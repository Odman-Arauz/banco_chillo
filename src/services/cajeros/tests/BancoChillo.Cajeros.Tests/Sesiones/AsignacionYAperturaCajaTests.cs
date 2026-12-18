using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Application.Sesiones;
using BancoChillo.Cajeros.Application.Sesiones.Comandos;
using BancoChillo.Cajeros.Application.Sesiones.Consultas;
using BancoChillo.Cajeros.Domain.Sesiones;
using BancoChillo.Cajeros.Domain.Ventanillas;
using FluentAssertions;

namespace BancoChillo.Cajeros.Tests.Sesiones;

public sealed class AsignacionYAperturaCajaTests
{
    private static readonly Guid CajeroId = Guid.Parse("00000000-0000-0000-0000-000000000046");
    private static readonly Guid SupervisorId = Guid.Parse("00000000-0000-0000-0000-000000000047");

    [Fact]
    public async Task Denominaciones_activas_se_listan_de_mayor_a_menor()
    {
        var repositorio = new RepositorioFlujoCajaEnMemoria();
        repositorio.AgregarDenominacion(1, "MONEDA", 0.10m);
        repositorio.AgregarDenominacion(2, "BILLETE", 20m);
        repositorio.AgregarDenominacion(3, "BILLETE", 5m, activa: false);
        var handler = new ListarDenominacionesHandler(repositorio);

        var resultado = await handler.Handle(new ListarDenominacionesConsulta(), CancellationToken.None);

        resultado.Select(d => d.Valor).Should().Equal(20m, 0.10m);
    }

    [Fact]
    public async Task Asignar_ventanilla_disponible_registra_actor_y_cajero()
    {
        var repositorio = new RepositorioFlujoCajaEnMemoria();
        repositorio.AgregarVentanilla(1);
        var handler = new AsignarVentanillaHandler(repositorio);

        var resultado = await handler.Handle(
            new AsignarVentanillaComando(1, CajeroId, SupervisorId), CancellationToken.None);

        resultado.CajeroId.Should().Be(CajeroId);
        resultado.AsignadoPor.Should().Be(SupervisorId);
        repositorio.VecesGuardado.Should().Be(1);
    }

    [Fact]
    public async Task Rechazar_segunda_asignacion_vigente_del_cajero()
    {
        var repositorio = new RepositorioFlujoCajaEnMemoria();
        repositorio.AgregarVentanilla(1);
        repositorio.AgregarVentanilla(2);
        repositorio.AgregarAsignacionSemilla(AsignacionVentanilla.Asignar(1, CajeroId, SupervisorId, DateTimeOffset.UtcNow));
        var handler = new AsignarVentanillaHandler(repositorio);

        var accion = () => handler.Handle(new AsignarVentanillaComando(2, CajeroId, SupervisorId), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repositorio.VecesGuardado.Should().Be(0);
    }

    [Fact]
    public async Task Rechazar_asignacion_de_ventanilla_ocupada()
    {
        var repositorio = new RepositorioFlujoCajaEnMemoria();
        repositorio.AgregarVentanilla(1, EstadoVentanilla.Ocupada);
        var handler = new AsignarVentanillaHandler(repositorio);

        var accion = () => handler.Handle(new AsignarVentanillaComando(1, CajeroId, SupervisorId), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
    }

    [Fact]
    public async Task Abrir_caja_suma_billetes_y_monedas_y_ocupa_ventanilla()
    {
        var repositorio = CrearRepositorioAsignado(out var ventanilla);
        repositorio.AgregarDenominacion(1, "BILLETE", 20m);
        repositorio.AgregarDenominacion(2, "MONEDA", 1m);
        var handler = new AbrirCajaHandler(repositorio);

        var resultado = await handler.Handle(new AbrirCajaComando(CajeroId, 1,
        [
            new LineaDesgloseRequest(1, 10),
            new LineaDesgloseRequest(2, 20),
        ]), CancellationToken.None);

        resultado.SaldoInicial.Should().Be(220.00m);
        resultado.Estado.Should().Be("ABIERTA");
        ventanilla.Estado.Should().Be(EstadoVentanilla.Ocupada);
        repositorio.VecesGuardado.Should().Be(1);
        resultado.Desglose.Should().HaveCount(2);
    }

    [Fact]
    public async Task Suma_tres_monedas_de_diez_centavos_sin_error_de_redondeo()
    {
        var repositorio = CrearRepositorioAsignado(out _);
        repositorio.AgregarDenominacion(1, "MONEDA", 0.10m);
        var handler = new AbrirCajaHandler(repositorio);

        var resultado = await handler.Handle(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 3)]), CancellationToken.None);

