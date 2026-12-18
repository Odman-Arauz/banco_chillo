using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Sesiones;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Sesiones.Comandos;

public sealed record AbrirCajaComando(
    Guid CajeroId,
    int VentanillaId,
    IReadOnlyList<LineaDesgloseRequest> Desglose) : IRequest<SesionCajaDto>;

public sealed class AbrirCajaValidador : AbstractValidator<AbrirCajaComando>
{
    public AbrirCajaValidador()
    {
        RuleFor(x => x.CajeroId).NotEqual(Guid.Empty);
        RuleFor(x => x.VentanillaId).GreaterThan(0);
        RuleFor(x => x.Desglose).NotNull().NotEmpty();
        RuleForEach(x => x.Desglose).ChildRules(linea =>
        {
            linea.RuleFor(x => x.DenominacionId).GreaterThan(0);
            linea.RuleFor(x => x.Cantidad).InclusiveBetween(0, 10_000);
        });
        RuleFor(x => x.Desglose)
            .Must(lineas => lineas is not null && lineas.Select(l => l.DenominacionId).Distinct().Count() == lineas.Count)
            .WithMessage("El desglose no puede repetir denominaciones.");
        RuleFor(x => x.Desglose)
            .Must(lineas => lineas is not null && lineas.Any(l => l.Cantidad > 0))
            .WithMessage("El desglose debe incluir al menos una cantidad mayor que cero.");
    }
}

public sealed class AbrirCajaHandler(IFlujoCajaRepositorio repositorio)
    : IRequestHandler<AbrirCajaComando, SesionCajaDto>
{
    public async Task<SesionCajaDto> Handle(AbrirCajaComando comando, CancellationToken ct)
    {
        if (await repositorio.ObtenerSesionAbiertaPorCajeroAsync(comando.CajeroId, ct) is not null)
        {
            throw new ExcepcionConflicto("El cajero ya tiene una caja abierta.");
        }

        var asignacion = await repositorio.ObtenerAsignacionVigentePorCajeroAsync(comando.CajeroId, ct);
        if (asignacion is null || asignacion.VentanillaId != comando.VentanillaId)
        {
            throw new ExcepcionDominio("El cajero no tiene asignada esta ventanilla.");
        }

        var ventanilla = await repositorio.ObtenerVentanillaAsync(comando.VentanillaId, ct)
                         ?? throw new ExcepcionNoEncontrado("Ventanilla", comando.VentanillaId);

        var ids = comando.Desglose.Select(linea => linea.DenominacionId).ToArray();
        var denominaciones = await repositorio.ObtenerDenominacionesActivasAsync(ids, ct);
        if (denominaciones.Count != ids.Length)
        {
            throw new ExcepcionValidacion(new Dictionary<string, string[]>
            {
                [nameof(comando.Desglose)] = ["Todas las denominaciones deben existir y estar activas."],
            });
        }

        var porId = denominaciones.ToDictionary(denominacion => denominacion.Id);
        var detalle = comando.Desglose
            .Select(linea => (porId[linea.DenominacionId], linea.Cantidad))
            .ToArray();

        var sesion = SesionCaja.Abrir(ventanilla, comando.CajeroId, detalle, DateTimeOffset.UtcNow);
        var lineas = detalle
            .Select(linea => AperturaDenominacion.Crear(sesion.Id, linea.Item1, linea.Cantidad))
            .ToArray();

        ventanilla.Ocupar();
        await repositorio.GuardarAperturaAsync(ventanilla, sesion, lineas, ct);

        return SesionCajaDto.DesdeEntidad(sesion, lineas);
    }
}
