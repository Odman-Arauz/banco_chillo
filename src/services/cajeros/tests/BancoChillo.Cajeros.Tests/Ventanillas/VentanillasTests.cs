using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Application.Ventanillas.Comandos;
using BancoChillo.Cajeros.Application.Ventanillas.Consultas;
using BancoChillo.Cajeros.Domain.Agencias;
using BancoChillo.Cajeros.Domain.Ventanillas;
using FluentAssertions;

namespace BancoChillo.Cajeros.Tests.Ventanillas;

public sealed class VentanillasTests
{
    [Fact]
    public async Task Crear_con_datos_validos_guarda_ventanilla_disponible()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia();
        var handler = new CrearVentanillaHandler(repositorio, repositorio);

        var resultado = await handler.Handle(new CrearVentanillaComando(agencia.Id, 1, TipoVentanilla.General), CancellationToken.None);

        resultado.Id.Should().Be(1);
        resultado.AgenciaId.Should().Be(agencia.Id);
        resultado.Estado.Should().Be(EstadoVentanilla.Disponible);
        repositorio.VecesGuardado.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void Validador_rechaza_numero_fuera_del_rango(int numero)
    {
        var resultado = new CrearVentanillaValidador()
            .Validate(new CrearVentanillaComando(1, numero, TipoVentanilla.General));

        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(CrearVentanillaComando.NumeroVentanilla));
    }

    [Fact]
    public async Task Crear_numero_repetido_en_agencia_lanza_conflicto()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia();
        var handler = new CrearVentanillaHandler(repositorio, repositorio);
        var comando = new CrearVentanillaComando(agencia.Id, 1, TipoVentanilla.General);
        await handler.Handle(comando, CancellationToken.None);

        var accion = () => handler.Handle(comando, CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
    }

    [Fact]
    public async Task Crear_en_agencia_inexistente_lanza_no_encontrado()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var handler = new CrearVentanillaHandler(repositorio, repositorio);

        var accion = () => handler.Handle(new CrearVentanillaComando(99, 1, TipoVentanilla.General), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    [Fact]
    public async Task Crear_en_agencia_inactiva_viola_regla_de_dominio()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia(EstadoAgencia.Inactiva);
        var handler = new CrearVentanillaHandler(repositorio, repositorio);

        var accion = () => handler.Handle(new CrearVentanillaComando(agencia.Id, 1, TipoVentanilla.General), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>();
    }

    [Fact]
    public async Task Desactivar_ventanilla_con_caja_abierta_viola_regla_de_dominio()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia();
        var ventanilla = Ventanilla.Crear(agencia.Id, 1, TipoVentanilla.General);
        repositorio.Agregar(ventanilla);
        repositorio.MarcarCajaAbierta(ventanilla.Id);
        var handler = new DesactivarVentanillaHandler(repositorio);

        var accion = () => handler.Handle(new DesactivarVentanillaComando(ventanilla.Id), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>();
        repositorio.VecesGuardado.Should().Be(0);
    }

    [Fact]
    public async Task Actualizar_solo_cambia_el_tipo()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia();
        var ventanilla = Ventanilla.Crear(agencia.Id, 3, TipoVentanilla.General);
        repositorio.Agregar(ventanilla);
        var handler = new ActualizarVentanillaHandler(repositorio);

        var resultado = await handler.Handle(
            new ActualizarVentanillaComando(ventanilla.Id, TipoVentanilla.Empresarial), CancellationToken.None);

        resultado.Tipo.Should().Be(TipoVentanilla.Empresarial);
        resultado.NumeroVentanilla.Should().Be(3);
        resultado.Estado.Should().Be(EstadoVentanilla.Disponible);
    }

    [Fact]
    public async Task Desactivar_sin_caja_abierta_realiza_baja_logica()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia();
        var ventanilla = Ventanilla.Crear(agencia.Id, 3, TipoVentanilla.General);
        repositorio.Agregar(ventanilla);
        var handler = new DesactivarVentanillaHandler(repositorio);

        await handler.Handle(new DesactivarVentanillaComando(ventanilla.Id), CancellationToken.None);

        ventanilla.Estado.Should().Be(EstadoVentanilla.Inactiva);
        repositorio.VecesGuardado.Should().Be(1);
    }

    [Fact]
    public async Task Listar_consulta_ventanillas_por_agencia()
    {
        var repositorio = new RepositorioVentanillasEnMemoria();
        var agencia = repositorio.AgregarAgencia();
        repositorio.Agregar(Ventanilla.Crear(agencia.Id, 2, TipoVentanilla.General));
        repositorio.Agregar(Ventanilla.Crear(agencia.Id, 1, TipoVentanilla.Preferencial));
        var handler = new ListarVentanillasHandler(repositorio, repositorio);

        var resultado = await handler.Handle(new ListarVentanillasConsulta(agencia.Id), CancellationToken.None);

        resultado.Select(v => v.NumeroVentanilla).Should().Equal(1, 2);
    }
}