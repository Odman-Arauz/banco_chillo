namespace BancoChillo.Cuentas.Domain.Cuentas;

public interface ICuentaRepositorio
{
    Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct);
    Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct);
    Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct);
    Task<ResultadoMovimientoCuenta> RegistrarMovimientoAsync(
        string numero,
        string tipo,
        decimal monto,
        string referencia,
        string origen,
        Guid idOperacionOrigen,
        CancellationToken ct);
}
