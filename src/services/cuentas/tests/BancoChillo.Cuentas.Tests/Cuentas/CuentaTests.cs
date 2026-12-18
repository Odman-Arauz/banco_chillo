using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cuentas.Application.Cuentas.Comandos;
using BancoChillo.Cuentas.Domain.Cuentas;
using FluentAssertions;

namespace BancoChillo.Cuentas.Tests.Cuentas;

public sealed class CuentaTests
{
    [Fact]
    public void Abrir_CreaCuentaActivaConSaldosEnCero()
    {
        var cuenta = NuevaCuenta();

        cuenta.Estado.Should().Be(EstadoCuenta.Activa);
        cuenta.SaldoDisponible.Should().Be(0m);
        cuenta.SaldoContable.Should().Be(0m);
        cuenta.Version.Should().Be(1);
    }

    [Fact]
    public void Acreditar_ActualizaAmbosSaldosEIncrementaVersion()
    {
        var cuenta = NuevaCuenta();

        cuenta.Acreditar(125.50m);

        cuenta.SaldoDisponible.Should().Be(125.50m);
        cuenta.SaldoContable.Should().Be(125.50m);
        cuenta.Version.Should().Be(2);
    }

    [Fact]
    public void Debitar_RestaAmbosSaldosEIncrementaVersion()
    {
        var cuenta = NuevaCuenta();
        cuenta.Acreditar(200m);

        cuenta.Debitar(75.25m);

        cuenta.SaldoDisponible.Should().Be(124.75m);
        cuenta.SaldoContable.Should().Be(124.75m);
        cuenta.Version.Should().Be(3);
    }

    [Fact]
    public void Debitar_ConSaldoInsuficiente_LanzaExcepcionDominio()
    {
        var cuenta = NuevaCuenta();
        cuenta.Acreditar(50m);

        var accion = () => cuenta.Debitar(50.01m);

        accion.Should().Throw<ExcepcionDominio>().WithMessage("Saldo insuficiente.");
    }

    [Theory]
    [InlineData(EstadoCuenta.Bloqueada)]
    [InlineData(EstadoCuenta.Cerrada)]
    public void Acreditar_CuentaNoActiva_LanzaExcepcionDominio(string estado)
    {
        var cuenta = NuevaCuenta();
        typeof(Cuenta).GetProperty(nameof(Cuenta.Estado))!.SetValue(cuenta, estado);

        var accion = () => cuenta.Acreditar(1m);

        accion.Should().Throw<ExcepcionDominio>().WithMessage("La cuenta no está activa.");
    }

    [Fact]
    public void Debitar_ConMontoCero_LanzaExcepcionDominio()
    {
        var cuenta = NuevaCuenta();

        var accion = () => cuenta.Debitar(0m);

        accion.Should().Throw<ExcepcionDominio>()
            .WithMessage("El monto debe ser positivo y tener como máximo dos decimales.");
    }

    [Fact]
    public void Acreditar_ConMontoNegativo_LanzaExcepcionDominio()
    {
        var cuenta = NuevaCuenta();

        var accion = () => cuenta.Acreditar(-1m);

        accion.Should().Throw<ExcepcionDominio>()
            .WithMessage("El monto debe ser positivo y tener como máximo dos decimales.");
    }

    [Fact]
    public void Acreditar_ConMasDeDosDecimales_LanzaExcepcionDominio()
    {
        var cuenta = NuevaCuenta();

        var accion = () => cuenta.Acreditar(10.001m);

        accion.Should().Throw<ExcepcionDominio>()
            .WithMessage("El monto debe ser positivo y tener como máximo dos decimales.");
    }

    [Fact]
    public void Acreditar_ConTresDecimalesIncluyendoCeroFinal_LanzaExcepcionDominio()
    {
        var cuenta = NuevaCuenta();

        var accion = () => cuenta.Acreditar(10.230m);

        accion.Should().Throw<ExcepcionDominio>()
            .WithMessage("El monto debe ser positivo y tener como máximo dos decimales.");
    }

    [Fact]
    public async Task RegistrarMovimiento_ReintentoIdentico_DevuelveElMovimientoOriginal()
    {
        var repositorio = new CuentaRepositorioEnMemoria(NuevaCuenta());
        var handler = new RegistrarMovimientoHandler(repositorio);
        var comando = new RegistrarMovimientoComando(
            "2200000100", TipoMovimiento.Credito, 100m, "Depósito de prueba",
            OrigenMovimiento.Ventanilla, Guid.NewGuid());

        var primero = await handler.Handle(comando, CancellationToken.None);
        var segundo = await handler.Handle(comando, CancellationToken.None);

        segundo.MovimientoId.Should().Be(primero.MovimientoId);
        segundo.SaldoResultante.Should().Be(100m);
        segundo.EsRepetido.Should().BeTrue();
        repositorio.Movimientos.Should().ContainSingle();
        repositorio.Cuenta.SaldoDisponible.Should().Be(100m);
    }

