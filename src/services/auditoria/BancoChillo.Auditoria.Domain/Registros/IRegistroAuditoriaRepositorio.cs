namespace BancoChillo.Auditoria.Domain.Registros;

/// <summary>
/// Contrato append-only de persistencia para la bitácora de auditoría.
/// No define operaciones de actualización ni eliminación.
/// </summary>
public interface IRegistroAuditoriaRepositorio
{
    Task<string?> ObtenerUltimoHashAsync(CancellationToken ct);

    Task<bool> RegistrarEventoProcesadoAsync(Guid eventoId, CancellationToken ct);

    Task<RegistroAuditoria?> ObtenerPorIdAsync(long id, CancellationToken ct);

    void Agregar(RegistroAuditoria registro);

    Task<(IReadOnlyList<RegistroAuditoria> Datos, int Total)> ConsultarAsync(
        DateTime? desde,
        DateTime? hasta,
        Guid? usuarioId,
        string? tipoOperacion,
        int pagina,
        int tamanio,
        CancellationToken ct);

    Task<IReadOnlyList<RegistroAuditoria>> ObtenerLoteCadenaAsync(long ultimoId, int tamanio, CancellationToken ct);

    Task GuardarCambiosAsync(CancellationToken ct);

    Task<T> EjecutarEnTransaccionExclusivaAsync<T>(
        Func<CancellationToken, Task<T>> accion,
        CancellationToken ct);
}
