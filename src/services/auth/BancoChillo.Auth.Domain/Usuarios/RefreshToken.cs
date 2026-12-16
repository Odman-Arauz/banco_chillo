using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Token de renovación de sesión persistente (almacenado solo como hash SHA-256). Tabla: auth_bc.refresh_tokens.
/// </summary>
public sealed class RefreshToken : Entidad<Guid>
{
    public Guid UsuarioId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiraEn { get; private set; }
    public DateTimeOffset? RevocadoEn { get; private set; }
    public string? IpOrigen { get; private set; }
    public string? AgenteUsuario { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private RefreshToken()
    {
    }

    public static RefreshToken Crear(
        Guid usuarioId,
        string tokenHash,
        DateTimeOffset expiraEn,
        string? ipOrigen,
        string? agenteUsuario,
        DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ExcepcionDominio("El hash del refresh token es obligatorio.");
        }

        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuarioId,
            TokenHash = tokenHash,
            ExpiraEn = expiraEn,
            IpOrigen = ipOrigen,
            AgenteUsuario = agenteUsuario,
            CreadoEn = ahora,
        };
    }

    public bool EstaVigente(DateTimeOffset ahora) =>
        !RevocadoEn.HasValue && ExpiraEn > ahora;

    public void Revocar(DateTimeOffset ahora)
    {
        if (!RevocadoEn.HasValue)
        {
            RevocadoEn = ahora;
        }
    }
}
