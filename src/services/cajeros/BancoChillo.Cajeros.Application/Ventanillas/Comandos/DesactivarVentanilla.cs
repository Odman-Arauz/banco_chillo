using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Ventanillas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Ventanillas.Comandos;

public sealed record DesactivarVentanillaComando(int Id) : IRequest;

public sealed class DesactivarVentanillaValidador : AbstractValidator<DesactivarVentanillaComando>
{
    public DesactivarVentanillaValidador() => RuleFor(x => x.Id).GreaterThan(0);
}

public sealed class DesactivarVentanillaHandler(IVentanillaRepositorio repositorio)
    : IRequestHandler<DesactivarVentanillaComando>
{
    public async Task Handle(DesactivarVentanillaComando comando, CancellationToken ct)
    {
        var ventanilla = await repositorio.ObtenerPorIdAsync(comando.Id, ct)
                         ?? throw new ExcepcionNoEncontrado("Ventanilla", comando.Id);

        var tieneCajaAbierta = await repositorio.TieneCajaAbiertaAsync(comando.Id, ct);
        ventanilla.Desactivar(tieneCajaAbierta);
        await repositorio.GuardarCambiosAsync(ct);
    }
}