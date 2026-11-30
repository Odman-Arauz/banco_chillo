namespace BancoChillo.Cuentas.Domain.Socios;

public interface ISocioRepositorio
{
    Task<Socio?> ObtenerPorIdAsync(int id, CancellationToken ct);
    Task<Socio?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct);
    Task<bool> ExisteCedulaAsync(string cedula, CancellationToken ct);
    Task<IReadOnlyList<Socio>> ListarAsync(string? busqueda, int pagina, int tamanio, CancellationToken ct);
    Task<int> ContarAsync(string? busqueda, CancellationToken ct);
    void Agregar(Socio socio);
    Task GuardarCambiosAsync(CancellationToken ct);
}
