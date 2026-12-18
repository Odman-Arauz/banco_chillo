using Microsoft.EntityFrameworkCore;

namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Punto de entrada para publicar eventos desde un caso de uso.
/// <see cref="Encolar"/> NO envía nada a RabbitMQ: agrega el evento al mismo DbContext que la operación,
/// así ambos se guardan en la misma transacción al llamar a SaveChanges. El envío lo hace <see cref="DespachadorOutbox{TContexto}"/>.
/// </summary>
public interface IPublicadorEventos
{
    void Encolar(EventoIntegracion evento);
}

public sealed class PublicadorEventos<TContexto>(TContexto contexto) : IPublicadorEventos
    where TContexto : DbContext
{
    public void Encolar(EventoIntegracion evento) =>
        contexto.Set<MensajeOutbox>().Add(MensajeOutbox.Crear(evento));
}
