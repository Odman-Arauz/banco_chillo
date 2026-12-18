using BancoChillo.Cuentas.Domain.Cuentas;

namespace BancoChillo.Cuentas.Application.Cuentas;

public sealed record CuentaDto(
    Guid Id,
    string Numero,
    Guid SocioId,
    string Tipo,
    decimal SaldoDisponible,
    decimal SaldoContable,
    string Estado)
{
    public static CuentaDto DesdeEntidad(Cuenta cuenta) =>
        new(cuenta.Id, cuenta.Numero, cuenta.SocioId, cuenta.TipoCuenta.Codigo,
            cuenta.SaldoDisponible, cuenta.SaldoContable, cuenta.Estado);
}

public sealed record SaldoDto(decimal SaldoDisponible, decimal SaldoContable);

public sealed record CuentaServicioDto(
    string Numero,
    string Estado,
    string Tipo,
    decimal SaldoDisponible,
    string Titular,
    string IdentificacionTitular);
