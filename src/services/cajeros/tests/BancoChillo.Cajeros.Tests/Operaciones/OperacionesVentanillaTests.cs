using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Application.Operaciones;
using BancoChillo.Cajeros.Application.Operaciones.Comandos;
using BancoChillo.Cajeros.Domain.Operaciones;
using FluentAssertions;

namespace BancoChillo.Cajeros.Tests.Operaciones;

public sealed class OperacionesVentanillaTests
{
    private static readonly Guid SesionId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid CajeroId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid SupervisorId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private const string CuentaDemo = "2200000001";
    private const string CedulaDemo = "3000000061";

    private static (
        RepositorioOperacionesEnMemoria Repo,
        ClienteCuentasEnMemoria Cuentas,
        RelojFijo Reloj,
        RegistrarDepositoHandler DepositoHandler,
        RegistrarRetiroHandler RetiroHandler,
        AutorizarRetiroHandler AutorizarHandler)
        CrearEscenario(decimal saldoInicialGaveta = 5000.00m, decimal saldoCuenta = 4000.00m, string estadoSesion = "ABIERTA")
    {
        var repo = new RepositorioOperacionesEnMemoria();
        repo.AgregarSesion(new SesionCajaOperacion(SesionId, CajeroId, saldoInicialGaveta, estadoSesion));

        var cuentas = new ClienteCuentasEnMemoria();
        cuentas.RegistrarCuenta(new CuentaConsultadaDto(
            CuentaDemo,
            "ACTIVA",
            "AHORROS",
            saldoCuenta,
            "Socio Demo Uno Prueba Uno",
            CedulaDemo));

        var reloj = new RelojFijo(new DateTimeOffset(2026, 12, 17, 15, 0, 0, TimeSpan.Zero));
        return (
            repo,
            cuentas,
            reloj,
            new RegistrarDepositoHandler(repo, cuentas, reloj),
            new RegistrarRetiroHandler(repo, cuentas, reloj),
            new AutorizarRetiroHandler(repo, reloj));
    }

