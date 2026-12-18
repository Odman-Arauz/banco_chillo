using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Una vuelta del Outbox: lee los mensajes pendientes, los envía en orden y marca cada uno como publicado.
/// Está separada de <see cref="DespachadorOutbox{TContexto}"/> para poder probarla sin esperar al temporizador.
/// </summary>
public sealed class ProcesadorOutbox<TContexto>(
    TContexto contexto,
    IEmisorEventos emisor,
    IOptions<OpcionesMensajeria> opciones,
    ILogger<ProcesadorOutbox<TContexto>> logger)
    where TContexto : DbContext
{
    private const string ProveedorPostgres = "Npgsql.EntityFrameworkCore.PostgreSQL";

    /// <returns>Cuántos mensajes se publicaron en esta vuelta.</returns>
    public async Task<int> ProcesarPendientesAsync(CancellationToken ct)
    {
        // En PostgreSQL la lectura bloquea las filas (FOR UPDATE) hasta el COMMIT: si hay dos instancias
        // del servicio, SKIP LOCKED hace que cada una tome filas distintas y ningún evento salga dos veces.
        await using var transaccion = contexto.Database.IsRelational()
            ? await contexto.Database.BeginTransactionAsync(ct)
            : null;

        var pendientes = await LeerPendientesAsync(opciones.Value.TamanoLote, ct);
        var publicados = 0;

        foreach (var mensaje in pendientes)
        {
            try
            {
                await emisor.EnviarAsync(mensaje, ct);
                mensaje.MarcarPublicado(DateTimeOffset.UtcNow);
                publicados++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                mensaje.RegistrarFallo(ex.Message);
                // Sin la traza completa: con el broker caído esto se repite cada pocos segundos.
                logger.LogWarning("No se pudo publicar el evento {Tipo} {Id} (intento {Intentos}); se reintentará: {Error}",
                    mensaje.Tipo, mensaje.Id, mensaje.Intentos, ex.Message);
                // Si el broker está caído fallarán todos: se corta aquí y se respeta el orden en la próxima vuelta.
                break;
            }
        }

        await contexto.SaveChangesAsync(ct);
        if (transaccion is not null)
        {
            await transaccion.CommitAsync(ct);
        }

        return publicados;
    }

    private Task<List<MensajeOutbox>> LeerPendientesAsync(int lote, CancellationToken ct)
    {
        var mensajes = contexto.Set<MensajeOutbox>();

        if (contexto.Database.ProviderName != ProveedorPostgres)
        {
            // Proveedores de prueba (InMemory/SQLite) no entienden FOR UPDATE SKIP LOCKED.
            return mensajes.Where(m => m.PublicadoEn == null).OrderBy(m => m.CreadoEn).Take(lote).ToListAsync(ct);
        }

        var entidad = contexto.Model.FindEntityType(typeof(MensajeOutbox))
                      ?? throw new InvalidOperationException(
                          "El DbContext no tiene la tabla outbox. Llama a modelBuilder.AplicarOutbox() en OnModelCreating.");
        // El nombre de la tabla sale del modelo de EF (código), nunca de datos del usuario: no hay riesgo de inyección.
        // El tamaño del lote sí va como parámetro ({0}).
        var tabla = $"\"{entidad.GetSchema() ?? "public"}\".\"{entidad.GetTableName()}\"";
        var sql = "SELECT * FROM " + tabla +
                  " WHERE publicado_en IS NULL ORDER BY creado_en LIMIT {0} FOR UPDATE SKIP LOCKED";

        return mensajes.FromSqlRaw(sql, lote).ToListAsync(ct);
    }
}

/// <summary>
/// Servicio en segundo plano: cada <see cref="OpcionesMensajeria.IntervaloSegundos"/> segundos ejecuta una vuelta
/// del <see cref="ProcesadorOutbox{TContexto}"/>. Si RabbitMQ está caído solo registra el error y vuelve a intentar.
/// </summary>
public sealed class DespachadorOutbox<TContexto>(
    IServiceScopeFactory fabricaAlcances,
    IOptions<OpcionesMensajeria> opciones,
    ILogger<DespachadorOutbox<TContexto>> logger) : BackgroundService
    where TContexto : DbContext
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(opciones.Value.Url))
        {
            logger.LogWarning(
                "RabbitMq:Url no está configurada: los eventos se guardan en outbox_mensajes pero no se envían");
            return;
        }

        using var temporizador = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, opciones.Value.IntervaloSegundos)));

        do
        {
            try
            {
                // Un alcance por vuelta: DbContext nuevo, sin entidades viejas en memoria.
                await using var alcance = fabricaAlcances.CreateAsyncScope();
                var procesador = alcance.ServiceProvider.GetRequiredService<ProcesadorOutbox<TContexto>>();
                var publicados = await procesador.ProcesarPendientesAsync(stoppingToken);
                if (publicados > 0)
                {
                    logger.LogInformation("Outbox: {Cantidad} eventos publicados", publicados);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error en la vuelta del Outbox; se reintentará");
            }
        }
        while (await temporizador.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false) is true);
    }
}
