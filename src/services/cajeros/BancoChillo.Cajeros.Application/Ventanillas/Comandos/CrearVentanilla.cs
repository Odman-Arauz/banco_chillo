using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Agencias;
using BancoChillo.Cajeros.Domain.Ventanillas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Ventanillas.Comandos;

public sealed record CrearVentanillaComando(int AgenciaId, int NumeroVentanilla, string Tipo) : IRequest<VentanillaDto>;

public sealed class CrearVentanillaValidador : AbstractValidator<CrearVentanillaComando>
{
    public CrearVentanillaValidador()
    {
        RuleFor(x => x.AgenciaId).GreaterThan(0).WithMessage("La agencia es obligatoria.");
        RuleFor(x => x.NumeroVentanilla)
            .InclusiveBetween(1, 50).WithMessage("El número de ventanilla debe estar entre 1 y 50.");
        RuleFor(x => x.Tipo)
            .Must(TipoVentanilla.EsValido)
            .WithMessage("El tipo debe ser GENERAL, PREFERENCIAL o EMPRESARIAL.");
    }
}

public sealed class CrearVentanillaHandler(
    IAgenciaRepositorio agencias,
    IVentanillaRepositorio ventanillas) : IRequestHandler<CrearVentanillaComando, VentanillaDto>
{
    public async Task<VentanillaDto> Handle(CrearVentanillaComando comando, CancellationToken ct)
    {
        var agencia = await agencias.ObtenerPorIdAsync(comando.AgenciaId, ct)
                      ?? throw new ExcepcionNoEncontrado("Agencia", comando.AgenciaId);

        if (agencia.Estado != EstadoAgencia.Activa)
        {
            throw new BancoChillo.BuildingBlocks.Domain.ExcepcionDominio(
                $"La agencia {agencia.Codigo} está inactiva y no admite nuevas ventanillas.");
        }

        if (await ventanillas.ExisteNumeroAsync(comando.AgenciaId, comando.NumeroVentanilla, null, ct))
        {
            throw new ExcepcionConflicto(
                $"Ya existe la ventanilla número {comando.NumeroVentanilla} en la agencia {comando.AgenciaId}.");
        }

        var ventanilla = Ventanilla.Crear(comando.AgenciaId, comando.NumeroVentanilla, comando.Tipo);
        ventanillas.Agregar(ventanilla);
        await ventanillas.GuardarCambiosAsync(ct);

        return VentanillaDto.DesdeEntidad(ventanilla);
    }
}