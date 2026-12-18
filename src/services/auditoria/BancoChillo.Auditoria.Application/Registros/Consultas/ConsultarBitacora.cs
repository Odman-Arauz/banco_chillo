using BancoChillo.Auditoria.Domain.Registros;
using BancoChillo.BuildingBlocks.Application;
using FluentValidation;
using MediatR;

namespace BancoChillo.Auditoria.Application.Registros.Consultas;

public sealed record ConsultarBitacoraConsulta(
    DateTime? Desde = null,
    DateTime? Hasta = null,
    Guid? UsuarioId = null,
    string? TipoOperacion = null,
    int Pagina = 1,
    int Tamanio = 20)
    : IRequest<BitacoraPaginadaDto>;

public sealed record BitacoraPaginadaDto(
    IReadOnlyList<RegistroAuditoriaDto> Datos,
    int Pagina,
    int Total);

public sealed record ConsultarRegistroPorIdConsulta(long Id)
    : IRequest<RegistroAuditoriaDto>;

public sealed class ConsultarRegistroPorIdHandler(IRegistroAuditoriaRepositorio repositorio)
    : IRequestHandler<ConsultarRegistroPorIdConsulta, RegistroAuditoriaDto>
{
    public async Task<RegistroAuditoriaDto> Handle(
        ConsultarRegistroPorIdConsulta consulta,
        CancellationToken ct)
    {
        var registro = await repositorio.ObtenerPorIdAsync(consulta.Id, ct)
                       ?? throw new ExcepcionNoEncontrado("Registro de auditoría", consulta.Id);

        return RegistroAuditoriaDto.DesdeEntidad(registro);
    }
}

public sealed class ConsultarBitacoraValidador : AbstractValidator<ConsultarBitacoraConsulta>
{
    public ConsultarBitacoraValidador()
    {
        RuleFor(x => x.Pagina)
            .GreaterThanOrEqualTo(1)
            .WithMessage("La página debe ser mayor o igual a 1.");

        RuleFor(x => x.Tamanio)
            .InclusiveBetween(1, 100)
            .WithMessage("El tamaño de página debe estar entre 1 y 100.");

        RuleFor(x => x.TipoOperacion)
            .Must(Domain.Registros.TipoOperacion.EsValido)
            .When(x => !string.IsNullOrWhiteSpace(x.TipoOperacion))
            .WithMessage($"El tipo de operación debe ser uno de: {string.Join(", ", Domain.Registros.TipoOperacion.Todos)}.");

        RuleFor(x => x.Hasta)
            .GreaterThanOrEqualTo(x => x.Desde!.Value)
            .When(x => x.Desde.HasValue && x.Hasta.HasValue)
            .WithMessage("La fecha 'hasta' no puede ser anterior a 'desde'.");
    }
}

public sealed class ConsultarBitacoraHandler(IRegistroAuditoriaRepositorio repositorio)
    : IRequestHandler<ConsultarBitacoraConsulta, BitacoraPaginadaDto>
{
    public async Task<BitacoraPaginadaDto> Handle(ConsultarBitacoraConsulta consulta, CancellationToken ct)
    {
        var desdeUtc = consulta.Desde.HasValue ? NormalizarUtc(consulta.Desde.Value) : (DateTime?)null;
        var hastaUtc = consulta.Hasta.HasValue ? NormalizarUtc(consulta.Hasta.Value) : (DateTime?)null;
        var tipoNormalizado = string.IsNullOrWhiteSpace(consulta.TipoOperacion)
            ? null
            : Domain.Registros.TipoOperacion.Normalizar(consulta.TipoOperacion);

        var (registros, total) = await repositorio.ConsultarAsync(
            desdeUtc,
            hastaUtc,
            consulta.UsuarioId,
            tipoNormalizado,
            consulta.Pagina,
            consulta.Tamanio,
            ct);

        var dtos = registros.Select(RegistroAuditoriaDto.DesdeEntidad).ToList();
        return new BitacoraPaginadaDto(dtos, consulta.Pagina, total);
    }

    private static DateTime NormalizarUtc(DateTime fecha) => fecha.Kind switch
    {
        DateTimeKind.Utc => fecha,
        DateTimeKind.Unspecified => DateTime.SpecifyKind(fecha, DateTimeKind.Utc),
        _ => fecha.ToUniversalTime(),
    };
}
