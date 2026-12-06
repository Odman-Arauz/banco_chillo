using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Registro inmutable de cada intento de autenticación. Tabla: auth_bc.intentos_acceso.
/// </summary>
public sealed class IntentoAcceso : Entidad<long>
{
    public Guid? UsuarioId { get; private set; }
    public string IdentificacionIngresada { get; private set; } = string.Empty;
    public bool Exitoso { get; private set; }
    public string Motivo { get; private set; } = string.Empty;
    public string? IpOrigen { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private IntentoAcceso()
    {
    }

    public static IntentoAcceso Crear(
        Guid? usuarioId,
        string identificacionIngresada,
        bool exitoso,
        string motivo,
        string? ipOrigen,
        DateTimeOffset ahora) =>
        new()
        {
            UsuarioId = usuarioId,
            IdentificacionIngresada = identificacionIngresada.Trim(),
            Exitoso = exitoso,
            Motivo = motivo.Trim(),
            IpOrigen = ipOrigen?.Trim(),
            CreadoEn = ahora,
        };
}
