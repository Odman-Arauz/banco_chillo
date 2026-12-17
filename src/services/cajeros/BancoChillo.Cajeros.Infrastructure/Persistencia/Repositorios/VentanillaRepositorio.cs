using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Ventanillas;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Repositorios;

public sealed class VentanillaRepositorio(CajerosDbContext db) : IVentanillaRepositorio
{
    public Task<Ventanilla?> ObtenerPorIdAsync(int id, CancellationToken ct) =>
        db.Ventanillas.FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<IReadOnlyList<Ventanilla>> ListarPorAgenciaAsync(int agenciaId, CancellationToken ct) =>
        await db.Ventanillas
            .AsNoTracking()
            .Where(v => v.AgenciaId == agenciaId)
            .OrderBy(v => v.NumeroVentanilla)
            .ToListAsync(ct);

    public Task<bool> ExisteNumeroAsync(int agenciaId, int numeroVentanilla, int? excluirId, CancellationToken ct) =>
        db.Ventanillas.AnyAsync(v =>
            v.AgenciaId == agenciaId &&
            v.NumeroVentanilla == numeroVentanilla &&
            (!excluirId.HasValue || v.Id != excluirId.Value), ct);

    public Task<bool> TieneCajaAbiertaAsync(int ventanillaId, CancellationToken ct) =>
        db.Database.SqlQuery<bool>($"""
            SELECT EXISTS (
                SELECT 1
                FROM cajeros_bc.sesiones_caja
                WHERE ventanilla_id = {ventanillaId}
                  AND estado = 'ABIERTA'
            ) AS "Value"
            """).SingleAsync(ct);

    public void Agregar(Ventanilla ventanilla) => db.Ventanillas.Add(ventanilla);

    public async Task GuardarCambiosAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException excepcion) when (excepcion.GetBaseException() is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        })
        {
            throw new ExcepcionConflicto("Ya existe una ventanilla con ese número para la agencia.");
        }
    }
}