using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Ventanillas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Ventanillas.Comandos;

public sealed record ActualizarVentanillaComando(int Id, string Tipo) : IRequest<VentanillaDto>;

public sealed class ActualizarVentanillaValidador : AbstractValidator<ActualizarVentanillaComando>
{
    public ActualizarVentanillaValidador()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Tipo)
            .Must(TipoVentanilla.EsValido)
            .WithMessage("El tipo debe ser GENERAL, PREFERENCIAL o EMPRESARIAL.");
    }
}

public sealed class ActualizarVentanillaHandler(IVentanillaRepositorio repositorio)
    : IRequestHandler<ActualizarVentanillaComando, VentanillaDto>
{
    public async Task<VentanillaDto> Handle(ActualizarVentanillaComando comando, CancellationToken ct)
    {
        var ventanilla = await repositorio.ObtenerPorIdAsync(comando.Id, ct)
                         ?? throw new ExcepcionNoEncontrado("Ventanilla", comando.Id);

        ventanilla.ActualizarTipo(comando.Tipo);
        await repositorio.GuardarCambiosAsync(ct);

        return VentanillaDto.DesdeEntidad(ventanilla);
    }
}