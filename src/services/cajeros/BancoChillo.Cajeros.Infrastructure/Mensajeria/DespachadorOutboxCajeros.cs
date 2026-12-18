using System.Text;
using BancoChillo.Cajeros.Infrastructure.Persistencia;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace BancoChillo.Cajeros.Infrastructure.Mensajeria;

public sealed class DespachadorOutboxCajeros(
    IServiceScopeFactory scopes,
    IConfiguration configuracion,
    ILogger<DespachadorOutboxCajeros> logger) : BackgroundService
{
    private const string Exchange = "banco_chillo.eventos";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DespacharPendientesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception excepcion)
            {
                logger.LogWarning(excepcion, "No fue posible publicar mensajes pendientes del outbox");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private async Task DespacharPendientesAsync(CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CajerosDbContext>();

        await using var transaccion = await db.Database.BeginTransactionAsync(ct);
        var pendientes = await db.OutboxMensajes
            .FromSqlInterpolated(
                $"""
                SELECT * FROM cajeros_bc.outbox_mensajes
                WHERE publicado_en IS NULL
                ORDER BY creado_en
                LIMIT 20
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(ct);

        if (pendientes.Count == 0)
        {
            await transaccion.CommitAsync(ct);
            return;
        }

        var fabrica = new ConnectionFactory
        {
            Uri = new Uri(configuracion["RabbitMq:Url"] ?? "amqp://guest:guest@localhost:5672"),
        };

        await using var conexion = await fabrica.CreateConnectionAsync(ct);
        await using var canal = await conexion.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            ct);
        await canal.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, true, false, cancellationToken: ct);
        await canal.QueueDeclareAsync(
            "auditoria.eventos",
            true,
            false,
            false,
            cancellationToken: ct);
        await canal.QueueBindAsync("auditoria.eventos", Exchange, "#", cancellationToken: ct);

        foreach (var mensaje in pendientes)
        {
            try
            {
                await canal.BasicPublishAsync(
                    Exchange,
                    mensaje.Tipo,
                    true,
                    new BasicProperties { Persistent = true },
                    Encoding.UTF8.GetBytes(mensaje.Contenido),
                    ct);

                mensaje.MarcarPublicado(DateTimeOffset.UtcNow);
            }
            catch (Exception excepcion)
            {
                mensaje.RegistrarFallo(excepcion.Message);
            }
        }

        await db.SaveChangesAsync(ct);
        await transaccion.CommitAsync(ct);
    }
}
