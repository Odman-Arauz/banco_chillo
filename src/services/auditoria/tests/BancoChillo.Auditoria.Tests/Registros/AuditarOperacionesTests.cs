using BancoChillo.Auditoria.Application.Registros.Comandos;
using BancoChillo.Auditoria.Application.Registros.Consultas;
using BancoChillo.Auditoria.Application.Registros;
using BancoChillo.Auditoria.Domain.Registros;
using BancoChillo.BuildingBlocks.Application;
using FluentAssertions;

namespace BancoChillo.Auditoria.Tests.Registros;

public sealed class AuditarOperacionesTests
{
    private static readonly Guid UsuarioUno = Guid.Parse("33333333-3333-3333-3333-333333333301");
    private static readonly Guid UsuarioDos = Guid.Parse("33333333-3333-3333-3333-333333333302");

    private static RegistrarEventoComando ComandoValido(
        Guid? eventoId = null,
        string tipoOperacion = TipoOperacion.Deposito,
        Guid? usuarioId = null,
        string? datosDespues = null,
        DateTime? fecha = null) =>
        new(
            eventoId ?? Guid.NewGuid(),
            tipoOperacion,
            usuarioId ?? UsuarioUno,
            "transacciones",
            """{"saldo": 100.00}""",
            datosDespues ?? """{"saldo": 200.00}""",
            "192.168.1.10",
            fecha ?? new DateTime(2026, 11, 29, 15, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task EventoId_repetido_despues_de_particionar_usa_deduplicacion_independiente()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var handler = new RegistrarEventoHandler(repositorio);
        var eventoId = Guid.Parse("44444444-4444-4444-4444-444444444401");

        await handler.Handle(ComandoValido(eventoId: eventoId), CancellationToken.None);

        var accion = () => handler.Handle(ComandoValido(eventoId: eventoId), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repositorio.VecesGuardado.Should().Be(1);
        repositorio.CantidadEventosProcesados.Should().Be(1);
    }

    [Fact]
    public async Task Verificacion_devuelve_integra_true_cuando_cadena_es_valida()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var registrar = new RegistrarEventoHandler(repositorio);
        var verificar = new VerificarIntegridadHandler(repositorio);

        var primero = await registrar.Handle(ComandoValido(tipoOperacion: TipoOperacion.Login), CancellationToken.None);
        var segundo = await registrar.Handle(ComandoValido(tipoOperacion: TipoOperacion.AperturaCaja), CancellationToken.None);
        var tercero = await registrar.Handle(ComandoValido(tipoOperacion: TipoOperacion.Deposito), CancellationToken.None);

        primero.HashAnterior.Should().Be(CalculadorHashIntegridad.HashGenesis);
        segundo.HashAnterior.Should().Be(primero.HashIntegridad);
        tercero.HashAnterior.Should().Be(segundo.HashIntegridad);

        var resultado = await verificar.Handle(new VerificarIntegridadConsulta(), CancellationToken.None);

        resultado.Integra.Should().BeTrue();
        resultado.PrimerIdAlterado.Should().BeNull();
        resultado.RegistrosRevisados.Should().Be(3);
    }

    [Fact]
    public async Task Verificacion_detecta_registro_alterado_en_repositorio_en_memoria()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var registrar = new RegistrarEventoHandler(repositorio);
        var verificar = new VerificarIntegridadHandler(repositorio);

        await registrar.Handle(ComandoValido(tipoOperacion: TipoOperacion.Login), CancellationToken.None);
        var segundo = await registrar.Handle(ComandoValido(tipoOperacion: TipoOperacion.Deposito), CancellationToken.None);
        await registrar.Handle(ComandoValido(tipoOperacion: TipoOperacion.Retiro), CancellationToken.None);

        // Simulamos manipulación externa directa en la tabla sobre el registro #2.
        repositorio.AlterarCampoParaPrueba(segundo.Id, nameof(RegistroAuditoria.DatosDespues), """{"saldo": 999999.00}""");

        var resultado = await verificar.Handle(new VerificarIntegridadConsulta(), CancellationToken.None);

        resultado.Integra.Should().BeFalse();
        resultado.PrimerIdAlterado.Should().Be(segundo.Id);
        resultado.RegistrosRevisados.Should().Be(2);
    }

