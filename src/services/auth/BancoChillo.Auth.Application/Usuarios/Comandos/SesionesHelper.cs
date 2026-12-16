using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.BuildingBlocks.Security;

namespace BancoChillo.Auth.Application.Usuarios.Comandos;

internal static class SesionesHelper
{
    private static readonly TimeSpan DuracionRefreshToken = TimeSpan.FromDays(7);

    public static async Task<IniciarSesionDto> EmitirSesionCompletaAsync(
        Usuario usuario,
        IUsuarioRepositorio repositorio,
        IGeneradorTokenJwt generadorToken,
        IGeneradorTokensSesion generadorTokensSesion,
        OpcionesJwt opcionesJwt,
        string? ipOrigen,
        string? agenteUsuario,
        DateTimeOffset ahora,
        CancellationToken ct,
        IPublicadorEventos? publicadorEventos = null)
    {
        var roles = usuario.Roles.Select(r => r.Codigo).ToList();
        var accessToken = generadorToken.Generar(usuario.Id, usuario.Identificacion.Valor, roles);
        var expiraEn = ahora.AddMinutes(opcionesJwt.MinutosExpiracion);

        var (refreshPlano, refreshHash) = generadorTokensSesion.GenerarRefreshToken();
        var entidadRefresh = RefreshToken.Crear(
            usuario.Id,
            refreshHash,
            ahora.Add(DuracionRefreshToken),
            ipOrigen,
            agenteUsuario,
            ahora);

        await repositorio.AgregarRefreshTokenAsync(entidadRefresh, ct);

        if (publicadorEventos is not null)
        {
            await publicadorEventos.EncolarAsync(
                new EventoIntegracion(
                    EventoId: Guid.NewGuid(),
                    Tipo: TiposEventoAuth.SesionIniciada,
                    OcurridoEn: ahora,
                    UsuarioId: usuario.Id,
                    ServicioOrigen: "auth",
                    IpOrigen: ipOrigen,
                    CorrelacionId: Guid.NewGuid(),
                    Datos: new { mfa = usuario.MfaHabilitado }),
                ct);
        }

        return new IniciarSesionDto(
            RequiereMfa: false,
            AccessToken: accessToken,
            ExpiraEn: expiraEn,
            RefreshToken: refreshPlano,
            TokenDesafio: null,
            Roles: roles);
    }
}
