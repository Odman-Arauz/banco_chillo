using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BancoChillo.Auditoria.Application.Registros.Comandos;
using BancoChillo.Auditoria.Application.Registros;
using BancoChillo.BuildingBlocks.Application;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BancoChillo.Auditoria.Infrastructure.Mensajeria;

public sealed class ConsumidorEventos(
    IServiceScopeFactory scopes,
    IConfiguration configuracion,
    ILogger<ConsumidorEventos> logger) : BackgroundService
{
    private const string Exchange = "banco_chillo.eventos";
    private const string Cola = "auditoria.eventos";
    private const string ColaFallidos = "auditoria.eventos.fallidos";
    private static readonly TimeSpan EsperaReconexion = TimeSpan.FromSeconds(5);

    private readonly ConcurrentDictionary<string, int> _intentos = new(StringComparer.Ordinal);
    private readonly PoliticaReintentosEvento _politicaReintentos = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            IConnection? conexion = null;
            IChannel? canal = null;

            try
            {
                var fabrica = new ConnectionFactory
                {
                    Uri = new Uri(configuracion["RabbitMq:Url"] ?? "amqp://guest:guest@localhost:5672"),
                };

                conexion = await fabrica.CreateConnectionAsync(stoppingToken);
                canal = await conexion.CreateChannelAsync(
                    new CreateChannelOptions(
                        publisherConfirmationsEnabled: true,
                        publisherConfirmationTrackingEnabled: true),
                    stoppingToken);

                await canal.BasicQosAsync(0, 1, false, stoppingToken);
                await canal.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, true, false, cancellationToken: stoppingToken);
                await canal.QueueDeclareAsync(Cola, true, false, false, cancellationToken: stoppingToken);
                await canal.QueueBindAsync(Cola, Exchange, "#", cancellationToken: stoppingToken);
                await canal.QueueDeclareAsync(ColaFallidos, true, false, false, cancellationToken: stoppingToken);

                var consumidor = new AsyncEventingBasicConsumer(canal);
                consumidor.ReceivedAsync += async (_, entrega) =>
                    await ProcesarEntregaAsync(canal, entrega, stoppingToken);

                await canal.BasicConsumeAsync(Cola, false, consumidor, stoppingToken);

                logger.LogInformation("Consumidor RabbitMQ conectado a {Cola}", Cola);
                await EsperarConexionAsync(conexion, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception excepcion)
            {
                logger.LogWarning(excepcion, "RabbitMQ no disponible; reintentando en {Segundos} segundos", EsperaReconexion.TotalSeconds);
            }
            finally
            {
                if (canal is not null)
                {
                    await canal.DisposeAsync();
                }

                if (conexion is not null)
                {
                    await conexion.DisposeAsync();
                }
            }

            await Task.Delay(EsperaReconexion, stoppingToken);
        }
    }

    private static async Task EsperarConexionAsync(IConnection conexion, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested && conexion.IsOpen)
        {
            await Task.Delay(TimeSpan.FromSeconds(1), ct);
        }
    }

    private async Task ProcesarEntregaAsync(
        IChannel canal,
        BasicDeliverEventArgs entrega,
        CancellationToken ct)
    {
        var hashMensaje = Convert.ToHexString(SHA256.HashData(entrega.Body.Span));
        var claveEntrega = $"{entrega.RoutingKey}:{hashMensaje}";
        var intento = _intentos.AddOrUpdate(claveEntrega, 1, (_, actual) => actual + 1);

        try
        {
            var evento = JsonSerializer.Deserialize<EventoIntegracion>(
                Encoding.UTF8.GetString(entrega.Body.Span),
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

            if (evento is null
                || evento.EventoId == Guid.Empty
                || evento.UsuarioId == Guid.Empty
                || string.IsNullOrWhiteSpace(evento.Tipo)
                || string.IsNullOrWhiteSpace(evento.ServicioOrigen)
                || evento.Datos.ValueKind == JsonValueKind.Undefined)
            {
                await PublicarFallidoAsync(canal, entrega, "Mensaje inválido: JSON incompleto o contrato incorrecto", ct);
                await canal.BasicAckAsync(entrega.DeliveryTag, false, ct);
                _intentos.TryRemove(claveEntrega, out _);
                return;
            }

            var tipoOperacion = MapeadorTipoOperacion.Mapear(entrega.RoutingKey);
            if (tipoOperacion is null || !string.Equals(entrega.RoutingKey, evento.Tipo, StringComparison.Ordinal))
            {
                await PublicarFallidoAsync(canal, entrega, $"Routing key desconocida: {entrega.RoutingKey}", ct);
                await canal.BasicAckAsync(entrega.DeliveryTag, false, ct);
                _intentos.TryRemove(claveEntrega, out _);
                return;
            }

            using var scope = scopes.CreateScope();
            var mediator = scope.ServiceProvider.GetRequiredService<ISender>();
            await mediator.Send(
                new RegistrarEventoComando(
                    evento.EventoId,
                    tipoOperacion,
                    evento.UsuarioId,
                    evento.ServicioOrigen,
                    null,
                    evento.Datos.GetRawText(),
                    evento.IpOrigen,
                    evento.OcurridoEn),
                ct);

            await canal.BasicAckAsync(entrega.DeliveryTag, false, ct);
            _intentos.TryRemove(claveEntrega, out _);
        }
        catch (ExcepcionConflicto)
        {
            await canal.BasicAckAsync(entrega.DeliveryTag, false, ct);
            _intentos.TryRemove(claveEntrega, out _);
        }
        catch (JsonException excepcion)
        {
            await PublicarFallidoAsync(canal, entrega, $"JSON inválido: {excepcion.Message}", ct);
            await canal.BasicAckAsync(entrega.DeliveryTag, false, ct);
            _intentos.TryRemove(claveEntrega, out _);
        }
        catch (Exception excepcion)
        {
            if (_politicaReintentos.DebeEnviarAFallidos(intento))
            {
                await PublicarFallidoAsync(canal, entrega, $"Cinco intentos fallidos: {excepcion.Message}", ct);
                await canal.BasicAckAsync(entrega.DeliveryTag, false, ct);
                _intentos.TryRemove(claveEntrega, out _);
            }
            else
            {
                logger.LogWarning(excepcion, "Fallo temporal al procesar {Evento}; intento {Intento}/5", entrega.RoutingKey, intento);
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
                await canal.BasicNackAsync(entrega.DeliveryTag, false, true, ct);
            }
        }
    }

    private static async Task PublicarFallidoAsync(
        IChannel canal,
        BasicDeliverEventArgs entrega,
        string motivo,
        CancellationToken ct)
    {
        var fallo = new
        {
            Motivo = motivo,
            RoutingKey = entrega.RoutingKey,
            Contenido = Encoding.UTF8.GetString(entrega.Body.Span),
        };
        var cuerpo = JsonSerializer.SerializeToUtf8Bytes(fallo, JsonSerializerOptions.Web);
        await canal.BasicPublishAsync(
            "",
            ColaFallidos,
            true,
            new BasicProperties { Persistent = true },
            cuerpo,
            ct);
    }

    private sealed record EventoIntegracion(
        Guid EventoId,
        string Tipo,
        DateTime? OcurridoEn,
        Guid UsuarioId,
        string ServicioOrigen,
        string? IpOrigen,
        Guid? CorrelacionId,
        JsonElement Datos);
}
