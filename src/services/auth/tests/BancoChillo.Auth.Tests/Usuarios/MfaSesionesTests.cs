using System.IdentityModel.Tokens.Jwt;
using BancoChillo.Auth.Application.Usuarios.Comandos;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.Auth.Infrastructure.Seguridad;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.BuildingBlocks.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using OtpNet;

namespace BancoChillo.Auth.Tests.Usuarios;

public sealed class MfaSesionesTests
{
    private static readonly IOptions<OpcionesJwt> OpcionesJwtPrueba = Options.Create(new OpcionesJwt
    {
        Secreto = "solo-desarrollo-local-clave-jwt-banco-chillo-2026",
        Emisor = "BancoChillo.Auth",
        Audiencia = "BancoChillo.Clientes",
        MinutosExpiracion = 15,
    });

    private static string GenerarCodigoActual(string secretoBase32, DateTimeOffset ahora)
    {
        var totp = new Totp(Base32Encoding.ToBytes(secretoBase32), step: 30, totpSize: 6);
        return totp.ComputeTotp(ahora.UtcDateTime);
    }

    private static (RepositorioUsuariosEnMemoria Repo, Usuario Usuario, string SecretoBase32, RelojFijo Reloj)
        CrearUsuarioConMfaActivo()
    {
        var ahora = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario("3000000020", "admin@bancochillo.test", RolesBancarios.Admin);
        var servicioTotp = new ServicioTotpOtpNet();
        var cifrador = new CifradorSecretosFalso();

        var secreto = servicioTotp.GenerarSecretoBase32();
        usuario.PrepararMfa(cifrador.Cifrar(secreto), ahora.AddMinutes(-5));
        usuario.ConfirmarMfa(ahora.AddMinutes(-5));

        return (repo, usuario, secreto, reloj);
    }

    [Fact]
    public async Task Login_con_mfa_devuelve_desafio_con_audiencia_mfa_y_sin_access_token()
    {
        var (repo, _, _, reloj) = CrearUsuarioConMfaActivo();
        var handler = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            new GeneradorTokensSesionJwt(OpcionesJwtPrueba),
            OpcionesJwtPrueba,
            reloj);

        var resultado = await handler.Handle(new IniciarSesionComando("3000000020", "Demo#2026", "127.0.0.1"), CancellationToken.None);

        resultado.RequiereMfa.Should().BeTrue();
        resultado.AccessToken.Should().BeNull();
        resultado.RefreshToken.Should().BeNull();
        resultado.TokenDesafio.Should().NotBeNullOrWhiteSpace();
        resultado.Roles.Should().BeEmpty();

