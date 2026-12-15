using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Socios;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Consultas;

public sealed record ListarSociosConsulta(string? Busqueda, int Pagina = 1, int Tamanio = 20)
    : IRequest<ResultadoPaginadoSocios>;

public sealed record ResultadoPaginadoSocios(
    IReadOnlyList<SocioDto> Datos,
    int Pagina,
    int Tamanio,
    int Total);

public sealed class ListarSociosHandler(ISocioRepositorio repositorio)
    : IRequestHandler<ListarSociosConsulta, ResultadoPaginadoSocios>
{
    public async Task<ResultadoPaginadoSocios> Handle(ListarSociosConsulta consulta, CancellationToken ct)
    {
        var pagina = Math.Max(1, consulta.Pagina);
        var tamanio = Math.Clamp(consulta.Tamanio, 1, 100);
        var socios = await repositorio.ListarAsync(consulta.Busqueda, pagina, tamanio, ct);
        var total = await repositorio.ContarAsync(consulta.Busqueda, ct);
        return new ResultadoPaginadoSocios(
            socios.Select(SocioDto.DesdeEntidad).ToList(), pagina, tamanio, total);
    }
}

public sealed record ObtenerSocioConsulta(Guid Id) : IRequest<SocioDto>;

public sealed class ObtenerSocioHandler(ISocioRepositorio repositorio)
    : IRequestHandler<ObtenerSocioConsulta, SocioDto>
{
    public async Task<SocioDto> Handle(ObtenerSocioConsulta consulta, CancellationToken ct)
    {
        var socio = await repositorio.ObtenerPorIdAsync(consulta.Id, ct)
                    ?? throw new ExcepcionNoEncontrado("Socio", consulta.Id);
        return SocioDto.DesdeEntidad(socio);
    }
}
