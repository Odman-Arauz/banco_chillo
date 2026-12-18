using BancoChillo.Transacciones.Domain.Entities;

namespace BancoChillo.Transacciones.Domain.Repositories;

public interface ITransferenciaRepositorio
{
    Task<ClaveIdempotencia?> ObtenerClaveAsync(Guid clave, CancellationToken ct);
    Task<bool> GuardarResultadoAsync(
        Transferencia transferencia,
        ClaveIdempotencia clave,
        EventoOutbox? evento,
        CancellationToken ct);
    Task<IReadOnlyList<Transferencia>> ListarPropiasAsync(
        Guid usuarioId,
        int pagina,
        int tamanio,
        CancellationToken ct);
    Task<int> ContarPropiasAsync(Guid usuarioId, CancellationToken ct);
    Task<Transferencia?> ObtenerPorIdAsync(Guid id, CancellationToken ct);
}
