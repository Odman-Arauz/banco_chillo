using BancoChillo.Gateway.Middlewares;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace BancoChillo.Gateway.Tests.Integracion;

// Identificador de correlación de punta a punta (spec-0052, escenarios de la sección 4).
// "ServicioEco" es un microservicio falso: responde con el X-Correlacion-Id que le llegó,
// así comprobamos qué reenvió el gateway sin depender de Docker.
public sealed class CorrelacionIntegracionTests : IAsyncLifetime
{
    private WebApplication? _servicioEco;
    private string _direccionEco = "";

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0"); // puerto libre al azar
        _servicioEco = builder.Build();
        _servicioEco.Map("/{**ruta}", (HttpContext http) =>
            http.Request.Headers[CorrelacionMiddleware.Cabecera].ToString());
        await _servicioEco.StartAsync();
        _direccionEco = _servicioEco.Urls.First();
    }

    public async Task DisposeAsync()
    {
        if (_servicioEco is not null)
        {
            await _servicioEco.DisposeAsync();
        }
    }

    private WebApplicationFactory<Program> CrearGateway() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReverseProxy:Clusters:cajeros:Destinations:d1:Address"] = _direccionEco,
            })));

    [Fact]
    public async Task Sin_cabecera_el_gateway_genera_un_uuid_y_lo_reenvia_y_devuelve()
    {
        await using var gateway = CrearGateway();
        var cliente = gateway.CreateClient();

        var respuesta = await cliente.GetAsync("/api/v1/cajeros/agencias");

        var recibidoPorServicio = await respuesta.Content.ReadAsStringAsync();
        var devuelto = respuesta.Headers.GetValues(CorrelacionMiddleware.Cabecera).Single();
        Guid.TryParse(devuelto, out _).Should().BeTrue();
        recibidoPorServicio.Should().Be(devuelto);
    }

    [Fact]
    public async Task Con_uuid_valido_el_gateway_lo_conserva()
    {
        await using var gateway = CrearGateway();
        var cliente = gateway.CreateClient();
        const string id = "0b6a3c3e-5f1d-4f1a-9d0e-7a2b1c4d5e6f";
        using var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/v1/cajeros/agencias");
        peticion.Headers.Add(CorrelacionMiddleware.Cabecera, id);

        var respuesta = await cliente.SendAsync(peticion);

        (await respuesta.Content.ReadAsStringAsync()).Should().Be(id);
        respuesta.Headers.GetValues(CorrelacionMiddleware.Cabecera).Single().Should().Be(id);
    }

    [Fact]
    public async Task Con_valor_invalido_el_gateway_lo_descarta_y_usa_uno_nuevo()
    {
        await using var gateway = CrearGateway();
        var cliente = gateway.CreateClient();
        using var peticion = new HttpRequestMessage(HttpMethod.Get, "/api/v1/cajeros/agencias");
        peticion.Headers.TryAddWithoutValidation(CorrelacionMiddleware.Cabecera, "hola<script>");

        var respuesta = await cliente.SendAsync(peticion);

        var recibidoPorServicio = await respuesta.Content.ReadAsStringAsync();
        recibidoPorServicio.Should().NotContain("script");
        Guid.TryParse(recibidoPorServicio, out _).Should().BeTrue();
    }

    [Fact]
    public async Task La_respuesta_429_tambien_lleva_el_id()
    {
        await using var gateway = CrearGateway();
        var cliente = gateway.CreateClient();
        HttpResponseMessage? ultima = null;
        for (var i = 1; i <= 11; i++)
        {
            ultima = await cliente.PostAsync("/api/v1/auth/login", content: null);
        }

        ultima!.StatusCode.Should().Be(System.Net.HttpStatusCode.TooManyRequests);
        ultima.Headers.Contains(CorrelacionMiddleware.Cabecera).Should().BeTrue();
    }

    [Theory]
    [InlineData("0B6A3C3E-5F1D-4F1A-9D0E-7A2B1C4D5E6F", "0b6a3c3e-5f1d-4f1a-9d0e-7a2b1c4d5e6f")]
    public void Normalizar_deja_el_uuid_en_formato_estandar(string entrada, string esperado)
    {
        CorrelacionMiddleware.Normalizar(entrada).Should().Be(esperado);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("1700000001")]
    public void Normalizar_genera_uno_nuevo_si_no_sirve(string? entrada)
    {
        var resultado = CorrelacionMiddleware.Normalizar(entrada);

        Guid.TryParse(resultado, out var guid).Should().BeTrue();
        guid.Should().NotBe(Guid.Empty);
        resultado.Should().NotBe(entrada);
    }
}
