using System.Reflection;
using BancoChillo.Auditoria.Domain.Registros;

namespace BancoChillo.Auditoria.Tests.Registros;

/// <summary>
/// Repositorio en memoria para pruebas unitarias sin base de datos.
/// Incluye un método auxiliar para simular manipulación directa en BD durante pruebas de integridad.
/// </summary>
internal sealed class RepositorioAuditoriaEnMemoria : IRegistroAuditoriaRepositorio
{
    private readonly List<RegistroAuditoria> _registros = [];
    private readonly HashSet<Guid> _eventosProcesados = [];
    private long _siguienteId = 1;

    public int VecesGuardado { get; private set; }
    public int CantidadEventosProcesados => _eventosProcesados.Count;

    public Task<string?> ObtenerUltimoHashAsync(CancellationToken ct) =>
        Task.FromResult(_registros.OrderByDescending(r => r.Id).Select(r => r.HashIntegridad).FirstOrDefault());

    public Task<bool> RegistrarEventoProcesadoAsync(Guid eventoId, CancellationToken ct) =>
        Task.FromResult(_eventosProcesados.Add(eventoId));

    public Task<RegistroAuditoria?> ObtenerPorIdAsync(long id, CancellationToken ct) =>
        Task.FromResult(_registros.FirstOrDefault(r => r.Id == id));

    public void Agregar(RegistroAuditoria registro)
    {
        typeof(RegistroAuditoria)
            .GetProperty(nameof(RegistroAuditoria.Id), BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(registro, _siguienteId++);

        _registros.Add(registro);
    }

    public Task<(IReadOnlyList<RegistroAuditoria> Datos, int Total)> ConsultarAsync(
        DateTime? desde,
        DateTime? hasta,
        Guid? usuarioId,
        string? tipoOperacion,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        IEnumerable<RegistroAuditoria> consulta = _registros;

        if (desde.HasValue)
        {
            consulta = consulta.Where(r => r.FechaTimestamp >= desde.Value);
        }

        if (hasta.HasValue)
        {
            consulta = consulta.Where(r => r.FechaTimestamp <= hasta.Value);
        }

        if (usuarioId.HasValue)
        {
            consulta = consulta.Where(r => r.UsuarioId == usuarioId.Value);
        }

        if (!string.IsNullOrWhiteSpace(tipoOperacion))
        {
            consulta = consulta.Where(r => r.TipoOperacion == tipoOperacion);
        }

        var filtrados = consulta
            .OrderByDescending(r => r.FechaTimestamp)
            .ThenByDescending(r => r.Id)
            .ToList();

        var paginaDatos = filtrados
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToList();

        return Task.FromResult<(IReadOnlyList<RegistroAuditoria>, int)>((paginaDatos, filtrados.Count));
    }

    public Task<IReadOnlyList<RegistroAuditoria>> ObtenerLoteCadenaAsync(
        long ultimoId,
        int tamanio,
        CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RegistroAuditoria>>(
            _registros
                .Where(r => r.Id > ultimoId)
                .OrderBy(r => r.Id)
                .Take(tamanio)
                .ToList());

    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        VecesGuardado++;
        return Task.CompletedTask;
    }

    public Task<T> EjecutarEnTransaccionExclusivaAsync<T>(
        Func<CancellationToken, Task<T>> accion,
        CancellationToken ct) => accion(ct);

    /// <summary>Simula alteración externa directa sobre la tabla para validar la detección de integridad.</summary>
    public void AlterarCampoParaPrueba(long id, string nombrePropiedad, object? nuevoValor)
    {
        var registro = _registros.Single(r => r.Id == id);
        var propiedad = typeof(RegistroAuditoria).GetProperty(
            nombrePropiedad,
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!;
        propiedad.SetValue(registro, nuevoValor);
    }
}
