using BancoChillo.Cuentas.Domain.Socios;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Repositorios;

public sealed class SocioRepositorio(CuentasDbContext db) : ISocioRepositorio
{
    public Task<Socio?> ObtenerPorIdAsync(int id, CancellationToken ct) =>
        db.Socios.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<Socio?> ObtenerPorUsuarioIdAsync(Guid usuarioId, CancellationToken ct) =>
        db.Socios.FirstOrDefaultAsync(x => x.UsuarioId == usuarioId, ct);

    public Task<bool> ExisteCedulaAsync(string cedula, CancellationToken ct) =>
        db.Socios.AnyAsync(x => x.Cedula.Valor == cedula, ct);

    public async Task<IReadOnlyList<Socio>> ListarAsync(
        string? busqueda,
        int pagina,
        int tamanio,
        CancellationToken ct)
    {
        var consulta = db.Socios.AsNoTracking().Where(x => x.Estado == EstadoSocio.Activo);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var texto = busqueda.Trim();
            consulta = consulta.Where(x =>
                x.Cedula.Valor.Contains(texto) ||
                x.Nombres.Contains(texto) ||
                x.Apellidos.Contains(texto));
        }

        return await consulta
            .OrderBy(x => x.Apellidos)
            .ThenBy(x => x.Nombres)
            .Skip((pagina - 1) * tamanio)
            .Take(tamanio)
            .ToListAsync(ct);
    }

    public Task<int> ContarAsync(string? busqueda, CancellationToken ct)
    {
        var consulta = db.Socios.AsNoTracking().Where(x => x.Estado == EstadoSocio.Activo);
        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var texto = busqueda.Trim();
            consulta = consulta.Where(x =>
                x.Cedula.Valor.Contains(texto) ||
                x.Nombres.Contains(texto) ||
                x.Apellidos.Contains(texto));
        }

        return consulta.CountAsync(ct);
    }

    public void Agregar(Socio socio) => db.Socios.Add(socio);
    public Task GuardarCambiosAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
