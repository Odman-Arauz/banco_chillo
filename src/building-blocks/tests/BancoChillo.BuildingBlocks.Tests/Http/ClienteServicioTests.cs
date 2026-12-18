using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using BancoChillo.BuildingBlocks.Infrastructure.Http;
using BancoChillo.BuildingBlocks.Security;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Polly.CircuitBreaker;
using CorrelacionActual = BancoChillo.BuildingBlocks.Domain.Correlacion;

namespace BancoChillo.BuildingBlocks.Tests.Http;

// Clientes HTTP resilientes entre microservicios (spec-0052, reglas RR-01 a RR-05 y escenarios de la sección 4).
public sealed class ClienteServicioTests
{
    // ---------- Reintentos (RR-02 y RR-03) ----------

    [Fact]
    public async Task GET_con_un_503_temporal_reintenta_y_termina_en_200()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();
        servidor.Responder(HttpStatusCode.ServiceUnavailable, HttpStatusCode.OK);

        var respuesta = await cliente.Http.GetAsync("api/v1/cuentas/saldo");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        servidor.Recibidas.Should().HaveCount(2, "1 intento + 1 reintento");
    }

    [Fact]
    public async Task Un_422_no_se_reintenta()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();
        servidor.PorDefecto = HttpStatusCode.UnprocessableEntity;

        var respuesta = await cliente.Http.GetAsync("api/v1/cuentas/saldo");

        respuesta.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        servidor.Recibidas.Should().ContainSingle("repetir un error del cliente daría el mismo error");
    }

    [Fact]
    public async Task POST_sin_Idempotency_Key_no_se_reintenta()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();
        servidor.PorDefecto = HttpStatusCode.ServiceUnavailable;

        var respuesta = await cliente.Http.PostAsync("api/v1/cuentas/movimientos", new StringContent("{}"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        servidor.Recibidas.Should().ContainSingle("sin clave, repetir un depósito podría duplicar el dinero");
    }

    [Fact]
    public async Task POST_con_Idempotency_Key_si_se_reintenta()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();
        servidor.Responder(HttpStatusCode.ServiceUnavailable, HttpStatusCode.Created);
        using var peticion = new HttpRequestMessage(HttpMethod.Post, "api/v1/cuentas/movimientos")
        {
            Content = new StringContent("{}"),
        };
        peticion.Headers.Add(PoliticaResiliencia.CabeceraIdempotencia, Guid.NewGuid().ToString());

        var respuesta = await cliente.Http.SendAsync(peticion);

        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        servidor.Recibidas.Should().HaveCount(2);
    }

    [Fact]
    public async Task Como_maximo_hace_2_reintentos()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();
        servidor.PorDefecto = HttpStatusCode.InternalServerError;

        var respuesta = await cliente.Http.GetAsync("api/v1/cuentas/saldo");

        respuesta.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        servidor.Recibidas.Should().HaveCount(3, "1 intento + 2 reintentos");
    }

    // ---------- Tiempos (RR-01) ----------

    [Fact]
    public async Task Servicio_lento_falla_por_timeout_y_cuenta_como_no_disponible()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear(new()
        {
            ["Resiliencia:TiempoPorIntento"] = "00:00:00.100",
            ["Resiliencia:TiempoTotal"] = "00:00:00.500",
        });
        servidor.Demora = TimeSpan.FromSeconds(10);
        var cronometro = Stopwatch.StartNew();

        var llamada = () => cliente.Http.GetAsync("api/v1/cuentas/saldo");

        var error = await llamada.Should().ThrowAsync<Exception>();
        cronometro.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(3), "no espera a que el servicio lento conteste");
        PoliticaResiliencia.EsServicioNoDisponible(error.Which).Should().BeTrue();
    }

    // ---------- Circuit breaker (RR-04) ----------

    [Fact]
    public async Task Tras_10_fallos_el_circuito_se_abre_y_la_llamada_11_falla_sin_tocar_el_servicio()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear(new() { ["Resiliencia:Reintentos"] = "0" });
        servidor.PorDefecto = HttpStatusCode.ServiceUnavailable;
        for (var i = 0; i < 10; i++)
        {
            await cliente.Http.GetAsync("api/v1/cuentas/saldo");
        }

        var llamada11 = () => cliente.Http.GetAsync("api/v1/cuentas/saldo");

        var error = await llamada11.Should().ThrowAsync<BrokenCircuitException>();
        servidor.Recibidas.Should().HaveCount(10, "con el circuito abierto no se llama al servicio caído");
        PoliticaResiliencia.EsServicioNoDisponible(error.Which).Should().BeTrue();
    }

    // ---------- Token de servicio (RR-05) y correlación (RC-02) ----------

    [Fact]
    public async Task Cada_llamada_lleva_un_token_con_ROLE_SERVICIO_y_se_reutiliza()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();

        await cliente.Http.GetAsync("api/v1/cuentas/saldo");
        await cliente.Http.GetAsync("api/v1/cuentas/saldo");

        var tokens = servidor.Recibidas.Select(p => p.Headers.Authorization!.Parameter).ToList();
        servidor.Recibidas.Should().OnlyContain(p => p.Headers.Authorization!.Scheme == "Bearer");
        tokens.Distinct().Should().ContainSingle("el mismo token sirve hasta que esté por vencer");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokens[0]);
        jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value).Should().Equal(RolesBancarios.Servicio);
    }

    [Fact]
    public void El_token_se_renueva_un_minuto_antes_de_vencer()
    {
        var reloj = new RelojPrueba();
        var (_, _, proveedor) = FabricaClientes.Crear(reloj: reloj);
        var tokens = proveedor.GetRequiredService<ProveedorTokenServicio>();

        var primero = tokens.Obtener();
        reloj.Ahora = reloj.Ahora.AddMinutes(13);
        var aLos13Minutos = tokens.Obtener();
        reloj.Ahora = reloj.Ahora.AddMinutes(1);
        var aLos14Minutos = tokens.Obtener();

        aLos13Minutos.Should().Be(primero);
        aLos14Minutos.Should().NotBe(primero, "vence a los 15 minutos y se renueva 1 minuto antes");
    }

    [Fact]
    public async Task La_llamada_lleva_el_X_Correlacion_Id_de_la_peticion_en_curso()
    {
        var (cliente, servidor, _) = FabricaClientes.Crear();
        var id = Guid.NewGuid().ToString();
        CorrelacionActual.Actual = id;

        await cliente.Http.GetAsync("api/v1/cuentas/saldo");

        servidor.Recibidas.Single().Headers.GetValues(CorrelacionActual.Cabecera).Should().Equal(id);
    }
}
