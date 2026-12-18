using BancoChillo.BuildingBlocks.Mensajeria;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BancoChillo.BuildingBlocks.Tests.Mensajeria;

/// <summary>DbContext mínimo con la tabla outbox, sobre EF InMemory (sin PostgreSQL).</summary>
public sealed class ContextoPrueba(DbContextOptions<ContextoPrueba> opciones) : DbContext(opciones)
{
    public static ContextoPrueba Crear() =>
        new(new DbContextOptionsBuilder<ContextoPrueba>().UseInMemoryDatabase($"outbox-{Guid.NewGuid()}").Options);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("prueba_bc");
        modelBuilder.AplicarOutbox();
    }
}

/// <summary>
/// Doble de RabbitMQ: guarda lo que se le envía. Con <see cref="Fallar"/> simula un broker caído.
/// </summary>
public sealed class EmisorDePrueba : IEmisorEventos
{
    public List<MensajeOutbox> Enviados { get; } = [];

    public bool Fallar { get; set; }

    public Task EnviarAsync(MensajeOutbox mensaje, CancellationToken ct)
    {
        if (Fallar)
        {
            throw new InvalidOperationException("RabbitMQ no responde (simulado)");
        }

        Enviados.Add(mensaje);
        return Task.CompletedTask;
    }
}

internal static class Fabrica
{
    public static EventoIntegracion Deposito(decimal monto = 100.00m) => new()
    {
        Tipo = TiposEvento.DepositoRegistrado,
        ServicioOrigen = "cajeros",
        UsuarioId = Guid.NewGuid(),
        CorrelacionId = Guid.NewGuid(),
        Datos = new { operacionId = Guid.NewGuid(), monto, cuenta = "******0001", socioUsuarioId = (Guid?)null },
    };

    public static ProcesadorOutbox<ContextoPrueba> Procesador(ContextoPrueba contexto, IEmisorEventos emisor) =>
        new(contexto, emisor, Options.Create(new OpcionesMensajeria()), NullLogger<ProcesadorOutbox<ContextoPrueba>>.Instance);
}
