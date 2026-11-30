using BancoChillo.Cuentas.Domain.Cuentas;

namespace BancoChillo.Cuentas.Application.Cuentas;

public sealed record CuentaDto(
    int Id,
    string Numero,
    int SocioId,
    string Tipo,
    string Moneda,
    decimal SaldoDisponible,
    decimal SaldoContable,
    bool Activa)
{
    public static CuentaDto DesdeEntidad(Cuenta cuenta) =>
        new(cuenta.Id, cuenta.Numero, cuenta.SocioId, cuenta.Tipo, cuenta.Moneda,
            cuenta.SaldoDisponible, cuenta.SaldoContable, cuenta.Activa);
}

public sealed record SaldoDto(decimal SaldoDisponible, decimal SaldoContable);
