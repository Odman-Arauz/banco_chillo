using BancoChillo.Cuentas.Domain.Cuentas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Cuentas.Consultas;

public sealed record ConsultarMovimientosCuentaConsulta(
    Guid CuentaId,
    DateTimeOffset? Desde,
    DateTimeOffset? Hasta,
    string? Tipo,
    int Pagina,
    int Tamanio) : IRequest<ResultadoPaginadoMovimientos>;

public sealed class ConsultarMovimientosCuentaValidador
    : AbstractValidator<ConsultarMovimientosCuentaConsulta>
{
    public ConsultarMovimientosCuentaValidador()
    {
        RuleFor(x => x.CuentaId).NotEmpty();
        RuleFor(x => x.Pagina).GreaterThan(0);
        RuleFor(x => x.Tamanio).InclusiveBetween(1, 100);
        RuleFor(x => x.Tipo)
            .Must(tipo => string.IsNullOrWhiteSpace(tipo) ||
                          tipo is TipoMovimiento.Credito or TipoMovimiento.Debito)
            .WithMessage("El tipo debe ser CREDITO o DEBITO.");
        RuleFor(x => x)
            .Must(x => x.Desde is null || x.Hasta is null || x.Desde <= x.Hasta)
            .WithMessage("La fecha desde debe ser anterior o igual a la fecha hasta.");
    }
}

public sealed class ConsultarMovimientosCuentaHandler(ICuentaRepositorio cuentas)
    : IRequestHandler<ConsultarMovimientosCuentaConsulta, ResultadoPaginadoMovimientos>
{
    public async Task<ResultadoPaginadoMovimientos> Handle(
        ConsultarMovimientosCuentaConsulta consulta,
        CancellationToken ct)
    {
        var movimientos = await cuentas.ListarMovimientosAsync(
            consulta.CuentaId,
            consulta.Desde,
            consulta.Hasta,
            consulta.Tipo,
            consulta.Pagina,
            consulta.Tamanio,
            ct);
        var total = await cuentas.ContarMovimientosAsync(
            consulta.CuentaId,
            consulta.Desde,
            consulta.Hasta,
            consulta.Tipo,
            ct);
        return new ResultadoPaginadoMovimientos(
            movimientos.Select(MovimientoCuentaDto.DesdeEntidad).ToList(),
            consulta.Pagina,
            consulta.Tamanio,
            total);
    }
}

public sealed record ResultadoPaginadoMovimientos(
    IReadOnlyList<MovimientoCuentaDto> Datos,
    int Pagina,
    int Tamanio,
    int Total);

public sealed record MovimientoCuentaDto(
    Guid Id,
    string Tipo,
    decimal Monto,
    decimal SaldoResultante,
    string Referencia,
    DateTimeOffset CreadoEn)
{
    public static MovimientoCuentaDto DesdeEntidad(Movimiento movimiento) =>
        new(
            movimiento.Id,
            movimiento.Tipo,
            movimiento.Monto,
            movimiento.SaldoResultante,
            movimiento.Referencia,
            movimiento.CreadoEn);
}
