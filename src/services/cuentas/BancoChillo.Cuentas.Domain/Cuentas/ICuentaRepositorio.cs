namespace BancoChillo.Cuentas.Domain.Cuentas;

public interface ICuentaRepositorio
{
    Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(int socioId, CancellationToken ct);
    Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct);
    Task<bool> TieneCuentasActivasAsync(int socioId, CancellationToken ct);
}
