using BancoChillo.Cuentas.Application.Cuentas.Comandos;
using BancoChillo.Cuentas.Domain.Cuentas;
using FluentAssertions;

namespace BancoChillo.Cuentas.Tests.Cuentas;

public sealed class RegistrarMovimientoCuentaTests
{
    [Fact]
    public async Task Handler_envia_solicitud_normalizada_y_devuelve_estado_de_reintento()
    {
        var idOperacion = Guid.NewGuid();
        var movimiento = MovimientoCuenta.Crear(
            Guid.NewGuid(),
            TipoMovimientoCuenta.Credito,
            20.50m,
            120.50m,
            "Depósito de prueba",
            OrigenMovimientoCuenta.Ventanilla,
            idOperacion);
        var repositorio = new RepositorioCuentasFalso
        {
            Resultado = new ResultadoMovimientoCuenta(movimiento, true),
        };
        var handler = new RegistrarMovimientoCuentaHandler(repositorio);

        var resultado = await handler.Handle(
            new RegistrarMovimientoCuentaComando(
                " 2200000001 ",
                TipoMovimientoCuenta.Credito,
                20.50m,
                " Depósito de prueba ",
                OrigenMovimientoCuenta.Ventanilla,
                idOperacion),
            CancellationToken.None);

        repositorio.Numero.Should().Be("2200000001");
        repositorio.Referencia.Should().Be("Depósito de prueba");
        resultado.EsReintento.Should().BeTrue();
        resultado.Movimiento.MovimientoId.Should().Be(movimiento.Id);
        resultado.Movimiento.SaldoResultante.Should().Be(120.50m);
    }

    [Fact]
    public void Validador_rechaza_tipo_monto_origen_y_clave_invalidos()
    {
        var validador = new RegistrarMovimientoCuentaValidador();
        var comando = new RegistrarMovimientoCuentaComando(
            "2200000001",
            "OTRO",
            10.001m,
            "Prueba",
            "OTRO",
            Guid.Empty);

        var errores = validador.Validate(comando).Errors;

        errores.Select(error => error.PropertyName)
            .Should()
            .Contain(["Tipo", "Monto", "Origen", "IdOperacionOrigen"]);
    }

    private sealed class RepositorioCuentasFalso : ICuentaRepositorio
    {
        public ResultadoMovimientoCuenta Resultado { get; init; } = null!;
        public string Numero { get; private set; } = string.Empty;
        public string Referencia { get; private set; } = string.Empty;

        public Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<ResultadoMovimientoCuenta> RegistrarMovimientoAsync(
            string numero,
            string tipo,
            decimal monto,
            string referencia,
            string origen,
            Guid idOperacionOrigen,
            CancellationToken ct)
        {
            Numero = numero;
            Referencia = referencia;
            return Task.FromResult(Resultado);
        }
    }
}
