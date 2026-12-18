using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cajeros.Domain.Sesiones;
using BancoChillo.Cajeros.Domain.Ventanillas;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Sesiones.Comandos;

public sealed record AsignarVentanillaComando(int VentanillaId, Guid CajeroId, Guid AsignadoPor)
    : IRequest<AsignacionVentanillaDto>;

public sealed class AsignarVentanillaValidador : AbstractValidator<AsignarVentanillaComando>
{
    public AsignarVentanillaValidador()
    {
        RuleFor(x => x.VentanillaId).GreaterThan(0);
        RuleFor(x => x.CajeroId).NotEqual(Guid.Empty);
        RuleFor(x => x.AsignadoPor).NotEqual(Guid.Empty);
    }
}

public sealed class AsignarVentanillaHandler(IFlujoCajaRepositorio repositorio)
    : IRequestHandler<AsignarVentanillaComando, AsignacionVentanillaDto>
{
    public async Task<AsignacionVentanillaDto> Handle(AsignarVentanillaComando comando, CancellationToken ct)
    {
        var ventanilla = await repositorio.ObtenerVentanillaAsync(comando.VentanillaId, ct)
                         ?? throw new ExcepcionNoEncontrado("Ventanilla", comando.VentanillaId);

        if (ventanilla.Estado != EstadoVentanilla.Disponible)
        {
            throw new ExcepcionConflicto("Solo se puede asignar una ventanilla DISPONIBLE.");
        }

        if (await repositorio.ObtenerAsignacionVigentePorCajeroAsync(comando.CajeroId, ct) is not null)
        {
            throw new ExcepcionConflicto("El cajero ya tiene una asignación de ventanilla vigente.");
        }

        if (await repositorio.ObtenerAsignacionVigentePorVentanillaAsync(comando.VentanillaId, ct) is not null)
        {
            throw new ExcepcionConflicto("La ventanilla ya tiene una asignación vigente.");
        }

        var asignacion = AsignacionVentanilla.Asignar(
            comando.VentanillaId, comando.CajeroId, comando.AsignadoPor, DateTimeOffset.UtcNow);
        repositorio.AgregarAsignacion(asignacion);
        await repositorio.GuardarAsignacionAsync(ct);

        return AsignacionVentanillaDto.DesdeEntidad(asignacion);
    }
}
