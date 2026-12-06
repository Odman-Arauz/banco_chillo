using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Rol bancario asignable a usuarios. Tabla: auth_bc.roles.
/// </summary>
public sealed class Rol : Entidad<int>
{
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public string? Descripcion { get; private set; }
    public DateTimeOffset CreadoEn { get; private set; }

    private Rol()
    {
    }

    public static Rol Crear(int id, string codigo, string nombre, string? descripcion = null) =>
        new()
        {
            Id = id,
            Codigo = codigo.Trim().ToUpperInvariant(),
            Nombre = nombre.Trim(),
            Descripcion = descripcion?.Trim(),
            CreadoEn = DateTimeOffset.UtcNow,
        };
}
