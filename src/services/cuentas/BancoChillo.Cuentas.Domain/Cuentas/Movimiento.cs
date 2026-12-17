using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Cuentas;

public sealed class Movimiento : Entidad<Guid>
{
    private Movimiento()
    {
    }

    public Guid CuentaId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public decimal Monto { get; private set; }
    public decimal SaldoResultante { get; private set; }
    public string Referencia { get; private set; } = string.Empty;
    public string Origen { get; private set; } = string.Empty;
    public Guid? IdOperacionOrigen { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    public static Movimiento Crear(
        Guid cuentaId,
        string tipo,
        decimal monto,
        decimal saldoResultante,
        string referencia,
        string origen,
        Guid idOperacionOrigen,
        DateTimeOffset ahora) =>
        new()
        {
            Id = Guid.NewGuid(),
            CuentaId = cuentaId,
            Tipo = tipo,
            Monto = monto,
            SaldoResultante = saldoResultante,
            Referencia = referencia.Trim(),
            Origen = origen,
            IdOperacionOrigen = idOperacionOrigen,
            CreadoEn = ahora,
        };
}
