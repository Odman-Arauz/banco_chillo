using System.Text.Json;
using BancoChillo.BuildingBlocks.Mensajeria;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using CorrelacionActual = BancoChillo.BuildingBlocks.Domain.Correlacion;

namespace BancoChillo.BuildingBlocks.Tests.Mensajeria;

// El evento guardado en el Outbox lleva el id de la petición (spec-0052, regla RC-02).
public sealed class CorrelacionEventosTests
{
    // Fabrica.Deposito() ya trae un CorrelacionId; aquí se quita para probar el caso "sin id".
    private static EventoIntegracion DepositoSinCorrelacion() => Fabrica.Deposito() with { CorrelacionId = null };

    private static async Task<Guid?> CorrelacionGuardadaAsync(EventoIntegracion evento)
    {
        await using var contexto = ContextoPrueba.Crear();
        new PublicadorEventos<ContextoPrueba>(contexto).Encolar(evento);
        await contexto.SaveChangesAsync();

        var mensaje = await contexto.Set<MensajeOutbox>().SingleAsync();
        using var json = JsonDocument.Parse(mensaje.Contenido);
        var propiedad = json.RootElement.GetProperty("correlacionId");
        return propiedad.ValueKind == JsonValueKind.Null ? null : propiedad.GetGuid();
    }

    [Fact]
    public async Task Sin_correlacionId_el_evento_toma_el_de_la_peticion()
    {
        var idPeticion = Guid.NewGuid();
        CorrelacionActual.Actual = idPeticion.ToString();

        (await CorrelacionGuardadaAsync(DepositoSinCorrelacion())).Should().Be(idPeticion);
    }

    [Fact]
    public async Task Si_el_evento_ya_trae_correlacionId_se_respeta()
    {
        CorrelacionActual.Actual = Guid.NewGuid().ToString();
        var propio = Guid.NewGuid();

        (await CorrelacionGuardadaAsync(Fabrica.Deposito() with { CorrelacionId = propio })).Should().Be(propio);
    }

    [Fact]
    public async Task Fuera_de_una_peticion_queda_vacio()
    {
        CorrelacionActual.Actual = null;

        (await CorrelacionGuardadaAsync(DepositoSinCorrelacion())).Should().BeNull();
    }
}
