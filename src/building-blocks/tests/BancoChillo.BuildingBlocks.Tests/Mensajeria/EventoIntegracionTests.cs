using System.Text.Json;
using BancoChillo.BuildingBlocks.Mensajeria;
using FluentAssertions;

namespace BancoChillo.BuildingBlocks.Tests.Mensajeria;

public sealed class EventoIntegracionTests
{
    [Fact]
    public void El_evento_se_serializa_segun_el_contrato()
    {
        var evento = Fabrica.Deposito(monto: 100.00m);

        using var json = JsonDocument.Parse(evento.AJson());
        var raiz = json.RootElement;

        // Exactamente los 8 campos del contrato del Issue #45, en camelCase.
        raiz.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(
            "eventoId", "tipo", "ocurridoEn", "usuarioId", "servicioOrigen", "ipOrigen", "correlacionId", "datos");

        raiz.GetProperty("eventoId").GetGuid().Should().Be(evento.EventoId);
        raiz.GetProperty("tipo").GetString().Should().Be("cajeros.deposito.registrado");
        raiz.GetProperty("ocurridoEn").GetDateTimeOffset().Offset.Should().Be(TimeSpan.Zero, "las fechas viajan en UTC");
        raiz.GetProperty("servicioOrigen").GetString().Should().Be("cajeros");
        raiz.GetProperty("ipOrigen").ValueKind.Should().Be(JsonValueKind.Null);
        raiz.GetProperty("datos").GetProperty("monto").GetDecimal().Should().Be(100.00m);
        raiz.GetProperty("datos").GetProperty("cuenta").GetString().Should().Be("******0001");
    }

    [Fact]
    public void El_mensaje_outbox_conserva_el_id_y_el_tipo_del_evento()
    {
        var evento = Fabrica.Deposito();

        var mensaje = MensajeOutbox.Crear(evento);

        mensaje.Id.Should().Be(evento.EventoId, "el consumidor usa eventoId para descartar duplicados");
        mensaje.Tipo.Should().Be(evento.Tipo, "el tipo es la routing key en RabbitMQ");
        mensaje.Contenido.Should().Be(evento.AJson());
        mensaje.PublicadoEn.Should().BeNull();
        mensaje.Intentos.Should().Be(0);
    }
}
