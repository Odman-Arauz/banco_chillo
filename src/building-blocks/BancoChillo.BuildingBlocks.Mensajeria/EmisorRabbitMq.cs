using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Envía un mensaje ya serializado al broker. Está separado del despachador para poder
/// probar el Outbox sin un RabbitMQ real (en las pruebas se reemplaza por un doble).
/// </summary>
public interface IEmisorEventos
{
    /// <summary>Termina solo cuando el broker confirma el mensaje; si no, lanza una excepción.</summary>
    Task EnviarAsync(MensajeOutbox mensaje, CancellationToken ct);
}

/// <summary>
/// Implementación con RabbitMQ.Client 7. Mantiene una conexión y un canal abiertos y los recrea si se caen.
/// Usa confirmaciones del publicador: BasicPublishAsync espera el "ack" del broker y lanza excepción si no llega.
/// </summary>
public sealed class EmisorRabbitMq(IOptions<OpcionesMensajeria> opciones, ILogger<EmisorRabbitMq> logger)
    : IEmisorEventos, IAsyncDisposable
{
    private readonly SemaphoreSlim _candado = new(1, 1);
    private IConnection? _conexion;
    private IChannel? _canal;

    public async Task EnviarAsync(MensajeOutbox mensaje, CancellationToken ct)
    {
        await _candado.WaitAsync(ct);
        try
        {
            var canal = await ObtenerCanalAsync(ct);

            var propiedades = new BasicProperties
            {
                MessageId = mensaje.Id.ToString(),
                Type = mensaje.Tipo,
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent, // el mensaje sobrevive a un reinicio del broker
                Timestamp = new AmqpTimestamp(mensaje.CreadoEn.ToUnixTimeSeconds()),
            };

            await canal.BasicPublishAsync(
                exchange: TiposEvento.Exchange,
                routingKey: mensaje.Tipo,
                mandatory: false,
                basicProperties: propiedades,
                body: Encoding.UTF8.GetBytes(mensaje.Contenido),
                cancellationToken: ct);
        }
        catch
        {
            // Conexión rota o mensaje rechazado: se descarta el canal para reconectar en el próximo intento.
            await CerrarAsync();
            throw;
        }
        finally
        {
            _candado.Release();
        }
    }

    private async Task<IChannel> ObtenerCanalAsync(CancellationToken ct)
    {
        if (_canal is { IsOpen: true })
        {
            return _canal;
        }

        await CerrarAsync();

        var fabrica = new ConnectionFactory { Uri = new Uri(opciones.Value.Url), ClientProvidedName = "banco-chillo-outbox" };
        _conexion = await fabrica.CreateConnectionAsync(ct);
        _canal = await _conexion.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);

        await _canal.ExchangeDeclareAsync(TiposEvento.Exchange, ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: ct);

        logger.LogInformation("Conectado a RabbitMQ; exchange {Exchange} listo", TiposEvento.Exchange);
        return _canal;
    }

    private async Task CerrarAsync()
    {
        try
        {
            if (_canal is not null) await _canal.DisposeAsync();
            if (_conexion is not null) await _conexion.DisposeAsync();
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Error al cerrar la conexión con RabbitMQ");
        }
        finally
        {
            _canal = null;
            _conexion = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CerrarAsync();
        _candado.Dispose();
    }
}
