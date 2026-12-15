using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Socios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Comandos;

public sealed record CrearSocioComando(
    string Identificacion,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string Correo,
    string? Telefono,
    Guid? UsuarioId) : IRequest<SocioDto>;

public sealed class CrearSocioValidador : AbstractValidator<CrearSocioComando>
{
    public CrearSocioValidador()
    {
        RuleFor(x => x.Identificacion)
            .NotEmpty().WithMessage("La cédula es obligatoria.")
            .Must(Cedula.EsValida).WithMessage("La cédula no cumple con el módulo 10.");
        RuleFor(x => x.Nombres).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Apellidos).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FechaNacimiento).NotEmpty();
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(120);
        RuleFor(x => x.Telefono).MaximumLength(20);
    }
}

public sealed class CrearSocioHandler(ISocioRepositorio repositorio) : IRequestHandler<CrearSocioComando, SocioDto>
{
    public async Task<SocioDto> Handle(CrearSocioComando comando, CancellationToken ct)
    {
        if (await repositorio.ExisteIdentificacionAsync(comando.Identificacion.Trim(), ct))
        {
            throw new ExcepcionConflicto($"Ya existe un socio con la cédula {comando.Identificacion.Trim()}.");
        }

        if (comando.UsuarioId is { } usuarioId && await repositorio.ObtenerPorUsuarioIdAsync(usuarioId, ct) is not null)
        {
            throw new ExcepcionConflicto("Ese usuario ya está enlazado a otro socio.");
        }

        var socio = Socio.Crear(comando.Identificacion, comando.Nombres, comando.Apellidos,
            comando.FechaNacimiento, comando.Correo, comando.Telefono, comando.UsuarioId);

        repositorio.Agregar(socio);
        await repositorio.GuardarCambiosAsync(ct);
        return SocioDto.DesdeEntidad(socio);
    }
}
