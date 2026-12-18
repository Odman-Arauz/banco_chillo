using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cuentas.Domain.Cuentas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas.Comandos;

public sealed record RegistrarMovimientoComando(
    string Numero,
    string Tipo,
    decimal Monto,
    string Referencia,
    string Origen,
    Guid IdOperacionOrigen) : IRequest<ResultadoMovimientoDto>;

public sealed class RegistrarMovimientoValidador : AbstractValidator<RegistrarMovimientoComando>
{
    public RegistrarMovimientoValidador()
    {
        RuleFor(x => x.Numero).NotEmpty();
        RuleFor(x => x.Tipo)
            .Must(x => x is TipoMovimiento.Credito or TipoMovimiento.Debito)
            .WithMessage("El tipo debe ser CREDITO o DEBITO.");
        RuleFor(x => x.Referencia).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Origen)
            .Must(x => x is OrigenMovimiento.Ventanilla or OrigenMovimiento.Transferencia or OrigenMovimiento.Ajuste)
            .WithMessage("El origen del movimiento no es válido.");
        RuleFor(x => x.IdOperacionOrigen).NotEmpty();
    }
}

public sealed class RegistrarMovimientoHandler(ICuentaRepositorio cuentas)
    : IRequestHandler<RegistrarMovimientoComando, ResultadoMovimientoDto>
{
    private const int MaximoIntentos = 3;

    public async Task<ResultadoMovimientoDto> Handle(RegistrarMovimientoComando comando, CancellationToken ct)
    {
        for (var intento = 1; intento <= MaximoIntentos; intento++)
        {
            var resultadoIntento = await cuentas.EjecutarConBloqueoAsync(
                comando.Numero,
                () => RegistrarUnaVezAsync(comando, ct),
                ct);
            if (resultadoIntento.ResultadoGuardado == ResultadoGuardadoMovimiento.ConflictoConcurrencia ||
                resultadoIntento.ResultadoGuardado == ResultadoGuardadoMovimiento.OperacionDuplicada)
            {
                continue;
            }

            return resultadoIntento.Resultado
                   ?? throw new InvalidOperationException("El intento de movimiento no produjo un resultado.");
        }

        throw new ExcepcionConflicto("La cuenta tuvo cambios concurrentes. Reintente la operación.");
    }

    private async Task<IntentoMovimientoDto> RegistrarUnaVezAsync(
        RegistrarMovimientoComando comando,
        CancellationToken ct)
    {
        var cuenta = await cuentas.ObtenerParaMovimientoAsync(comando.Numero, ct)
                     ?? throw new ExcepcionNoEncontrado("Cuenta", comando.Numero);
        var existente = await cuentas.ObtenerMovimientoPorOperacionAsync(
            cuenta.Id, comando.IdOperacionOrigen, comando.Tipo, ct);
        if (existente is not null)
        {
            if (existente.Monto != comando.Monto)
            {
                throw new ExcepcionConflicto("El idOperacionOrigen ya fue usado con otro monto.");
            }

            return new IntentoMovimientoDto(
                null,
                new ResultadoMovimientoDto(existente.Id, existente.SaldoResultante, cuenta.Socio?.UsuarioId, true));
        }

        if (comando.Tipo == TipoMovimiento.Credito)
        {
            cuenta.Acreditar(comando.Monto);
        }
        else
        {
            cuenta.Debitar(comando.Monto);
        }

        var movimiento = Movimiento.Crear(
            cuenta.Id,
            comando.Tipo,
            comando.Monto,
            cuenta.SaldoDisponible,
            comando.Referencia,
            comando.Origen,
            comando.IdOperacionOrigen,
            DateTimeOffset.UtcNow);

        cuentas.Agregar(movimiento);
        var guardado = await cuentas.GuardarMovimientoAsync(ct);
        return guardado == ResultadoGuardadoMovimiento.Guardado
            ? new IntentoMovimientoDto(
                guardado,
                new ResultadoMovimientoDto(movimiento.Id, movimiento.SaldoResultante, cuenta.Socio?.UsuarioId, false))
            : new IntentoMovimientoDto(guardado, null);
    }

    private sealed record IntentoMovimientoDto(
        ResultadoGuardadoMovimiento? ResultadoGuardado,
        ResultadoMovimientoDto? Resultado);
}

public sealed record ResultadoMovimientoDto(
    Guid MovimientoId,
    decimal SaldoResultante,
    Guid? SocioUsuarioId,
    bool EsRepetido);
