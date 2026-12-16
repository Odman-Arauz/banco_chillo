using System.Text.Json;
using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Application.Usuarios.Comandos;
using BancoChillo.Auth.Application.Usuarios.Consultas;
using BancoChillo.Auth.Infrastructure.Seguridad;
using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using OtpNet;

namespace BancoChillo.Auth.Tests.Usuarios;

public sealed class ConsultasEventosTests
{
    private static readonly IOptions<OpcionesJwt> OpcionesJwtPrueba = Options.Create(new OpcionesJwt
    {
        Secreto = "solo-desarrollo-local-clave-jwt-banco-chillo-2026",
        Emisor = "BancoChillo.Auth",
        Audiencia = "BancoChillo.Clientes",
        MinutosExpiracion = 15,
    });

    [Fact]
    public async Task Listar_usuarios_filtra_por_rol_y_enmascara_identificacion_sin_datos_sensibles()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        repo.SembrarUsuario("3000000046", "cajero@bancochillo.test", RolesBancarios.Cajero);
        repo.SembrarUsuario("3000000061", "socio@bancochillo.test", RolesBancarios.Socio);
        var handler = new ListarUsuariosHandler(repo);

        var resultado = await handler.Handle(
            new ListarUsuariosConsulta(null, RolesBancarios.Cajero, null, 1, 20),
            CancellationToken.None);

