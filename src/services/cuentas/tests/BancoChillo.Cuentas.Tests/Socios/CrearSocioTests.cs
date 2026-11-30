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
    private static CrearSocioComando ComandoValido(string cedula = "1710034065") =>
        new(cedula, "Ana", "Prueba", new DateOnly(1990, 1, 15),
            "ana.prueba@ejemplo.test", "022000000", "Calle Ficticia 123", null);

    [Fact]
    public void Cedula_valida_pasa_modulo_10()
    {
        Cedula.EsValida("1710034065").Should().BeTrue();
    }

    [Theory]
    [InlineData("1710034064")]
    [InlineData("123")]
    [InlineData("abcdefghij")]
    public void Cedula_invalida_es_rechazada(string cedula)
    {
        var accion = () => Cedula.Crear(cedula);
        accion.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Menor_de_18_anos_es_rechazado()
    {
        var accion = () => Socio.Crear(
            "1710034065", "Ana", "Menor",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-17)),
            null, null, null, null);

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

        var accion = () => handler.Handle(new ObtenerSocioConsulta(99), CancellationToken.None);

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
        var socio = Socio.Crear("1710034065", "Ana", "Prueba",
            new DateOnly(1990, 1, 15), null, null, null, null);
        socios.AgregarDirecto(socio);
        var handler = new DesactivarSocioHandler(socios, cuentas);

        var accion = () => handler.Handle(new DesactivarSocioComando(1), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>();
    }

    [Fact]
    public async Task Listar_por_cedula_aplica_busqueda()
    {
        var repositorio = new RepositorioSociosEnMemoria();
        repositorio.AgregarDirecto(Socio.Crear("1710034065", "Ana", "Prueba",
            new DateOnly(1990, 1, 15), null, null, null, null));
        var handler = new ListarSociosHandler(repositorio);

        var resultado = await handler.Handle(
            new ListarSociosConsulta("1710034065"), CancellationToken.None);

        resultado.Datos.Should().ContainSingle();
    }
}
