using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Operaciones;

/// <summary>
/// Autorización digital emitida por un supervisor para retiros que superan el límite del cajero.
/// Tabla: cajeros_bc.autorizaciones_retiro (append-only, vigencia de 5 minutos, un solo uso).
/// </summary>
public sealed class AutorizacionRetiro : Entidad<Guid>
{
    public static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(5);

    public Guid SesionCajaId { get; private set; }
    public string NumeroCuenta { get; private set; } = string.Empty;
    public decimal Monto { get; private set; }
    public Guid SupervisorId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset ExpiraEn { get; private set; }

    private AutorizacionRetiro()
    {
    }

    public static AutorizacionRetiro Crear(
        Guid sesionCajaId,
        string numeroCuenta,
        decimal monto,
        Guid supervisorId,
        DateTimeOffset ahora)
    {
        if (sesionCajaId == Guid.Empty)
        {
            throw new ExcepcionDominio("La sesión de caja es obligatoria.");
        }

        if (supervisorId == Guid.Empty)
        {
            throw new ExcepcionDominio("La identidad del supervisor es obligatoria.");
        }

        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new ExcepcionDominio("El número de cuenta es obligatorio.");
        }

        CalculadorSaldoGaveta.ValidarMonto(monto);

        return new AutorizacionRetiro
        {
            Id = Guid.NewGuid(),
            SesionCajaId = sesionCajaId,
            NumeroCuenta = numeroCuenta.Trim(),
            Monto = monto,
            SupervisorId = supervisorId,
            CreadoEn = ahora,
            ExpiraEn = ahora.Add(Vigencia),
        };
    }

    public bool EsValidaPara(Guid sesionCajaId, string numeroCuenta, decimal monto, DateTimeOffset ahora) =>
        SesionCajaId == sesionCajaId
        && NumeroCuenta == numeroCuenta.Trim()
        && Monto == monto
        && ahora <= ExpiraEn;
}
