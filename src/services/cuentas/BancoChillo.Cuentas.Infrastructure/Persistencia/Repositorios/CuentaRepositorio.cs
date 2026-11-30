using BancoChillo.Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Repositorios;

public sealed class CuentaRepositorio(CuentasDbContext db) : ICuentaRepositorio
{
    public async Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(int socioId, CancellationToken ct) =>
        await db.Cuentas
            .AsNoTracking()
            .Where(x => x.SocioId == socioId)
            .OrderBy(x => x.Numero)
            .ToListAsync(ct);

    public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
        db.Cuentas.AsNoTracking().FirstOrDefaultAsync(x => x.Numero == numero, ct);

    public Task<bool> TieneCuentasActivasAsync(int socioId, CancellationToken ct) =>
        db.Cuentas.AnyAsync(x => x.SocioId == socioId && x.Activa, ct);
}
