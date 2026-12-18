using BancoChillo.Cajeros.Domain.Operaciones;

namespace BancoChillo.Cajeros.Tests.Operaciones;

internal sealed class RelojFijo(DateTimeOffset inicio) : TimeProvider
{
    private DateTimeOffset _ahora = inicio;

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Avanzar(TimeSpan delta) => _ahora = _ahora.Add(delta);
}

internal sealed class RepositorioOperacionesEnMemoria : IOperacionVentanillaRepositorio
{
    private readonly Dictionary<Guid, SesionCajaOperacion> _sesiones = [];
    private readonly List<OperacionVentanilla> _operaciones = [];
    private readonly List<AutorizacionRetiro> _autorizaciones = [];
    private readonly Dictionary<(string Rol, string Tipo), decimal> _limites = new()
    {
        [("ROLE_CAJERO", TipoOperacionVentanilla.Retiro)] = 1999.99m,
        [("ROLE_CAJERO", TipoOperacionVentanilla.Deposito)] = 5000.00m,
    };

    public bool FallarAlGuardar { get; set; }
    public IReadOnlyList<OperacionVentanilla> Operaciones => _operaciones;

    public void AgregarSesion(SesionCajaOperacion sesion) => _sesiones[sesion.Id] = sesion;

    public Task<T> EjecutarEnTransaccionAsync<T>(Func<CancellationToken, Task<T>> accion, CancellationToken ct) =>
        accion(ct);

    public Task<SesionCajaOperacion?> ObtenerSesionParaActualizarAsync(Guid sesionCajaId, CancellationToken ct) =>
        Task.FromResult(_sesiones.GetValueOrDefault(sesionCajaId));

    public Task<SesionCajaOperacion?> ObtenerSesionLecturaAsync(Guid sesionCajaId, CancellationToken ct) =>
        Task.FromResult(_sesiones.GetValueOrDefault(sesionCajaId));

    public Task<OperacionVentanilla?> ObtenerPorClaveIdempotenciaAsync(Guid claveIdempotencia, CancellationToken ct) =>
        Task.FromResult(_operaciones.FirstOrDefault(o => o.ClaveIdempotencia == claveIdempotencia));

    public Task<bool> ExisteReversoAsync(Guid operacionOriginalId, CancellationToken ct) =>
        Task.FromResult(_operaciones.Any(o => o.OperacionReversadaId == operacionOriginalId));

    public Task<decimal?> ObtenerLimiteOperacionAsync(string rol, string tipo, CancellationToken ct) =>
        Task.FromResult(_limites.TryGetValue((rol, tipo), out var limite) ? (decimal?)limite : null);

    public Task<(decimal TotalDepositos, decimal TotalRetiros)> ObtenerTotalesSesionAsync(
        Guid sesionCajaId,
        CancellationToken ct)
    {
        var depositos = _operaciones
            .Where(o => o.SesionCajaId == sesionCajaId && o.Tipo == TipoOperacionVentanilla.Deposito)
            .Sum(o => o.Monto);
        var retiros = _operaciones
            .Where(o => o.SesionCajaId == sesionCajaId && o.Tipo == TipoOperacionVentanilla.Retiro)
            .Sum(o => o.Monto);

        return Task.FromResult((depositos, retiros));
    }

    public void AgregarOperacion(OperacionVentanilla operacion) => _operaciones.Add(operacion);

    public Task<AutorizacionRetiro?> ObtenerAutorizacionAsync(Guid autorizacionId, CancellationToken ct) =>
        Task.FromResult(_autorizaciones.FirstOrDefault(a => a.Id == autorizacionId));

    public Task<bool> AutorizacionYaUtilizadaAsync(Guid autorizacionId, CancellationToken ct) =>
        Task.FromResult(_operaciones.Any(o => o.AutorizacionId == autorizacionId));

    public void AgregarAutorizacion(AutorizacionRetiro autorizacion) => _autorizaciones.Add(autorizacion);

    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        if (FallarAlGuardar)
        {
            _operaciones.RemoveAt(_operaciones.Count - 1);
            throw new InvalidOperationException("Fallo simulado al confirmar guardado en base local.");
        }

        return Task.CompletedTask;
    }

    public Task<(IReadOnlyList<OperacionVentanilla> Datos, int Total)> ConsultarOperacionesAsync(
        Guid? cajeroId,
        Guid? sesionId,
        string? tipo,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        IEnumerable<OperacionVentanilla> consulta = _operaciones;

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

        var filtradas = consulta
            .OrderByDescending(o => o.CreadoEn)
            .ToList();
        var paginaDatos = filtradas
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToList();

        return Task.FromResult<(IReadOnlyList<OperacionVentanilla>, int)>((paginaDatos, filtradas.Count));
    }

    public Task<OperacionVentanilla?> ObtenerOperacionPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(_operaciones.FirstOrDefault(o => o.Id == id));
}
