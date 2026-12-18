using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Sesiones;
using MediatR;

namespace BancoChillo.Cajeros.Application.Sesiones.Consultas;

public sealed record ListarDenominacionesConsulta : IRequest<IReadOnlyList<DenominacionDto>>;

public sealed class ListarDenominacionesHandler(IFlujoCajaRepositorio repositorio)
    : IRequestHandler<ListarDenominacionesConsulta, IReadOnlyList<DenominacionDto>>
{
    public async Task<IReadOnlyList<DenominacionDto>> Handle(ListarDenominacionesConsulta consulta, CancellationToken ct)
    {
        var denominaciones = await repositorio.ListarDenominacionesActivasAsync(ct);
        return denominaciones.Select(DenominacionDto.DesdeEntidad).ToList();
    }
}

public sealed record ObtenerSesionActivaConsulta(Guid CajeroId) : IRequest<SesionCajaDto>;

public sealed class ObtenerSesionActivaHandler(IFlujoCajaRepositorio repositorio)
    : IRequestHandler<ObtenerSesionActivaConsulta, SesionCajaDto>
{
    public async Task<SesionCajaDto> Handle(ObtenerSesionActivaConsulta consulta, CancellationToken ct)
    {
        var sesion = await repositorio.ObtenerSesionAbiertaPorCajeroAsync(consulta.CajeroId, ct)
                     ?? throw new ExcepcionNoEncontrado("Sesión de caja activa", consulta.CajeroId);
        var desglose = await repositorio.ObtenerDesgloseAsync(sesion.Id, ct);
        return SesionCajaDto.DesdeEntidad(sesion, desglose);
    }
}
