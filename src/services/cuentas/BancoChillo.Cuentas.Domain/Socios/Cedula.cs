using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Socios;

/// <summary>Validación de cédula ecuatoriana (módulo 10). La provincia 30 se admite para los datos ficticios de prueba.</summary>
public static class Cedula
{
    private const int ProvinciaDePrueba = 30;

    /// <summary>Devuelve la cédula normalizada o lanza <see cref="ExcepcionDominio"/> si no es válida.</summary>
    public static string Validar(string valor)
    {
        var normalizada = valor?.Trim() ?? string.Empty;
        return EsValida(normalizada)
            ? normalizada
            : throw new ExcepcionDominio("La cédula no cumple con el módulo 10.");
    }

    public static bool EsValida(string? valor)
    {
        if (valor is not { Length: 10 } || !valor.All(char.IsAsciiDigit))
        {
            return false;
        }

        var provincia = int.Parse(valor[..2]);
        if (provincia is (< 1 or > 24) and not ProvinciaDePrueba)
        {
            return false;
        }

        if (valor[2] - '0' > 5)
        {
            return false;
        }

        var suma = 0;
        for (var i = 0; i < 9; i++)
        {
            var digito = valor[i] - '0';
            if (i % 2 == 0)
            {
                digito *= 2;
                if (digito > 9)
                {
                    digito -= 9;
                }
            }

            suma += digito;
        }

        return (10 - (suma % 10)) % 10 == valor[9] - '0';
    }
}
