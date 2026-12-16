namespace BancoChillo.Auth.Application.Servicios;

public static class TiposEventoAuth
{
    public const string SesionIniciada = "auth.sesion.iniciada";
}

/// <summary>
/// Sobre estándar de eventos de integración (exchange banco_chillo.eventos).
/// Contrato temporal local mientras se integra BancoChillo.BuildingBlocks.Mensajeria (#45).
/// </summary>
public sealed record EventoIntegracion(
    Guid EventoId,
    string Tipo,
    DateTimeOffset OcurridoEn,
    Guid? UsuarioId,
    string ServicioOrigen,
    string? IpOrigen,
    Guid CorrelacionId,
    object Datos);

/// <summary>
/// Encola eventos de integración en la misma transacción de base de datos (Outbox Pattern).
/// </summary>
public interface IPublicadorEventos
{
    Task EncolarAsync(EventoIntegracion evento, CancellationToken ct);
}
