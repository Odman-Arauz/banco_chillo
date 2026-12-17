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

    private static Cuenta NuevaCuenta() =>
        Cuenta.Abrir(Guid.NewGuid(), 1, "2200000100", DateTimeOffset.UtcNow);

    private sealed class CuentaRepositorioEnMemoria(Cuenta cuenta) : ICuentaRepositorio
    {
        private Movimiento? _pendiente;

        public Cuenta Cuenta { get; } = cuenta;
        public List<Movimiento> Movimientos { get; } = [];

        public Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Cuenta>>([]);

        public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
            Task.FromResult(numero == Cuenta.Numero ? Cuenta : null);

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

        public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
            Task.FromResult(false);

        public void Agregar(Cuenta nuevaCuenta)
        {
        }

        public void Agregar(Movimiento movimiento) => _pendiente = movimiento;

        public Task GuardarCambiosAsync(CancellationToken ct) => Task.CompletedTask;

        public Task<ResultadoGuardadoMovimiento> GuardarMovimientoAsync(CancellationToken ct)
        {
            Movimientos.Add(_pendiente!);
            _pendiente = null;
            return Task.FromResult(ResultadoGuardadoMovimiento.Guardado);
        }

        public Task<T> EjecutarConBloqueoAsync<T>(string numero, Func<Task<T>> operacion, CancellationToken ct) =>
            operacion();
    }
}
