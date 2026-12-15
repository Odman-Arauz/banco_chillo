namespace BancoChillo.Cuentas.Domain.Socios;

public interface ISocioRepositorio
{
    Task<Socio?> ObtenerPorIdAsync(Guid id, CancellationToken ct);
    Task<Socio?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct);
    Task<bool> ExisteIdentificacionAsync(string identificacion, CancellationToken ct);
    Task<IReadOnlyList<Socio>> ListarAsync(string? busqueda, int pagina, int tamanio, CancellationToken ct);
    Task<int> ContarAsync(string? busqueda, CancellationToken ct);
    void Agregar(Socio socio);
    Task GuardarCambiosAsync(CancellationToken ct);
}
