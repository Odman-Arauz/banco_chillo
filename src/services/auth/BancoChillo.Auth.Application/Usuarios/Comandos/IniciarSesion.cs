using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.BuildingBlocks.Security;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record IniciarSesionComando(
    string Identificacion,
    string Clave,
    string? IpOrigen = null) : IRequest<IniciarSesionDto>;

public sealed record IniciarSesionDto(
    string AccessToken,
    DateTimeOffset ExpiraEn,
    IReadOnlyList<string> Roles);

public sealed class IniciarSesionValidador : AbstractValidator<IniciarSesionComando>
{
    public IniciarSesionValidador()
    {
        RuleFor(x => x.Identificacion)
            .NotEmpty().WithMessage("La identificación es obligatoria.")
            .MaximumLength(13);

        RuleFor(x => x.Clave)
            .NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}

public sealed class IniciarSesionHandler(
    IUsuarioRepositorio repositorio,
    IHashContrasena hashContrasena,
    IGeneradorTokenJwt generadorToken,
    IOptions<OpcionesJwt> opcionesJwt,
    TimeProvider? reloj = null) : IRequestHandler<IniciarSesionComando, IniciarSesionDto>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;
    private readonly OpcionesJwt _opcionesJwt = opcionesJwt.Value;

    public async Task<IniciarSesionDto> Handle(IniciarSesionComando comando, CancellationToken ct)
    {
        var ahora = _reloj.GetUtcNow();
        var identificacion = comando.Identificacion.Trim();
        var usuario = await repositorio.ObtenerPorIdentificacionAsync(identificacion, ct);

        if (usuario is null)
        {
            await repositorio.RegistrarIntentoAsync(
                IntentoAcceso.Crear(null, identificacion, false, "USUARIO_INEXISTENTE", comando.IpOrigen, ahora),
                ct);
            await repositorio.GuardarCambiosAsync(ct);

            throw new ExcepcionNoAutorizado("Credenciales inválidas.");
        }

        if (!usuario.PuedeIniciarSesion(ahora))
        {
            var esBloqueado = usuario.Estado == EstadoUsuario.Bloqueado;
            var motivo = esBloqueado ? "USUARIO_BLOQUEADO" : "USUARIO_INACTIVO";

            await repositorio.RegistrarIntentoAsync(
                IntentoAcceso.Crear(usuario.Id, identificacion, false, motivo, comando.IpOrigen, ahora),
                ct);
            await repositorio.GuardarCambiosAsync(ct);

            if (esBloqueado)
            {
                throw new ExcepcionDominio(
                    "La cuenta se encuentra bloqueada temporalmente por múltiples intentos fallidos. Intente nuevamente en 15 minutos.");
            }

            throw new ExcepcionNoAutorizado("Credenciales inválidas.");
        }

        if (!hashContrasena.Verificar(comando.Clave, usuario.PasswordHash))
        {
            usuario.RegistrarIntentoFallido(ahora);
            var motivo = usuario.Estado == EstadoUsuario.Bloqueado ? "USUARIO_BLOQUEADO" : "CLAVE_INCORRECTA";

            await repositorio.RegistrarIntentoAsync(
                IntentoAcceso.Crear(usuario.Id, identificacion, false, motivo, comando.IpOrigen, ahora),
                ct);
            await repositorio.GuardarCambiosAsync(ct);

            throw new ExcepcionNoAutorizado("Credenciales inválidas.");
        }

        usuario.RegistrarAccesoExitoso(ahora);
        await repositorio.RegistrarIntentoAsync(
            IntentoAcceso.Crear(usuario.Id, identificacion, true, "OK", comando.IpOrigen, ahora),
            ct);
        await repositorio.GuardarCambiosAsync(ct);

        var roles = usuario.Roles.Select(r => r.Codigo).ToList();
        var accessToken = generadorToken.Generar(usuario.Id, usuario.Identificacion.Valor, roles);
        var expiraEn = ahora.AddMinutes(_opcionesJwt.MinutosExpiracion);

        return new IniciarSesionDto(accessToken, expiraEn, roles);
    }
}
