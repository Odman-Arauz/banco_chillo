namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Estados permitidos para una cuenta en auth_bc.usuarios (CHECK en BD).
/// </summary>
public static class EstadoUsuario
{
    public const string Activo = "ACTIVO";
    public const string Bloqueado = "BLOQUEADO";
    public const string Inactivo = "INACTIVO";
}
