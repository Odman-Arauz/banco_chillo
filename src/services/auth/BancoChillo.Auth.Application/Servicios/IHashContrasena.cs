namespace BancoChillo.Auth.Application.Servicios;

/// <summary>
/// Abstracción para hashing y verificación segura de contraseñas (implementada con BCrypt en Infrastructure).
/// </summary>
public interface IHashContrasena
{
    string Hash(string contrasena);

    bool Verificar(string contrasena, string hash);
}
