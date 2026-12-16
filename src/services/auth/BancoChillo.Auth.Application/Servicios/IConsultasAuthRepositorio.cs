using BancoChillo.Auth.Application.Usuarios.Consultas;

namespace BancoChillo.Auth.Application.Servicios;

/// <summary>
/// Consultas de solo lectura sobre auth_bc (proyecciones sin datos sensibles).
/// </summary>
public interface IConsultasAuthRepositorio
{
    Task<ResultadoPaginado<UsuarioResumenDto>> ListarUsuariosAsync(
        string? busqueda,
        string? rol,
        string? estado,
        int pagina,
        int tamanio,
        CancellationToken ct);

    Task<UsuarioDetalleDto?> ObtenerUsuarioPorIdAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<RolDto>> ListarRolesAsync(CancellationToken ct);

    Task<bool> ExisteUsuarioAsync(Guid id, CancellationToken ct);

    Task<ResultadoPaginado<IntentoAccesoDto>> ListarIntentosAccesoAsync(
        Guid usuarioId,
        int pagina,
        int tamanio,
        CancellationToken ct);
}