    [Fact]
    public async Task Deposito_suma_a_la_gaveta_y_acredita_la_cuenta()
    {
        var (repo, cuentas, _, depositoHandler, _, _) = CrearEscenario(saldoInicialGaveta: 500.00m, saldoCuenta: 1000.00m);

        var comprobante = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 250.00m, Guid.NewGuid(), CajeroId, "Depósito demo", null),
            CancellationToken.None);

        comprobante.Tipo.Should().Be(TipoOperacionVentanilla.Deposito);
        comprobante.NumeroCuenta.Should().Be("******0001");
        cuentas.SaldoDe(CuentaDemo).Should().Be(1250.00m);
        CalculadorSaldoGaveta.Calcular(500.00m, repo.Operaciones).Should().Be(750.00m);
    }

    [Fact]
    public async Task Retiro_resta_de_la_gaveta_y_debita_la_cuenta()
    {
        var (repo, cuentas, _, _, retiroHandler, _) = CrearEscenario(saldoInicialGaveta: 1000.00m, saldoCuenta: 1500.00m);

        var comprobante = await retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 300.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, "Retiro demo"),
            CancellationToken.None);

        comprobante.Tipo.Should().Be(TipoOperacionVentanilla.Retiro);
        comprobante.RequiereAutorizacion.Should().BeFalse();
        cuentas.SaldoDe(CuentaDemo).Should().Be(1200.00m);
        CalculadorSaldoGaveta.Calcular(1000.00m, repo.Operaciones).Should().Be(700.00m);
    }

    [Fact]
    public async Task Retiro_con_gaveta_insuficiente_lanza_excepcion_dominio_y_no_debita()
    {
        var (_, cuentas, _, _, retiroHandler, _) = CrearEscenario(saldoInicialGaveta: 200.00m, saldoCuenta: 1000.00m);

        var accion = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 250.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>()
            .WithMessage("*gaveta*");
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Operacion_en_caja_cerrada_lanza_excepcion_dominio_y_no_llama_a_cuentas()
    {
        var (_, cuentas, _, depositoHandler, retiroHandler, _) = CrearEscenario(estadoSesion: "CERRADA");

        var accionDeposito = () => depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var accionRetiro = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 100.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await accionDeposito.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*ABIERTA*");
        await accionRetiro.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*ABIERTA*");
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Retiro_de_1999_99_procede_sin_autorizacion_de_supervisor()
    {
        var (_, cuentas, _, _, retiroHandler, _) = CrearEscenario(saldoInicialGaveta: 3000.00m, saldoCuenta: 3000.00m);

        var comprobante = await retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 1999.99m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        comprobante.RequiereAutorizacion.Should().BeFalse();
        comprobante.SupervisorId.Should().BeNull();
        cuentas.SaldoDe(CuentaDemo).Should().Be(1000.01m);
    }

    [Fact]
    public async Task Retiro_de_2000_00_sin_supervisor_lanza_403_y_no_debita()
    {
        var (_, cuentas, _, _, retiroHandler, _) = CrearEscenario(saldoInicialGaveta: 3000.00m, saldoCuenta: 3000.00m);

        var accion = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 2000.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Retiro_de_2000_00_con_autorizacion_valida_se_registra_con_supervisor()
    {
        var (_, cuentas, _, _, retiroHandler, autorizarHandler) = CrearEscenario(saldoInicialGaveta: 3000.00m, saldoCuenta: 3000.00m);

        var autorizacion = await autorizarHandler.Handle(
            new AutorizarRetiroComando(SesionId, CuentaDemo, 2000.00m, SupervisorId),
            CancellationToken.None);

        var comprobante = await retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 2000.00m, CedulaDemo, Guid.NewGuid(), CajeroId, autorizacion.AutorizacionId, null),
            CancellationToken.None);

        comprobante.RequiereAutorizacion.Should().BeTrue();
        comprobante.SupervisorId.Should().Be(SupervisorId);
        cuentas.SaldoDe(CuentaDemo).Should().Be(1000.00m);
    }

    [Fact]
    public async Task Retiro_con_autorizacion_vencida_lanza_403()
    {
        var (_, cuentas, reloj, _, retiroHandler, autorizarHandler) = CrearEscenario(saldoInicialGaveta: 3000.00m, saldoCuenta: 3000.00m);

        var autorizacion = await autorizarHandler.Handle(
            new AutorizarRetiroComando(SesionId, CuentaDemo, 2000.00m, SupervisorId),
            CancellationToken.None);

        reloj.Avanzar(TimeSpan.FromMinutes(6));

        var accion = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 2000.00m, CedulaDemo, Guid.NewGuid(), CajeroId, autorizacion.AutorizacionId, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Retiro_con_autorizacion_reutilizada_lanza_403()
    {
        var (_, cuentas, _, _, retiroHandler, autorizarHandler) = CrearEscenario(saldoInicialGaveta: 6000.00m, saldoCuenta: 6000.00m);

        var autorizacion = await autorizarHandler.Handle(
            new AutorizarRetiroComando(SesionId, CuentaDemo, 2000.00m, SupervisorId),
            CancellationToken.None);

        await retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 2000.00m, CedulaDemo, Guid.NewGuid(), CajeroId, autorizacion.AutorizacionId, null),
            CancellationToken.None);

        var segundoIntento = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 2000.00m, CedulaDemo, Guid.NewGuid(), CajeroId, autorizacion.AutorizacionId, null),
            CancellationToken.None);

        await segundoIntento.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        cuentas.MovimientosAplicados.Should().Be(1);
    }

    [Fact]
    public async Task Misma_clave_idempotencia_dos_veces_no_duplica_en_cuentas()
    {
        var (repo, cuentas, _, depositoHandler, _, _) = CrearEscenario(saldoInicialGaveta: 500.00m, saldoCuenta: 1000.00m);
        var clave = Guid.NewGuid();
        var comando = new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, clave, CajeroId, "Depósito K", null);

        // Primer intento falla al guardar en Cajeros después de acreditar en Cuentas.
        repo.FallarAlGuardar = true;
        var primerIntento = () => depositoHandler.Handle(comando, CancellationToken.None);
        await primerIntento.Should().ThrowAsync<InvalidOperationException>();

        // Reintento tras fallo parcial: Cuentas recibe mismo idOperacionOrigen y no vuelve a acreditar.
        repo.FallarAlGuardar = false;
        var segundo = await depositoHandler.Handle(comando, CancellationToken.None);
        var tercero = await depositoHandler.Handle(comando, CancellationToken.None);

        segundo.NumeroComprobante.Should().Be(tercero.NumeroComprobante);
        cuentas.SaldoDe(CuentaDemo).Should().Be(1100.00m);
        cuentas.MovimientosAplicados.Should().Be(1);
        cuentas.LlamadasMovimiento.Should().Be(2);
    }

    [Fact]
    public async Task Misma_clave_idempotencia_con_datos_distintos_lanza_conflicto_409()
    {
        var (_, _, _, depositoHandler, _, _) = CrearEscenario();
        var clave = Guid.NewGuid();

        await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, clave, CajeroId, null, null),
            CancellationToken.None);

        var accion = () => depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 200.00m, clave, CajeroId, null, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
    }

    [Fact]
    public async Task Deposito_de_5000_01_sin_declaracion_uafe_lanza_excepcion_dominio()
    {
        var (_, cuentas, _, depositoHandler, _, _) = CrearEscenario();

        var accion = () => depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 5000.01m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*declaración*");
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Deposito_de_5000_01_con_declaracion_uafe_se_registra_correctamente()
    {
        var (repo, cuentas, _, depositoHandler, _, _) = CrearEscenario(saldoInicialGaveta: 500.00m, saldoCuenta: 1000.00m);
        var declaracion = new DeclaracionOrigenFondosDto("Venta de vehículo demo", "Comercio", "Respaldo contractual");

        var comprobante = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 5000.01m, Guid.NewGuid(), CajeroId, null, declaracion),
            CancellationToken.None);

        comprobante.Monto.Should().Be(5000.01m);
        cuentas.SaldoDe(CuentaDemo).Should().Be(6000.01m);
        repo.Operaciones.Single().DeclaracionFondos.Should().Contain("Venta de veh");
    }

    [Fact]
    public async Task Consulta_de_operaciones_filtra_por_cajero_y_enmascara_cuenta()
    {
        var (repo, _, _, depositoHandler, _, _) = CrearEscenario();
        await depositoHandler.Handle(
            new RegistrarDepositoComando(
                SesionId,
                CuentaDemo,
                75.00m,
                Guid.NewGuid(),
                CajeroId,
                null,
                null),
            CancellationToken.None);

        var handler = new ConsultarOperacionesHandler(repo);
        var propias = await handler.Handle(
            new ConsultarOperacionesConsulta(null, null, null, null, 1, 20, CajeroId),
            CancellationToken.None);
        var ajenas = await handler.Handle(
            new ConsultarOperacionesConsulta(null, null, null, null, 1, 20, SupervisorId),
            CancellationToken.None);

        propias.Datos.Should().ContainSingle()
            .Which.NumeroCuenta.Should().Be("******0001");
        propias.Datos.Single().NumeroCuenta.Should().NotContain(CedulaDemo);
        ajenas.Total.Should().Be(0);
    }

    [Fact]
    public async Task Cajero_no_puede_consultar_comprobante_ajeno()
    {
        var (repo, _, _, depositoHandler, _, _) = CrearEscenario();
        var comprobante = await depositoHandler.Handle(
            new RegistrarDepositoComando(
                SesionId,
                CuentaDemo,
                75.00m,
                Guid.NewGuid(),
                CajeroId,
                null,
                null),
            CancellationToken.None);
        var handler = new ConsultarComprobanteHandler(repo);

        var accion = () => handler.Handle(
            new ConsultarComprobanteConsulta(comprobante.OperacionId, SupervisorId, false),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
    }

    [Fact]
    public void Monto_con_mas_de_dos_decimales_es_rechazado_en_dominio_y_validador()
    {
        var accionDominio = () => CalculadorSaldoGaveta.ValidarMonto(10.123m);
        accionDominio.Should().Throw<ExcepcionDominio>();

        var resultadoValidador = new RegistrarDepositoValidador().Validate(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 10.123m, Guid.NewGuid(), CajeroId, null, null));
        resultadoValidador.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Retiro_con_cedula_que_no_corresponde_al_titular_lanza_excepcion_dominio()
    {
        var (_, cuentas, _, _, retiroHandler, _) = CrearEscenario();

        var accion = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 100.00m, "3000000087", Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*titular*");
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Deposito_de_5000_00_exacto_procede_sin_declaracion_uafe()
    {
        var (_, cuentas, _, depositoHandler, _, _) = CrearEscenario(saldoInicialGaveta: 500.00m, saldoCuenta: 1000.00m);

        var comprobante = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 5000.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        comprobante.Monto.Should().Be(5000.00m);
        cuentas.SaldoDe(CuentaDemo).Should().Be(6000.00m);
    }

    [Fact]
    public async Task Retiro_con_saldo_insuficiente_en_cuenta_lanza_excepcion_dominio_y_no_debita()
    {
        var (_, cuentas, _, _, retiroHandler, _) = CrearEscenario(saldoInicialGaveta: 3000.00m, saldoCuenta: 300.00m);

        var accion = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 500.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*Saldo insuficiente*");
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Operacion_en_sesion_de_otro_cajero_lanza_403()
    {
        var (_, cuentas, _, depositoHandler, retiroHandler, _) = CrearEscenario();
        var otroCajero = Guid.NewGuid();

        var accionDeposito = () => depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), otroCajero, null, null),
            CancellationToken.None);
        var accionRetiro = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 100.00m, CedulaDemo, Guid.NewGuid(), otroCajero, null, null),
            CancellationToken.None);

        await accionDeposito.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        await accionRetiro.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Retiro_con_autorizacion_de_otra_cuenta_o_monto_lanza_403()
    {
        var (_, cuentas, _, _, retiroHandler, autorizarHandler) = CrearEscenario(saldoInicialGaveta: 5000.00m, saldoCuenta: 5000.00m);

        var autorizacion = await autorizarHandler.Handle(
            new AutorizarRetiroComando(SesionId, CuentaDemo, 2000.00m, SupervisorId),
            CancellationToken.None);

        var accionMontoDistinto = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 2500.00m, CedulaDemo, Guid.NewGuid(), CajeroId, autorizacion.AutorizacionId, null),
            CancellationToken.None);

        await accionMontoDistinto.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        cuentas.LlamadasMovimiento.Should().Be(0);
    }

    [Fact]
    public async Task Operacion_con_sesion_o_cuenta_inexistente_lanza_404()
    {
        var (_, _, _, depositoHandler, retiroHandler, _) = CrearEscenario();

        var sesionInexistente = () => depositoHandler.Handle(
            new RegistrarDepositoComando(Guid.NewGuid(), CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var cuentaInexistente = () => retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, "2299999999", 100.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);

        await sesionInexistente.Should().ThrowAsync<ExcepcionNoEncontrado>();
        await cuentaInexistente.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    [Fact]
    public void CoincideCon_reconoce_jsonb_normalizado_con_claves_reordenadas()
    {
        var ahora = DateTimeOffset.UtcNow;
        var clave = Guid.NewGuid();
        var operacion = OperacionVentanilla.RegistrarDeposito(
            SesionId,
            CuentaDemo,
            5500.00m,
            clave,
            CajeroId,
            "Depósito UAFE",
            "DEP-20261217-ABCD1234",
            """{"observacion": "Respaldo", "origenFondos": "Ahorros", "actividadEconomica": "Comercio"}""",
            ahora);

        var coincide = operacion.CoincideCon(
            TipoOperacionVentanilla.Deposito,
            SesionId,
            CuentaDemo,
            5500.00m,
            "Depósito UAFE",
            null,
            """{"origenFondos":"Ahorros","actividadEconomica":"Comercio","observacion":"Respaldo"}""");

        coincide.Should().BeTrue();
    }

    [Fact]
    public async Task Reverso_de_deposito_registra_retiro_y_restablece_saldos_sin_alterar_original()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) =
            CrearEscenario(saldoInicialGaveta: 1000.00m, saldoCuenta: 1000.00m);
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 500.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var eventos = new EventosEnMemoria();
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj, eventos);

        var comprobante = await reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Depósito ingresado por error", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        comprobante.Tipo.Should().Be(TipoOperacionVentanilla.Retiro);
        cuentas.SaldoDe(CuentaDemo).Should().Be(1000.00m);
        CalculadorSaldoGaveta.Calcular(1000.00m, repo.Operaciones).Should().Be(1000.00m);
        repo.Operaciones.Should().HaveCount(2);
        repo.Operaciones[0].OperacionReversadaId.Should().BeNull();
        repo.Operaciones[1].OperacionReversadaId.Should().Be(original.OperacionId);
        repo.Operaciones[1].MotivoReverso.Should().Be("Depósito ingresado por error");
        eventos.Eventos.Should().ContainSingle()
            .Which.RoutingKey.Should().Be("cajeros.operacion.reversada");
    }

    [Fact]
    public async Task Reverso_de_retiro_registra_deposito_y_restablece_saldos()
    {
        var (repo, cuentas, reloj, _, retiroHandler, _) =
            CrearEscenario(saldoInicialGaveta: 1000.00m, saldoCuenta: 1500.00m);
        var original = await retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 300.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);

        var comprobante = await reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Retiro confirmado por error", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        comprobante.Tipo.Should().Be(TipoOperacionVentanilla.Deposito);
        cuentas.SaldoDe(CuentaDemo).Should().Be(1500.00m);
        CalculadorSaldoGaveta.Calcular(1000.00m, repo.Operaciones).Should().Be(1000.00m);
        repo.Operaciones.Should().HaveCount(2);
    }

    [Fact]
    public async Task Operacion_ya_reversada_responde_conflicto_409()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) = CrearEscenario();
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);
        await reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Corrección", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        var accion = () => reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Segunda corrección", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repo.Operaciones.Should().HaveCount(2);
    }

    [Fact]
    public async Task No_se_puede_reversar_un_reverso()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) = CrearEscenario();
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);
        var reverso = await reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Corrección", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        var accion = () => reversar.Handle(
            new ReversarOperacionComando(reverso.OperacionId, "Reverso de reverso", Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*ya es un reverso*");
        repo.Operaciones.Should().HaveCount(2);
    }

    [Fact]
    public async Task No_se_reversa_con_sesion_cerrada()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) = CrearEscenario();
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        repo.AgregarSesion(new SesionCajaOperacion(SesionId, CajeroId, 5000.00m, "CERRADA"));
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);

        var accion = () => reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Caja cerrada", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*ABIERTA*");
        cuentas.MovimientosAplicados.Should().Be(1);
    }

    [Fact]
    public async Task Cajero_original_no_puede_autorizar_su_propio_reverso()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) = CrearEscenario();
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);

        var accion = () => reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Autorreverso", Guid.NewGuid(), CajeroId),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionAutorizacionRequerida>();
        cuentas.MovimientosAplicados.Should().Be(1);
    }

    [Fact]
    public async Task Deposito_no_se_reversa_si_la_cuenta_ya_no_tiene_saldo_suficiente()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) = CrearEscenario(saldoCuenta: 100.00m);
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 80.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        cuentas.RegistrarCuenta(new CuentaConsultadaDto(
            CuentaDemo,
            "ACTIVA",
            "AHORROS",
            20.00m,
            "Socio Demo Uno Prueba Uno",
            CedulaDemo));
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);

        var accion = () => reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "No hay saldo", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*Saldo insuficiente*");
        cuentas.MovimientosAplicados.Should().Be(1);
        repo.Operaciones.Should().ContainSingle();
    }

    [Fact]
    public async Task Deposito_no_se_reversa_si_la_gaveta_no_tiene_efectivo_suficiente()
    {
        var (repo, cuentas, reloj, depositoHandler, retiroHandler, _) =
            CrearEscenario(saldoInicialGaveta: 1000.00m, saldoCuenta: 5000.00m);
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 500.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        await retiroHandler.Handle(
            new RegistrarRetiroComando(SesionId, CuentaDemo, 1200.00m, CedulaDemo, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);

        var accion = () => reversar.Handle(
            new ReversarOperacionComando(original.OperacionId, "Efectivo insuficiente", Guid.NewGuid(), SupervisorId),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("*gaveta*");
        cuentas.MovimientosAplicados.Should().Be(2);
        repo.Operaciones.Should().HaveCount(2);
    }

    [Fact]
    public async Task Reintento_del_reverso_con_misma_clave_devuelve_el_mismo_comprobante()
    {
        var (repo, cuentas, reloj, depositoHandler, _, _) = CrearEscenario();
        var original = await depositoHandler.Handle(
            new RegistrarDepositoComando(SesionId, CuentaDemo, 100.00m, Guid.NewGuid(), CajeroId, null, null),
            CancellationToken.None);
        var reversar = new ReversarOperacionHandler(repo, cuentas, reloj);
        var comando = new ReversarOperacionComando(original.OperacionId, "Reintento seguro", Guid.NewGuid(), SupervisorId);

        var primero = await reversar.Handle(comando, CancellationToken.None);
        var segundo = await reversar.Handle(comando, CancellationToken.None);

        segundo.OperacionId.Should().Be(primero.OperacionId);
        repo.Operaciones.Should().HaveCount(2);
        cuentas.MovimientosAplicados.Should().Be(2);
    }

    private sealed class EventosEnMemoria : IPublicadorEventos
    {
        public List<(Guid EventoId, string RoutingKey, Guid UsuarioId)> Eventos { get; } = [];

        public void Encolar(Guid eventoId, string routingKey, object datos, Guid usuarioId, DateTimeOffset ocurridoEn) =>
            Eventos.Add((eventoId, routingKey, usuarioId));
    }
}
