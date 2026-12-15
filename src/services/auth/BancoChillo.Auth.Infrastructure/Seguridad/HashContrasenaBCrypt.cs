using BancoChillo.Auth.Application.Servicios;

namespace BancoChillo.Auth.Infrastructure.Seguridad;

/// <summary>
/// Implementación BCrypt para hash y verificación de contraseñas usando BCrypt.Net-Next.
/// </summary>
public sealed class HashContrasenaBCrypt : IHashContrasena
{
    private const int FactorCosto = 12;

    public string Hash(string contrasena) =>
        BCrypt.Net.BCrypt.HashPassword(contrasena, workFactor: FactorCosto);

    public bool Verificar(string contrasena, string hash)
    {
        if (string.IsNullOrWhiteSpace(contrasena) || string.IsNullOrWhiteSpace(hash))
        {
            return false;
        }

        return BCrypt.Net.BCrypt.Verify(contrasena, hash);
    }
}
