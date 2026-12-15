using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas;

public sealed record ListarCuentasDeSocioConsulta(Guid SocioId) : IRequest<IReadOnlyList<CuentaDto>>;

public sealed class ListarCuentasDeSocioHandler(
    ISocioRepositorio socios,
    ICuentaRepositorio cuentas) : IRequestHandler<ListarCuentasDeSocioConsulta, IReadOnlyList<CuentaDto>>
{
    public async Task<IReadOnlyList<CuentaDto>> Handle(ListarCuentasDeSocioConsulta consulta, CancellationToken ct)
    {
        _ = await socios.ObtenerPorIdAsync(consulta.SocioId, ct)
            ?? throw new ExcepcionNoEncontrado("Socio", consulta.SocioId);
        var resultado = await cuentas.ListarPorSocioAsync(consulta.SocioId, ct);
        return resultado.Select(CuentaDto.DesdeEntidad).ToList();
    }
}

public sealed record ObtenerSaldoConsulta(string Numero) : IRequest<SaldoDto>;

public sealed class ObtenerSaldoHandler(ICuentaRepositorio cuentas)
    : IRequestHandler<ObtenerSaldoConsulta, SaldoDto>
{
    public async Task<SaldoDto> Handle(ObtenerSaldoConsulta consulta, CancellationToken ct)
    {
        var cuenta = await cuentas.ObtenerPorNumeroAsync(consulta.Numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", consulta.Numero);
        return new SaldoDto(cuenta.SaldoDisponible, cuenta.SaldoContable);
    }
}
