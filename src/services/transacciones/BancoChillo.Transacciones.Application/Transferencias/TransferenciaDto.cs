using BancoChillo.Transacciones.Domain.Entities;
using BancoChillo.Transacciones.Domain.Enums;

namespace BancoChillo.Transacciones.Application.Transferencias;

public sealed record TransferenciaRespuestaDto(
    Guid Id,
    string Tipo,
    decimal Monto,
    string Concepto,
    string Estado,
    string? MotivoRechazo,
    DateTimeOffset CreadoEn,
    Guid? MovimientoDebitoId = null,
    Guid? MovimientoCreditoId = null,
    decimal? SaldoOrigen = null,
    decimal? SaldoDestino = null)
{
    public static TransferenciaRespuestaDto DesdeEntidad(Transferencia transferencia) =>
        new(
            transferencia.Id,
            transferencia.Tipo,
            transferencia.Monto,
            transferencia.Concepto,
            transferencia.Estado == EstadoTransferencia.Completada ? "COMPLETADA" : "RECHAZADA",
            transferencia.MotivoRechazo,
            transferencia.FechaCreacion);
}

public sealed record ResultadoSolicitudTransferencia(
    int CodigoHttp,
    TransferenciaRespuestaDto Respuesta);

public sealed record ResultadoPaginadoTransferencias(
    IReadOnlyList<TransferenciaRespuestaDto> Datos,
    int Pagina,
    int Tamanio,
    int Total);
