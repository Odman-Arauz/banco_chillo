using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Transacciones.Domain.Enums;

namespace BancoChillo.Transacciones.Domain.Entities;

public sealed class Transferencia : Entidad<Guid>
{
    private Transferencia()
    {
        CuentaOrigen = string.Empty;
        CuentaDestino = string.Empty;
        Tipo = string.Empty;
        Concepto = string.Empty;
    }

    public Guid ClaveIdempotencia { get; private set; }
    public string CuentaOrigen { get; private set; }
    public string CuentaDestino { get; private set; }
    public string Tipo { get; private set; }
    public decimal Monto { get; private set; }
    public string Concepto { get; private set; }
    public EstadoTransferencia Estado { get; private set; }
    public string? MotivoRechazo { get; private set; }
    public Guid SolicitadoPor { get; private set; }
    public DateTimeOffset FechaCreacion { get; private set; }

    public static Transferencia Crear(
        Guid claveIdempotencia,
        string cuentaOrigen,
        string cuentaDestino,
        string tipo,
        decimal monto,
        string concepto,
        EstadoTransferencia estado,
        string? motivoRechazo,
        Guid solicitadoPor,
        DateTimeOffset fechaCreacion)
    {
        if (claveIdempotencia == Guid.Empty || solicitadoPor == Guid.Empty)
        {
            throw new ExcepcionDominio("La clave y el usuario solicitante son obligatorios.");
        }

        if (string.IsNullOrWhiteSpace(cuentaOrigen) ||
            string.IsNullOrWhiteSpace(cuentaDestino) ||
            string.Equals(cuentaOrigen.Trim(), cuentaDestino.Trim(), StringComparison.Ordinal))
        {
            throw new ExcepcionDominio("Las cuentas de origen y destino deben ser diferentes.");
        }

        if (!string.Equals(tipo, "INTERNA", StringComparison.Ordinal))
        {
            throw new ExcepcionDominio("Solo se permiten transferencias internas.");
        }

        var escala = (decimal.GetBits(monto)[3] >> 16) & 0xFF;
        if (monto <= 0m || monto > 999999999999.99m || escala > 2)
        {
            throw new ExcepcionDominio("El monto debe ser positivo y tener como máximo dos decimales.");
        }

        if (string.IsNullOrWhiteSpace(concepto) || concepto.Trim().Length > 250)
        {
            throw new ExcepcionDominio("El concepto es obligatorio y no puede exceder 250 caracteres.");
        }

        if (!Enum.IsDefined(estado) ||
            (estado == EstadoTransferencia.Rechazada && string.IsNullOrWhiteSpace(motivoRechazo)) ||
            (estado == EstadoTransferencia.Completada && !string.IsNullOrWhiteSpace(motivoRechazo)))
        {
            throw new ExcepcionDominio("El estado final y el motivo de rechazo no son consistentes.");
        }

        return new Transferencia
        {
            Id = Guid.NewGuid(),
            ClaveIdempotencia = claveIdempotencia,
            CuentaOrigen = cuentaOrigen.Trim(),
            CuentaDestino = cuentaDestino.Trim(),
            Tipo = tipo,
            Monto = monto,
            Concepto = concepto.Trim(),
            Estado = estado,
            MotivoRechazo = string.IsNullOrWhiteSpace(motivoRechazo) ? null : motivoRechazo.Trim(),
            SolicitadoPor = solicitadoPor,
            FechaCreacion = fechaCreacion,
        };
    }
}
