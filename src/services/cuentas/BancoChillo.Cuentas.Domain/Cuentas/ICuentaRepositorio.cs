namespace BancoChillo.Cuentas.Domain.Cuentas;

public interface ICuentaRepositorio
{
    Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct);
    Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct);
    Task<Cuenta?> ObtenerParaMovimientoAsync(string numero, CancellationToken ct);
    Task<Cuenta?> ObtenerDetallePorNumeroAsync(string numero, CancellationToken ct);
    Task<TipoCuenta?> ObtenerTipoCuentaAsync(int id, CancellationToken ct);
    Task<string> ObtenerSiguienteNumeroAsync(CancellationToken ct);
    Task<Movimiento?> ObtenerMovimientoPorOperacionAsync(Guid cuentaId, Guid idOperacionOrigen, string tipo, CancellationToken ct);
    Task<IReadOnlyList<Movimiento>> ListarMovimientosAsync(
        Guid cuentaId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? tipo,
        int pagina,
        int tamanio,
        CancellationToken ct);
    Task<int> ContarMovimientosAsync(
        Guid cuentaId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        string? tipo,
        CancellationToken ct);
    Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct);
    void Agregar(Cuenta cuenta);
    void Agregar(Movimiento movimiento);
    Task GuardarCambiosAsync(CancellationToken ct);
    Task<ResultadoGuardadoMovimiento> GuardarMovimientoAsync(CancellationToken ct);
    Task<T> EjecutarConBloqueoAsync<T>(string numero, Func<Task<T>> operacion, CancellationToken ct);
    Task<T> EjecutarConBloqueoAsync<T>(
        string numeroOrigen,
        string numeroDestino,
        Func<Task<T>> operacion,
        CancellationToken ct);
}