    [Fact]
    public async Task RegistrarMovimiento_MismoIdConMontoDistinto_LanzaConflicto()
    {
        var repositorio = new CuentaRepositorioEnMemoria(NuevaCuenta());
        var handler = new RegistrarMovimientoHandler(repositorio);
        var idOperacion = Guid.NewGuid();
        await handler.Handle(
            new RegistrarMovimientoComando(
                "2200000100", TipoMovimiento.Credito, 100m, "Depósito de prueba",
                OrigenMovimiento.Ventanilla, idOperacion),
            CancellationToken.None);

        var accion = () => handler.Handle(
            new RegistrarMovimientoComando(
                "2200000100", TipoMovimiento.Credito, 101m, "Depósito de prueba",
                OrigenMovimiento.Ventanilla, idOperacion),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repositorio.Movimientos.Should().ContainSingle();
        repositorio.Cuenta.SaldoDisponible.Should().Be(100m);
    }

    [Fact]
    public async Task RegistrarTransferenciaInterna_DebitaYAcreditaEnUnaOperacion()
    {
        var origen = NuevaCuenta("2200000100");
        origen.Acreditar(200m);
        var destino = NuevaCuenta("2200000101");
        var repositorio = new CuentaRepositorioEnMemoria(origen, destino);
        var handler = new RegistrarTransferenciaInternaHandler(repositorio);

        var resultado = await handler.Handle(
            new RegistrarTransferenciaInternaComando(
                origen.Numero, destino.Numero, 75.25m, Guid.NewGuid()),
            CancellationToken.None);

        origen.SaldoDisponible.Should().Be(124.75m);
        destino.SaldoDisponible.Should().Be(75.25m);
        resultado.SaldoOrigen.Should().Be(124.75m);
        resultado.SaldoDestino.Should().Be(75.25m);
        resultado.EsRepetido.Should().BeFalse();
        repositorio.Movimientos.Should().HaveCount(2);
        repositorio.Movimientos.Select(x => x.Tipo).Should()
            .BeEquivalentTo(TipoMovimiento.Debito, TipoMovimiento.Credito);
        repositorio.Movimientos.Select(x => x.IdOperacionOrigen).Distinct().Should().ContainSingle();
    }

    [Fact]
    public async Task RegistrarTransferenciaInterna_ReintentoDevuelveLosMismosMovimientos()
    {
        var origen = NuevaCuenta("2200000100");
        origen.Acreditar(200m);
        var destino = NuevaCuenta("2200000101");
        var repositorio = new CuentaRepositorioEnMemoria(origen, destino);
        var handler = new RegistrarTransferenciaInternaHandler(repositorio);
        var comando = new RegistrarTransferenciaInternaComando(
            origen.Numero, destino.Numero, 75m, Guid.NewGuid());

        var primero = await handler.Handle(comando, CancellationToken.None);
        var segundo = await handler.Handle(comando, CancellationToken.None);

        segundo.MovimientoDebitoId.Should().Be(primero.MovimientoDebitoId);
        segundo.MovimientoCreditoId.Should().Be(primero.MovimientoCreditoId);
        segundo.EsRepetido.Should().BeTrue();
        origen.SaldoDisponible.Should().Be(125m);
        destino.SaldoDisponible.Should().Be(75m);
        repositorio.Movimientos.Should().HaveCount(2);
    }

    [Fact]
    public async Task RegistrarTransferenciaInterna_SaldoInsuficiente_NoGuardaMovimientos()
    {
        var origen = NuevaCuenta("2200000100");
        origen.Acreditar(50m);
        var destino = NuevaCuenta("2200000101");
        var repositorio = new CuentaRepositorioEnMemoria(origen, destino);
        var handler = new RegistrarTransferenciaInternaHandler(repositorio);

        var accion = () => handler.Handle(
            new RegistrarTransferenciaInternaComando(
                origen.Numero, destino.Numero, 100m, Guid.NewGuid()),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>().WithMessage("Saldo insuficiente.");
        origen.SaldoDisponible.Should().Be(50m);
        destino.SaldoDisponible.Should().Be(0m);
        repositorio.Movimientos.Should().BeEmpty();
    }

    [Fact]
    public async Task RegistrarTransferenciaInterna_MismoIdConMontoDistinto_LanzaConflicto()
    {
        var origen = NuevaCuenta("2200000100");
        origen.Acreditar(200m);
        var destino = NuevaCuenta("2200000101");
        var repositorio = new CuentaRepositorioEnMemoria(origen, destino);
        var handler = new RegistrarTransferenciaInternaHandler(repositorio);
        var idOperacion = Guid.NewGuid();
        await handler.Handle(
            new RegistrarTransferenciaInternaComando(
                origen.Numero, destino.Numero, 75m, idOperacion),
            CancellationToken.None);

        var accion = () => handler.Handle(
            new RegistrarTransferenciaInternaComando(
                origen.Numero, destino.Numero, 76m, idOperacion),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repositorio.Movimientos.Should().HaveCount(2);
        origen.SaldoDisponible.Should().Be(125m);
        destino.SaldoDisponible.Should().Be(75m);
    }

    private static Cuenta NuevaCuenta() =>
        NuevaCuenta("2200000100");

    private static Cuenta NuevaCuenta(string numero) =>
        Cuenta.Abrir(Guid.NewGuid(), 1, numero, DateTimeOffset.UtcNow);

    private sealed class CuentaRepositorioEnMemoria : ICuentaRepositorio
    {
        private readonly List<Movimiento> _pendientes = [];
        private readonly List<Cuenta> _cuentas;

        public CuentaRepositorioEnMemoria(params Cuenta[] cuentas) => _cuentas = [.. cuentas];

        public Cuenta Cuenta => _cuentas[0];
        public List<Movimiento> Movimientos { get; } = [];

        public Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Cuenta>>([]);

        public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
            Task.FromResult(_cuentas.FirstOrDefault(x => x.Numero == numero));

        public Task<Cuenta?> ObtenerParaMovimientoAsync(string numero, CancellationToken ct) =>
            ObtenerPorNumeroAsync(numero, ct);

        public Task<Cuenta?> ObtenerDetallePorNumeroAsync(string numero, CancellationToken ct) =>
            ObtenerPorNumeroAsync(numero, ct);

        public Task<TipoCuenta?> ObtenerTipoCuentaAsync(int id, CancellationToken ct) =>
            Task.FromResult<TipoCuenta?>(null);

        public Task<string> ObtenerSiguienteNumeroAsync(CancellationToken ct) =>
            Task.FromResult("2200000101");

        public Task<Movimiento?> ObtenerMovimientoPorOperacionAsync(
            Guid cuentaId,
            Guid idOperacionOrigen,
            string tipo,
            CancellationToken ct) =>
            Task.FromResult(Movimientos.FirstOrDefault(x =>
                x.CuentaId == cuentaId &&
                x.IdOperacionOrigen == idOperacionOrigen &&
                x.Tipo == tipo));

        public Task<IReadOnlyList<Movimiento>> ListarMovimientosAsync(
            Guid cuentaId,
            DateTimeOffset? desde,
            DateTimeOffset? hasta,
            string? tipo,
            int pagina,
            int tamanio,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Movimiento>>(
                Movimientos.Where(x => x.CuentaId == cuentaId)
                    .OrderByDescending(x => x.CreadoEn)
                    .Skip((pagina - 1) * tamanio)
                    .Take(tamanio)
                    .ToList());

        public Task<int> ContarMovimientosAsync(
            Guid cuentaId,
            DateTimeOffset? desde,
            DateTimeOffset? hasta,
            string? tipo,
            CancellationToken ct) =>
            Task.FromResult(Movimientos.Count(x => x.CuentaId == cuentaId));

        public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
            Task.FromResult(false);

        public void Agregar(Cuenta nuevaCuenta)
        {
        }

        public void Agregar(Movimiento movimiento) => _pendientes.Add(movimiento);

        public Task GuardarCambiosAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<ResultadoGuardadoMovimiento> GuardarMovimientoAsync(CancellationToken ct)
        {
            Movimientos.AddRange(_pendientes);
            _pendientes.Clear();
            return Task.FromResult(ResultadoGuardadoMovimiento.Guardado);
        }

        public Task<T> EjecutarConBloqueoAsync<T>(string numero, Func<Task<T>> operacion, CancellationToken ct) =>
            operacion();

        public Task<T> EjecutarConBloqueoAsync<T>(
            string numeroOrigen,
            string numeroDestino,
            Func<Task<T>> operacion,
            CancellationToken ct) =>
            operacion();
    }
}
