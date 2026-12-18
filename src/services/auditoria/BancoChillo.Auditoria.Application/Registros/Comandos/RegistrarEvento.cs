using System.Text.Json;
using BancoChillo.Auditoria.Domain.Registros;
using BancoChillo.BuildingBlocks.Application;
using FluentValidation;
using MediatR;

namespace BancoChillo.Auditoria.Application.Registros.Comandos;

public sealed record RegistrarEventoComando(
    Guid EventoId,
    string TipoOperacion,
    Guid UsuarioId,
    string ServicioOrigen,
    string? DatosAntes,
    string? DatosDespues,
    string? IpOrigen,
    DateTime? FechaTimestamp)
    : IRequest<RegistroAuditoriaDto>;

public sealed class RegistrarEventoValidador : AbstractValidator<RegistrarEventoComando>
{
    public RegistrarEventoValidador()
    {
        RuleFor(x => x.EventoId)
            .NotEmpty().WithMessage("El identificador del evento es obligatorio.");

        RuleFor(x => x.TipoOperacion)
            .NotEmpty().WithMessage("El tipo de operación es obligatorio.")
            .Must(Domain.Registros.TipoOperacion.EsValido)
            .When(x => !string.IsNullOrWhiteSpace(x.TipoOperacion))
            .WithMessage($"El tipo de operación debe ser uno de: {string.Join(", ", Domain.Registros.TipoOperacion.Todos)}.");

        RuleFor(x => x.UsuarioId)
            .NotEmpty().WithMessage("El identificador del usuario es obligatorio.");

        RuleFor(x => x.ServicioOrigen)
            .NotEmpty().WithMessage("El servicio de origen es obligatorio.")
            .MaximumLength(40).WithMessage("El servicio de origen no puede superar los 40 caracteres.");

        RuleFor(x => x.IpOrigen)
            .MaximumLength(45).WithMessage("La dirección IP de origen no puede superar los 45 caracteres.")
            .When(x => !string.IsNullOrWhiteSpace(x.IpOrigen));

        RuleFor(x => x.DatosAntes)
            .Must(EsJsonValido)
            .When(x => !string.IsNullOrWhiteSpace(x.DatosAntes))
            .WithMessage("El campo 'datosAntes' debe contener un JSON válido.");

        RuleFor(x => x.DatosDespues)
            .Must(EsJsonValido)
            .When(x => !string.IsNullOrWhiteSpace(x.DatosDespues))
            .WithMessage("El campo 'datosDespues' debe contener un JSON válido.");
    }

    private static bool EsJsonValido(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            using var _ = JsonDocument.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}

public sealed class RegistrarEventoHandler(IRegistroAuditoriaRepositorio repositorio)
    : IRequestHandler<RegistrarEventoComando, RegistroAuditoriaDto>
{
    public Task<RegistroAuditoriaDto> Handle(RegistrarEventoComando comando, CancellationToken ct) =>
        repositorio.EjecutarEnTransaccionExclusivaAsync(async token =>
        {
            if (!await repositorio.RegistrarEventoProcesadoAsync(comando.EventoId, token))
            {
                throw new ExcepcionConflicto(
                    $"Ya existe un registro de auditoría para el evento '{comando.EventoId}'.");
            }

            var ultimoHash = await repositorio.ObtenerUltimoHashAsync(token);

            var registro = RegistroAuditoria.Crear(
                comando.EventoId,
                comando.TipoOperacion,
                comando.UsuarioId,
                comando.ServicioOrigen,
                comando.DatosAntes,
                comando.DatosDespues,
                comando.IpOrigen,
                comando.FechaTimestamp,
                ultimoHash);

            repositorio.Agregar(registro);
            await repositorio.GuardarCambiosAsync(token);

            return RegistroAuditoriaDto.DesdeEntidad(registro);
        }, ct);
}
