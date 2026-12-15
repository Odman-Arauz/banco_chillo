using System.Runtime.CompilerServices;
using BancoChillo.BuildingBlocks.Domain;

[assembly: InternalsVisibleTo("BancoChillo.Auth.Infrastructure")]

namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Value Object para cédula de identidad ecuatoriana validada mediante algoritmo Módulo 10.
/// </summary>
public sealed record Identificacion
{
    public string Valor { get; }

    private Identificacion(string valor) => Valor = valor;

    /// <summary>
    /// Crea y valida una cédula ecuatoriana (10 dígitos, provincia 01-24 o 30 de prueba, algoritmo módulo 10).
    /// </summary>
    public static Identificacion Crear(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ExcepcionDominio("La identificación es obligatoria.");
        }

        var limpia = valor.Trim();
        if (limpia.Length != 10 || !limpia.All(char.IsDigit))
        {
            throw new ExcepcionDominio("La identificación debe ser una cédula ecuatoriana de 10 dígitos numéricos.");
        }

        var provincia = int.Parse(limpia[..2]);
        if (provincia is (< 1 or > 24) and not 30)
        {
            throw new ExcepcionDominio("El código de provincia de la cédula no es válido.");
        }

        var tercerDigito = limpia[2] - '0';
        if (tercerDigito >= 6)
        {
            throw new ExcepcionDominio("El tercer dígito de la cédula de persona natural debe ser menor a 6.");
        }

        ReadOnlySpan<int> coeficientes = [2, 1, 2, 1, 2, 1, 2, 1, 2];
        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var producto = (limpia[i] - '0') * coeficientes[i];
            suma += producto >= 10 ? producto - 9 : producto;
        }

        var digitoVerificador = (10 - (suma % 10)) % 10;
        if (digitoVerificador != (limpia[9] - '0'))
        {
            throw new ExcepcionDominio("La cédula ingresada no es válida (dígito verificador incorrecto).");
        }

        return new Identificacion(limpia);
    }

    internal static Identificacion DesdePersistencia(string valor) => new(valor.Trim());

    public override string ToString() => Valor;
}
