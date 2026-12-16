using System.IdentityModel.Tokens.Jwt;
using BancoChillo.Auth.Application.Usuarios.Comandos;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.Auth.Infrastructure.Seguridad;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.BuildingBlocks.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace BancoChillo.Auth.Tests.Usuarios;

public sealed class AuthHandlersTests
{
    private static readonly IOptions<OpcionesJwt> OpcionesJwtPrueba = Options.Create(new OpcionesJwt
    {
        Secreto = "solo-desarrollo-local-clave-jwt-banco-chillo-2026",
        Emisor = "BancoChillo.Auth",
        Audiencia = "BancoChillo.Clientes",
        MinutosExpiracion = 60,
    });

    private static IniciarSesionHandler CrearLoginHandler(
        RepositorioUsuariosEnMemoria repo,
        RelojFijo? reloj = null) =>
        new(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            new GeneradorTokensSesionJwt(OpcionesJwtPrueba),
            OpcionesJwtPrueba,
            reloj ?? new RelojFijo(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)));

    [Fact]
    public async Task Login_correcto_devuelve_token_jwt_con_claim_role_y_registra_intento_exitoso()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var handler = CrearLoginHandler(repo);

        var resultado = await handler.Handle(new IniciarSesionComando("3000000046", "Demo#2026", "127.0.0.1"), CancellationToken.None);

        resultado.RequiereMfa.Should().BeFalse();
        resultado.AccessToken.Should().NotBeNullOrWhiteSpace();
        resultado.RefreshToken.Should().NotBeNullOrWhiteSpace();
        resultado.Roles.Should().ContainSingle().Which.Should().Be(RolesBancarios.Cajero);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(resultado.AccessToken);
        jwt.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Sub && c.Value == usuario.Id.ToString());
        jwt.Claims.Should().Contain(c => c.Type == "role" && c.Value == RolesBancarios.Cajero);
        jwt.Claims.Should().Contain(c => c.Type == "identificacion" && c.Value == "3000000046");

        repo.IntentosRegistrados.Should().ContainSingle(i => i.Exitoso && i.Motivo == "OK");
    }

    [Fact]
    public async Task Login_con_clave_incorrecta_suma_intento_y_lanza_no_autorizado_generico()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var handler = CrearLoginHandler(repo);

        var accion = () => handler.Handle(new IniciarSesionComando("3000000046", "ClaveMala1!", "127.0.0.1"), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionNoAutorizado>()
            .WithMessage("Credenciales inválidas.");
        usuario.IntentosFallidos.Should().Be(1);
        usuario.Estado.Should().Be(EstadoUsuario.Activo);
        repo.IntentosRegistrados.Should().ContainSingle(i => !i.Exitoso && i.Motivo == "CLAVE_INCORRECTA");
    }

    [Fact]
    public async Task Login_tercer_intento_fallido_bloquea_usuario_por_15_minutos()
    {
        var ahora = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var handler = CrearLoginHandler(repo, reloj);

        for (var i = 0; i < 3; i++)
        {
            var intento = () => handler.Handle(new IniciarSesionComando("3000000046", "Incorrecta#1", "127.0.0.1"), CancellationToken.None);
            await intento.Should().ThrowAsync<ExcepcionNoAutorizado>();
        }

        usuario.Estado.Should().Be(EstadoUsuario.Bloqueado);
        usuario.IntentosFallidos.Should().Be(3);
        usuario.BloqueadoHasta.Should().Be(ahora.AddMinutes(15));
    }

    [Fact]
    public async Task Login_usuario_bloqueado_es_rechazado_aun_con_clave_correcta_y_registra_intento()
    {
        var ahora = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        repo.SembrarUsuario();
        var handler = CrearLoginHandler(repo, reloj);

        for (var i = 0; i < 3; i++)
        {
            await Assert.ThrowsAsync<ExcepcionNoAutorizado>(() =>
                handler.Handle(new IniciarSesionComando("3000000046", "Mala#123", "127.0.0.1"), CancellationToken.None));
        }

        var cuartoIntento = () => handler.Handle(new IniciarSesionComando("3000000046", "Demo#2026", "127.0.0.1"), CancellationToken.None);

        await cuartoIntento.Should().ThrowAsync<ExcepcionDominio>();
        repo.IntentosRegistrados.Should().HaveCount(4);
        repo.IntentosRegistrados[^1].Exitoso.Should().BeFalse();
        repo.IntentosRegistrados[^1].Motivo.Should().Be("USUARIO_BLOQUEADO");
    }

    [Fact]
    public async Task Registrar_usuario_con_datos_validos_crea_usuario_activo_con_rol()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        var handler = new RegistrarUsuarioHandler(repo, new HashContrasenaFalso());
        var comando = new RegistrarUsuarioComando(
            "1710034065",
            "Socio Prueba",
            "Uno",
            "socio.prueba@bancochillo.test",
            "0991234567",
            "ClaveSegura#2026",
            RolesBancarios.Socio);

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.Identificacion.Should().Be("1710034065");
        resultado.Estado.Should().Be(EstadoUsuario.Activo);
        resultado.Roles.Should().ContainSingle().Which.Should().Be(RolesBancarios.Socio);
        repo.VecesGuardado.Should().Be(1);
    }

    [Fact]
    public async Task Registrar_usuario_con_correo_duplicado_lanza_conflicto()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        repo.SembrarUsuario("3000000046", "repetido@bancochillo.test");
        var handler = new RegistrarUsuarioHandler(repo, new HashContrasenaFalso());

        var comando = new RegistrarUsuarioComando(
            "1710034065",
            "Otro Usuario",
            "Demo",
            "REPETIDO@bancochillo.test",
            null,
            "ClaveSegura#2026",
            RolesBancarios.Socio);

        var accion = () => handler.Handle(comando, CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
    }

    [Fact]
    public void Validador_registro_rechaza_clave_debil_y_correo_invalido()
    {
        var validador = new RegistrarUsuarioValidador();
        var comando = new RegistrarUsuarioComando(
            "1710034065",
            "Socio",
            "Demo",
            "correo-invalido",
            null,
            "debil",
            RolesBancarios.Socio);

        var resultado = validador.Validate(comando);

        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(RegistrarUsuarioComando.Correo));
        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(RegistrarUsuarioComando.Clave));
    }

    [Fact]
    public void HashContrasenaBCrypt_verifica_hash_de_semilla_Demo2026()
    {
        var hashSemilla = "$2a$12$8IFwAuRD1z4tChTG5lzowugGet7uxQntd9mbVJW/4CYTzOzadEe8S";
        var servicio = new HashContrasenaBCrypt();

        servicio.Verificar("Demo#2026", hashSemilla).Should().BeTrue();
        servicio.Verificar("ClaveIncorrecta", hashSemilla).Should().BeFalse();
    }
}
