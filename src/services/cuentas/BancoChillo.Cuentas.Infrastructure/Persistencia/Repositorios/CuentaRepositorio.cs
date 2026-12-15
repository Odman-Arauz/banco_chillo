using BancoChillo.Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Repositorios;

public sealed class CuentaRepositorio(CuentasDbContext db) : ICuentaRepositorio
{
    public async Task<IReadOnlyList<Cuenta>> ListarPorSocioAsync(Guid socioId, CancellationToken ct) =>
        await db.Cuentas
            .AsNoTracking()
            .Include(x => x.TipoCuenta)
            .Where(x => x.SocioId == socioId)
            .OrderBy(x => x.Numero)
            .ToListAsync(ct);

    public Task<Cuenta?> ObtenerPorNumeroAsync(string numero, CancellationToken ct) =>
        db.Cuentas.AsNoTracking().FirstOrDefaultAsync(x => x.Numero == numero, ct);

    // Una cuenta BLOQUEADA sigue teniendo saldo: solo las CERRADAS permiten dar de baja al socio.
    public Task<bool> TieneCuentasActivasAsync(Guid socioId, CancellationToken ct) =>
        db.Cuentas.AnyAsync(x => x.SocioId == socioId && x.Estado != EstadoCuenta.Cerrada, ct);
}
