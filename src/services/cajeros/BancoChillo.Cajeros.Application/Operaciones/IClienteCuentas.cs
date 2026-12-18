namespace BancoChillo.Cajeros.Application.Operaciones;

public sealed record CuentaConsultadaDto(
    string Numero,
    string Estado,
    string Tipo,
    decimal SaldoDisponible,
    string Titular,
    string IdentificacionTitular);

public sealed record SolicitudMovimientoCuenta(
    string Tipo,
    decimal Monto,
    string Referencia,
    string Origen,
    Guid IdOperacionOrigen);

public sealed record MovimientoCuentaDto(Guid MovimientoId, decimal SaldoResultante);

public interface IClienteCuentas
{
    Task<CuentaConsultadaDto?> ObtenerCuentaAsync(string numeroCuenta, CancellationToken ct);

    Task<MovimientoCuentaDto> RegistrarMovimientoAsync(
        string numeroCuenta,
        SolicitudMovimientoCuenta solicitud,
        CancellationToken ct);
}
