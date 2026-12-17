using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Agencias;
using BancoChillo.Cajeros.Domain.Ventanillas;
using MediatR;

namespace BancoChillo.Cajeros.Application.Ventanillas.Consultas;

public sealed record ListarVentanillasConsulta(int AgenciaId) : IRequest<IReadOnlyList<VentanillaDto>>;

public sealed class ListarVentanillasHandler(
    IAgenciaRepositorio agencias,
    IVentanillaRepositorio ventanillas) : IRequestHandler<ListarVentanillasConsulta, IReadOnlyList<VentanillaDto>>
{
    public async Task<IReadOnlyList<VentanillaDto>> Handle(ListarVentanillasConsulta consulta, CancellationToken ct)
    {
        _ = await agencias.ObtenerPorIdAsync(consulta.AgenciaId, ct)
            ?? throw new ExcepcionNoEncontrado("Agencia", consulta.AgenciaId);

        var resultado = await ventanillas.ListarPorAgenciaAsync(consulta.AgenciaId, ct);
        return resultado.Select(VentanillaDto.DesdeEntidad).ToList();
    }
}

public sealed record ObtenerVentanillaConsulta(int Id) : IRequest<VentanillaDto>;

public sealed class ObtenerVentanillaHandler(IVentanillaRepositorio repositorio)
    : IRequestHandler<ObtenerVentanillaConsulta, VentanillaDto>
{
    public async Task<VentanillaDto> Handle(ObtenerVentanillaConsulta consulta, CancellationToken ct)
    {
        var ventanilla = await repositorio.ObtenerPorIdAsync(consulta.Id, ct)
                         ?? throw new ExcepcionNoEncontrado("Ventanilla", consulta.Id);
        return VentanillaDto.DesdeEntidad(ventanilla);
    }
}