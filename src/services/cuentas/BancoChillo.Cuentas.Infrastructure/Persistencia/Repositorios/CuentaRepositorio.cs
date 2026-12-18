using BancoChillo.BuildingBlocks.Application;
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
        db.Cuentas
            .AsNoTracking()
            .Include(x => x.TipoCuenta)
            .FirstOrDefaultAsync(x => x.Numero == numero, ct);

    // Una cuenta BLOQUEADA sigue teniendo saldo: solo las CERRADAS permiten dar de baja al socio.
    public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
        db.Cuentas.AnyAsync(x => x.SocioId == socioId && x.Estado != EstadoCuenta.Cerrada, ct);

    public async Task<ResultadoMovimientoCuenta> RegistrarMovimientoAsync(
        string numero,
        string tipo,
        decimal monto,
        string referencia,
        string origen,
        Guid idOperacionOrigen,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var cuenta = await db.Cuentas
            .FromSqlInterpolated(
                $"SELECT * FROM cuentas_bc.cuentas WHERE numero = {numero} FOR UPDATE")
            .SingleOrDefaultAsync(ct)
            ?? throw new ExcepcionNoEncontrado("Cuenta", numero);

        var existente = await db.Movimientos
            .SingleOrDefaultAsync(x => x.IdOperacionOrigen == idOperacionOrigen, ct);
        if (existente is not null)
        {
            if (!existente.CoincideCon(cuenta.Id, tipo, monto, referencia, origen))
            {
                throw new ExcepcionConflicto("La clave de idempotencia ya se utilizó con otros datos.");
            }

            await transaccion.CommitAsync(ct);
            return new ResultadoMovimientoCuenta(existente, true);
        }

        var saldoResultante = cuenta.AplicarMovimiento(tipo, monto);
        var movimiento = MovimientoCuenta.Crear(
            cuenta.Id,
            tipo,
            monto,
            saldoResultante,
            referencia,
            origen,
            idOperacionOrigen);
        db.Movimientos.Add(movimiento);

        try
        {
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return new ResultadoMovimientoCuenta(movimiento, false);
        }
        catch (DbUpdateException ex) when (
            ex.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "ux_movimientos_id_operacion_origen",
            })
        {
            await transaccion.RollbackAsync(ct);
            throw new ExcepcionConflicto("La clave de idempotencia ya se utilizó con otros datos.");
        }
    }
}
