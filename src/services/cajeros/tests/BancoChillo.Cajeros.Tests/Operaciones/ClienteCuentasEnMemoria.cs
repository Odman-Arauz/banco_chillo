using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Application.Operaciones;

namespace BancoChillo.Cajeros.Tests.Operaciones;

internal sealed class ClienteCuentasEnMemoria : IClienteCuentas
{
    private readonly Dictionary<string, CuentaConsultadaDto> _cuentas = [];
    private readonly Dictionary<(string Cuenta, Guid OperacionId), MovimientoCuentaDto> _movimientos = [];

    public int LlamadasMovimiento { get; private set; }
    public int MovimientosAplicados { get; private set; }

    public void RegistrarCuenta(CuentaConsultadaDto cuenta) => _cuentas[cuenta.Numero] = cuenta;

    public decimal SaldoDe(string numeroCuenta) => _cuentas[numeroCuenta].SaldoDisponible;

    public Task<CuentaConsultadaDto?> ObtenerCuentaAsync(string numeroCuenta, CancellationToken ct) =>
        Task.FromResult(_cuentas.GetValueOrDefault(numeroCuenta));

    public Task<MovimientoCuentaDto> RegistrarMovimientoAsync(
        string numeroCuenta,
        SolicitudMovimientoCuenta solicitud,
        CancellationToken ct)
    {
        LlamadasMovimiento++;

        var llave = (numeroCuenta, solicitud.IdOperacionOrigen);
        if (_movimientos.TryGetValue(llave, out var existente))
        {
            return Task.FromResult(existente);
        }

        var cuenta = _cuentas[numeroCuenta];
        var nuevoSaldo = solicitud.Tipo == "CREDITO"
            ? cuenta.SaldoDisponible + solicitud.Monto
            : cuenta.SaldoDisponible - solicitud.Monto;

        if (nuevoSaldo < 0)
        {
            throw new ExcepcionDominio("Saldo insuficiente.");
        }

        _cuentas[numeroCuenta] = cuenta with { SaldoDisponible = nuevoSaldo };
        MovimientosAplicados++;

        var resultado = new MovimientoCuentaDto(Guid.NewGuid(), nuevoSaldo);
        _movimientos[llave] = resultado;
        return Task.FromResult(resultado);
    }
}
