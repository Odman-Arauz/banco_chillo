namespace BancoChillo.Cuentas.Domain.Socios;

public sealed class Cedula
{
    private Cedula(string valor)
    {
        Valor = valor;
    }

    public string Valor { get; }

    public static Cedula Crear(string valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException("La cédula es obligatoria.", nameof(valor));
        }

        var normalizada = valor.Trim();
        if (!EsValida(normalizada))
        {
            throw new ArgumentException("La cédula no cumple con el módulo 10.", nameof(valor));
        }

        return new Cedula(normalizada);
    }

    public static bool EsValida(string valor)
    {
        if (valor is not { Length: 10 } || !valor.All(char.IsDigit))
        {
            return false;
        }

        var provincia = int.Parse(valor[..2]);
        if (provincia < 1 || provincia > 24)
        {
            return false;
        }

        var tercerDigito = valor[2] - '0';
        if (tercerDigito > 5)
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

        var digitoVerificador = (10 - (suma % 10)) % 10;
        return digitoVerificador == valor[9] - '0';
    }

    public override string ToString() => Valor;
}
