namespace BancoChillo.Cajeros.Domain.Ventanillas;

public interface IVentanillaRepositorio
{
    Task<Ventanilla?> ObtenerPorIdAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<Ventanilla>> ListarPorAgenciaAsync(int agenciaId, CancellationToken ct);

    Task<bool> ExisteNumeroAsync(int agenciaId, int numeroVentanilla, int? excluirId, CancellationToken ct);

    Task<bool> TieneCajaAbiertaAsync(int ventanillaId, CancellationToken ct);

    void Agregar(Ventanilla ventanilla);

    Task GuardarCambiosAsync(CancellationToken ct);
}