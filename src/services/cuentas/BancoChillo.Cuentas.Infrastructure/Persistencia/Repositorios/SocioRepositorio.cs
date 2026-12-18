using BancoChillo.Cuentas.Domain.Socios;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Repositorios;

public sealed class SocioRepositorio(CuentasDbContext db) : ISocioRepositorio
{
    public Task<Socio?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        db.Socios.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Socio?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        db.Socios.AsNoTracking().FirstOrDefaultAsync(x => x.UsuarioId == usuarioId, ct);

    public Task<bool> ExisteIdentificacionAsync(string identificacion, CancellationToken ct) =>
        db.Socios.AnyAsync(x => x.Identificacion == identificacion, ct);

    public async Task<IReadOnlyList<Socio>> ListarAsync(
        string? busqueda,
        int pagina,
        int tamanio,
        CancellationToken ct) =>
        await Filtrar(busqueda)
            .OrderBy(x => x.Apellidos)
            .ThenBy(x => x.Nombres)
            .ThenBy(x => x.Id)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);

    public Task<int> ContarAsync(string? busqueda, CancellationToken ct) => Filtrar(busqueda).CountAsync(ct);

    public void Agregar(Socio socio) => db.Socios.Add(socio);

    public async Task GuardarCambiosAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException excepcion) when (
            excepcion.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "ux_socios_usuario_id" or "socios_usuario_id_key",
            })
        {
            db.ChangeTracker.Clear();
            throw new BancoChillo.BuildingBlocks.Application.ExcepcionConflicto(
                "El usuario ya está vinculado a otro socio.");
        }
    }

    private IQueryable<Socio> Filtrar(string? busqueda)
    {
        var consulta = db.Socios.AsNoTracking().Where(x => x.Estado == EstadoSocio.Activo);
        if (string.IsNullOrWhiteSpace(busqueda))
        {
            return consulta;
        }

        // Sin distinguir mayúsculas de minúsculas.
        var texto = busqueda.Trim().ToLower();
        return consulta.Where(x =>
            x.Identificacion.Contains(texto) ||
            x.Nombres.ToLower().Contains(texto) ||
            x.Apellidos.ToLower().Contains(texto));
    }
}
