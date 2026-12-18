using System.Net.Http.Json;
using System.Text.Json;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using CorrelacionActual = BancoChillo.BuildingBlocks.Domain.Correlacion;

namespace BancoChillo.BuildingBlocks.Tests.Correlacion;

// Correlación en los microservicios .NET (spec-0052, reglas RC-01 y RC-02).
// Se levanta una API de prueba con la misma base que los servicios reales: AgregarBaseApi + UsarBaseApi.
public sealed class CorrelacionServiciosTests : IAsyncLifetime
{
    private const string IdDePrueba = "0b6a3c3e-5f1d-4f1a-9d0e-7a2b1c4d5e6f";
    private WebApplication _api = null!;
    private HttpClient _cliente = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["Jwt:Secreto"] = "secreto-solo-para-pruebas-de-correlacion-0052"; // ficticio
        builder.AgregarBaseApi("Prueba");

        _api = builder.Build();
        _api.UsarBaseApi();
        // "eco" devuelve el id que ve el código del servicio; "conflicto" simula una regla incumplida.
        _api.MapGet("/eco", () => CorrelacionActual.Actual);
        _api.MapGet("/conflicto", () => { throw new ExcepcionConflicto("La caja ya está abierta"); });

        await _api.StartAsync();
        _cliente = _api.GetTestClient();
    }

    public async Task DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task Sin_cabecera_el_servicio_crea_un_id_y_lo_devuelve()
    {
        var respuesta = await _cliente.GetAsync("/eco");

        var visto = await respuesta.Content.ReadAsStringAsync();
        var devuelto = respuesta.Headers.GetValues(CorrelacionActual.Cabecera).Single();
        Guid.TryParse(devuelto, out _).Should().BeTrue();
        visto.Should().Be(devuelto);
    }

    [Fact]
    public async Task Con_el_id_del_gateway_el_servicio_usa_el_mismo()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, "/eco");
        peticion.Headers.Add(CorrelacionActual.Cabecera, IdDePrueba);

        var respuesta = await _cliente.SendAsync(peticion);

        (await respuesta.Content.ReadAsStringAsync()).Should().Be(IdDePrueba);
        respuesta.Headers.GetValues(CorrelacionActual.Cabecera).Single().Should().Be(IdDePrueba);
    }

    [Fact]
    public async Task El_error_incluye_el_correlacionId_en_el_ProblemDetails()
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Get, "/conflicto");
        peticion.Headers.Add(CorrelacionActual.Cabecera, IdDePrueba);

        var respuesta = await _cliente.SendAsync(peticion);

        respuesta.StatusCode.Should().Be(System.Net.HttpStatusCode.Conflict);
        var problema = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        problema.GetProperty("correlacionId").GetString().Should().Be(IdDePrueba);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("hola<script>")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void Normalizar_cambia_lo_invalido_por_un_uuid_nuevo(string? entrada)
    {
        var resultado = CorrelacionActual.Normalizar(entrada);

        Guid.TryParse(resultado, out var guid).Should().BeTrue();
        guid.Should().NotBe(Guid.Empty);
    }

    [Theory]
    [InlineData("/api/v1/cuentas/1700000001/saldo", "/api/v1/cuentas/***/saldo")]
    [InlineData("/api/v1/cajeros/agencias/12", "/api/v1/cajeros/agencias/12")]
    public void El_log_oculta_los_numeros_largos_de_la_ruta(string ruta, string esperado)
    {
        CorrelacionMiddleware.EnmascararRuta(ruta).Should().Be(esperado);
    }
}
