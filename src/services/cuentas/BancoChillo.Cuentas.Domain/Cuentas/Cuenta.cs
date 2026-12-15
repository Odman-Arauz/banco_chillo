using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cuentas.Domain.Cuentas;

/// <summary>Cuenta de un socio. Tabla: cuentas_bc.cuentas. Solo lectura: el saldo cambia con movimientos (semanas 6 y 7).</summary>
public sealed class Cuenta : Entidad<Guid>
{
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
}
