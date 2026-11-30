using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Cuentas;

public sealed class Cuenta : Entidad<int>
{
    private Cuenta()
    {
    }

    public string Numero { get; private set; } = string.Empty;
    public int SocioId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Moneda { get; private set; } = "USD";
    public decimal SaldoDisponible { get; private set; }
    public decimal SaldoContable { get; private set; }
    public bool Activa { get; private set; } = true;
}
