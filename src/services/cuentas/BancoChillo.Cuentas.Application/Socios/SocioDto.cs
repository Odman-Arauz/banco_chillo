using BancoChillo.Cuentas.Domain.Socios;

namespace BancoChillo.Cuentas.Application.Socios;

public sealed record SocioDto(
    int Id,
    string Cedula,
    string Nombres,
    string Apellidos,
    DateOnly FechaNacimiento,
    string? Email,
    string? Telefono,
    string? Direccion,
    string Estado,
    Guid? UsuarioId)
{
    public static SocioDto DesdeEntidad(Socio socio) =>
        new(socio.Id, socio.Cedula.Valor, socio.Nombres, socio.Apellidos, socio.FechaNacimiento,
            socio.Email, socio.Telefono, socio.Direccion, socio.Estado, socio.UsuarioId);
}
