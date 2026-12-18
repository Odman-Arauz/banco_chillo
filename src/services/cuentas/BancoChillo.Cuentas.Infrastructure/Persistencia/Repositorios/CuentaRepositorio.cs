using System.Globalization;
using BancoChillo.Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Repositorios;

public sealed class CuentaRepositorio(CuentasDbContext db) : ICuentaRepositorio
{
    public async Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct) =>
        await db.Cuentas
            .AsNoTracking()
            .Include(x => x.TipoCuenta)
            .Where(x => x.SocioId == socioId)
            .OrderBy(x => x.Numero)
            .ToListAsync(ct);

    public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
        db.Cuentas.AsNoTracking().FirstOrDefaultAsync(x => x.Numero == numero, ct);

    public Task<Cuenta?> ObtenerParaMovimientoAsync(string numero, CancellationToken ct) =>
        db.Cuentas.Include(x => x.Socio).FirstOrDefaultAsync(x => x.Numero == numero, ct);

    public Task<Cuenta?> ObtenerDetallePorNumeroAsync(string numero, CancellationToken ct) =>
        db.Cuentas.AsNoTracking()
            .Include(x => x.Socio)
            .Include(x => x.TipoCuenta)
            .FirstOrDefaultAsync(x => x.Numero == numero, ct);

    public Task<TipoCuenta?> ObtenerTipoCuentaAsync(int id, CancellationToken ct) =>
        db.TiposCuenta.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<string> ObtenerSiguienteNumeroAsync(CancellationToken ct)
    {
        var siguiente = await db.Database
            .SqlQueryRaw<long>("SELECT nextval('cuentas_bc.seq_numero_cuenta') AS \"Value\"")
            .SingleAsync(ct);
        return siguiente.ToString(CultureInfo.InvariantCulture);
    }

    public Task<Movimiento?> ObtenerMovimientoPorOperacionAsync(
        Guid cuentaId,
        Guid idOperacionOrigen,
        string tipo,
        CancellationToken ct) =>
        db.Movimientos.AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.CuentaId == cuentaId &&
                     x.IdOperacionOrigen == idOperacionOrigen &&
                     x.Tipo == tipo,
                ct);

    public async Task<IReadOnlyList<Movimiento>> ListarMovimientosAsync(
        Guid cuentaId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? tipo,
        int pagina,
        int tamanio,
        CancellationToken ct) =>
        await FiltrarMovimientos(cuentaId, desde, hasta, tipo)
            .OrderByDescending(x => x.CreadoEn)
            .ThenByDescending(x => x.Id)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

    public Task<int> ContarMovimientosAsync(
        Guid cuentaId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? tipo,
        CancellationToken ct) =>
        FiltrarMovimientos(cuentaId, desde, hasta, tipo).CountAsync(ct);

    // Una cuenta BLOQUEADA sigue teniendo saldo: solo las CERRADAS permiten dar de baja al socio.
    public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
        db.Cuentas.AnyAsync(x => x.SocioId == socioId && x.Estado != EstadoCuenta.Cerrada, ct);

    public void Agregar(Cuenta cuenta) => db.Cuentas.Add(cuenta);

    public void Agregar(Movimiento movimiento) => db.Movimientos.Add(movimiento);

    public Task GuardarCambiosAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<ResultadoGuardadoMovimiento> GuardarMovimientoAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return ResultadoGuardadoMovimiento.Guardado;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return ResultadoGuardadoMovimiento.ConflictoConcurrencia;
        }
        catch (DbUpdateException excepcion) when (
            excepcion.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "ux_movimientos_idempotencia",
            })
        {
            db.ChangeTracker.Clear();
            return ResultadoGuardadoMovimiento.OperacionDuplicada;
        }
    }

    public async Task<T> EjecutarConBloqueoAsync<T>(
        string numero,
        Func<Task<T>> operacion,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        _ = await db.Cuentas
            .FromSqlInterpolated($"SELECT * FROM cuentas_bc.cuentas WHERE numero = {numero} FOR UPDATE")
            .ToListAsync(ct);

        var resultado = await operacion();
        await transaccion.CommitAsync(ct);
        return resultado;
    }

    public async Task<T> EjecutarConBloqueoAsync<T>(
        string numeroOrigen,
        string numeroDestino,
        Func<Task<T>> operacion,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        foreach (var numero in new[] { numeroOrigen, numeroDestino }
                     .Distinct(StringComparer.Ordinal)
                     .OrderBy(x => x, StringComparer.Ordinal))
        {
            _ = await db.Cuentas
                .FromSqlInterpolated(
                    $"SELECT * FROM cuentas_bc.cuentas WHERE numero = {numero} FOR UPDATE")
                .ToListAsync(ct);
        }

        var resultado = await operacion();
        await transaccion.CommitAsync(ct);
        return resultado;
    }

    private IQueryable<Movimiento> FiltrarMovimientos(
        Guid cuentaId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? tipo)
    {
        var consulta = db.Movimientos.AsNoTracking().Where(x => x.CuentaId == cuentaId);
        if (desde.HasValue)
        {
            consulta = consulta.Where(x => x.CreadoEn >= desde.Value);
        }

        if (hasta.HasValue)
        {
            consulta = consulta.Where(x => x.CreadoEn <= hasta.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            consulta = consulta.Where(x => x.Tipo == tipo);
        }

        return consulta;
    }
}
