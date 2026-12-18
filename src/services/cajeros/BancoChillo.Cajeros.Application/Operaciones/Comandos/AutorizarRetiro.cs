using BancoChillo.BuildingBlocks.Application;
using BancoChillo.BuildingBlocks.Domain;
using BancoChillo.Cajeros.Domain.Operaciones;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cajeros.Application.Operaciones.Comandos;

public sealed record AutorizarRetiroComando(
    Guid SesionCajaId,
    string NumeroCuenta,
    decimal Monto,
    Guid SupervisorId) : IRequest<AutorizacionRetiroDto>;

public sealed class AutorizarRetiroValidador : AbstractValidator<AutorizarRetiroComando>
{
    public AutorizarRetiroValidador()
    {
        RuleFor(x => x.SesionCajaId).NotEmpty();
        RuleFor(x => x.NumeroCuenta).NotEmpty().MaximumLength(20);
        RuleFor(x => x.SupervisorId).NotEmpty();
        RuleFor(x => x.Monto)
            .GreaterThan(0).WithMessage("El monto debe ser mayor a cero.")
            .Must(m => decimal.Round(m, 2) == m).WithMessage("El monto no puede tener más de dos decimales.");
    }
}

public sealed class AutorizarRetiroHandler(
    IOperacionVentanillaRepositorio repositorio,
    TimeProvider reloj) : IRequestHandler<AutorizarRetiroComando, AutorizacionRetiroDto>
{
    public async Task<AutorizacionRetiroDto> Handle(AutorizarRetiroComando comando, CancellationToken ct)
    {
        var sesion = await repositorio.ObtenerSesionLecturaAsync(comando.SesionCajaId, ct)
                     ?? throw new ExcepcionNoEncontrado("Sesión de caja", comando.SesionCajaId);

        if (sesion.Estado != OperacionesInternas.EstadoSesionAbierta)
        {
            throw new ExcepcionDominio("No se puede autorizar un retiro porque la sesión de caja no está ABIERTA.");
        }

        var autorizacion = AutorizacionRetiro.Crear(
            comando.SesionCajaId,
            comando.NumeroCuenta,
            comando.Monto,
            comando.SupervisorId,
            reloj.GetUtcNow());

        repositorio.AgregarAutorizacion(autorizacion);
        await repositorio.GuardarCambiosAsync(ct);

        return AutorizacionRetiroDto.DesdeEntidad(autorizacion);
    }
}
