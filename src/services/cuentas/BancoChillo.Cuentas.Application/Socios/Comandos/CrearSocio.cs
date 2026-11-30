using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Socios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Comandos;

public sealed record CrearSocioComando(
    string Cedula,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? Email,
    string? Telefono,
    string? Direccion,
    Guid? UsuarioId) : IRequest<SocioDto>;

public sealed class CrearSocioValidador : AbstractValidator<CrearSocioComando>
{
    public CrearSocioValidador()
    {
        RuleFor(x => x.Cedula)
            .NotEmpty().WithMessage("La cédula es obligatoria.")
            .Must(Cedula.EsValida).WithMessage("La cédula no cumple con el módulo 10.");
        RuleFor(x => x.Nombres).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Apellidos).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FechaNacimiento).NotEmpty();
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Telefono).MaximumLength(20);
        RuleFor(x => x.Direccion).MaximumLength(250);
    }
}

public sealed class CrearSocioHandler(ISocioRepositorio repositorio) : IRequestHandler<CrearSocioComando, SocioDto>
{
    public async Task<SocioDto> Handle(CrearSocioComando comando, CancellationToken ct)
    {
        if (await repositorio.ExisteCedulaAsync(comando.Cedula.Trim(), ct))
        {
            throw new ExcepcionConflicto($"Ya existe un socio con la cédula {comando.Cedula.Trim()}.");
        }

        var socio = Socio.Crear(comando.Cedula, comando.Nombres, comando.Apellidos,
            comando.FechaNacimiento, comando.Email, comando.Telefono, comando.Direccion, comando.UsuarioId);

        repositorio.Agregar(socio);
        await repositorio.GuardarCambiosAsync(ct);
        return SocioDto.DesdeEntidad(socio);
    }
}
