namespace BancoChillo.Cajeros.Application.Operaciones;

public interface IPublicadorEventos
{
    void Encolar(Guid eventoId, string routingKey, object datos, Guid usuarioId, DateTimeOffset ocurridoEn);
}
