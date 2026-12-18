using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Denominaciones;
using BancoChillo.Cajeros.Domain.Sesiones;
using BancoChillo.Cajeros.Domain.Ventanillas;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Repositorios;

public sealed class FlujoCajaRepositorio(CajerosDbContext db) : IFlujoCajaRepositorio
{
    public async Task<IReadOnlyList<Denominacion>> ListarDenominacionesActivasAsync(CancellationToken ct) =>
        await db.Denominaciones
            .AsNoTracking()
            .Where(d => d.Activa)
            .OrderByDescending(d => d.Valor)
            .ThenBy(d => d.Tipo)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Denominacion>> ObtenerDenominacionesActivasAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct) =>
        await db.Denominaciones
            .Where(d => d.Activa && ids.Contains(d.Id))
            .ToListAsync(ct);

    public Task<Ventanilla?> ObtenerVentanillaAsync(int id, CancellationToken ct) =>
        db.Ventanillas.FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<AsignacionVentanilla?> ObtenerAsignacionVigentePorCajeroAsync(Guid cajeroId, CancellationToken ct) =>
        db.AsignacionesVentanilla.FirstOrDefaultAsync(a => a.CajeroId == cajeroId && a.VigenteHasta == null, ct);

    public Task<AsignacionVentanilla?> ObtenerAsignacionVigentePorVentanillaAsync(int ventanillaId, CancellationToken ct) =>
        db.AsignacionesVentanilla.FirstOrDefaultAsync(a => a.VentanillaId == ventanillaId && a.VigenteHasta == null, ct);

    public Task<SesionCaja?> ObtenerSesionAbiertaPorCajeroAsync(Guid cajeroId, CancellationToken ct) =>
        db.SesionesCaja.FirstOrDefaultAsync(s => s.CajeroId == cajeroId && s.Estado == "ABIERTA", ct);

    public async Task<IReadOnlyList<AperturaDenominacion>> ObtenerDesgloseAsync(Guid sesionCajaId, CancellationToken ct) =>
        await db.AperturaDenominaciones
            .AsNoTracking()
            .Where(a => a.SesionCajaId == sesionCajaId)
            .OrderByDescending(a => a.ValorUnitario)
            .ThenBy(a => a.DenominacionId)
            .ToListAsync(ct);

    public void AgregarAsignacion(AsignacionVentanilla asignacion) => db.AsignacionesVentanilla.Add(asignacion);

    public Task GuardarAsignacionAsync(CancellationToken ct) => GuardarConConflictoAsync(ct,
        "El cajero o la ventanilla ya tiene una asignación vigente.");

    public async Task GuardarAperturaAsync(
        Ventanilla ventanilla,
        SesionCaja sesion,
        IReadOnlyCollection<AperturaDenominacion> desglose,
        CancellationToken ct)
    {
        db.Entry(ventanilla).Property(v => v.Estado).IsModified = true;
        db.SesionesCaja.Add(sesion);
        db.AperturaDenominaciones.AddRange(desglose);
        await GuardarConConflictoAsync(ct, "El cajero o la ventanilla ya tiene una caja abierta.");
    }

    private async Task GuardarConConflictoAsync(CancellationToken ct, string mensaje)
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
            throw new ExcepcionConflicto(mensaje);
        }
    }
}
