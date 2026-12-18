using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Transacciones.Application.Transferencias;
using BancoChillo.Transacciones.Domain.Repositories;
using FluentValidation;
using MediatR;

namespace BancoChillo.Transacciones.Application.Transferencias.Consultas;

public sealed record ListarTransferenciasConsulta(Guid UsuarioId, int Pagina, int Tamanio)
    : IRequest<ResultadoPaginadoTransferencias>;

public sealed class ListarTransferenciasValidador : AbstractValidator<ListarTransferenciasConsulta>
{
    public ListarTransferenciasValidador()
    {
        RuleFor(x => x.UsuarioId).NotEmpty();
        RuleFor(x => x.Pagina).GreaterThan(0);
        RuleFor(x => x.Tamanio).InclusiveBetween(1, 100);
    }
}

public sealed class ListarTransferenciasHandler(ITransferenciaRepositorio transferencias)
    : IRequestHandler<ListarTransferenciasConsulta, ResultadoPaginadoTransferencias>
{
    public async Task<ResultadoPaginadoTransferencias> Handle(
        ListarTransferenciasConsulta consulta,
        CancellationToken ct)
    {
        var datos = await transferencias.ListarPropiasAsync(
            consulta.UsuarioId, consulta.Pagina, consulta.Tamanio, ct);
        var total = await transferencias.ContarPropiasAsync(consulta.UsuarioId, ct);
        return new ResultadoPaginadoTransferencias(
            datos.Select(TransferenciaRespuestaDto.DesdeEntidad).ToList(),
            consulta.Pagina,
            consulta.Tamanio,
            total);
    }
}

public sealed record ObtenerTransferenciaConsulta(
    Guid TransferenciaId,
    Guid UsuarioId,
    bool EsAdministracion) : IRequest<TransferenciaRespuestaDto>;

public sealed class ObtenerTransferenciaHandler(ITransferenciaRepositorio transferencias)
    : IRequestHandler<ObtenerTransferenciaConsulta, TransferenciaRespuestaDto>
{
    public async Task<TransferenciaRespuestaDto> Handle(
        ObtenerTransferenciaConsulta consulta,
        CancellationToken ct)
    {
        var transferencia = await transferencias.ObtenerPorIdAsync(consulta.TransferenciaId, ct)
                            ?? throw new ExcepcionNoEncontrado("Transferencia", consulta.TransferenciaId);
        if (!consulta.EsAdministracion && transferencia.SolicitadoPor != consulta.UsuarioId)
        {
            throw new ExcepcionNoEncontrado("Transferencia", consulta.TransferenciaId);
        }

        return TransferenciaRespuestaDto.DesdeEntidad(transferencia);
    }
}
