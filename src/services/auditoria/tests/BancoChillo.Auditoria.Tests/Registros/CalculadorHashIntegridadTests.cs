using BancoChillo.Auditoria.Domain.Registros;
using FluentAssertions;

namespace BancoChillo.Auditoria.Tests.Registros;

public sealed class CalculadorHashIntegridadTests
{
    private static readonly Guid EventoDemo = Guid.Parse("11111111-1111-1111-1111-111111111101");
    private static readonly Guid UsuarioDemo = Guid.Parse("22222222-2222-2222-2222-222222222201");
    private static readonly DateTime FechaDemoUtc = new(2026, 11, 29, 14, 30, 0, DateTimeKind.Utc);

    [Fact]
    public void Hash_es_determinista_para_el_mismo_registro()
    {
        var registroA = RegistroAuditoria.Crear(
            EventoDemo,
            TipoOperacion.Deposito,
            UsuarioDemo,
            "transacciones",
            """{"saldo": 100.00, "cuenta": "****1234"}""",
            """{"saldo": 250.00, "cuenta": "****1234"}""",
            "192.168.10.20",
            FechaDemoUtc,
            null);

        var registroB = RegistroAuditoria.Crear(
            EventoDemo,
            TipoOperacion.Deposito,
            UsuarioDemo,
            "transacciones",
            """{"saldo": 100.00, "cuenta": "****1234"}""",
            """{"saldo": 250.00, "cuenta": "****1234"}""",
            "192.168.10.20",
            FechaDemoUtc,
            null);

        registroA.HashIntegridad.Should().HaveLength(64);
        registroA.HashIntegridad.Should().Be(registroB.HashIntegridad);
        registroA.HashAnterior.Should().Be(new string('0', 64));
    }

    [Fact]
    public void Cambiar_un_campo_produce_un_hash_distinto()
    {
        var original = RegistroAuditoria.Crear(
            EventoDemo,
            TipoOperacion.Retiro,
            UsuarioDemo,
            "cajeros",
            """{"monto": 50.00}""",
            """{"monto": 50.00, "estado": "COMPLETADO"}""",
            "10.0.0.10",
            FechaDemoUtc,
            null);

        var modificado = RegistroAuditoria.Crear(
            EventoDemo,
            TipoOperacion.Retiro,
            UsuarioDemo,
            "cajeros",
            """{"monto": 50.00}""",
            """{"monto": 500.00, "estado": "COMPLETADO"}""",
            "10.0.0.10",
            FechaDemoUtc,
            null);

        original.HashIntegridad.Should().NotBe(modificado.HashIntegridad);
    }

    [Fact]
    public void El_orden_de_las_propiedades_json_no_altera_el_hash()
    {
        var ordenUno = RegistroAuditoria.Crear(
            EventoDemo,
            TipoOperacion.Transferencia,
            UsuarioDemo,
            "transacciones",
            """{"cuenta": "****1234", "saldo": 500.00, "detalle": {"agencia": "AG-001", "moneda": "USD"}}""",
            """{"cuenta": "****1234", "saldo": 300.00, "monto": 200.00}""",
            "10.0.0.15",
            FechaDemoUtc,
            null);

        var ordenDos = RegistroAuditoria.Crear(
            EventoDemo,
            TipoOperacion.Transferencia,
            UsuarioDemo,
            "transacciones",
            """{  "detalle" : { "moneda" : "USD", "agencia" : "AG-001" }, "saldo": 500.00 , "cuenta": "****1234" }""",
            """{ "monto": 200.00, "cuenta": "****1234", "saldo": 300.00 }""",
            "10.0.0.15",
            FechaDemoUtc,
            null);

        ordenUno.HashIntegridad.Should().Be(ordenDos.HashIntegridad);
    }

    [Theory]
    [InlineData("""{"concepto":"Dep\u00F3sito"}""", """{"concepto": "Depósito"}""")]
    [InlineData("""{"monto":1e2}""", """{"monto": 100}""")]
    [InlineData("""{"a":1,"a":2}""", """{"a": 2}""")]
    public void El_json_devuelto_por_jsonb_conserva_el_hash(string enviado, string devueltoPorPostgres)
    {
        RegistroAuditoria Crear(string json) => RegistroAuditoria.Crear(
            EventoDemo, TipoOperacion.Deposito, UsuarioDemo, "cajeros", null, json, null, FechaDemoUtc, null);

        Crear(enviado).HashIntegridad.Should().Be(Crear(devueltoPorPostgres).HashIntegridad);
    }
}
