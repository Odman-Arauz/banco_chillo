using System.Text.Json;
using BancoChillo.BuildingBlocks.Mensajeria;
using BancoChillo.Cajeros.Infrastructure;
using BancoChillo.Cajeros.Infrastructure.Persistencia;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BancoChillo.Cajeros.Tests.Mensajeria;

/// <summary>
/// Primer uso de BuildingBlocks.Mensajeria (Issue #45): Cajeros encola un evento en su propio DbContext
/// y el Outbox lo envía. RabbitMQ se reemplaza por <see cref="EmisorDePrueba"/>; la base, por EF InMemory.
/// </summary>
public sealed class PublicarEventoCajerosTests
{
    [Fact]
    public void La_infraestructura_de_cajeros_registra_la_mensajeria()
    {
        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:BancoChillo"] = "Host=localhost;Database=no_se_usa",
                ["RabbitMq:Url"] = "amqp://guest:guest@localhost:5672",
            })
            .Build();

        var services = new ServiceCollection().AddLogging();
        services.AgregarInfraestructuraCajeros(configuracion);
        using var proveedor = services.BuildServiceProvider();
        using var alcance = proveedor.CreateScope();

        alcance.ServiceProvider.GetRequiredService<IPublicadorEventos>().Should().BeOfType<PublicadorEventos<CajerosDbContext>>();
        proveedor.GetServices<IHostedService>().Should().ContainSingle(s => s is DespachadorOutbox<CajerosDbContext>);
    }

    [Fact]
    public async Task Un_deposito_de_prueba_se_guarda_en_el_outbox_y_se_publica()
    {
        await using var contexto = CrearContexto();
        var evento = new EventoIntegracion
        {
            Tipo = TiposEvento.DepositoRegistrado,
            ServicioOrigen = "cajeros",
            UsuarioId = Guid.NewGuid(),
            Datos = new { operacionId = Guid.NewGuid(), monto = 100.00m, cuenta = "******0001", socioUsuarioId = (Guid?)null },
        };

        new PublicadorEventos<CajerosDbContext>(contexto).Encolar(evento);
        await contexto.SaveChangesAsync();

        var emisor = new EmisorDePrueba();
        var procesador = new ProcesadorOutbox<CajerosDbContext>(contexto, emisor,
            Options.Create(new OpcionesMensajeria()), NullLogger<ProcesadorOutbox<CajerosDbContext>>.Instance);

        var publicados = await procesador.ProcesarPendientesAsync(CancellationToken.None);

        publicados.Should().Be(1);
        var enviado = emisor.Enviados.Should().ContainSingle().Subject;
        enviado.Tipo.Should().Be("cajeros.deposito.registrado");

        using var json = JsonDocument.Parse(enviado.Contenido);
        json.RootElement.GetProperty("eventoId").GetGuid().Should().Be(evento.EventoId);
        json.RootElement.GetProperty("servicioOrigen").GetString().Should().Be("cajeros");
        json.RootElement.GetProperty("datos").GetProperty("cuenta").GetString().Should().Be("******0001");

        (await contexto.Set<MensajeOutbox>().SingleAsync()).PublicadoEn.Should().NotBeNull();
    }

    private static CajerosDbContext CrearContexto() =>
        new(new DbContextOptionsBuilder<CajerosDbContext>()
            .UseInMemoryDatabase($"cajeros-outbox-{Guid.NewGuid()}")
            .Options);

    /// <summary>Doble de RabbitMQ: guarda lo que se le envía en lugar de publicarlo.</summary>
    private sealed class EmisorDePrueba : IEmisorEventos
    {
        public List<MensajeOutbox> Enviados { get; } = [];

        public Task EnviarAsync(MensajeOutbox mensaje, CancellationToken ct)
        {
            Enviados.Add(mensaje);
            return Task.CompletedTask;
        }
    }
}
