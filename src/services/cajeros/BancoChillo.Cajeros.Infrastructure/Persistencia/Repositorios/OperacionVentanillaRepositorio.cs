using BancoChillo.Cajeros.Domain.Operaciones;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Repositorios;

public sealed class OperacionVentanillaRepositorio(CajerosDbContext db) : IOperacionVentanillaRepositorio
{
    public async Task<T> EjecutarEnTransaccionAsync<T>(Func<CancellationToken, Task<T>> accion, CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null)
        {
            return await accion(ct);
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var resultado = await accion(ct);
        await transaccion.CommitAsync(ct);
        return resultado;
    }

    public async Task<SesionCajaOperacion?> ObtenerSesionParaActualizarAsync(Guid sesionCajaId, CancellationToken ct)
    {
        var filas = await db.Database
            .SqlQuery<SesionCajaFila>(
                $"""
                SELECT id, cajero_id, saldo_inicial, estado
                FROM cajeros_bc.sesiones_caja
                WHERE id = {sesionCajaId}
                FOR UPDATE
                """)
            .ToListAsync(ct);

        var fila = filas.FirstOrDefault();
        return fila is null
            ? null
            : new SesionCajaOperacion(fila.Id, fila.CajeroId, fila.SaldoInicial, fila.Estado);
    }

    public async Task<SesionCajaOperacion?> ObtenerSesionLecturaAsync(Guid sesionCajaId, CancellationToken ct)
    {
        var filas = await db.Database
            .SqlQuery<SesionCajaFila>(
                $"""
                SELECT id, cajero_id, saldo_inicial, estado
                FROM cajeros_bc.sesiones_caja
                WHERE id = {sesionCajaId}
                """)
            .ToListAsync(ct);

        var fila = filas.FirstOrDefault();
        return fila is null
            ? null
            : new SesionCajaOperacion(fila.Id, fila.CajeroId, fila.SaldoInicial, fila.Estado);
    }

    public Task<OperacionVentanilla?> ObtenerPorClaveIdempotenciaAsync(Guid claveIdempotencia, CancellationToken ct) =>
        db.OperacionesVentanilla
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.ClaveIdempotencia == claveIdempotencia, ct);

    public Task<bool> ExisteReversoAsync(Guid operacionOriginalId, CancellationToken ct) =>
        db.OperacionesVentanilla
            .AnyAsync(o => o.OperacionReversadaId == operacionOriginalId, ct);

    public async Task<decimal?> ObtenerLimiteOperacionAsync(string rol, string tipo, CancellationToken ct)
    {
        var filas = await db.Database
            .SqlQuery<LimiteFila>(
                $"""
                SELECT monto_maximo
                FROM cajeros_bc.limites_operacion
                WHERE rol = {rol} AND tipo = {tipo}
                LIMIT 1
                """)
            .ToListAsync(ct);

        return filas.FirstOrDefault()?.MontoMaximo;
    }

    public async Task<(decimal TotalDepositos, decimal TotalRetiros)> ObtenerTotalesSesionAsync(
        Guid sesionCajaId,
        CancellationToken ct)
    {
        var totales = await db.OperacionesVentanilla
            .AsNoTracking()
            .Where(o => o.SesionCajaId == sesionCajaId)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Depositos = g.Where(o => o.Tipo == TipoOperacionVentanilla.Deposito).Sum(o => o.Monto),
                Retiros = g.Where(o => o.Tipo == TipoOperacionVentanilla.Retiro).Sum(o => o.Monto),
            })
            .FirstOrDefaultAsync(ct);

        return totales is null ? (0m, 0m) : (totales.Depositos, totales.Retiros);
    }

    public void AgregarOperacion(OperacionVentanilla operacion) =>
        db.OperacionesVentanilla.Add(operacion);

    public Task<AutorizacionRetiro?> ObtenerAutorizacionAsync(Guid autorizacionId, CancellationToken ct) =>
        db.AutorizacionesRetiro
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == autorizacionId, ct);

    public Task<bool> AutorizacionYaUtilizadaAsync(Guid autorizacionId, CancellationToken ct) =>
        db.OperacionesVentanilla.AnyAsync(o => o.AutorizacionId == autorizacionId, ct);

    public void AgregarAutorizacion(AutorizacionRetiro autorizacion) =>
        db.AutorizacionesRetiro.Add(autorizacion);

    public Task GuardarCambiosAsync(CancellationToken ct) =>
        db.SaveChangesAsync(ct);

    public async Task<(IReadOnlyList<OperacionVentanilla> Datos, int Total)> ConsultarOperacionesAsync(
        Guid? cajeroId,
        Guid? sesionId,
        string? tipo,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        var consulta = db.OperacionesVentanilla.AsNoTracking().AsQueryable();

        if (cajeroId.HasValue)
        {
            consulta = consulta.Where(o => o.CajeroId == cajeroId.Value);
        }

        if (sesionId.HasValue)
        {
            consulta = consulta.Where(o => o.SesionCajaId == sesionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipo))
        {
            consulta = consulta.Where(o => o.Tipo == tipo.Trim().ToUpperInvariant());
        }

        if (desde.HasValue)
        {
            consulta = consulta.Where(o => o.CreadoEn >= desde.Value);
        }

        if (hasta.HasValue)
        {
            consulta = consulta.Where(o => o.CreadoEn <= hasta.Value);
        }

        var total = await consulta.CountAsync(ct);
        var datos = await consulta
            .OrderByDescending(o => o.CreadoEn)
            .ThenByDescending(o => o.Id)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

        return (datos, total);
    }

    public Task<OperacionVentanilla?> ObtenerOperacionPorIdAsync(Guid id, CancellationToken ct) =>
        db.OperacionesVentanilla
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    private sealed class SesionCajaFila
    {
        public Guid Id { get; init; }
        public Guid CajeroId { get; init; }
        public decimal SaldoInicial { get; init; }
        public string Estado { get; init; } = string.Empty;
    }

    private sealed class LimiteFila
    {
        public decimal MontoMaximo { get; init; }
    }
}
