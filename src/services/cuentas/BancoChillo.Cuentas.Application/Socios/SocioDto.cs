using BancoChillo.Cuentas.Domain.Socios;

namespace BancoChillo.Cuentas.Application.Socios;

public sealed record SocioDto(
    Guid Id,
    string Identificacion,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string Correo,
    string? Telefono,
    string Estado,
    Guid? UsuarioId)
{
    public static SocioDto DesdeEntidad(Socio socio) =>
        new(socio.Id, socio.Identificacion, socio.Nombres, socio.Apellidos, socio.FechaNacimiento,
            socio.Correo, socio.Telefono, socio.Estado, socio.UsuarioId);
}
