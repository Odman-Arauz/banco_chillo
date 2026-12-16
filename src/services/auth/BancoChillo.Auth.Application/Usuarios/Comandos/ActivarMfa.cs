using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Application;
using MediatR;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

public sealed record ActivarMfaComando(Guid UsuarioId) : IRequest<MfaActivacionDto>;

public sealed record MfaActivacionDto(string UriOtpauth, string Clave);

public sealed class ActivarMfaHandler(
    IUsuarioRepositorio repositorio,
    IServicioTotp servicioTotp,
    ICifradorSecretos cifrador,
    TimeProvider? reloj = null) : IRequestHandler<ActivarMfaComando, MfaActivacionDto>
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public async Task<MfaActivacionDto> Handle(ActivarMfaComando comando, CancellationToken ct)
    {
        var usuario = await repositorio.ObtenerPorIdAsync(comando.UsuarioId, ct)
                      ?? throw new ExcepcionNoEncontrado("Usuario", comando.UsuarioId);

        var secretoBase32 = servicioTotp.GenerarSecretoBase32();
        var secretoCifrado = cifrador.Cifrar(secretoBase32);
        var uriOtpauth = servicioTotp.ConstruirUriOtpauth(usuario.Identificacion.Valor, secretoBase32);

        usuario.PrepararMfa(secretoCifrado, _reloj.GetUtcNow());
        await repositorio.GuardarCambiosAsync(ct);

        return new MfaActivacionDto(uriOtpauth, secretoBase32);
    }
}
