using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas.Comandos;

public sealed record AbrirCuentaComando(Guid SocioId, int TipoCuentaId) : IRequest<CuentaAbiertaDto>;

public sealed class AbrirCuentaValidador : AbstractValidator<AbrirCuentaComando>
{
    public AbrirCuentaValidador()
    {
        RuleFor(x => x.SocioId).NotEmpty();
        RuleFor(x => x.TipoCuentaId).GreaterThan(0);
    }
}

public sealed class AbrirCuentaHandler(
    ISocioRepositorio socios,
    ICuentaRepositorio cuentas) : IRequestHandler<AbrirCuentaComando, CuentaAbiertaDto>
{
    public async Task<CuentaAbiertaDto> Handle(AbrirCuentaComando comando, CancellationToken ct)
    {
        var socio = await socios.ObtenerPorIdAsync(comando.SocioId, ct)
                    ?? throw new ExcepcionNoEncontrado("Socio", comando.SocioId);
        if (socio.Estado != EstadoSocio.Activo)
        {
            throw new ExcepcionDominio("El socio no está activo.");
        }

        var tipoCuenta = await cuentas.ObtenerTipoCuentaAsync(comando.TipoCuentaId, ct)
                         ?? throw new ExcepcionNoEncontrado("Tipo de cuenta", comando.TipoCuentaId);
        var numero = await cuentas.ObtenerSiguienteNumeroAsync(ct);
        var cuenta = Cuenta.Abrir(socio.Id, tipoCuenta.Id, numero, DateTimeOffset.UtcNow);

        cuentas.Agregar(cuenta);
        await cuentas.GuardarCambiosAsync(ct);

        return new CuentaAbiertaDto(
            cuenta.Numero,
            cuenta.Estado,
            tipoCuenta.Codigo,
            cuenta.SaldoDisponible,
            cuenta.SaldoContable);
    }
}

public sealed record CuentaAbiertaDto(
    string Numero,
    string Estado,
    string Tipo,
    decimal SaldoDisponible,
    decimal SaldoContable);
