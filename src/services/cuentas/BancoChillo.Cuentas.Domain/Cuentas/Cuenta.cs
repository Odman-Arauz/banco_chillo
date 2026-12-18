using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Cuentas;

/// <summary>Cuenta de un socio. Tabla: cuentas_bc.cuentas. Solo lectura: el saldo cambia con movimientos (semanas 6 y 7).</summary>
public sealed class Cuenta : Entidad<Guid>
{
    private const decimal SaldoMaximo = 999999999999.99m;

    private Cuenta()
    {
    }

    public string Numero { get; private set; } = string.Empty;
    public Guid SocioId { get; private set; }
    public int TipoCuentaId { get; private set; }
    public TipoCuenta TipoCuenta { get; private set; } = null!;
    public decimal SaldoDisponible { get; private set; }
    public decimal SaldoContable { get; private set; }
    public string Estado { get; private set; } = EstadoCuenta.Activa;
    public DateTimeOffset FechaApertura { get; private set; }
    public int Version { get; private set; } = 1;

    public decimal AplicarMovimiento(string tipo, decimal monto)
    {
        if (Estado != EstadoCuenta.Activa)
        {
            throw new ExcepcionDominio("La cuenta no está activa y no puede operar.");
        }

        if (monto <= 0 || monto > SaldoMaximo || decimal.Round(monto, 2) != monto)
        {
            throw new ExcepcionDominio(
                "El monto debe ser positivo, respetar dos decimales y no exceder NUMERIC(14,2).");
        }

        switch (tipo)
        {
            case TipoMovimientoCuenta.Credito:
                var saldoDisponible = SaldoDisponible + monto;
                var saldoContable = SaldoContable + monto;
                if (saldoDisponible > SaldoMaximo || saldoContable > SaldoMaximo)
                {
                    throw new ExcepcionDominio("El saldo resultante excede la precisión máxima de la cuenta.");
                }

                SaldoDisponible = saldoDisponible;
                SaldoContable = saldoContable;
                break;
            case TipoMovimientoCuenta.Debito when SaldoDisponible >= monto && SaldoContable >= monto:
                SaldoDisponible -= monto;
                SaldoContable -= monto;
                break;
            case TipoMovimientoCuenta.Debito:
                throw new ExcepcionDominio("Saldo insuficiente en la cuenta.");
            default:
                throw new ExcepcionDominio("El tipo de movimiento no es válido.");
        }

        Version++;
        return SaldoDisponible;
    }
}
