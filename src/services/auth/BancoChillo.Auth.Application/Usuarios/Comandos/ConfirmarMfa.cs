using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using FluentValidation;
using MediatR;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record ConfirmarMfaComando(Guid UsuarioId, string Codigo) : IRequest;

public sealed class ConfirmarMfaValidador : AbstractValidator<ConfirmarMfaComando>
{
    public ConfirmarMfaValidador()
    {
        RuleFor(x => x.UsuarioId).NotEmpty();
        RuleFor(x => x.Codigo)
            .NotEmpty().WithMessage("El código MFA es obligatorio.")
            .Matches(@"^\d{6}$").WithMessage("El código MFA debe tener exactamente 6 dígitos.");
    }
}

public sealed class ConfirmarMfaHandler(
    IUsuarioRepositorio repositorio,
    IServicioTotp servicioTotp,
    ICifradorSecretos cifrador,
    TimeProvider? reloj = null) : IRequestHandler<ConfirmarMfaComando>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public async Task Handle(ConfirmarMfaComando comando, CancellationToken ct)
    {
        var ahora = _reloj.GetUtcNow();
        var usuario = await repositorio.ObtenerPorIdAsync(comando.UsuarioId, ct)
                      ?? throw new ExcepcionNoEncontrado("Usuario", comando.UsuarioId);

        if (string.IsNullOrWhiteSpace(usuario.MfaSecreto))
        {
            throw new ExcepcionDominio("Debe iniciar la activación de MFA antes de confirmarlo.");
        }

        var secretoBase32 = cifrador.Descifrar(usuario.MfaSecreto);
        if (!servicioTotp.VerificarCodigo(secretoBase32, comando.Codigo.Trim(), ahora, out var paso))
        {
            throw new ExcepcionDominio("El código de verificación no es válido.");
        }

        usuario.RegistrarPasoMfa(paso);
        usuario.ConfirmarMfa(ahora);
        await repositorio.GuardarCambiosAsync(ct);
    }
}
