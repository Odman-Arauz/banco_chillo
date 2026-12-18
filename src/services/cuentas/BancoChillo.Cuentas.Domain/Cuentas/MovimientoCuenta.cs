using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Cuentas;

public static class TipoMovimientoCuenta
{
    public const string Credito = "CREDITO";
    public const string Debito = "DEBITO";
}

public static class OrigenMovimientoCuenta
{
    public const string Ventanilla = "VENTANILLA";
    public const string Transferencia = "TRANSFERENCIA";
    public const string Ajuste = "AJUSTE";
}

public sealed class MovimientoCuenta : Entidad<Guid>
{
    private MovimientoCuenta()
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

    public static MovimientoCuenta Crear(
        Guid cuentaId,
        string tipo,
        decimal monto,
        decimal saldoResultante,
        string referencia,
        string origen,
        Guid idOperacionOrigen)
    {
        if (cuentaId == Guid.Empty || idOperacionOrigen == Guid.Empty)
        {
            throw new ExcepcionDominio("La cuenta y la operación de origen son obligatorias.");
        }

        return new MovimientoCuenta
        {
            Id = Guid.NewGuid(),
            CuentaId = cuentaId,
            Tipo = tipo,
            Monto = monto,
            SaldoResultante = saldoResultante,
            Referencia = referencia.Trim(),
            Origen = origen,
            IdOperacionOrigen = idOperacionOrigen,
            CreadoEn = DateTimeOffset.UtcNow,
        };
    }

    public bool CoincideCon(
        Guid cuentaId,
        string tipo,
        decimal monto,
        string referencia,
        string origen) =>
        CuentaId == cuentaId
        && Tipo == tipo
        && Monto == monto
        && Referencia == referencia
        && Origen == origen;
}

public sealed record ResultadoMovimientoCuenta(MovimientoCuenta Movimiento, bool EsReintento);
