using BancoChillo.BuildingBlocks.Domain;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Punto de entrada para publicar eventos desde un caso de uso.
/// <see cref="Encolar"/> NO envía nada a RabbitMQ: agrega el evento al mismo DbContext que la operación,
/// así ambos se guardan en la misma transacción al llamar a SaveChanges. El envío lo hace <see cref="DespachadorOutbox{TContexto}"/>.
/// Si el evento no trae CorrelacionId, se usa el de la petición en curso (spec-0052, regla RC-02):
/// así el consumidor (ej. Auditoría) puede seguir la misma operación sin que cada handler lo copie a mano.
/// </summary>
public interface IPublicadorEventos
{
    void Encolar(EventoIntegracion evento);
}

public sealed class PublicadorEventos<TContexto>(TContexto contexto) : IPublicadorEventos
    where TContexto : DbContext
{
    public void Encolar(EventoIntegracion evento)
    {
        // Correlacion.Actual siempre es un UUID válido (lo normaliza el middleware) o null fuera de una petición.
        var conCorrelacion = evento.CorrelacionId is null && Guid.TryParse(Correlacion.Actual, out var idActual)
            ? evento with { CorrelacionId = idActual }
            : evento;

        contexto.Set<MensajeOutbox>().Add(MensajeOutbox.Crear(conCorrelacion));
    }
}
