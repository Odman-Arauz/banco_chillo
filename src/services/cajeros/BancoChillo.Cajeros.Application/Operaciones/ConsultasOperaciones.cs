using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Operaciones;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Operaciones;

public sealed record ConsultarOperacionesConsulta(
    Guid? SesionId,
    string? Tipo,
    DateTimeOffset? Desde,
    DateTimeOffset? Hasta,
    int Pagina,
    int Tamanio,
    Guid? CajeroId) : IRequest<OperacionesPaginadasDto>;

public sealed record OperacionesPaginadasDto(
    IReadOnlyList<ComprobanteOperacionDto> Datos,
    int Pagina,
    int Total);

public sealed record ConsultarComprobanteConsulta(
    Guid OperacionId,
    Guid SolicitanteId,
    bool PermitirConsultaAjena)
    : IRequest<ComprobanteOperacionDto>;

public sealed class ConsultarOperacionesValidador : AbstractValidator<ConsultarOperacionesConsulta>
{
    public ConsultarOperacionesValidador()
    {
        RuleFor(x => x.Pagina).GreaterThanOrEqualTo(1);
        RuleFor(x => x.Tamanio).InclusiveBetween(1, 100);
        RuleFor(x => x.Tipo)
            .Must(t => string.IsNullOrWhiteSpace(t)
                || t.Equals(TipoOperacionVentanilla.Deposito, StringComparison.OrdinalIgnoreCase)
                || t.Equals(TipoOperacionVentanilla.Retiro, StringComparison.OrdinalIgnoreCase))
            .WithMessage("El tipo debe ser DEPOSITO o RETIRO.");
        RuleFor(x => x.Hasta)
            .GreaterThanOrEqualTo(x => x.Desde!.Value)
            .When(x => x.Desde.HasValue && x.Hasta.HasValue);
    }
}

public sealed class ConsultarOperacionesHandler(IOperacionVentanillaRepositorio repositorio)
    : IRequestHandler<ConsultarOperacionesConsulta, OperacionesPaginadasDto>
{
    public async Task<OperacionesPaginadasDto> Handle(
        ConsultarOperacionesConsulta consulta,
        CancellationToken ct)
    {
        var tipo = string.IsNullOrWhiteSpace(consulta.Tipo)
            ? null
            : consulta.Tipo.Trim().ToUpperInvariant();

        var (datos, total) = await repositorio.ConsultarOperacionesAsync(
            consulta.CajeroId,
            consulta.SesionId,
            tipo,
            consulta.Desde,
            consulta.Hasta,
            consulta.Pagina,
            consulta.Tamanio,
            ct);

        return new OperacionesPaginadasDto(
            datos.Select(ComprobanteOperacionDto.DesdeEntidad).ToList(),
            consulta.Pagina,
            total);
    }
}

public sealed class ConsultarComprobanteHandler(IOperacionVentanillaRepositorio repositorio)
    : IRequestHandler<ConsultarComprobanteConsulta, ComprobanteOperacionDto>
{
    public async Task<ComprobanteOperacionDto> Handle(
        ConsultarComprobanteConsulta consulta,
        CancellationToken ct)
    {
        var operacion = await repositorio.ObtenerOperacionPorIdAsync(consulta.OperacionId, ct)
                        ?? throw new ExcepcionNoEncontrado("Operación de ventanilla", consulta.OperacionId);

        if (!consulta.PermitirConsultaAjena && operacion.CajeroId != consulta.SolicitanteId)
        {
            throw new ExcepcionAutorizacionRequerida(
                "Solo el cajero dueño puede consultar esta operación.");
        }

        return ComprobanteOperacionDto.DesdeEntidad(operacion);
    }
}
