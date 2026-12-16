using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.BuildingBlocks.Security;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record VerificarMfaComando(
    string TokenDesafio,
    string Codigo,
    string? IpOrigen = null,
    string? AgenteUsuario = null) : IRequest<IniciarSesionDto>;

public sealed class VerificarMfaValidador : AbstractValidator<VerificarMfaComando>
{
    public VerificarMfaValidador()
    {
        RuleFor(x => x.TokenDesafio)
            .NotEmpty().WithMessage("El token de desafío es obligatorio.");

        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código MFA es obligatorio.")
            .Matches(@"^\d{6}$").WithMessage("El código MFA debe tener exactamente 6 dígitos.");
    }
}

public sealed class VerificarMfaHandler(
    IUsuarioRepositorio repositorio,
    IServicioTotp servicioTotp,
    ICifradorSecretos cifrador,
    IGeneradorTokenJwt generadorToken,
    IGeneradorTokensSesion generadorTokensSesion,
    IOptions<OpcionesJwt> opcionesJwt,
    TimeProvider? reloj = null,
    IPublicadorEventos? publicadorEventos = null) : IRequestHandler<VerificarMfaComando, IniciarSesionDto>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;
    private readonly OpcionesJwt _opcionesJwt = opcionesJwt.Value;

    public async Task<IniciarSesionDto> Handle(VerificarMfaComando comando, CancellationToken ct)
    {
        var ahora = _reloj.GetUtcNow();
        var usuarioId = generadorTokensSesion.ValidarTokenDesafioMfa(comando.TokenDesafio)
                        ?? throw new ExcepcionNoAutorizado("Desafío MFA inválido o expirado.");

        var usuario = await repositorio.ObtenerPorIdAsync(usuarioId, ct)
                      ?? throw new ExcepcionNoAutorizado("Desafío MFA inválido o expirado.");

        if (!usuario.MfaHabilitado || string.IsNullOrWhiteSpace(usuario.MfaSecreto))
        {
            throw new ExcepcionNoAutorizado("Desafío MFA inválido o expirado.");
        }

        if (!usuario.PuedeIniciarSesion(ahora))
        {
            var esBloqueado = usuario.Estado == EstadoUsuario.Bloqueado;
            await repositorio.RegistrarIntentoAsync(
                IntentoAcceso.Crear(
                    usuario.Id,
                    usuario.Identificacion.Valor,
                    false,
                    esBloqueado ? "USUARIO_BLOQUEADO" : "USUARIO_INACTIVO",
                    comando.IpOrigen,
                    ahora),
                ct);
            await repositorio.GuardarCambiosAsync(ct);

            if (esBloqueado)
            {
                throw new ExcepcionDominio(
                    "La cuenta se encuentra bloqueada temporalmente por múltiples intentos fallidos. Intente nuevamente en 15 minutos.");
            }

            throw new ExcepcionNoAutorizado("Desafío MFA inválido o expirado.");
        }

        var secretoBase32 = cifrador.Descifrar(usuario.MfaSecreto);
        if (!servicioTotp.VerificarCodigo(secretoBase32, comando.Codigo.Trim(), ahora, out var paso))
        {
            await RegistrarFalloMfaAsync(usuario, "MFA_INCORRECTO", comando.IpOrigen, ahora, ct);
            throw new ExcepcionNoAutorizado("Código de verificación inválido.");
        }

        try
        {
            usuario.RegistrarPasoMfa(paso);
        }
        catch (ExcepcionDominio)
        {
            await RegistrarFalloMfaAsync(usuario, "MFA_REUTILIZADO", comando.IpOrigen, ahora, ct);
            throw new ExcepcionNoAutorizado("Código de verificación inválido o ya utilizado.");
        }

        usuario.RegistrarAccesoExitoso(ahora);
        await repositorio.RegistrarIntentoAsync(
            IntentoAcceso.Crear(usuario.Id, usuario.Identificacion.Valor, true, "OK", comando.IpOrigen, ahora),
            ct);

        var sesion = await SesionesHelper.EmitirSesionCompletaAsync(
            usuario,
            repositorio,
            generadorToken,
            generadorTokensSesion,
            _opcionesJwt,
            comando.IpOrigen,
            comando.AgenteUsuario,
            ahora,
            ct,
            publicadorEventos);

        await repositorio.GuardarCambiosAsync(ct);
        return sesion;
    }

    private async Task RegistrarFalloMfaAsync(
        Usuario usuario,
        string motivoBase,
        string? ipOrigen,
        DateTimeOffset ahora,
        CancellationToken ct)
    {
        usuario.RegistrarIntentoFallido(ahora);
        var motivo = usuario.Estado == EstadoUsuario.Bloqueado ? "USUARIO_BLOQUEADO" : motivoBase;
        await repositorio.RegistrarIntentoAsync(
            IntentoAcceso.Crear(usuario.Id, usuario.Identificacion.Valor, false, motivo, ipOrigen, ahora),
            ct);
        await repositorio.GuardarCambiosAsync(ct);
    }
}
