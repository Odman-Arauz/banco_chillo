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
