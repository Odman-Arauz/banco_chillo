using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;

namespace BancoChillo.Cuentas.Tests.Socios;

public sealed class RepositorioSociosEnMemoria : ISocioRepositorio
{
    private readonly List<Socio> _socios = [];
    public int VecesGuardado { get; private set; }

    public Task<Socio?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(_socios.FirstOrDefault(x => x.Id == id));

    public Task<Socio?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        Task.FromResult(_socios.FirstOrDefault(x => x.UsuarioId == usuarioId));

    public Task<bool> ExisteIdentificacionAsync(string identificacion, CancellationToken ct) =>
        Task.FromResult(_socios.Any(x => x.Identificacion == identificacion));

    public Task<IReadOnlyList<Socio>> ListarAsync(
        string? busqueda,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        var consulta = _socios.Where(x => x.Estado == EstadoSocio.Activo).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(x =>
                x.Identificacion.Contains(busqueda) ||
                x.Nombres.Contains(busqueda, StringComparison.OrdinalIgnoreCase) ||
                x.Apellidos.Contains(busqueda, StringComparison.OrdinalIgnoreCase));
        }

        IReadOnlyList<Socio> resultado = consulta
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToList();
        return Task.FromResult(resultado);
    }

    public Task<int> ContarAsync(string? busqueda, CancellationToken ct)
    {
        var consulta = _socios.Where(x => x.Estado == EstadoSocio.Activo).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            consulta = consulta.Where(x =>
                x.Identificacion.Contains(busqueda) ||
                x.Nombres.Contains(busqueda, StringComparison.OrdinalIgnoreCase) ||
                x.Apellidos.Contains(busqueda, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult(consulta.Count());
    }

    public void Agregar(Socio socio)
    {
        _socios.Add(socio);
    }

    public void AgregarDirecto(Socio socio)
    {
        _socios.Add(socio);
    }

    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        VecesGuardado++;
        return Task.CompletedTask;
    }
}

public sealed class RepositorioCuentasEnMemoria : ICuentaRepositorio
{
    public bool TieneCuentaActiva { get; set; }

    public Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Cuenta>>([]);

    public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
        Task.FromResult<Cuenta?>(null);

    public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
        Task.FromResult(TieneCuentaActiva);

    public Task<ResultadoMovimientoCuenta> RegistrarMovimientoAsync(
        string numero,
        string tipo,
        decimal monto,
        string referencia,
        string origen,
        Guid idOperacionOrigen,
        CancellationToken ct) =>
        throw new NotSupportedException();
}
