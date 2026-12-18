using System.Reflection;
using BancoChillo.Cajeros.Domain.Denominaciones;
using BancoChillo.Cajeros.Domain.Sesiones;
using BancoChillo.Cajeros.Domain.Ventanillas;

namespace BancoChillo.Cajeros.Tests.Sesiones;

internal sealed class RepositorioFlujoCajaEnMemoria : IFlujoCajaRepositorio
{
    private readonly List<Denominacion> _denominaciones = [];
    private readonly List<Ventanilla> _ventanillas = [];
    private readonly List<AsignacionVentanilla> _asignaciones = [];
    private readonly List<SesionCaja> _sesiones = [];
    private readonly List<AperturaDenominacion> _desgloses = [];

    public int VecesGuardado { get; private set; }
    public IReadOnlyList<SesionCaja> Sesiones => _sesiones;
    public IReadOnlyList<AperturaDenominacion> Desgloses => _desgloses;

    public Denominacion AgregarDenominacion(int id, string tipo, decimal valor, bool activa = true)
    {
        var denominacion = Denominacion.Crear(tipo, valor, activa);
        AsignarId(denominacion, id);
        _denominaciones.Add(denominacion);
        return denominacion;
    }

    public Ventanilla AgregarVentanilla(int id, string estado = EstadoVentanilla.Disponible)
    {
        var ventanilla = Ventanilla.Crear(1, id, TipoVentanilla.General);
        AsignarId(ventanilla, id);
        if (estado == EstadoVentanilla.Ocupada)
        {
            ventanilla.Ocupar();
        }

        _ventanillas.Add(ventanilla);
        return ventanilla;
    }

    public void AgregarAsignacionSemilla(AsignacionVentanilla asignacion) => _asignaciones.Add(asignacion);

    public Task<IReadOnlyList<Denominacion>> ListarDenominacionesActivasAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Denominacion>>(_denominaciones
            .Where(d => d.Activa)
            .OrderByDescending(d => d.Valor)
            .ThenBy(d => d.Tipo)
            .ToList());

    public Task<IReadOnlyList<Denominacion>> ObtenerDenominacionesActivasAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Denominacion>>(_denominaciones
            .Where(d => d.Activa && ids.Contains(d.Id))
            .ToList());

    public Task<Ventanilla?> ObtenerVentanillaAsync(int id, CancellationToken ct) =>
        Task.FromResult(_ventanillas.FirstOrDefault(v => v.Id == id));

    public Task<AsignacionVentanilla?> ObtenerAsignacionVigentePorCajeroAsync(Guid cajeroId, CancellationToken ct) =>
        Task.FromResult(_asignaciones.FirstOrDefault(a => a.CajeroId == cajeroId && a.VigenteHasta is null));

    public Task<AsignacionVentanilla?> ObtenerAsignacionVigentePorVentanillaAsync(int ventanillaId, CancellationToken ct) =>
        Task.FromResult(_asignaciones.FirstOrDefault(a => a.VentanillaId == ventanillaId && a.VigenteHasta is null));

    public Task<SesionCaja?> ObtenerSesionAbiertaPorCajeroAsync(Guid cajeroId, CancellationToken ct) =>
        Task.FromResult(_sesiones.FirstOrDefault(s => s.CajeroId == cajeroId && s.Estado == "ABIERTA"));

    public Task<IReadOnlyList<AperturaDenominacion>> ObtenerDesgloseAsync(Guid sesionCajaId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AperturaDenominacion>>(_desgloses
            .Where(a => a.SesionCajaId == sesionCajaId)
            .ToList());

    public void AgregarAsignacion(AsignacionVentanilla asignacion) => _asignaciones.Add(asignacion);

    public Task GuardarAsignacionAsync(CancellationToken ct)
    {
        VecesGuardado++;
        return Task.CompletedTask;
    }

    public Task GuardarAperturaAsync(
        Ventanilla ventanilla,
        SesionCaja sesion,
        IReadOnlyCollection<AperturaDenominacion> desglose,
        CancellationToken ct)
    {
        _sesiones.Add(sesion);
        _desgloses.AddRange(desglose);
        VecesGuardado++;
        return Task.CompletedTask;
    }

    private static void AsignarId<T>(T entidad, int id) where T : class =>
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entidad, id);
}
