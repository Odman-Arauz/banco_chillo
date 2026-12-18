using System.Text.Json;

namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Sobre común de todos los eventos entre microservicios (contrato del Issue #45, ADR-0009).
/// Se serializa en camelCase: { "eventoId", "tipo", "ocurridoEn", "usuarioId", "servicioOrigen",
/// "ipOrigen", "correlacionId", "datos" }.
/// NUNCA pongas en <see cref="Datos"/> claves, tokens, cédulas ni números de cuenta completos:
/// las cuentas van enmascaradas (******0001).
/// </summary>
public sealed record EventoIntegracion
{
    /// <summary>Identificador único. El consumidor lo usa para ignorar un evento que ya procesó.</summary>
    public Guid EventoId { get; init; } = Guid.NewGuid();

    /// <summary>Routing key en RabbitMQ: &lt;servicio&gt;.&lt;entidad&gt;.&lt;acción&gt;. Usa <see cref="TiposEvento"/>.</summary>
    public required string Tipo { get; init; }

    public DateTimeOffset OcurridoEn { get; init; } = DateTimeOffset.UtcNow;

    /// <summary>Usuario que hizo la operación (cajero, socio, administrador).</summary>
    public Guid? UsuarioId { get; init; }

    /// <summary>Nombre corto del servicio que publica: auth, cajeros, transacciones…</summary>
    public required string ServicioOrigen { get; init; }

    public string? IpOrigen { get; init; }

    /// <summary>Mismo valor en todos los servicios que tocan una operación (se completa en el Issue #52).</summary>
    public Guid? CorrelacionId { get; init; }

    /// <summary>Datos propios del evento (un objeto anónimo o un record).</summary>
    public required object Datos { get; init; }

    /// <summary>Opciones únicas de serialización para que todos los servicios produzcan el mismo JSON.</summary>
    public static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    public string AJson() => JsonSerializer.Serialize(this, OpcionesJson);
}
