using BancoChillo.Transacciones.Domain.Entities;
using BancoChillo.Transacciones.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BancoChillo.Transacciones.Infrastructure.Persistencia.Repositorios;

public sealed class TransferenciaRepositorio(TransaccionesDbContext db) : ITransferenciaRepositorio
{
    public Task<ClaveIdempotencia?> ObtenerClaveAsync(Guid clave, CancellationToken ct) =>
        db.ClavesIdempotencia.AsNoTracking().FirstOrDefaultAsync(x => x.Clave == clave, ct);

    public async Task<bool> GuardarResultadoAsync(
        Transferencia transferencia,
        ClaveIdempotencia clave,
        EventoOutbox? evento,
        CancellationToken ct)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        db.Transferencias.Add(transferencia);
        db.ClavesIdempotencia.Add(clave);
        if (evento is not null)
        {
            db.EventosOutbox.Add(evento);
        }

        try
        {
            await db.SaveChangesAsync(ct);
            await transaccion.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateException excepcion) when (EsClaveDuplicada(excepcion))
        {
            await transaccion.RollbackAsync(ct);
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<IReadOnlyList<Transferencia>> ListarPropiasAsync(
        Guid usuarioId,
        int pagina,
        int tamanio,
        CancellationToken ct) =>
        await db.Transferencias.AsNoTracking()
            .Where(x => x.SolicitadoPor == usuarioId)
            .OrderByDescending(x => x.FechaCreacion)
            .ThenByDescending(x => x.Id)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

    public Task<int> ContarPropiasAsync(Guid usuarioId, CancellationToken ct) =>
        db.Transferencias.AsNoTracking().CountAsync(x => x.SolicitadoPor == usuarioId, ct);

    public Task<Transferencia?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        db.Transferencias.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);

    private static bool EsClaveDuplicada(DbUpdateException excepcion) =>
        excepcion.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "transferencias_clave_idempotencia_key" or "claves_idempotencia_pkey",
        };
}
