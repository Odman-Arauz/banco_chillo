using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Transacciones.Application.Transferencias;
using BancoChillo.Transacciones.Application.Transferencias.Comandos;
using BancoChillo.Transacciones.Application.Transferencias.Consultas;
using BancoChillo.Transacciones.Domain.Entities;
using BancoChillo.Transacciones.Domain.Enums;
using BancoChillo.Transacciones.Domain.Repositories;
using FluentAssertions;

namespace BancoChillo.Transacciones.Tests.Transferencias;

public sealed class RealizarTransferenciaTests
{
    [Fact]
    public async Task RealizarTransferencia_InternaCompleta_GuardaOutbox()
    {
        var usuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(usuarioId);
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);

        var resultado = await handler.Handle(Comando(usuarioId), CancellationToken.None);

        resultado.CodigoHttp.Should().Be(201);
        resultado.Respuesta.Estado.Should().Be("COMPLETADA");
        repositorio.Transferencias.Should().ContainSingle();
        repositorio.Claves.Should().ContainSingle();
        repositorio.Eventos.Should().ContainSingle();
        cliente.VecesTransferido.Should().Be(1);
        repositorio.Eventos[0].Tipo.Should().Be("transacciones.transferencia.completada");
        repositorio.Eventos[0].Datos.Should().Contain("******0001");
        repositorio.Eventos[0].Datos.Should().Contain("******0003");
        repositorio.Eventos[0].Datos.Should().NotContain("2200000001");
        repositorio.Eventos[0].Datos.Should().NotContain("2200000003");
    }

    [Fact]
    public async Task RealizarTransferencia_MismaClaveYMismosDatos_DevuelveRespuestaOriginal()
    {
        var usuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(usuarioId);
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);
        var comando = Comando(usuarioId);

        var primero = await handler.Handle(comando, CancellationToken.None);
        var segundo = await handler.Handle(comando, CancellationToken.None);

        segundo.Should().BeEquivalentTo(primero);
        repositorio.Transferencias.Should().ContainSingle();
        repositorio.Eventos.Should().ContainSingle();
        cliente.VecesTransferido.Should().Be(1);
    }

    [Fact]
    public async Task RealizarTransferencia_MismaClaveYDatosDistintos_Conflicto()
    {
        var usuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(usuarioId);
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);
        var comando = Comando(usuarioId);
        await handler.Handle(comando, CancellationToken.None);

        var accion = () => handler.Handle(comando with { Monto = 101m }, CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionConflicto>();
        repositorio.Transferencias.Should().ContainSingle();
        cliente.VecesTransferido.Should().Be(1);
    }

    [Fact]
    public async Task RealizarTransferencia_CuentaOrigenAjena_ProhibidoSinPersistencia()
    {
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(Guid.NewGuid());
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);

        var accion = () => handler.Handle(Comando(Guid.NewGuid()), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionUsuarioSinPermiso>();
        repositorio.Transferencias.Should().BeEmpty();
        repositorio.Claves.Should().BeEmpty();
        repositorio.Eventos.Should().BeEmpty();
        cliente.VecesTransferido.Should().Be(0);
    }

    [Fact]
    public async Task RealizarTransferencia_SaldoInsuficiente_PersisteRechazoSinEvento()
    {
        var usuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(usuarioId)
        {
            Resultado = new ResultadoTransferenciaCuentas(
                null, null, null, null, null, null, false, true, "Saldo insuficiente."),
        };
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);

        var resultado = await handler.Handle(Comando(usuarioId), CancellationToken.None);

        resultado.CodigoHttp.Should().Be(422);
        resultado.Respuesta.Estado.Should().Be("RECHAZADA");
        resultado.Respuesta.MotivoRechazo.Should().Be("Saldo insuficiente.");
        repositorio.Transferencias.Should().ContainSingle();
        repositorio.Claves.Should().ContainSingle();
        repositorio.Eventos.Should().BeEmpty();
    }

    [Fact]
    public async Task RealizarTransferencia_CuentasNoDisponible_503SinPersistencia()
    {
        var usuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(usuarioId)
        {
            FallarTransferencia = true,
        };
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);

        var accion = () => handler.Handle(Comando(usuarioId), CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionServicioNoDisponible>();
        repositorio.Transferencias.Should().BeEmpty();
        repositorio.Claves.Should().BeEmpty();
        repositorio.Eventos.Should().BeEmpty();
    }

    [Fact]
    public async Task RealizarTransferencia_Interbancaria_DevuelveReglaProximamente()
    {
        var usuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var cliente = new ClienteCuentasEnMemoria(usuarioId);
        var handler = new RealizarTransferenciaHandler(repositorio, cliente);

        var accion = () => handler.Handle(
            Comando(usuarioId) with { Tipo = "INTERBANCARIA" },
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionDominio>()
            .WithMessage("Disponible próximamente.");
        cliente.VecesTransferido.Should().Be(0);
        repositorio.Transferencias.Should().BeEmpty();
    }

    [Fact]
    public void Transferencia_Validador_RechazaCuentasIguales()
    {
        var comando = Comando(Guid.NewGuid()) with { CuentaDestino = "2200000001" };
        var validador = new RealizarTransferenciaValidador();

        var resultado = validador.Validate(comando);

        resultado.IsValid.Should().BeFalse();
        resultado.Errors.Should().Contain(x => x.PropertyName == nameof(comando.CuentaDestino));
    }

    [Fact]
    public async Task ListarTransferencias_SoloDevuelveLasDelUsuarioYRespetaPagina()
    {
        var usuarioId = Guid.NewGuid();
        var otroUsuarioId = Guid.NewGuid();
        var repositorio = new TransferenciaRepositorioEnMemoria();
        repositorio.AgregarDirecto(NuevaTransferencia(usuarioId, 10m));
        repositorio.AgregarDirecto(NuevaTransferencia(usuarioId, 20m));
        repositorio.AgregarDirecto(NuevaTransferencia(otroUsuarioId, 30m));
        var handler = new ListarTransferenciasHandler(repositorio);

        var resultado = await handler.Handle(
            new ListarTransferenciasConsulta(usuarioId, 2, 1),
            CancellationToken.None);

        resultado.Total.Should().Be(2);
        resultado.Datos.Should().ContainSingle();
        resultado.Datos[0].Monto.Should().Be(10m);
    }

    [Fact]
    public async Task ObtenerTransferencia_DeOtroUsuario_Devuelve404()
    {
        var repositorio = new TransferenciaRepositorioEnMemoria();
        var transferencia = NuevaTransferencia(Guid.NewGuid(), 25m);
        repositorio.AgregarDirecto(transferencia);
        var handler = new ObtenerTransferenciaHandler(repositorio);

        var accion = () => handler.Handle(
            new ObtenerTransferenciaConsulta(transferencia.Id, Guid.NewGuid(), false),
            CancellationToken.None);

        await accion.Should().ThrowAsync<ExcepcionNoEncontrado>();
    }

    private static RealizarTransferenciaComando Comando(Guid usuarioId) =>
        new(
            Guid.Parse("d2c3b4a5-0000-4000-8000-000000000001"),
            "2200000001",
            "2200000003",
            "INTERNA",
            100m,
            "Transferencia de prueba",
            usuarioId,
            Guid.Parse("d2c3b4a5-0000-4000-8000-000000000002"),
            null);

    private static Transferencia NuevaTransferencia(Guid usuarioId, decimal monto) =>
        Transferencia.Crear(
            Guid.NewGuid(),
            "2200000001",
            "2200000003",
            "INTERNA",
            monto,
            "Prueba",
            EstadoTransferencia.Completada,
            null,
            usuarioId,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).AddSeconds((double)monto));

    private sealed class TransferenciaRepositorioEnMemoria : ITransferenciaRepositorio
    {
        private readonly Dictionary<Guid, ClaveIdempotencia> _claves = [];
        public List<Transferencia> Transferencias { get; } = [];
        public List<EventoOutbox> Eventos { get; } = [];
        public IReadOnlyCollection<ClaveIdempotencia> Claves => _claves.Values;

        public Task<ClaveIdempotencia?> ObtenerClaveAsync(Guid clave, CancellationToken ct) =>
            Task.FromResult(_claves.GetValueOrDefault(clave));

        public Task<bool> GuardarResultadoAsync(
            Transferencia transferencia,
            ClaveIdempotencia clave,
            EventoOutbox? evento,
            CancellationToken ct)
        {
            if (_claves.ContainsKey(clave.Clave))
            {
                return Task.FromResult(false);
            }

            Transferencias.Add(transferencia);
            _claves.Add(clave.Clave, clave);
            if (evento is not null)
            {
                Eventos.Add(evento);
            }

            return Task.FromResult(true);
        }

        public Task<IReadOnlyList<Transferencia>> ListarPropiasAsync(
            Guid usuarioId,
            int pagina,
            int tamanio,
            CancellationToken ct)
        {
            IReadOnlyList<Transferencia> resultado = Transferencias
                .Where(x => x.SolicitadoPor == usuarioId)
                .OrderByDescending(x => x.FechaCreacion)
                .ThenByDescending(x => x.Id)
                .Skip((pagina - 1) * tamanio)
                .Take(tamanio)
                .ToList();
            return Task.FromResult(resultado);
        }

        public Task<int> ContarPropiasAsync(Guid usuarioId, CancellationToken ct) =>
            Task.FromResult(Transferencias.Count(x => x.SolicitadoPor == usuarioId));

        public Task<Transferencia?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Transferencias.FirstOrDefault(x => x.Id == id));

        public void AgregarDirecto(Transferencia transferencia) => Transferencias.Add(transferencia);
    }

    private sealed class ClienteCuentasEnMemoria(Guid usuarioId) : IClienteCuentas
    {
        public int VecesTransferido { get; private set; }
        public bool FallarTransferencia { get; init; }
        public ResultadoTransferenciaCuentas Resultado { get; init; } =
            new(
                Guid.NewGuid(),
                1150.50m,
                Guid.NewGuid(),
                975.25m,
                usuarioId,
                Guid.NewGuid(),
                false,
                false,
                null);

        public Task<CuentaRemotaDto> ObtenerCuentaAsync(
            string numero,
            Guid correlacionId,
            CancellationToken ct) =>
            Task.FromResult(new CuentaRemotaDto(numero, usuarioId));

        public Task<ResultadoTransferenciaCuentas> TransferirInternamenteAsync(
            SolicitudTransferenciaInternaCuentas solicitud,
            Guid correlacionId,
            CancellationToken ct)
        {
            VecesTransferido++;
            if (FallarTransferencia)
            {
                throw new ExcepcionServicioNoDisponible("Cuentas no disponible.");
            }

            return Task.FromResult(Resultado);
        }
    }
}
