using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cuentas.Domain.Socios;

namespace BancoChillo.Cuentas.Domain.Cuentas;

/// <summary>Cuenta de un socio. Tabla: cuentas_bc.cuentas. Solo lectura: el saldo cambia con movimientos (semanas 6 y 7).</summary>
public sealed class Cuenta : Entidad<Guid>
{
    private const decimal MontoMaximo = 999999999999.99m;

    private Cuenta()
    {
    }

    public string Numero { get; private set; } = string.Empty;
    public Guid SocioId { get; private set; }
    public int TipoCuentaId { get; private set; }
    public Socio Socio { get; private set; } = null!;
    public TipoCuenta TipoCuenta { get; private set; } = null!;
    public decimal SaldoDisponible { get; private set; }
    public decimal SaldoContable { get; private set; }
    public string Estado { get; private set; } = EstadoCuenta.Activa;
    public DateTimeOffset FechaApertura { get; private set; }
    public int Version { get; private set; } = 1;

    public static Cuenta Abrir(Guid socioId, int tipoCuentaId, string numero, DateTimeOffset ahora)
    {
        if (socioId == Guid.Empty)
        {
            throw new ExcepcionDominio("El socio es obligatorio.");
        }

        if (tipoCuentaId <= 0)
        {
            throw new ExcepcionDominio("El tipo de cuenta es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(numero))
        {
            throw new ExcepcionDominio("El número de cuenta es obligatorio.");
        }

        return new Cuenta
        {
            Id = Guid.NewGuid(),
            Numero = numero,
            SocioId = socioId,
            TipoCuentaId = tipoCuentaId,
            SaldoDisponible = 0m,
            SaldoContable = 0m,
            Estado = EstadoCuenta.Activa,
            FechaApertura = ahora,
            Version = 1,
        };
    }

    public void Acreditar(decimal monto)
    {
        ValidarMovimiento(monto);
        ValidarActiva();

        if (SaldoDisponible > MontoMaximo - monto || SaldoContable > MontoMaximo - monto)
        {
            throw new ExcepcionDominio("El saldo excede el máximo permitido.");
        }

        SaldoDisponible += monto;
        SaldoContable += monto;
        Version = checked(Version + 1);
    }

    public void Debitar(decimal monto)
    {
        ValidarMovimiento(monto);
        ValidarActiva();

        if (SaldoDisponible < monto || SaldoContable < monto)
        {
            throw new ExcepcionDominio("Saldo insuficiente.");
        }

        SaldoDisponible -= monto;
        SaldoContable -= monto;
        Version = checked(Version + 1);
    }

    private static void ValidarMovimiento(decimal monto)
    {
        var escala = (decimal.GetBits(monto)[3] >> 16) & 0xFF;
        if (monto <= 0m || escala > 2 || monto > MontoMaximo)
        {
            throw new ExcepcionDominio("El monto debe ser positivo y tener como máximo dos decimales.");
        }
    }

    private void ValidarActiva()
    {
        if (Estado != EstadoCuenta.Activa)
        {
            throw new ExcepcionDominio("La cuenta no está activa.");
        }
    }
}
