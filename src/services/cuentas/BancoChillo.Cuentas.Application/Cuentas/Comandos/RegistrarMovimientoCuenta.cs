using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Cuentas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas.Comandos;

public sealed record RegistrarMovimientoCuentaComando(
    string Numero,
    string Tipo,
    decimal Monto,
    string Referencia,
    string Origen,
    Guid IdOperacionOrigen) : IRequest<ResultadoMovimientoCuentaDto>;

public sealed class RegistrarMovimientoCuentaValidador : AbstractValidator<RegistrarMovimientoCuentaComando>
{
    public RegistrarMovimientoCuentaValidador()
    {
        RuleFor(x => x.Numero)
            .NotEmpty()
            .Must(numero => !string.IsNullOrWhiteSpace(numero))
            .MaximumLength(20);
        RuleFor(x => x.Tipo).Must(tipo =>
                tipo is TipoMovimientoCuenta.Credito or TipoMovimientoCuenta.Debito)
            .WithMessage("El tipo de movimiento debe ser CREDITO o DEBITO.");
        RuleFor(x => x.Monto)
            .GreaterThan(0)
            .LessThanOrEqualTo(999999999999.99m)
            .Must(monto => decimal.Round(monto, 2) == monto)
            .WithMessage("El monto debe ser positivo, respetar dos decimales y no exceder NUMERIC(14,2).");
        RuleFor(x => x.Referencia)
            .NotEmpty()
            .Must(referencia => !string.IsNullOrWhiteSpace(referencia))
            .MaximumLength(100);
        RuleFor(x => x.Origen).Must(origen =>
                origen is OrigenMovimientoCuenta.Ventanilla
                    or OrigenMovimientoCuenta.Transferencia
                    or OrigenMovimientoCuenta.Ajuste)
            .WithMessage("El origen del movimiento no es válido.");
        RuleFor(x => x.IdOperacionOrigen).NotEmpty();
    }
}

public sealed class RegistrarMovimientoCuentaHandler(ICuentaRepositorio cuentas)
    : IRequestHandler<RegistrarMovimientoCuentaComando, ResultadoMovimientoCuentaDto>
{
    public async Task<ResultadoMovimientoCuentaDto> Handle(
        RegistrarMovimientoCuentaComando comando,
        CancellationToken ct)
    {
        var resultado = await cuentas.RegistrarMovimientoAsync(
            comando.Numero.Trim(),
            comando.Tipo,
            comando.Monto,
            comando.Referencia.Trim(),
            comando.Origen,
            comando.IdOperacionOrigen,
            ct);

        return new ResultadoMovimientoCuentaDto(
            new MovimientoCuentaDto(resultado.Movimiento.Id, resultado.Movimiento.SaldoResultante),
            resultado.EsReintento);
    }
}

public sealed record MovimientoCuentaDto(Guid MovimientoId, decimal SaldoResultante);

public sealed record ResultadoMovimientoCuentaDto(MovimientoCuentaDto Movimiento, bool EsReintento);
