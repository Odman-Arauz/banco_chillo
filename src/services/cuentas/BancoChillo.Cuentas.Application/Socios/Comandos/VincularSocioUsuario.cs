using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Socios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Comandos;

public sealed record VincularSocioUsuarioComando(Guid SocioId, Guid UsuarioId) : IRequest<SocioDto>;

public sealed class VincularSocioUsuarioValidador : AbstractValidator<VincularSocioUsuarioComando>
{
    public VincularSocioUsuarioValidador()
    {
        RuleFor(x => x.SocioId).NotEmpty();
        RuleFor(x => x.UsuarioId).NotEmpty();
    }
}

public sealed class VincularSocioUsuarioHandler(ISocioRepositorio socios)
    : IRequestHandler<VincularSocioUsuarioComando, SocioDto>
{
    public async Task<SocioDto> Handle(VincularSocioUsuarioComando comando, CancellationToken ct)
    {
        var socio = await socios.ObtenerPorIdAsync(comando.SocioId, ct)
                    ?? throw new ExcepcionNoEncontrado("Socio", comando.SocioId);
        var socioExistente = await socios.ObtenerPorUsuarioIdAsync(comando.UsuarioId, ct);
        if (socioExistente is not null && socioExistente.Id != socio.Id)
        {
            throw new ExcepcionConflicto("El usuario ya está vinculado a otro socio.");
        }

        socio.VincularUsuario(comando.UsuarioId);
        await socios.GuardarCambiosAsync(ct);
        return SocioDto.DesdeEntidad(socio);
    }
}