        resultado.Total.Should().Be(1);
        resultado.Datos.Should().ContainSingle();
        resultado.Datos[0].Identificacion.Should().Be("300000****");
        typeof(UsuarioResumenDto).GetProperties()
            .Select(p => p.Name)
            .Should().NotContain(["PasswordHash", "MfaSecreto"]);
        typeof(UsuarioDetalleDto).GetProperties()
            .Select(p => p.Name)
            .Should().NotContain(["PasswordHash", "MfaSecreto"]);
    }

    [Fact]
    public async Task Listar_usuarios_pagina_correctamente()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        repo.SembrarUsuario("3000000012", "u1@bancochillo.test", RolesBancarios.SuperAdmin);
        repo.SembrarUsuario("3000000020", "u2@bancochillo.test", RolesBancarios.Admin);
        repo.SembrarUsuario("3000000046", "u3@bancochillo.test", RolesBancarios.Cajero);
        var handler = new ListarUsuariosHandler(repo);

        var pagina2 = await handler.Handle(
            new ListarUsuariosConsulta(null, null, null, Pagina: 2, Tamanio: 2),
            CancellationToken.None);

        pagina2.Total.Should().Be(3);
        pagina2.Pagina.Should().Be(2);
        pagina2.Tamanio.Should().Be(2);
        pagina2.Datos.Should().ContainSingle();
    }

    [Fact]
    public async Task Listar_usuarios_con_tamanio_500_lanza_excepcion_validacion_400()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        var handler = new ListarUsuariosHandler(repo);
        var pipeline = new ComportamientoValidacion<ListarUsuariosConsulta, ResultadoPaginado<UsuarioResumenDto>>(
            [new ListarUsuariosValidador()]);

        var accion = () => pipeline.Handle(
            new ListarUsuariosConsulta(null, null, null, Pagina: 1, Tamanio: 500),
            ct => handler.Handle(new ListarUsuariosConsulta(null, null, null, 1, 500), ct),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionValidacion>();
    }

    [Fact]
    public async Task Obtener_usuario_e_intentos_de_id_inexistente_lanzan_no_encontrado_404()
    {
        var repo = new RepositorioUsuariosEnMemoria();
        var obtenerHandler = new ObtenerUsuarioHandler(repo);
        var intentosHandler = new ListarIntentosAccesoHandler(repo);
        var idInexistente = Guid.NewGuid();

        var obtenerAccion = () => obtenerHandler.Handle(new ObtenerUsuarioConsulta(idInexistente), CancellationToken.None);
        var intentosAccion = () => intentosHandler.Handle(new ListarIntentosAccesoConsulta(idInexistente), CancellationToken.None);

        await obtenerAccion.Should().ThrowAsync<ExcepcionNoEncontrado>();
        await intentosAccion.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    [Fact]
    public async Task Login_exitoso_encola_un_evento_auth_sesion_iniciada_sin_datos_sensibles()
    {
        var ahora = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var publicador = new PublicadorEventosEnMemoria(repo.EventosEncolados);
        var handler = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj),
            OpcionesJwtPrueba,
            reloj,
            publicador);

        await handler.Handle(new IniciarSesionComando("3000000046", "Demo#2026", "127.0.0.1"), CancellationToken.None);

        repo.EventosEncolados.Should().ContainSingle();
        var evento = repo.EventosEncolados[0];
        evento.Tipo.Should().Be(TiposEventoAuth.SesionIniciada);
        evento.UsuarioId.Should().Be(usuario.Id);
        evento.ServicioOrigen.Should().Be("auth");
        var json = JsonSerializer.Serialize(evento);
        json.Should().Contain("\"mfa\":false");
        json.Should().NotContain("Demo#2026");
        json.Should().NotContain("3000000046");
    }

    [Fact]
    public async Task Login_fallido_no_encola_ningun_evento_en_outbox()
    {
        var ahora = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        repo.SembrarUsuario();
        var publicador = new PublicadorEventosEnMemoria(repo.EventosEncolados);
        var handler = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj),
            OpcionesJwtPrueba,
            reloj,
            publicador);

        var accion = () => handler.Handle(new IniciarSesionComando("3000000046", "Incorrecta#1", "127.0.0.1"), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionNoAutorizado>();
        repo.EventosEncolados.Should().BeEmpty();
    }

    [Fact]
    public async Task Login_con_mfa_encola_evento_solo_al_verificar_segundo_factor()
    {
        var ahora = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario("3000000020", "admin@bancochillo.test", RolesBancarios.Admin);
        var totp = new ServicioTotpOtpNet();
        var cifrador = new CifradorSecretosFalso();
        var secreto = totp.GenerarSecretoBase32();
        usuario.PrepararMfa(cifrador.Cifrar(secreto), ahora.AddMinutes(-5));
        usuario.ConfirmarMfa(ahora.AddMinutes(-5));

        var publicador = new PublicadorEventosEnMemoria(repo.EventosEncolados);
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj);
        var login = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj,
            publicador);
        var verificar = new VerificarMfaHandler(
            repo,
            totp,
            cifrador,
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj,
            publicador);

        var paso1 = await login.Handle(new IniciarSesionComando("3000000020", "Demo#2026", "127.0.0.1"), CancellationToken.None);
        repo.EventosEncolados.Should().BeEmpty();

        var codigo = new Totp(Base32Encoding.ToBytes(secreto), step: 30, totpSize: 6).ComputeTotp(ahora.UtcDateTime);
        await verificar.Handle(new VerificarMfaComando(paso1.TokenDesafio!, codigo, "127.0.0.1"), CancellationToken.None);

        repo.EventosEncolados.Should().ContainSingle();
        JsonSerializer.Serialize(repo.EventosEncolados[0]).Should().Contain("\"mfa\":true");
    }

    [Fact]
    public async Task Listar_intentos_ordena_del_mas_reciente_al_mas_antiguo_y_perfil_devuelve_usuario()
    {
        var ahora = new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero);
        var reloj = new RelojFijo(ahora);
        var repo = new RepositorioUsuariosEnMemoria();
        var usuario = repo.SembrarUsuario();
        var generadorSesion = new GeneradorTokensSesionJwt(OpcionesJwtPrueba, reloj);
        var login = new IniciarSesionHandler(
            repo,
            new HashContrasenaFalso(),
            new GeneradorTokenJwt(OpcionesJwtPrueba),
            generadorSesion,
            OpcionesJwtPrueba,
            reloj);

        await Assert.ThrowsAsync<ExcepcionNoAutorizado>(() =>
            login.Handle(new IniciarSesionComando("3000000046", "Mala#123", "127.0.0.1"), CancellationToken.None));
        reloj.Avanzar(TimeSpan.FromMinutes(1));
        await login.Handle(new IniciarSesionComando("3000000046", "Demo#2026", "127.0.0.1"), CancellationToken.None);

        var intentos = await new ListarIntentosAccesoHandler(repo)
            .Handle(new ListarIntentosAccesoConsulta(usuario.Id), CancellationToken.None);
        var perfil = await new ObtenerMiPerfilHandler(repo)
            .Handle(new ObtenerMiPerfilConsulta(usuario.Id), CancellationToken.None);

        intentos.Total.Should().Be(2);
        intentos.Datos[0].Exitoso.Should().BeTrue();
        intentos.Datos[1].Exitoso.Should().BeFalse();
        perfil.Id.Should().Be(usuario.Id);
        perfil.Identificacion.Should().Be("3000000046");
    }
}
