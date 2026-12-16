namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Contrato de persistencia para usuarios, roles, refresh tokens e intentos de acceso en auth_bc.
/// </summary>
public interface IUsuarioRepositorio
{
    Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct);

    Task<Usuario?> ObtenerPorIdentificacionAsync(string identificacion, CancellationToken ct);

    Task<Rol?> ObtenerRolPorCodigoAsync(string codigoRol, CancellationToken ct);

    Task<bool> ExisteCorreoAsync(string correo, CancellationToken ct);

    Task<bool> ExisteIdentificacionAsync(string identificacion, CancellationToken ct);

    void Agregar(Usuario usuario);

    Task RegistrarIntentoAsync(IntentoAcceso intento, CancellationToken ct);

    Task AgregarRefreshTokenAsync(RefreshToken refreshToken, CancellationToken ct);

    Task<RefreshToken?> ObtenerRefreshTokenPorHashAsync(string tokenHash, CancellationToken ct);

    Task RevocarTodosRefreshTokensAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken ct);

    Task GuardarCambiosAsync(CancellationToken ct);
}