        resultado.SaldoInicial.Should().Be(0.30m);
        resultado.Desglose.Single().Subtotal.Should().Be(0.30m);
    }

    [Fact]
    public void Validador_rechaza_total_cero_denominaciones_repetidas_y_cantidades_invalidas()
    {
        var validador = new AbrirCajaValidador();
        var totalCero = validador.Validate(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 0)]));
        var repetida = validador.Validate(new AbrirCajaComando(CajeroId, 1,
        [
            new LineaDesgloseRequest(1, 1),
            new LineaDesgloseRequest(1, 2),
        ]));
        var fueraRango = validador.Validate(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 10_001)]));

        totalCero.IsValid.Should().BeFalse();
        repetida.IsValid.Should().BeFalse();
        fueraRango.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Rechazar_apertura_si_ventanilla_no_esta_asignada_al_cajero()
    {
        var repositorio = new RepositorioFlujoCajaEnMemoria();
        repositorio.AgregarVentanilla(1);
        repositorio.AgregarDenominacion(1, "BILLETE", 10m);
        var handler = new AbrirCajaHandler(repositorio);

        var accion = () => handler.Handle(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 1)]), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>();
        repositorio.VecesGuardado.Should().Be(0);
    }

    [Fact]
    public async Task Rechazar_apertura_si_ventanilla_esta_ocupada()
    {
        var repositorio = CrearRepositorioAsignado(out _);
        repositorio.AgregarDenominacion(1, "BILLETE", 10m);
        repositorio.AgregarVentanilla(2, EstadoVentanilla.Ocupada);
        repositorio.AgregarAsignacionSemilla(AsignacionVentanilla.Asignar(2,
            Guid.Parse("00000000-0000-0000-0000-000000000048"), SupervisorId, DateTimeOffset.UtcNow));
        var handler = new AbrirCajaHandler(repositorio);

        var accion = () => handler.Handle(new AbrirCajaComando(
            Guid.Parse("00000000-0000-0000-0000-000000000048"), 2,
            [new LineaDesgloseRequest(1, 1)]), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>();
    }

    [Fact]
    public async Task Rechazar_segunda_apertura_del_cajero_con_conflicto()
    {
        var repositorio = CrearRepositorioAsignado(out _);
        repositorio.AgregarDenominacion(1, "BILLETE", 10m);
        var primera = new AbrirCajaHandler(repositorio);
        await primera.Handle(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 1)]), CancellationToken.None);

        var accion = () => primera.Handle(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 1)]), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repositorio.VecesGuardado.Should().Be(1);
    }

    [Fact]
    public async Task Obtener_sesion_activa_devuelve_desglose_o_404_si_no_existe()
    {
        var repositorio = CrearRepositorioAsignado(out _);
        repositorio.AgregarDenominacion(1, "MONEDA", 1m);
        var abrir = new AbrirCajaHandler(repositorio);
        var sesion = await abrir.Handle(new AbrirCajaComando(CajeroId, 1,
            [new LineaDesgloseRequest(1, 2)]), CancellationToken.None);
        var consulta = new ObtenerSesionActivaHandler(repositorio);

        var resultado = await consulta.Handle(new ObtenerSesionActivaConsulta(CajeroId), CancellationToken.None);

        resultado.Id.Should().Be(sesion.Id);
        resultado.Desglose.Should().ContainSingle().Which.Cantidad.Should().Be(2);
        var accion = () => consulta.Handle(new ObtenerSesionActivaConsulta(Guid.NewGuid()), CancellationToken.None);
        await accion.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    private static RepositorioFlujoCajaEnMemoria CrearRepositorioAsignado(out Ventanilla ventanilla)
    {
        var repositorio = new RepositorioFlujoCajaEnMemoria();
        ventanilla = repositorio.AgregarVentanilla(1);
        repositorio.AgregarAsignacionSemilla(
            AsignacionVentanilla.Asignar(ventanilla.Id, CajeroId, SupervisorId, DateTimeOffset.UtcNow));
        return repositorio;
    }
}