    [Fact]
    public void Validador_consulta_rechaza_tamanio_de_500()
    {
        var validador = new ConsultarBitacoraValidador();
        var consulta = new ConsultarBitacoraConsulta(Pagina: 1, Tamanio: 500);

        var resultado = validador.Validate(consulta);

        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(ConsultarBitacoraConsulta.Tamanio));
    }

    [Fact]
    public async Task Consulta_bitacora_aplica_filtros_y_paginacion()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var registrar = new RegistrarEventoHandler(repositorio);
        var consultar = new ConsultarBitacoraHandler(repositorio);

        await registrar.Handle(
            ComandoValido(tipoOperacion: TipoOperacion.Deposito, usuarioId: UsuarioUno, fecha: new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc)),
            CancellationToken.None);
        await registrar.Handle(
            ComandoValido(tipoOperacion: TipoOperacion.Retiro, usuarioId: UsuarioUno, fecha: new DateTime(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc)),
            CancellationToken.None);
        await registrar.Handle(
            ComandoValido(tipoOperacion: TipoOperacion.Deposito, usuarioId: UsuarioDos, fecha: new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc)),
            CancellationToken.None);

        var resultado = await consultar.Handle(
            new ConsultarBitacoraConsulta(
                Desde: new DateTime(2026, 11, 29, 0, 0, 0, DateTimeKind.Utc),
                Hasta: new DateTime(2026, 11, 29, 23, 59, 59, DateTimeKind.Utc),
                UsuarioId: UsuarioUno,
                TipoOperacion: TipoOperacion.Retiro,
                Pagina: 1,
                Tamanio: 10),
            CancellationToken.None);

        resultado.Pagina.Should().Be(1);
        resultado.Total.Should().Be(1);
        resultado.Datos.Should().ContainSingle(r => r.UsuarioId == UsuarioUno && r.TipoOperacion == TipoOperacion.Retiro);
    }

    [Fact]
    public void Validador_registrar_rechaza_json_invalido_y_tipo_desconocido()
    {
        var validador = new RegistrarEventoValidador();
        var comando = new RegistrarEventoComando(
            Guid.NewGuid(),
            "OPERACION_INEXISTENTE",
            UsuarioUno,
            "transacciones",
            null,
            "{json roto",
            null,
            null);

        var resultado = validador.Validate(comando);

        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(RegistrarEventoComando.TipoOperacion));
        resultado.Errors.Should().Contain(e => e.PropertyName == nameof(RegistrarEventoComando.DatosDespues));
    }

    [Fact]
    public async Task Cadena_permanece_valida_despues_de_20_eventos()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var registrar = new RegistrarEventoHandler(repositorio);
        var verificar = new VerificarIntegridadHandler(repositorio);

        for (var i = 0; i < 20; i++)
        {
            await registrar.Handle(
                ComandoValido(
                    tipoOperacion: i % 2 == 0 ? TipoOperacion.Deposito : TipoOperacion.Retiro),
                CancellationToken.None);
        }

        var resultado = await verificar.Handle(new VerificarIntegridadConsulta(), CancellationToken.None);

        resultado.Integra.Should().BeTrue();
        resultado.PrimerIdAlterado.Should().BeNull();
        resultado.RegistrosRevisados.Should().Be(20);
    }

    [Fact]
    public async Task Verificacion_detecta_alteracion_en_el_segundo_lote()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var registrar = new RegistrarEventoHandler(repositorio);
        var verificar = new VerificarIntegridadHandler(repositorio);

        for (var i = 0; i < 1001; i++)
        {
            await registrar.Handle(
                ComandoValido(tipoOperacion: i % 2 == 0 ? TipoOperacion.Deposito : TipoOperacion.Retiro),
                CancellationToken.None);
        }

        repositorio.AlterarCampoParaPrueba(1001, nameof(RegistroAuditoria.DatosDespues), """{"saldo": 999999.00}""");

        var resultado = await verificar.Handle(new VerificarIntegridadConsulta(), CancellationToken.None);

        resultado.Integra.Should().BeFalse();
        resultado.PrimerIdAlterado.Should().Be(1001);
        resultado.RegistrosRevisados.Should().Be(1001);
    }

    [Fact]
    public async Task Consulta_por_id_devuelve_antes_despues_y_404_si_no_existe()
    {
        var repositorio = new RepositorioAuditoriaEnMemoria();
        var registrar = new RegistrarEventoHandler(repositorio);
        var consultar = new ConsultarRegistroPorIdHandler(repositorio);
        var creado = await registrar.Handle(
            ComandoValido(datosDespues: """{"cuenta":"******0001","monto":100.00}"""),
            CancellationToken.None);

        var encontrado = await consultar.Handle(
            new ConsultarRegistroPorIdConsulta(creado.Id),
            CancellationToken.None);

        encontrado.DatosDespues.Should().Contain("******0001");
        var accion = () => consultar.Handle(
            new ConsultarRegistroPorIdConsulta(999999),
            CancellationToken.None);
        await accion.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    [Theory]
    [InlineData("auth.sesion.iniciada", TipoOperacion.Login)]
    [InlineData("cajeros.caja.abierta", TipoOperacion.AperturaCaja)]
    [InlineData("cajeros.caja.cerrada", TipoOperacion.CierreCaja)]
    [InlineData("cajeros.deposito.registrado", TipoOperacion.Deposito)]
    [InlineData("cajeros.retiro.registrado", TipoOperacion.Retiro)]
    [InlineData("cajeros.operacion.reversada", TipoOperacion.Reverso)]
    [InlineData("auth.usuario.modificado", TipoOperacion.GestionUsuario)]
    [InlineData("creditos.solicitud.resuelta", TipoOperacion.SolicitudCredito)]
    [InlineData("transacciones.transferencia.completada", TipoOperacion.Transferencia)]
    public void Mapeador_convierte_routing_key_al_tipo_de_auditoria(string routingKey, string tipoEsperado)
    {
        MapeadorTipoOperacion.Mapear(routingKey).Should().Be(tipoEsperado);
    }

    [Fact]
    public void Mapeador_rechaza_routing_key_desconocida()
    {
        MapeadorTipoOperacion.Mapear("servicio.evento.desconocido").Should().BeNull();
    }

    [Fact]
    public void Quinto_fallo_envia_evento_a_cola_de_fallidos()
    {
        var politica = new PoliticaReintentosEvento();

        politica.DebeEnviarAFallidos(1).Should().BeFalse();
        politica.DebeEnviarAFallidos(4).Should().BeFalse();
        politica.DebeEnviarAFallidos(5).Should().BeTrue();
    }
}
