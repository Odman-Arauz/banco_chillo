using System.Text.Json;
using BancoChillo.Cajeros.Application.Operaciones;
using BancoChillo.Cajeros.Domain.Operaciones;
using BancoChillo.Cajeros.Infrastructure.Persistencia;

namespace BancoChillo.Cajeros.Infrastructure.Mensajeria;

public sealed class PublicadorEventosCajeros(CajerosDbContext db, TimeProvider reloj)
    : IPublicadorEventos
{
    public void Encolar(Guid eventoId, string routingKey, object datos, Guid usuarioId, DateTimeOffset ocurridoEn)
    {
        var sobre = new
        {
            eventoId,
            tipo = routingKey,
            ocurridoEn = ocurridoEn.UtcDateTime,
            usuarioId,
            servicioOrigen = "cajeros",
            ipOrigen = (string?)null,
            correlacionId = eventoId,
            datos,
        };

        var contenido = JsonSerializer.Serialize(sobre, JsonSerializerOptions.Web);
        db.OutboxMensajes.Add(
            MensajeOutbox.Crear(eventoId, routingKey, contenido, reloj.GetUtcNow()));
    }
}
