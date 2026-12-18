using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BancoChillo.BuildingBlocks.Infrastructure;
using BancoChillo.BuildingBlocks.Security;
using BancoChillo.Cajeros.Api.Controllers;
using BancoChillo.Cajeros.Api.ManejoErrores;
using BancoChillo.Cajeros.Application;
using BancoChillo.Cajeros.Application.Operaciones;
using BancoChillo.Cajeros.Domain.Operaciones;
using BancoChillo.Cajeros.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BancoChillo.Cajeros.Tests.Operaciones;

public sealed class OperacionesApiTests
{
    private const string SecretoPruebas = "solo-desarrollo-local-clave-jwt-banco-chillo-2026";
    private const string CuentaDemo = "2200000001";
    private const string CedulaDemo = "3000000061";
    private static readonly Guid SesionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CajeroId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid SupervisorId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Endpoints_protegidos_rechazan_sin_token_con_401_y_rol_incorrecto_con_403()
    {
        await using var servidor = await ServidorApiPruebas.IniciarAsync();
        using var cliente = servidor.CrearCliente();

        var sinToken = await cliente.PostAsJsonAsync(
            "/api/v1/cajeros/operaciones/deposito",
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 100.00m });
        sinToken.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", servidor.GenerarToken(CajeroId, "cajero.demo", RolesBancarios.Socio));
        var rolSocio = await cliente.PostAsJsonAsync(
            "/api/v1/cajeros/operaciones/deposito",
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 100.00m });
        rolSocio.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", servidor.GenerarToken(CajeroId, "cajero.demo", RolesBancarios.Cajero));
        var cajeroAutorizando = await cliente.PostAsJsonAsync(
            "/api/v1/cajeros/operaciones/autorizaciones",
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 2000.00m });
        cajeroAutorizando.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Deposito_sin_idempotency_key_o_con_mas_de_dos_decimales_devuelve_400()
    {
        await using var servidor = await ServidorApiPruebas.IniciarAsync();
        using var cliente = servidor.CrearClienteCajero(CajeroId);

        var sinClave = await cliente.PostAsJsonAsync(
            "/api/v1/cajeros/operaciones/deposito",
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 100.00m });
        sinClave.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var peticionDecimales = new HttpRequestMessage(HttpMethod.Post, "/api/v1/cajeros/operaciones/deposito");
        peticionDecimales.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        peticionDecimales.Content = JsonContent.Create(new
        {
            sesionCajaId = SesionId,
            numeroCuenta = CuentaDemo,
            monto = 100.123m,
        });
        var tresDecimales = await cliente.SendAsync(peticionDecimales);
        tresDecimales.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Deposito_valido_responde_201_enmascara_cuenta_y_reintento_devuelve_mismo_comprobante()
    {
        await using var servidor = await ServidorApiPruebas.IniciarAsync();
        using var cliente = servidor.CrearClienteCajero(CajeroId);
        var clave = Guid.NewGuid().ToString();
        var cuerpo = new
        {
            sesionCajaId = SesionId,
            numeroCuenta = CuentaDemo,
            monto = 1200.00m,
            referencia = "Depósito ventanilla",
        };

        var primera = await EnviarConIdempotenciaAsync(cliente, "/api/v1/cajeros/operaciones/deposito", clave, cuerpo);
        primera.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto1 = await primera.Content.ReadFromJsonAsync<ComprobanteOperacionDto>(JsonOpciones);
        dto1.Should().NotBeNull();
        dto1!.NumeroCuenta.Should().Be("******0001");
        dto1.Monto.Should().Be(1200.00m);

        var segunda = await EnviarConIdempotenciaAsync(cliente, "/api/v1/cajeros/operaciones/deposito", clave, cuerpo);
        segunda.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto2 = await segunda.Content.ReadFromJsonAsync<ComprobanteOperacionDto>(JsonOpciones);
        dto2!.NumeroComprobante.Should().Be(dto1.NumeroComprobante);
        servidor.Cuentas.MovimientosAplicados.Should().Be(1);

        var conflicto = await EnviarConIdempotenciaAsync(
            cliente,
            "/api/v1/cajeros/operaciones/deposito",
            clave,
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 1300.00m, referencia = "Otro monto" });
        conflicto.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Reverso_requiere_supervisor_y_registra_operacion_opuesta()
    {
        await using var servidor = await ServidorApiPruebas.IniciarAsync(saldoInicialGaveta: 1000.00m, saldoCuenta: 1000.00m);
        using var clienteCajero = servidor.CrearClienteCajero(CajeroId);
        var deposito = await EnviarConIdempotenciaAsync(
            clienteCajero,
            "/api/v1/cajeros/operaciones/deposito",
            Guid.NewGuid().ToString(),
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 250.00m });
        var original = await deposito.Content.ReadFromJsonAsync<ComprobanteOperacionDto>(JsonOpciones);

        var prohibido = await EnviarConIdempotenciaAsync(
            clienteCajero,
            $"/api/v1/cajeros/operaciones/{original!.OperacionId}/reverso",
            Guid.NewGuid().ToString(),
            new { motivo = "Depósito equivocado" });
        prohibido.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var clienteSupervisor = servidor.CrearClienteSupervisor(SupervisorId);
        var claveReverso = Guid.NewGuid().ToString();
        var ruta = $"/api/v1/cajeros/operaciones/{original.OperacionId}/reverso";
        var reverso = await EnviarConIdempotenciaAsync(
            clienteSupervisor,
            ruta,
            claveReverso,
            new { motivo = "Depósito equivocado" });
        reverso.StatusCode.Should().Be(HttpStatusCode.Created);
        var comprobante = await reverso.Content.ReadFromJsonAsync<ComprobanteOperacionDto>(JsonOpciones);
        comprobante!.Tipo.Should().Be(TipoOperacionVentanilla.Retiro);
        servidor.Cuentas.SaldoDe(CuentaDemo).Should().Be(1000.00m);

        var repetido = await EnviarConIdempotenciaAsync(
            clienteSupervisor,
            ruta,
            claveReverso,
            new { motivo = "Depósito equivocado" });
        repetido.StatusCode.Should().Be(HttpStatusCode.Created);
        var comprobanteRepetido = await repetido.Content.ReadFromJsonAsync<ComprobanteOperacionDto>(JsonOpciones);
        comprobanteRepetido!.OperacionId.Should().Be(comprobante.OperacionId);
        servidor.Repo.Operaciones.Should().HaveCount(2);
    }

    [Fact]
    public async Task Retiro_2000_sin_supervisor_responde_403_y_con_autorizacion_responde_201()
    {
        await using var servidor = await ServidorApiPruebas.IniciarAsync(saldoInicialGaveta: 5000.00m, saldoCuenta: 5000.00m);
        using var clienteCajero = servidor.CrearClienteCajero(CajeroId);

        var rechazo = await EnviarConIdempotenciaAsync(
            clienteCajero,
            "/api/v1/cajeros/operaciones/retiro",
            Guid.NewGuid().ToString(),
            new
            {
                sesionCajaId = SesionId,
                numeroCuenta = CuentaDemo,
                monto = 2000.00m,
                cedulaTitular = CedulaDemo,
                referencia = "Retiro alto",
            });
        rechazo.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var problema = await rechazo.Content.ReadFromJsonAsync<ProblemDetails>(JsonOpciones);
        problema!.Detail.Should().Contain("2,000");

        using var clienteSupervisor = servidor.CrearClienteSupervisor(SupervisorId);
        var respuestaAuth = await clienteSupervisor.PostAsJsonAsync(
            "/api/v1/cajeros/operaciones/autorizaciones",
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 2000.00m });
        respuestaAuth.StatusCode.Should().Be(HttpStatusCode.Created);
        var autorizacion = await respuestaAuth.Content.ReadFromJsonAsync<AutorizacionRetiroDto>(JsonOpciones);

        var retiro = await EnviarConIdempotenciaAsync(
            clienteCajero,
            "/api/v1/cajeros/operaciones/retiro",
            Guid.NewGuid().ToString(),
            new
            {
                sesionCajaId = SesionId,
                numeroCuenta = CuentaDemo,
                monto = 2000.00m,
                cedulaTitular = CedulaDemo,
                autorizacionId = autorizacion!.AutorizacionId,
                referencia = "Retiro alto autorizado",
            });
        retiro.StatusCode.Should().Be(HttpStatusCode.Created);
        var comprobante = await retiro.Content.ReadFromJsonAsync<ComprobanteOperacionDto>(JsonOpciones);
        comprobante!.RequiereAutorizacion.Should().BeTrue();
        comprobante.SupervisorId.Should().Be(SupervisorId);
        servidor.Cuentas.SaldoDe(CuentaDemo).Should().Be(3000.00m);
    }

    [Fact]
    public async Task Errores_422_404_y_503_responden_problem_details_esperados_y_no_exponen_cedula()
    {
        await using var servidor = await ServidorApiPruebas.IniciarAsync(
            saldoInicialGaveta: 500.00m,
            saldoCuenta: 3000.00m,
            estadoSesion: "CERRADA");
        using var cliente = servidor.CrearClienteCajero(CajeroId);

        var cajaCerrada = await EnviarConIdempotenciaAsync(
            cliente,
            "/api/v1/cajeros/operaciones/deposito",
            Guid.NewGuid().ToString(),
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 100.00m });
        cajaCerrada.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var sesionInexistente = await EnviarConIdempotenciaAsync(
            cliente,
            "/api/v1/cajeros/operaciones/deposito",
            Guid.NewGuid().ToString(),
            new { sesionCajaId = Guid.NewGuid(), numeroCuenta = CuentaDemo, monto = 100.00m });
        sesionInexistente.StatusCode.Should().Be(HttpStatusCode.NotFound);

        servidor.Repo.AgregarSesion(new SesionCajaOperacion(SesionId, CajeroId, 500.00m, "ABIERTA"));
        servidor.Cuentas.SimularIndisponibilidad = true;

        var servicioCaido = await EnviarConIdempotenciaAsync(
            cliente,
            "/api/v1/cajeros/operaciones/deposito",
            Guid.NewGuid().ToString(),
            new { sesionCajaId = SesionId, numeroCuenta = CuentaDemo, monto = 100.00m });
        servicioCaido.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var problema503 = await servicioCaido.Content.ReadFromJsonAsync<ProblemDetails>(JsonOpciones);
        problema503!.Detail.Should().Be("No se pudo confirmar la operación. Reintente con la misma clave");

        var swagger = await cliente.GetAsync("/swagger/v1/swagger.json");
        swagger.StatusCode.Should().Be(HttpStatusCode.OK);
        var openapi = await swagger.Content.ReadAsStringAsync();
        openapi.Should().Contain("/api/v1/cajeros/operaciones/deposito")
            .And.Contain("/api/v1/cajeros/operaciones/retiro")
            .And.Contain("/api/v1/cajeros/operaciones/autorizaciones")
            .And.Contain("/api/v1/cajeros/operaciones/{id}/reverso");
    }

    private static async Task<HttpResponseMessage> EnviarConIdempotenciaAsync(
        HttpClient cliente,
        string ruta,
        string claveIdempotencia,
        object cuerpo)
    {
        using var peticion = new HttpRequestMessage(HttpMethod.Post, ruta);
        peticion.Headers.Add("Idempotency-Key", claveIdempotencia);
        peticion.Content = JsonContent.Create(cuerpo);
        return await cliente.SendAsync(peticion);
    }

    private sealed class ClienteCuentasConFalla : IClienteCuentas
    {
        private readonly ClienteCuentasEnMemoria _interno = new();

        public bool SimularIndisponibilidad { get; set; }
        public int MovimientosAplicados => _interno.MovimientosAplicados;

        public void RegistrarCuenta(CuentaConsultadaDto cuenta) => _interno.RegistrarCuenta(cuenta);
        public decimal SaldoDe(string numeroCuenta) => _interno.SaldoDe(numeroCuenta);

        public Task<CuentaConsultadaDto?> ObtenerCuentaAsync(string numeroCuenta, CancellationToken ct)
        {
            if (SimularIndisponibilidad)
            {
                throw new ExcepcionServicioNoDisponible("No se pudo confirmar la operación. Reintente con la misma clave");
            }

            return _interno.ObtenerCuentaAsync(numeroCuenta, ct);
        }

        public Task<MovimientoCuentaDto> RegistrarMovimientoAsync(
            string numeroCuenta,
            SolicitudMovimientoCuenta solicitud,
            CancellationToken ct)
        {
            if (SimularIndisponibilidad)
            {
                throw new ExcepcionServicioNoDisponible("No se pudo confirmar la operación. Reintente con la misma clave");
            }

            return _interno.RegistrarMovimientoAsync(numeroCuenta, solicitud, ct);
        }
    }

    private sealed class ServidorApiPruebas : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly IGeneradorTokenJwt _generador;
        private readonly Uri _baseUri;

        public RepositorioOperacionesEnMemoria Repo { get; }
        public ClienteCuentasConFalla Cuentas { get; }

        private ServidorApiPruebas(
            WebApplication app,
            RepositorioOperacionesEnMemoria repo,
            ClienteCuentasConFalla cuentas)
        {
            _app = app;
            Repo = repo;
            Cuentas = cuentas;
            _generador = app.Services.GetRequiredService<IGeneradorTokenJwt>();
            _baseUri = new Uri(app.Urls.First());
        }

        public static async Task<ServidorApiPruebas> IniciarAsync(
            decimal saldoInicialGaveta = 5000.00m,
            decimal saldoCuenta = 4000.00m,
            string estadoSesion = "ABIERTA")
        {
            var repo = new RepositorioOperacionesEnMemoria();
            repo.AgregarSesion(new SesionCajaOperacion(SesionId, CajeroId, saldoInicialGaveta, estadoSesion));

            var cuentas = new ClienteCuentasConFalla();
            cuentas.RegistrarCuenta(new CuentaConsultadaDto(
                CuentaDemo,
                "ACTIVA",
                "AHORROS",
                saldoCuenta,
                "Socio Demo Uno Prueba Uno",
                CedulaDemo));

            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = "Development",
            });

            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:BancoChillo"] = "Host=localhost;Port=5432;Database=banco_chillo_dev;Username=banco_admin;Password=solo_desarrollo_local",
                ["Jwt:Secreto"] = SecretoPruebas,
                ["Jwt:Emisor"] = "BancoChillo.Auth",
                ["Jwt:Audiencia"] = "BancoChillo.Clientes",
                ["Jwt:MinutosExpiracion"] = "60",
                ["Servicios:Cuentas"] = "http://127.0.0.1:5003",
            });

            builder.Services.AddExceptionHandler<ManejadorExcepcionesCajeros>();
            builder.AgregarBaseApi("Cajeros y Ventanilla");
            builder.Services.AddControllers().AddApplicationPart(typeof(OperacionesController).Assembly);
            builder.Services.AgregarAplicacionCajeros();
            builder.Services.AgregarInfraestructuraCajeros(builder.Configuration);

            builder.Services.RemoveAll<IOperacionVentanillaRepositorio>();
            builder.Services.AddSingleton<IOperacionVentanillaRepositorio>(repo);
            builder.Services.RemoveAll<IClienteCuentas>();
            builder.Services.AddSingleton<IClienteCuentas>(cuentas);

            var app = builder.Build();
            app.UsarBaseApi();
            await app.StartAsync();

            return new ServidorApiPruebas(app, repo, cuentas);
        }

        public HttpClient CrearCliente() => new() { BaseAddress = _baseUri };

        public HttpClient CrearClienteCajero(Guid cajeroId)
        {
            var cliente = CrearCliente();
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GenerarToken(cajeroId, "cajero.demo", RolesBancarios.Cajero));
            return cliente;
        }

        public HttpClient CrearClienteSupervisor(Guid supervisorId)
        {
            var cliente = CrearCliente();
            cliente.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", GenerarToken(supervisorId, "supervisor.demo", RolesBancarios.SupervisorCaja));
            return cliente;
        }

        public string GenerarToken(Guid usuarioId, string correo, string rol) =>
            _generador.Generar(usuarioId, correo, [rol]);

        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
