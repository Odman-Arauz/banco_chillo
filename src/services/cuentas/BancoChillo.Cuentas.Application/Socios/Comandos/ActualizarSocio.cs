using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Socios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Comandos;

public sealed record ActualizarSocioComando(
    int Id,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? Email,
    string? Telefono,
    string? Direccion) : IRequest<SocioDto>;

public sealed class ActualizarSocioValidador : AbstractValidator<ActualizarSocioComando>
{
    public ActualizarSocioValidador()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Nombres).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Apellidos).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FechaNacimiento).NotEmpty();
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.Telefono).MaximumLength(20);
        RuleFor(x => x.Direccion).MaximumLength(250);
    }
}

public sealed class ActualizarSocioHandler(ISocioRepositorio repositorio)
    : IRequestHandler<ActualizarSocioComando, SocioDto>
{
    public async Task<SocioDto> Handle(ActualizarSocioComando comando, CancellationToken ct)
    {
        var socio = await repositorio.ObtenerPorIdAsync(comando.Id, ct)
                    ?? throw new ExcepcionNoEncontrado("Socio", comando.Id);

        socio.Actualizar(comando.Nombres, comando.Apellidos, comando.FechaNacimiento,
            comando.Email, comando.Telefono, comando.Direccion);
        await repositorio.GuardarCambiosAsync(ct);
        return SocioDto.DesdeEntidad(socio);
    }
}
