using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Domain;
using FluentAssertions;

namespace BancoChillo.Auth.Tests.Usuarios;

public sealed class IdentificacionTests
{
    [Theory]
    [InlineData("1710034065")]
    [InlineData("3000000012")]
    [InlineData("3000000046")]
    [InlineData("3000000079")]
    public void Crear_con_cedula_ecuatoriana_valida_retorna_value_object(string cedula)
    {
        var identificacion = Identificacion.Crear(cedula);

        identificacion.Valor.Should().Be(cedula);
    }

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("1710034060")] // dígito verificador incorrecto
    [InlineData("9910034065")] // provincia inválida
    [InlineData("1790034065")] // tercer dígito >= 6
    [InlineData("171003406A")] // no numérico
    public void Crear_con_cedula_invalida_lanza_excepcion_de_dominio(string cedulaInvalida)
    {
        var accion = () => Identificacion.Crear(cedulaInvalida);

        accion.Should().Throw<ExcepcionDominio>();
    }
}
