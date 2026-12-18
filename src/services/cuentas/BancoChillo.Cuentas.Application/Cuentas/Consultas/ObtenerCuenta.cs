using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Cuentas;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas.Consultas;

public sealed record ObtenerCuentaConsulta(string Numero) : IRequest<CuentaConTitularDto>;

public sealed class ObtenerCuentaHandler(ICuentaRepositorio cuentas)
    : IRequestHandler<ObtenerCuentaConsulta, CuentaConTitularDto>
{
    public async Task<CuentaConTitularDto> Handle(ObtenerCuentaConsulta consulta, CancellationToken ct)
    {
        var cuenta = await cuentas.ObtenerDetallePorNumeroAsync(consulta.Numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", consulta.Numero);

        return new CuentaConTitularDto(
            cuenta.Numero,
            cuenta.Estado,
            cuenta.TipoCuenta.Codigo,
            cuenta.SaldoDisponible,
            $"{cuenta.Socio.Nombres} {cuenta.Socio.Apellidos}",
            cuenta.Socio.Identificacion,
            cuenta.Socio.UsuarioId);
    }
}

public sealed record CuentaConTitularDto(
    string Numero,
    string Estado,
    string Tipo,
    decimal SaldoDisponible,
    string Titular,
    string IdentificacionTitular,
    Guid? SocioUsuarioId);
