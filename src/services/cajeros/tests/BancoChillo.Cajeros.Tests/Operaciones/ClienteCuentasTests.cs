using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cajeros.Application.Operaciones;
using BancoChillo.Cajeros.Infrastructure.Servicios;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BancoChillo.Cajeros.Tests.Operaciones;

public sealed class ClienteCuentasTests
{
    private static GeneradorTokenJwt CrearGenerador() =>
        new(Options.Create(new OpcionesJwt
        {
            Secreto = "solo-desarrollo-local-clave-jwt-banco-chillo-2026",
            Emisor = "BancoChillo.Auth",
            Audiencia = "BancoChillo.Clientes",
            MinutosExpiracion = 15,
        }));

    [Fact]
    public async Task RegistrarMovimiento_envia_token_con_role_servicio_y_deserializa_respuesta()
    {
        string? autorizacionRecibida = null;
        string? rutaRecibida = null;
        var movimientoId = Guid.NewGuid();
        var handler = new ManejadorHttpSimulado(req =>
        {
            autorizacionRecibida = req.Headers.Authorization?.Parameter;
            rutaRecibida = req.RequestUri?.AbsolutePath;
            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = JsonContent.Create(new MovimientoCuentaDto(movimientoId, 1350.50m)),
            };
        });

        var http = new HttpClient(handler) { BaseAddress = new Uri("http://cuentas.local/") };
        var cliente = new ClienteCuentas(http, CrearGenerador(), NullLogger<ClienteCuentas>.Instance);

        var respuesta = await cliente.RegistrarMovimientoAsync(
            "2200000001",
            new SolicitudMovimientoCuenta("CREDITO", 100.00m, "Depósito demo", "VENTANILLA", Guid.NewGuid()),
            CancellationToken.None);

        respuesta.MovimientoId.Should().Be(movimientoId);
        respuesta.SaldoResultante.Should().Be(1350.50m);
        rutaRecibida.Should().Be("/api/v1/cuentas/2200000001/movimientos");

        autorizacionRecibida.Should().NotBeNullOrWhiteSpace();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(autorizacionRecibida);
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == "ROLE_SERVICIO");
    }

    [Fact]
    public async Task RegistrarMovimiento_cuando_cuentas_no_responde_lanza_503_con_mensaje_esperado()
    {
        var handler = new ManejadorHttpSimulado(_ => throw new HttpRequestException("Conexión rechazada"));
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://cuentas.local/") };
        var cliente = new ClienteCuentas(http, CrearGenerador(), NullLogger<ClienteCuentas>.Instance);

        var accion = () => cliente.RegistrarMovimientoAsync(
            "2200000001",
            new SolicitudMovimientoCuenta("DEBITO", 50.00m, "Retiro demo", "VENTANILLA", Guid.NewGuid()),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionServicioNoDisponible>()
            .WithMessage("No se pudo confirmar la operación. Reintente con la misma clave");
    }

    [Fact]
    public async Task RegistrarMovimiento_cuando_timeout_vence_lanza_503()
    {
        var handler = new ManejadorHttpSimulado(_ => throw new TaskCanceledException("Timeout simulado"));
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://cuentas.local/") };
        var cliente = new ClienteCuentas(http, CrearGenerador(), NullLogger<ClienteCuentas>.Instance);

        var accion = () => cliente.RegistrarMovimientoAsync(
            "2200000001",
            new SolicitudMovimientoCuenta("DEBITO", 50.00m, "Retiro demo", "VENTANILLA", Guid.NewGuid()),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionServicioNoDisponible>()
            .WithMessage("No se pudo confirmar la operación. Reintente con la misma clave");
    }

    [Fact]
    public async Task ObtenerCuenta_cuando_responde_404_devuelve_null()
    {
        var handler = new ManejadorHttpSimulado(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://cuentas.local/") };
        var cliente = new ClienteCuentas(http, CrearGenerador(), NullLogger<ClienteCuentas>.Instance);

        var cuenta = await cliente.ObtenerCuentaAsync("2299999999", CancellationToken.None);

        cuenta.Should().BeNull();
    }

    [Fact]
    public async Task ObtenerCuenta_consulta_detalle_con_la_ruta_de_servicio_cuentas()
    {
        string? rutaRecibida = null;
        var handler = new ManejadorHttpSimulado(req =>
        {
            rutaRecibida = req.RequestUri?.AbsolutePath;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new CuentaConsultadaDto(
                    "2200000001",
                    "ACTIVA",
                    "AHORROS",
                    1350.50m,
                    "Socio Demo",
                    "0000000000")),
            };
        });
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://cuentas.local/") };
        var cliente = new ClienteCuentas(http, CrearGenerador(), NullLogger<ClienteCuentas>.Instance);

        var cuenta = await cliente.ObtenerCuentaAsync("2200000001", CancellationToken.None);

        rutaRecibida.Should().Be("/api/v1/cuentas/2200000001");
        cuenta.Should().NotBeNull();
        cuenta!.IdentificacionTitular.Should().Be("0000000000");
        cuenta.SaldoDisponible.Should().Be(1350.50m);
    }

    [Fact]
    public async Task ObtenerCuenta_cuando_responde_500_lanza_503()
    {
        var handler = new ManejadorHttpSimulado(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://cuentas.local/") };
        var cliente = new ClienteCuentas(http, CrearGenerador(), NullLogger<ClienteCuentas>.Instance);

        var accion = () => cliente.ObtenerCuentaAsync("2200000001", CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionServicioNoDisponible>()
            .WithMessage("No se pudo confirmar la operación. Reintente con la misma clave");
    }

    private sealed class ManejadorHttpSimulado(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
