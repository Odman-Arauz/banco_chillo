using System.Text.Json;
using System.Text.Json.Nodes;
using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Operaciones;

/// <summary>
/// Asiento inmutable (append-only) de depósito o retiro en ventanilla.
/// Tabla: cajeros_bc.operaciones_ventanilla. No tiene métodos de modificación ni eliminación.
/// </summary>
public sealed class OperacionVentanilla : Entidad<Guid>
{
    public Guid SesionCajaId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string NumeroCuenta { get; private set; } = string.Empty;
    public decimal Monto { get; private set; }
    public Guid ClaveIdempotencia { get; private set; }
    public bool RequiereAutorizacion { get; private set; }
    public Guid? SupervisorId { get; private set; }
    public Guid? AutorizacionId { get; private set; }
    public string? Referencia { get; private set; }
    public string NumeroComprobante { get; private set; } = string.Empty;
    public string? DeclaracionFondos { get; private set; }
    public Guid CajeroId { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private OperacionVentanilla()
    {
    }

    public static OperacionVentanilla RegistrarDeposito(
        Guid sesionCajaId,
        string numeroCuenta,
        decimal monto,
        Guid claveIdempotencia,
        Guid cajeroId,
        string? referencia,
        string numeroComprobante,
        string? declaracionFondosJson,
        DateTimeOffset ahora,
        decimal montoMaximoSinDeclaracion = 5000.00m)
    {
        ValidarCamposComunes(sesionCajaId, numeroCuenta, monto, claveIdempotencia, cajeroId, numeroComprobante);

        if (monto > montoMaximoSinDeclaracion && string.IsNullOrWhiteSpace(declaracionFondosJson))
        {
            throw new ExcepcionDominio(
                $"Los depósitos superiores a USD {montoMaximoSinDeclaracion:N2} requieren declaración de origen lícito de fondos.");
        }

        return new OperacionVentanilla
        {
            Id = Guid.NewGuid(),
            SesionCajaId = sesionCajaId,
            Tipo = TipoOperacionVentanilla.Deposito,
            NumeroCuenta = numeroCuenta.Trim(),
            Monto = monto,
            ClaveIdempotencia = claveIdempotencia,
            RequiereAutorizacion = false,
            SupervisorId = null,
            AutorizacionId = null,
            Referencia = NormalizarReferencia(referencia),
            NumeroComprobante = numeroComprobante.Trim(),
            DeclaracionFondos = string.IsNullOrWhiteSpace(declaracionFondosJson) ? null : declaracionFondosJson,
            CajeroId = cajeroId,
            CreadoEn = ahora,
        };
    }

    public static OperacionVentanilla RegistrarRetiro(
        Guid sesionCajaId,
        string numeroCuenta,
        decimal monto,
        Guid claveIdempotencia,
        Guid cajeroId,
        string? referencia,
        string numeroComprobante,
        bool requiereAutorizacion,
        Guid? supervisorId,
        Guid? autorizacionId,
        DateTimeOffset ahora)
    {
        ValidarCamposComunes(sesionCajaId, numeroCuenta, monto, claveIdempotencia, cajeroId, numeroComprobante);

        if (requiereAutorizacion && (supervisorId is null || supervisorId == Guid.Empty || autorizacionId is null || autorizacionId == Guid.Empty))
        {
            throw new ExcepcionDominio("El retiro requiere una autorización válida de supervisor.");
        }

        return new OperacionVentanilla
        {
            Id = Guid.NewGuid(),
            SesionCajaId = sesionCajaId,
            Tipo = TipoOperacionVentanilla.Retiro,
            NumeroCuenta = numeroCuenta.Trim(),
            Monto = monto,
            ClaveIdempotencia = claveIdempotencia,
            RequiereAutorizacion = requiereAutorizacion,
            SupervisorId = requiereAutorizacion ? supervisorId : null,
            AutorizacionId = requiereAutorizacion ? autorizacionId : null,
            Referencia = NormalizarReferencia(referencia),
            NumeroComprobante = numeroComprobante.Trim(),
            DeclaracionFondos = null,
            CajeroId = cajeroId,
            CreadoEn = ahora,
        };
    }

    public bool CoincideCon(
        string tipo,
        Guid sesionCajaId,
        string numeroCuenta,
        decimal monto,
        string? referencia,
        Guid? autorizacionId,
        string? declaracionFondosJson)
    {
        return Tipo == tipo
            && SesionCajaId == sesionCajaId
            && NumeroCuenta == numeroCuenta.Trim()
            && Monto == monto
            && Referencia == NormalizarReferencia(referencia)
            && AutorizacionId == autorizacionId
            && JsonEquivalente(DeclaracionFondos, declaracionFondosJson);
    }

    private static bool JsonEquivalente(string? izquierdo, string? derecho)
    {
        var normIzq = string.IsNullOrWhiteSpace(izquierdo) ? null : izquierdo.Trim();
        var normDer = string.IsNullOrWhiteSpace(derecho) ? null : derecho.Trim();

        if (normIzq is null || normDer is null)
        {
            return normIzq is null && normDer is null;
        }

        if (string.Equals(normIzq, normDer, StringComparison.Ordinal))
        {
            return true;
        }

        try
        {
            // PostgreSQL JSONB reordena claves y normaliza espacios al leer el registro.
            var nodoIzq = JsonNode.Parse(normIzq);
            var nodoDer = JsonNode.Parse(normDer);
            return JsonNode.DeepEquals(nodoIzq, nodoDer);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static void ValidarCamposComunes(
        Guid sesionCajaId,
        string numeroCuenta,
        decimal monto,
        Guid claveIdempotencia,
        Guid cajeroId,
        string numeroComprobante)
    {
        if (sesionCajaId == Guid.Empty)
        {
            throw new ExcepcionDominio("La sesión de caja es obligatoria.");
        }

        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new ExcepcionDominio("El número de cuenta es obligatorio.");
        }

        if (claveIdempotencia == Guid.Empty)
        {
            throw new ExcepcionDominio("La clave de idempotencia es obligatoria.");
        }

        if (cajeroId == Guid.Empty)
        {
            throw new ExcepcionDominio("La identidad del cajero es obligatoria.");
        }

        if (string.IsNullOrWhiteSpace(numeroComprobante))
        {
            throw new ExcepcionDominio("El número de comprobante es obligatorio.");
        }

        CalculadorSaldoGaveta.ValidarMonto(monto);
    }

    private static string? NormalizarReferencia(string? referencia) =>
        string.IsNullOrWhiteSpace(referencia) ? null : referencia.Trim();
}
