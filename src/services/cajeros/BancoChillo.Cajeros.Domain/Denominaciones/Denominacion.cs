using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Denominaciones;

public sealed class Denominacion : Entidad<int>
{
    public string Tipo { get; private set; } = string.Empty;
    public decimal Valor { get; private set; }
    public bool Activa { get; private set; }

    private Denominacion()
    {
    }

    public static Denominacion Crear(string tipo, decimal valor, bool activa = true)
    {
        var tipoNormalizado = tipo.Trim().ToUpperInvariant();
        if (tipoNormalizado is not ("BILLETE" or "MONEDA"))
        {
            throw new ExcepcionDominio("El tipo de denominación debe ser BILLETE o MONEDA.");
        }

        if (valor <= 0)
        {
            throw new ExcepcionDominio("El valor de la denominación debe ser mayor que cero.");
        }

        return new Denominacion { Tipo = tipoNormalizado, Valor = valor, Activa = activa };
    }
}
