using BancoChillo.BuildingBlocks.Application;
using BancoChillo.Cuentas.Domain.Socios;
using FluentValidation;
using MediatR;

namespace BancoChillo.Cuentas.Application.Socios.Comandos;

public sealed record ActualizarSocioComando(
    Guid Id,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string Correo,
    string? Telefono) : IRequest<SocioDto>;

public sealed class ActualizarSocioValidador : AbstractValidator<ActualizarSocioComando>
{
    public ActualizarSocioValidador()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Nombres).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Apellidos).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FechaNacimiento).NotEmpty();
        RuleFor(x => x.Correo).NotEmpty().EmailAddress().MaximumLength(120);
        RuleFor(x => x.Telefono).MaximumLength(20);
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
            comando.Correo, comando.Telefono);
        await repositorio.GuardarCambiosAsync(ct);
        return SocioDto.DesdeEntidad(socio);
    }
}
