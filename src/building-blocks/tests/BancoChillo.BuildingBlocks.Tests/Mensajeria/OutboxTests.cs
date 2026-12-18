using BancoChillo.BuildingBlocks.Mensajeria;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BancoChillo.BuildingBlocks.Tests.Mensajeria;

public sealed class OutboxTests
{
    [Fact]
    public async Task Encolar_no_publica_nada_por_si_solo()
    {
        await using var contexto = ContextoPrueba.Crear();
        var emisor = new EmisorDePrueba();

        new PublicadorEventos<ContextoPrueba>(contexto).Encolar(Fabrica.Deposito());

        emisor.Enviados.Should().BeEmpty("Encolar solo agrega la fila; el envío lo hace el despachador");
        (await contexto.Set<MensajeOutbox>().CountAsync()).Should().Be(0, "sin SaveChanges no se guarda nada");

        await contexto.SaveChangesAsync();

        (await contexto.Set<MensajeOutbox>().CountAsync()).Should().Be(1, "se guarda junto con la operación");
        emisor.Enviados.Should().BeEmpty();
    }

    [Fact]
    public async Task El_despachador_marca_como_publicado()
    {
        await using var contexto = await ContextoConEventosAsync(Fabrica.Deposito());
        var emisor = new EmisorDePrueba();

        var publicados = await Fabrica.Procesador(contexto, emisor).ProcesarPendientesAsync(CancellationToken.None);

        publicados.Should().Be(1);
        emisor.Enviados.Should().ContainSingle();
        var mensaje = await contexto.Set<MensajeOutbox>().SingleAsync();
        mensaje.PublicadoEn.Should().NotBeNull();
        mensaje.Intentos.Should().Be(1);
        mensaje.UltimoError.Should().BeNull();
    }

    [Fact]
    public async Task Si_falla_la_publicacion_suma_un_intento_y_no_marca()
    {
        await using var contexto = await ContextoConEventosAsync(Fabrica.Deposito());
        var emisor = new EmisorDePrueba { Fallar = true };

        var publicados = await Fabrica.Procesador(contexto, emisor).ProcesarPendientesAsync(CancellationToken.None);

        publicados.Should().Be(0);
        var mensaje = await contexto.Set<MensajeOutbox>().SingleAsync();
        mensaje.PublicadoEn.Should().BeNull("debe reintentarse en la próxima vuelta");
        mensaje.Intentos.Should().Be(1);
        mensaje.UltimoError.Should().Contain("RabbitMQ no responde");
    }

    [Fact]
    public async Task Un_mensaje_publicado_no_se_envia_otra_vez()
    {
        await using var contexto = await ContextoConEventosAsync(Fabrica.Deposito());
        var emisor = new EmisorDePrueba();
        var procesador = Fabrica.Procesador(contexto, emisor);

        await procesador.ProcesarPendientesAsync(CancellationToken.None);
        var segundaVuelta = await procesador.ProcesarPendientesAsync(CancellationToken.None);

        segundaVuelta.Should().Be(0);
        emisor.Enviados.Should().ContainSingle("el segundo recorrido no encuentra pendientes");
    }

    [Fact]
    public async Task Cuando_RabbitMQ_vuelve_se_publica_lo_que_estaba_pendiente()
    {
        await using var contexto = await ContextoConEventosAsync(Fabrica.Deposito());
        var emisor = new EmisorDePrueba { Fallar = true };
        var procesador = Fabrica.Procesador(contexto, emisor);

        await procesador.ProcesarPendientesAsync(CancellationToken.None); // broker caído
        emisor.Fallar = false;                                           // broker de vuelta
        var publicados = await procesador.ProcesarPendientesAsync(CancellationToken.None);

        publicados.Should().Be(1);
        var mensaje = await contexto.Set<MensajeOutbox>().SingleAsync();
        mensaje.PublicadoEn.Should().NotBeNull();
        mensaje.Intentos.Should().Be(2);
        mensaje.UltimoError.Should().BeNull("se limpia al publicar");
    }

    [Fact]
    public async Task Al_primer_fallo_se_detiene_para_respetar_el_orden()
    {
        var primero = Fabrica.Deposito(monto: 1);
        var segundo = Fabrica.Deposito(monto: 2);
        await using var contexto = await ContextoConEventosAsync(primero, segundo);
        var emisor = new EmisorDePrueba { Fallar = true };

        await Fabrica.Procesador(contexto, emisor).ProcesarPendientesAsync(CancellationToken.None);

        var mensajes = await contexto.Set<MensajeOutbox>().ToListAsync();
        mensajes.Single(m => m.Id == primero.EventoId).Intentos.Should().Be(1);
        mensajes.Single(m => m.Id == segundo.EventoId).Intentos.Should().Be(0, "no se intenta el segundo si falló el primero");
    }

    [Fact]
    public async Task Sin_url_de_RabbitMQ_el_despachador_no_arranca_y_el_servicio_sigue()
    {
        var servicios = new ServiceCollection().BuildServiceProvider();
        var despachador = new DespachadorOutbox<ContextoPrueba>(
            servicios.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new OpcionesMensajeria { Url = "" }),
            NullLogger<DespachadorOutbox<ContextoPrueba>>.Instance);

        await despachador.StartAsync(CancellationToken.None);

        despachador.ExecuteTask.Should().NotBeNull();
        await despachador.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5)); // termina sin lanzar error
        despachador.ExecuteTask.IsCompletedSuccessfully.Should().BeTrue();
    }

    private static async Task<ContextoPrueba> ContextoConEventosAsync(params EventoIntegracion[] eventos)
    {
        var contexto = ContextoPrueba.Crear();
        var publicador = new PublicadorEventos<ContextoPrueba>(contexto);
        foreach (var evento in eventos)
        {
            publicador.Encolar(evento);
            await contexto.SaveChangesAsync();
            await Task.Delay(5); // creado_en distinto: el orden de llegada es el orden de envío
        }

        return contexto;
    }
}
