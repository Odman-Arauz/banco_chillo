using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record CerrarSesionComando(Guid UsuarioId, string RefreshToken) : IRequest;

public sealed class CerrarSesionValidador : AbstractValidator<CerrarSesionComando>
{
    public CerrarSesionValidador()
    {
        RuleFor(x => x.UsuarioId).NotEmpty();
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("El refresh token es obligatorio.");
    }
}

public sealed class CerrarSesionHandler(
    IUsuarioRepositorio repositorio,
    IGeneradorTokensSesion generadorTokensSesion,
    TimeProvider? reloj = null) : IRequestHandler<CerrarSesionComando>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public async Task Handle(CerrarSesionComando comando, CancellationToken ct)
    {
        var ahora = _reloj.GetUtcNow();
        var hash = generadorTokensSesion.CalcularHashRefreshToken(comando.RefreshToken);
        var token = await repositorio.ObtenerRefreshTokenPorHashAsync(hash, ct);

        if (token is not null && token.UsuarioId == comando.UsuarioId && token.EstaVigente(ahora))
        {
            token.Revocar(ahora);
            await repositorio.GuardarCambiosAsync(ct);
        }
    }
}
