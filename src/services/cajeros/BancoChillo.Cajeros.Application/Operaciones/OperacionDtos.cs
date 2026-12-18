using System.Text.Json;
using BancoChillo.Cajeros.Domain.Operaciones;

namespace BancoChillo.Cajeros.Application.Operaciones;

public sealed record DeclaracionOrigenFondosDto(
    string OrigenFondos,
    string ActividadEconomica,
    string? Observacion);

public sealed record ComprobanteOperacionDto(
    Guid OperacionId,
    string Tipo,
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    string NumeroComprobante,
    bool RequiereAutorizacion,
    Guid? SupervisorId,
    DateTimeOffset CreadoEn)
{
    public static ComprobanteOperacionDto DesdeEntidad(OperacionVentanilla operacion) =>
        new(
            operacion.Id,
            operacion.Tipo,
            operacion.SesionCajaId,
            EnmascararCuenta(operacion.NumeroCuenta),
            operacion.Monto,
            operacion.NumeroComprobante,
            operacion.RequiereAutorizacion,
            operacion.SupervisorId,
            operacion.CreadoEn);

    public static string EnmascararCuenta(string numeroCuenta)
    {
        var limpia = numeroCuenta.Trim();
        if (limpia.Length <= 4)
        {
            return limpia;
        }

        return new string('*', limpia.Length - 4) + limpia[^4..];
    }
}

public sealed record AutorizacionRetiroDto(
    Guid AutorizacionId,
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    Guid SupervisorId,
    DateTimeOffset CreadoEn,
    DateTimeOffset ExpiraEn)
{
    public static AutorizacionRetiroDto DesdeEntidad(AutorizacionRetiro autorizacion) =>
        new(
            autorizacion.Id,
            autorizacion.SesionCajaId,
            ComprobanteOperacionDto.EnmascararCuenta(autorizacion.NumeroCuenta),
            autorizacion.Monto,
            autorizacion.SupervisorId,
            autorizacion.CreadoEn,
            autorizacion.ExpiraEn);
}

internal static class OperacionesInternas
{
    public const string RolCajero = "ROLE_CAJERO";
    public const string EstadoSesionAbierta = "ABIERTA";
    public const string EstadoCuentaActiva = "ACTIVA";
    public const string OrigenVentanilla = "VENTANILLA";
    public const string TipoMovimientoCredito = "CREDITO";
    public const string TipoMovimientoDebito = "DEBITO";
    public const decimal LimiteAutonomoRetiroPorDefecto = 1999.99m;
    public const decimal LimiteSinDeclaracionDepositoPorDefecto = 5000.00m;

    public static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    public static string? SerializarDeclaracion(DeclaracionOrigenFondosDto? declaracion) =>
        declaracion is null
            ? null
            : JsonSerializer.Serialize(
                new DeclaracionOrigenFondosDto(
                    declaracion.OrigenFondos.Trim(),
                    declaracion.ActividadEconomica.Trim(),
                    string.IsNullOrWhiteSpace(declaracion.Observacion) ? null : declaracion.Observacion.Trim()),
                JsonOpciones);

    public static string GenerarComprobante(string prefijo, DateTimeOffset ahora, Guid claveIdempotencia) =>
        $"{prefijo}-{ahora:yyyyMMdd}-{claveIdempotencia.ToString("N")[..8].ToUpperInvariant()}";

    public static string ReferenciaParaCuenta(string? referencia, string respaldo) =>
        string.IsNullOrWhiteSpace(referencia) ? respaldo : referencia.Trim();
}
