using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Comandos;

public sealed record DesactivarSocioComando(Guid Id) : IRequest;

public sealed class DesactivarSocioHandler(
    ISocioRepositorio socios,
    ICuentaRepositorio cuentas) : IRequestHandler<DesactivarSocioComando>
{
    public async Task Handle(DesactivarSocioComando comando, CancellationToken ct)
    {
        var socio = await socios.ObtenerPorIdAsync(comando.Id, ct)
                    ?? throw new ExcepcionNoEncontrado("Socio", comando.Id);

        var tieneCuentas = await cuentas.TieneCuentasActivasAsync(comando.Id, ct);
        socio.Desactivar(tieneCuentas);
        await socios.GuardarCambiosAsync(ct);
    }
}
