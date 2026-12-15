using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cuentas.Application.Socios.Comandos;
using BancoChillo.Cuentas.Application.Socios.Consultas;
using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using FluentAssertions;

namespace BancoChillo.Cuentas.Tests.Socios;

public sealed class CrearSocioTests
{
    private static CrearSocioComando ComandoValido(string cedula = "3000000061") =>
        new(cedula, "Socio Demo", "Prueba", new DateOnly(1990, 1, 15),
            "socio.demo@bancochillo.test", "022000000", null);

    [Fact]
    public void Cedula_valida_pasa_modulo_10()
    {
        Cedula.EsValida("3000000061").Should().BeTrue();
    }

    [Theory]
    [InlineData("3000000062")]
    [InlineData("123")]
    [InlineData("abcdefghij")]
    public void Cedula_invalida_es_rechazada(string cedula)
    {
        var accion = () => Cedula.Validar(cedula);
        accion.Should().Throw<ExcepcionDominio>();
    }

    [Fact]
    public void Menor_de_18_anos_es_rechazado()
    {
        var accion = () => Socio.Crear(
            "3000000061", "Socio Demo", "Menor",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-17)),
            "socio.demo@bancochillo.test", null, null);

        accion.Should().Throw<ExcepcionDominio>();
    }

    [Fact]
    public async Task Cedula_duplicada_genera_conflicto()
    {
        var repositorio = new RepositorioSociosEnMemoria();
        var handler = new CrearSocioHandler(repositorio);
        await handler.Handle(ComandoValido(), CancellationToken.None);

        var accion = () => handler.Handle(ComandoValido(), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
    }

    [Fact]
    public async Task Socio_inexistente_genera_404()
    {
        var repositorio = new RepositorioSociosEnMemoria();
        var handler = new ObtenerSocioHandler(repositorio);

        var accion = () => handler.Handle(new ObtenerSocioConsulta(Guid.NewGuid()), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    [Fact]
    public async Task No_desactiva_socio_con_cuentas_activas()
    {
        var socios = new RepositorioSociosEnMemoria();
        var cuentas = new RepositorioCuentasEnMemoria
        {
            TieneCuentaActiva = true,
        };
        var socio = Socio.Crear("3000000061", "Socio Demo", "Prueba",
            new DateOnly(1990, 1, 15), "socio.demo@bancochillo.test", null, null);
        socios.AgregarDirecto(socio);
        var handler = new DesactivarSocioHandler(socios, cuentas);

        var accion = () => handler.Handle(new DesactivarSocioComando(socio.Id), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>();
    }

    [Fact]
    public async Task Listar_por_cedula_aplica_busqueda()
    {
        var repositorio = new RepositorioSociosEnMemoria();
        repositorio.AgregarDirecto(Socio.Crear("3000000061", "Socio Demo", "Prueba",
            new DateOnly(1990, 1, 15), "socio.demo@bancochillo.test", null, null));
        var handler = new ListarSociosHandler(repositorio);

        var resultado = await handler.Handle(
            new ListarSociosConsulta("3000000061"), CancellationToken.None);

        resultado.Datos.Should().ContainSingle();
    }
}