        var jwtDesafio = new JwtSecurityTokenHandler().ReadJwtToken(resultado.TokenDesafio);
        jwtDesafio.Audiences.Should().Contain(GeneradorTokensSesionJwt.AudienciaMfa)
            .And.NotContain("BancoChillo.Clientes");
    }

    [Fact]
    public async Task Activar_y_confirmar_mfa_habilita_mfa_solo_tras_codigo_valido()
    {
        var ahora = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var totp = new ServicioTotpOtpNet();
        var cifrador = new CifradorSecretosFalso();

        var activar = new ActivarMfaHandler(repo, totp, cifrador, reloj);
        var confirmacion = new ConfirmarMfaHandler(repo, totp, cifrador, reloj);

        var datosActivacion = await activar.Handle(new ActivarMfaComando(usuario.Id), CancellationToken.None);

        datosActivacion.UriOtpauth.Should().StartWith("otpauth://totp/");
        datosActivacion.Clave.Should().NotBeNullOrWhiteSpace();
        usuario.MfaHabilitado.Should().BeFalse();

        var accionInvalida = () => confirmacion.Handle(new ConfirmarMfaComando(usuario.Id, "000000"), CancellationToken.None);
        await accionInvalida.Should().ThrowAsync<ExcepcionDominio>();
        usuario.MfaHabilitado.Should().BeFalse();

        var codigoValido = GenerarCodigoActual(datosActivacion.Clave, ahora);
        await confirmacion.Handle(new ConfirmarMfaComando(usuario.Id, codigoValido), CancellationToken.None);

        usuario.MfaHabilitado.Should().BeTrue();
        usuario.MfaUltimoPaso.Should().NotBeNull();
    }

    [Fact]
    public async Task Verificar_mfa_con_codigo_correcto_emite_tokens_y_registra_acceso_exitoso()
    {
        var (repo, usuario, secreto, reloj) = CrearUsuarioConMfaActivo();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj);
        var verificar = new VerificarMfaHandler(
            repo,
            new ServicioTotpOtpNet(),
            new CifradorSecretosFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);
        var desafio = generadorSesion.GenerarTokenDesafioMfa(usuario.Id, usuario.Identificacion.Valor, reloj.GetUtcNow(), out _);
        var codigo = GenerarCodigoActual(secreto, reloj.GetUtcNow());

        var sesion = await verificar.Handle(new VerificarMfaComando(desafio, codigo, "127.0.0.1"), CancellationToken.None);

        sesion.RequiereMfa.Should().BeFalse();
        sesion.AccessToken.Should().NotBeNullOrWhiteSpace();
        sesion.RefreshToken.Should().NotBeNullOrWhiteSpace();
        sesion.Roles.Should().Contain(RolesBancarios.Admin);
        repo.RefreshTokens.Should().ContainSingle(t => t.UsuarioId == usuario.Id && t.TokenHash != sesion.RefreshToken);
        repo.IntentosRegistrados.Should().ContainSingle(i => i.Exitoso && i.Motivo == "OK");
    }

    [Fact]
    public async Task Verificar_mfa_con_codigo_incorrecto_suma_intento_fallido_y_rechaza_401()
    {
        var (repo, usuario, _, reloj) = CrearUsuarioConMfaActivo();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj);
        var verificar = new VerificarMfaHandler(
            repo,
            new ServicioTotpOtpNet(),
            new CifradorSecretosFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);
        var desafio = generadorSesion.GenerarTokenDesafioMfa(usuario.Id, usuario.Identificacion.Valor, reloj.GetUtcNow(), out _);

        var accion = () => verificar.Handle(new VerificarMfaComando(desafio, "999999", "127.0.0.1"), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionNoAutorizado>();
        usuario.IntentosFallidos.Should().Be(1);
        repo.IntentosRegistrados.Should().ContainSingle(i => !i.Exitoso && i.Motivo == "MFA_INCORRECTO");
    }

    [Fact]
    public async Task Verificar_mfa_rechaza_reutilizacion_del_mismo_codigo_totp()
    {
        var (repo, usuario, secreto, reloj) = CrearUsuarioConMfaActivo();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj);
        var verificar = new VerificarMfaHandler(
            repo,
            new ServicioTotpOtpNet(),
            new CifradorSecretosFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);
        var desafio = generadorSesion.GenerarTokenDesafioMfa(usuario.Id, usuario.Identificacion.Valor, reloj.GetUtcNow(), out _);
        var codigo = GenerarCodigoActual(secreto, reloj.GetUtcNow());

        await verificar.Handle(new VerificarMfaComando(desafio, codigo, "127.0.0.1"), CancellationToken.None);
        var segundoUso = () => verificar.Handle(new VerificarMfaComando(desafio, codigo, "127.0.0.1"), CancellationToken.None);

        await segundoUso.Should().ThrowAsync<ExcepcionNoAutorizado>();
        repo.IntentosRegistrados.Should().Contain(i => !i.Exitoso && i.Motivo == "MFA_REUTILIZADO");
    }

    [Fact]
    public async Task Renovar_token_rota_el_refresh_token_y_revoca_el_anterior()
    {
        var ahora = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba);
        var login = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);
        var renovar = new RenovarTokenHandler(
            repo,
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);

        var sesionInicial = await login.Handle(new IniciarSesionComando("3000000046", "Demo#2026"), CancellationToken.None);
        reloj.Avanzar(TimeSpan.FromMinutes(10));

        var renovado = await renovar.Handle(new RenovarTokenComando(sesionInicial.RefreshToken!), CancellationToken.None);

        renovado.AccessToken.Should().NotBeNullOrWhiteSpace();
        renovado.RefreshToken.Should().NotBe(sesionInicial.RefreshToken);
        repo.RefreshTokens.Should().HaveCount(2);
        repo.RefreshTokens[0].RevocadoEn.Should().NotBeNull();
        repo.RefreshTokens[1].EstaVigente(reloj.GetUtcNow()).Should().BeTrue();
    }

    [Fact]
    public async Task Renovar_token_reutilizado_revoca_todas_las_sesiones_del_usuario()
    {
        var ahora = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba);
        var login = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);
        var renovar = new RenovarTokenHandler(
            repo,
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);

        var sesionInicial = await login.Handle(new IniciarSesionComando("3000000046", "Demo#2026"), CancellationToken.None);
        await renovar.Handle(new RenovarTokenComando(sesionInicial.RefreshToken!), CancellationToken.None);

        var reuso = () => renovar.Handle(new RenovarTokenComando(sesionInicial.RefreshToken!), CancellationToken.None);

        await reuso.Should().ThrowAsync<ExcepcionNoAutorizado>();
        repo.RefreshTokens.Should().OnlyContain(t => t.RevocadoEn.HasValue);
    }

    [Fact]
    public async Task Cerrar_sesion_revoca_el_refresh_token_y_bloquea_renovacion_posterior()
    {
        var ahora = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba);
        var login = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);
        var cerrar = new CerrarSesionHandler(repo, generadorSesion, reloj);
        var renovar = new RenovarTokenHandler(
            repo,
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);

        var sesion = await login.Handle(new IniciarSesionComando("3000000046", "Demo#2026"), CancellationToken.None);

        await cerrar.Handle(new CerrarSesionComando(usuario.Id, sesion.RefreshToken!), CancellationToken.None);

        repo.RefreshTokens.Should().ContainSingle(t => t.RevocadoEn.HasValue);
        var intentarRenovar = () => renovar.Handle(new RenovarTokenComando(sesion.RefreshToken!), CancellationToken.None);
        await intentarRenovar.Should().ThrowAsync<ExcepcionNoAutorizado>();
    }
}
