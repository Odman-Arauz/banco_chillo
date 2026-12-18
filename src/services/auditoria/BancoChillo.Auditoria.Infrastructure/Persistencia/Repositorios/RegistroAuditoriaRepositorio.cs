using BancoChillo.Auditoria.Domain.Registros;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Auditoria.Infrastructure.Persistencia.Repositorios;

public sealed class RegistroAuditoriaRepositorio(AuditoriaDbContext db) : IRegistroAuditoriaRepositorio
{
    private const long ClaveBloqueoCadena = 9009;

    public Task<string?> ObtenerUltimoHashAsync(CancellationToken ct) =>
        db.RegistrosAuditoria
            .AsNoTracking()
            .OrderByDescending(r => r.Id)
            .Select(r => r.HashIntegridad)
            .FirstOrDefaultAsync(ct);

    public async Task<bool> RegistrarEventoProcesadoAsync(Guid eventoId, CancellationToken ct)
    {
        var filasInsertadas = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO auditoria_bc.eventos_procesados (evento_id)
            VALUES ({eventoId})
            ON CONFLICT (evento_id) DO NOTHING
            """,
            ct);

        return filasInsertadas == 1;
    }

    public Task<RegistroAuditoria?> ObtenerPorIdAsync(long id, CancellationToken ct) =>
        db.RegistrosAuditoria
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public void Agregar(RegistroAuditoria registro) => db.RegistrosAuditoria.Add(registro);

    public async Task<(IReadOnlyList<RegistroAuditoria> Datos, int Total)> ConsultarAsync(
        DateTime? desde,
        DateTime? hasta,
        Guid? usuarioId,
        string? tipoOperacion,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        var consulta = db.RegistrosAuditoria.AsNoTracking().AsQueryable();

        if (desde.HasValue)
        {
            consulta = consulta.Where(r => r.FechaTimestamp >= desde.Value);
        }

        if (hasta.HasValue)
        {
            consulta = consulta.Where(r => r.FechaTimestamp <= hasta.Value);
        }

        if (usuarioId.HasValue)
        {
            consulta = consulta.Where(r => r.UsuarioId == usuarioId.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipoOperacion))
        {
            consulta = consulta.Where(r => r.TipoOperacion == tipoOperacion);
        }

        var total = await consulta.CountAsync(ct);

        var datos = await consulta
            .OrderByDescending(r => r.FechaTimestamp)
            .ThenByDescending(r => r.Id)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

        return (datos, total);
    }

    public async Task<IReadOnlyList<RegistroAuditoria>> ObtenerLoteCadenaAsync(
        long ultimoId,
        int tamanio,
        CancellationToken ct) =>
        await db.RegistrosAuditoria
            .AsNoTracking()
            .Where(r => r.Id > ultimoId)
            .OrderBy(r => r.Id)
            .Take(tamanio)
            .ToListAsync(ct);

    public Task GuardarCambiosAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<T> EjecutarEnTransaccionExclusivaAsync<T>(
        Func<CancellationToken, Task<T>> accion,
        CancellationToken ct)
    {
        if (!db.Database.IsRelational())
        {
            return await accion(ct);
        }

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);

        // Serializa el cálculo de hash entre transacciones concurrentes para que no lean el mismo último hash.
        await db.Database.ExecuteSqlRawAsync(
            $"SELECT pg_advisory_xact_lock({ClaveBloqueoCadena});",
            ct);

        var resultado = await accion(ct);
        await transaccion.CommitAsync(ct);
        return resultado;
    }
}
