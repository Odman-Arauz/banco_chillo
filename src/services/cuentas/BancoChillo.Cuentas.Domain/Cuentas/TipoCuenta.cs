using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Cuentas;

/// <summary>Catálogo de tipos de cuenta (AHORROS, CORRIENTE, AHORRO_PROGRAMADO). Tabla: cuentas_bc.tipos_cuenta.</summary>
public sealed class TipoCuenta : Entidad<int>
{
    private TipoCuenta()
    {
    }

    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public decimal TasaInteresAnual { get; private set; }
}
