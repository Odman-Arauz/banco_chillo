using System.Text.Json;
using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.Auth.Infrastructure.Persistencia;

namespace BancoChillo.Auth.Infrastructure.Mensajeria;

/// <summary>
/// Persiste eventos de integración en auth_bc.outbox_mensajes dentro de la misma transacción del DbContext.
/// </summary>
public sealed class PublicadorEventosOutbox(AuthDbContext db) : IPublicadorEventos
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web);

    public Task EncolarAsync(EventoIntegracion evento, CancellationToken ct)
    {
        var contenido = JsonSerializer.Serialize(evento, OpcionesJson);
        var mensaje = MensajeOutbox.Crear(evento.EventoId, evento.Tipo, contenido, evento.OcurridoEn);
        db.OutboxMensajes.Add(mensaje);
        return Task.CompletedTask;
    }
}
