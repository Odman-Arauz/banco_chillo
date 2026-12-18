using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cuentas.Domain.Cuentas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas.Comandos;

public sealed record RegistrarTransferenciaInternaComando(
    string NumeroOrigen,
    string NumeroDestino,
    decimal Monto,
    Guid IdOperacionOrigen) : IRequest<ResultadoTransferenciaInternaDto>;

public sealed class RegistrarTransferenciaInternaValidador
    : AbstractValidator<RegistrarTransferenciaInternaComando>
{
    private const decimal MontoMaximo = 999999999999.99m;

    public RegistrarTransferenciaInternaValidador()
    {
        RuleFor(x => x.NumeroOrigen).NotEmpty().MaximumLength(20);
        RuleFor(x => x.NumeroDestino).NotEmpty().MaximumLength(20);
        RuleFor(x => x.NumeroDestino)
            .NotEqual(x => x.NumeroOrigen)
            .WithMessage("Las cuentas de origen y destino deben ser diferentes.");
        RuleFor(x => x.Monto)
            .Must(EsMontoValido)
            .WithMessage("El monto debe ser positivo y tener como máximo dos decimales.");
        RuleFor(x => x.IdOperacionOrigen).NotEmpty();
    }

    private static bool EsMontoValido(decimal monto)
    {
        var escala = (decimal.GetBits(monto)[3] >> 16) & 0xFF;
        return monto > 0m && monto <= MontoMaximo && escala <= 2;
    }
}

public sealed class RegistrarTransferenciaInternaHandler(ICuentaRepositorio cuentas)
    : IRequestHandler<RegistrarTransferenciaInternaComando, ResultadoTransferenciaInternaDto>
{
    private const int MaximoIntentos = 3;
    private const string ReferenciaTransferencia = "Transferencia interna";
    public async Task<ResultadoTransferenciaInternaDto> Handle(
        RegistrarTransferenciaInternaComando comando,
        CancellationToken ct)
    {
        if (string.Equals(comando.NumeroOrigen, comando.NumeroDestino, StringComparison.Ordinal))
        {
            throw new ExcepcionDominio("Las cuentas de origen y destino deben ser diferentes.");
        }

        for (var intento = 1; intento <= MaximoIntentos; intento++)
        {
            var resultadoIntento = await cuentas.EjecutarConBloqueoAsync(
                comando.NumeroOrigen,
                comando.NumeroDestino,
                () => RegistrarUnaVezAsync(comando, ct),
                ct);
            if (resultadoIntento.ResultadoGuardado is not (
                ResultadoGuardadoMovimiento.ConflictoConcurrencia or
                ResultadoGuardadoMovimiento.OperacionDuplicada))
            {
                return resultadoIntento.Resultado
                       ?? throw new InvalidOperationException("La transferencia no produjo un resultado.");
            }
        }

        throw new ExcepcionConflicto("Las cuentas tuvieron cambios concurrentes. Reintente la operación.");
    }

    private async Task<IntentoTransferenciaDto> RegistrarUnaVezAsync(
        RegistrarTransferenciaInternaComando comando,
        CancellationToken ct)
    {
        var origen = await cuentas.ObtenerParaMovimientoAsync(comando.NumeroOrigen, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", comando.NumeroOrigen);
        var destino = await cuentas.ObtenerParaMovimientoAsync(comando.NumeroDestino, ct)
                      ?? throw new ExcepcionNoEncontrado("Cuenta", comando.NumeroDestino);

        var debitoExistente = await cuentas.ObtenerMovimientoPorOperacionAsync(
            origen.Id, comando.IdOperacionOrigen, TipoMovimiento.Debito, ct);
        var creditoExistente = await cuentas.ObtenerMovimientoPorOperacionAsync(
            destino.Id, comando.IdOperacionOrigen, TipoMovimiento.Credito, ct);

        if (debitoExistente is not null || creditoExistente is not null)
        {
            if (debitoExistente is null ||
                creditoExistente is null ||
                debitoExistente.Monto != comando.Monto ||
                creditoExistente.Monto != comando.Monto)
            {
                throw new ExcepcionConflicto("El idOperacionOrigen ya fue usado para otra operación.");
            }

            return new IntentoTransferenciaDto(
                null,
                CrearResultado(debitoExistente, creditoExistente, origen, destino, true));
        }

        origen.Debitar(comando.Monto);
        destino.Acreditar(comando.Monto);

        var debito = Movimiento.Crear(
            origen.Id,
            TipoMovimiento.Debito,
            comando.Monto,
            origen.SaldoDisponible,
            ReferenciaTransferencia,
            OrigenMovimiento.Transferencia,
            comando.IdOperacionOrigen,
            DateTimeOffset.UtcNow);
        var credito = Movimiento.Crear(
            destino.Id,
            TipoMovimiento.Credito,
            comando.Monto,
            destino.SaldoDisponible,
            ReferenciaTransferencia,
            OrigenMovimiento.Transferencia,
            comando.IdOperacionOrigen,
            DateTimeOffset.UtcNow);

        cuentas.Agregar(debito);
        cuentas.Agregar(credito);
        var guardado = await cuentas.GuardarMovimientoAsync(ct);
        return guardado == ResultadoGuardadoMovimiento.Guardado
            ? new IntentoTransferenciaDto(
                guardado,
                CrearResultado(debito, credito, origen, destino, false))
            : new IntentoTransferenciaDto(guardado, null);
    }

    private static ResultadoTransferenciaInternaDto CrearResultado(
        Movimiento debito,
        Movimiento credito,
        Cuenta origen,
        Cuenta destino,
        bool esRepetido) =>
        new(
            debito.Id,
            debito.SaldoResultante,
            credito.Id,
            credito.SaldoResultante,
            origen.Socio?.UsuarioId,
            destino.Socio?.UsuarioId,
            esRepetido);

    private sealed record IntentoTransferenciaDto(
        ResultadoGuardadoMovimiento? ResultadoGuardado,
        ResultadoTransferenciaInternaDto? Resultado);
}

public sealed record ResultadoTransferenciaInternaDto(
    Guid MovimientoDebitoId,
    decimal SaldoOrigen,
    Guid MovimientoCreditoId,
    decimal SaldoDestino,
    Guid? SocioUsuarioIdOrigen,
    Guid? SocioUsuarioIdDestino,
    bool EsRepetido);
