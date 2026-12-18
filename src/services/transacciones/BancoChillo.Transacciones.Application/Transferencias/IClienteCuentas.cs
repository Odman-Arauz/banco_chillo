namespace BancoChillo.Transacciones.Application.Transferencias;

public interface IClienteCuentas
{
    Task<CuentaRemotaDto> ObtenerCuentaAsync(
        string numero,
        Guid correlacionId,
        CancellationToken ct);

    Task<ResultadoTransferenciaCuentas> TransferirInternamenteAsync(
        SolicitudTransferenciaInternaCuentas solicitud,
        Guid correlacionId,
        CancellationToken ct);
}

public sealed record CuentaRemotaDto(string Numero, Guid? SocioUsuarioId);

public sealed record SolicitudTransferenciaInternaCuentas(
    string NumeroOrigen,
    string NumeroDestino,
    decimal Monto,
    Guid IdOperacionOrigen);

public sealed record ResultadoTransferenciaCuentas(
    Guid? MovimientoDebitoId,
    decimal? SaldoOrigen,
    Guid? MovimientoCreditoId,
    decimal? SaldoDestino,
    Guid? SocioUsuarioIdOrigen,
    Guid? SocioUsuarioIdDestino,
    bool EsRepetido,
    bool EsRechazada,
    string? MotivoRechazo);

public sealed class ExcepcionServicioNoDisponible(string mensaje) : Exception(mensaje);

public sealed class ExcepcionUsuarioSinPermiso(string mensaje) : Exception(mensaje);
