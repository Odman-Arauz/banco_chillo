using System.Reflection;
using BancoChillo.Cajeros.Domain.Agencias;
using BancoChillo.Cajeros.Domain.Ventanillas;

namespace BancoChillo.Cajeros.Tests.Ventanillas;

internal sealed class RepositorioVentanillasEnMemoria : IAgenciaRepositorio, IVentanillaRepositorio
{
    private readonly List<Agencia> _agencias = [];
    private readonly List<Ventanilla> _ventanillas = [];
    private readonly HashSet<int> _sesionesAbiertas = [];
    private int _siguienteAgenciaId = 1;
    private int _siguienteVentanillaId = 1;

    public int VecesGuardado { get; private set; }

    public Agencia AgregarAgencia(string estado = EstadoAgencia.Activa)
    {
        var id = _siguienteAgenciaId++;
        var agencia = Agencia.Crear($"AG-{id:000}", "Agencia de Prueba", "Calle Ficticia 123", "Ciudad Demo", null);
        if (estado == EstadoAgencia.Inactiva)
        {
            agencia.Desactivar();
        }

        AsignarId(agencia, id);
        _agencias.Add(agencia);
        return agencia;
    }

    public void MarcarCajaAbierta(int ventanillaId) => _sesionesAbiertas.Add(ventanillaId);

    Task<Agencia?> IAgenciaRepositorio.ObtenerPorIdAsync(int id, CancellationToken ct) =>
        Task.FromResult(_agencias.FirstOrDefault(a => a.Id == id));

    public Task<IReadOnlyList<Agencia>> ListarAsync(bool incluirInactivas, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Agencia>>(
            _agencias.Where(a => incluirInactivas || a.Estado == EstadoAgencia.Activa).ToList());

    public Task<bool> ExisteCodigoAsync(string codigo, CancellationToken ct) =>
        Task.FromResult(_agencias.Any(a => a.Codigo == codigo));

    public void Agregar(Agencia agencia)
    {
        AsignarId(agencia, _siguienteAgenciaId++);
        _agencias.Add(agencia);
    }

    public Task<Ventanilla?> ObtenerPorIdAsync(int id, CancellationToken ct) =>
        Task.FromResult(_ventanillas.FirstOrDefault(v => v.Id == id));

    public Task<IReadOnlyList<Ventanilla>> ListarPorAgenciaAsync(int agenciaId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Ventanilla>>(
            _ventanillas.Where(v => v.AgenciaId == agenciaId).OrderBy(v => v.NumeroVentanilla).ToList());

    public Task<bool> ExisteNumeroAsync(int agenciaId, int numeroVentanilla, int? excluirId, CancellationToken ct) =>
        Task.FromResult(_ventanillas.Any(v =>
            v.AgenciaId == agenciaId &&
            v.NumeroVentanilla == numeroVentanilla &&
            (!excluirId.HasValue || v.Id != excluirId.Value)));

    public Task<bool> TieneCajaAbiertaAsync(int ventanillaId, CancellationToken ct) =>
        Task.FromResult(_sesionesAbiertas.Contains(ventanillaId));

    public void Agregar(Ventanilla ventanilla)
    {
        AsignarId(ventanilla, _siguienteVentanillaId++);
        _ventanillas.Add(ventanilla);
    }

    public Task GuardarCambiosAsync(CancellationToken ct)
    {
        VecesGuardado++;
        return Task.CompletedTask;
    }

    private static void AsignarId<T>(T entidad, int id) where T : class =>
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!.SetValue(entidad, id);
}