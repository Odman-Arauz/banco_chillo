using BancoChillo.Auditoria.Domain.Registros;

namespace BancoChillo.Auditoria.Application.Registros;

/// <summary>Representación pública de un registro inmutable de auditoría.</summary>
public sealed record RegistroAuditoriaDto(
    long Id,
    Guid EventoId,
    string TipoOperacion,
    Guid UsuarioId,
    string ServicioOrigen,
    string? DatosAntes,
    string? DatosDespues,
    string? IpOrigen,
    DateTime FechaTimestamp,
    string? HashAnterior,
    string HashIntegridad)
{
    public static RegistroAuditoriaDto DesdeEntidad(RegistroAuditoria registro) =>
        new(
            registro.Id,
            registro.EventoId,
            registro.TipoOperacion,
            registro.UsuarioId,
            registro.ServicioOrigen,
            registro.DatosAntes,
            registro.DatosDespues,
            registro.IpOrigen,
            registro.FechaTimestamp,
            registro.HashAnterior,
            registro.HashIntegridad);
}
