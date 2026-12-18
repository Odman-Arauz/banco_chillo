using BancoChillo.Cajeros.Domain.Denominaciones;
using BancoChillo.Cajeros.Domain.Ventanillas;

namespace BancoChillo.Cajeros.Domain.Sesiones;

public interface IFlujoCajaRepositorio
{
    Task<IReadOnlyList<Denominacion>> ListarDenominacionesActivasAsync(CancellationToken ct);

    Task<IReadOnlyList<Denominacion>> ObtenerDenominacionesActivasAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct);

    Task<Ventanilla?> ObtenerVentanillaAsync(int id, CancellationToken ct);

    Task<AsignacionVentanilla?> ObtenerAsignacionVigentePorCajeroAsync(Guid cajeroId, CancellationToken ct);

    Task<AsignacionVentanilla?> ObtenerAsignacionVigentePorVentanillaAsync(int ventanillaId, CancellationToken ct);

    Task<SesionCaja?> ObtenerSesionAbiertaPorCajeroAsync(Guid cajeroId, CancellationToken ct);

    Task<IReadOnlyList<AperturaDenominacion>> ObtenerDesgloseAsync(Guid sesionCajaId, CancellationToken ct);

    void AgregarAsignacion(AsignacionVentanilla asignacion);

    Task GuardarAsignacionAsync(CancellationToken ct);

    Task GuardarAperturaAsync(
        Ventanilla ventanilla,
        SesionCaja sesion,
        IReadOnlyCollection<AperturaDenominacion> desglose,
        CancellationToken ct);
}
