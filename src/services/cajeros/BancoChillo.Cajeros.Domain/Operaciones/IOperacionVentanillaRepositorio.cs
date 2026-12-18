namespace BancoChillo.Cajeros.Domain.Operaciones;

public sealed record SesionCajaOperacion(Guid Id, Guid CajeroId, decimal SaldoInicial, string Estado);

public interface IOperacionVentanillaRepositorio
{
    Task<T> EjecutarEnTransaccionAsync<T>(Func<CancellationToken, Task<T>> accion, CancellationToken ct);
    Task<SesionCajaOperacion?> ObtenerSesionParaActualizarAsync(Guid sesionCajaId, CancellationToken ct);
    Task<SesionCajaOperacion?> ObtenerSesionLecturaAsync(Guid sesionCajaId, CancellationToken ct);
    Task<OperacionVentanilla?> ObtenerPorClaveIdempotenciaAsync(Guid claveIdempotencia, CancellationToken ct);
    Task<bool> ExisteReversoAsync(Guid operacionOriginalId, CancellationToken ct);
    Task<decimal?> ObtenerLimiteOperacionAsync(string rol, string tipo, CancellationToken ct);
    Task<(decimal TotalDepositos, decimal TotalRetiros)> ObtenerTotalesSesionAsync(Guid sesionCajaId, CancellationToken ct);
    void AgregarOperacion(OperacionVentanilla operacion);
    Task<AutorizacionRetiro?> ObtenerAutorizacionAsync(Guid autorizacionId, CancellationToken ct);
    Task<bool> AutorizacionYaUtilizadaAsync(Guid autorizacionId, CancellationToken ct);
    void AgregarAutorizacion(AutorizacionRetiro autorizacion);
    Task GuardarCambiosAsync(CancellationToken ct);
    Task<(IReadOnlyList<OperacionVentanilla> Datos, int Total)> ConsultarOperacionesAsync(
        Guid? cajeroId,
        Guid? sesionId,
        string? tipo,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        int pagina,
        int tamanio,
        CancellationToken ct);
    Task<OperacionVentanilla?> ObtenerOperacionPorIdAsync(Guid id, CancellationToken ct);
}
