using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record RenovarTokenComando(
    string RefreshToken,
    string? IpOrigen = null,
    string? AgenteUsuario = null) : IRequest<TokensRenovadosDto>;

public sealed record TokensRenovadosDto(
    string AccessToken,
    DateTimeOffset ExpiraEn,
    string RefreshToken,
    IReadOnlyList<string> Roles);

public sealed class RenovarTokenValidador : AbstractValidator<RenovarTokenComando>
{
    public RenovarTokenValidador()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithMessage("El refresh token es obligatorio.");
    }
}

public sealed class RenovarTokenHandler(
    IUsuarioRepositorio repositorio,
    IGeneradorTokenJwt generadorToken,
    IGeneradorTokensSesion generadorTokensSesion,
    IOptions<OpcionesJwt> opcionesJwt,
    TimeProvider? reloj = null) : IRequestHandler<RenovarTokenComando, TokensRenovadosDto>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;
    private readonly OpcionesJwt _opcionesJwt = opcionesJwt.Value;

    public async Task<TokensRenovadosDto> Handle(RenovarTokenComando comando, CancellationToken ct)
    {
        var ahora = _reloj.GetUtcNow();
        var hash = generadorTokensSesion.CalcularHashRefreshToken(comando.RefreshToken);
        var tokenActual = await repositorio.ObtenerRefreshTokenPorHashAsync(hash, ct)
                          ?? throw new ExcepcionNoAutorizado("Token de renovación inválido.");

        // Si un refresh token ya revocado vuelve a presentarse, se asume compromiso y se revocan todas las sesiones del usuario.
        if (tokenActual.RevocadoEn.HasValue)
        {
            await repositorio.RevocarTodosRefreshTokensAsync(tokenActual.UsuarioId, ahora, ct);
            await repositorio.GuardarCambiosAsync(ct);
            throw new ExcepcionNoAutorizado("Token de renovación reutilizado. Se revocaron todas las sesiones.");
        }

        if (!tokenActual.EstaVigente(ahora))
        {
            throw new ExcepcionNoAutorizado("Token de renovación expirado.");
        }

        var usuario = await repositorio.ObtenerPorIdAsync(tokenActual.UsuarioId, ct);
        if (usuario is null || usuario.Estado != EstadoUsuario.Activo)
        {
            tokenActual.Revocar(ahora);
            await repositorio.GuardarCambiosAsync(ct);
            throw new ExcepcionNoAutorizado("Sesión no válida.");
        }

        tokenActual.Revocar(ahora);
        var sesion = await SesionesHelper.EmitirSesionCompletaAsync(
            usuario,
            repositorio,
            generadorToken,
            generadorTokensSesion,
            _opcionesJwt,
            comando.IpOrigen,
            comando.AgenteUsuario,
            ahora,
            ct);

        await repositorio.GuardarCambiosAsync(ct);

        return new TokensRenovadosDto(
            sesion.AccessToken!,
            sesion.ExpiraEn!.Value,
            sesion.RefreshToken!,
            sesion.Roles);
    }
}
