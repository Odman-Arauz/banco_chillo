using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Repositorios;

public sealed class UsuarioRepositorio(AuthDbContext db) : IUsuarioRepositorio
{
    public Task<Usuario?> ObtenerPorIdAsync(Guid id, CancellationToken ct) =>
        db.Usuarios
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<Usuario?> ObtenerPorIdentificacionAsync(string identificacion, CancellationToken ct)
    {
        var buscada = Identificacion.DesdePersistencia(identificacion);
        return db.Usuarios
            .Include(u => u.Roles)
            .FirstOrDefaultAsync(u => u.Identificacion == buscada, ct);
    }

    public Task<Rol?> ObtenerRolPorCodigoAsync(string codigoRol, CancellationToken ct) =>
        db.Roles.FirstOrDefaultAsync(r => r.Codigo == codigoRol.Trim().ToUpperInvariant(), ct);

    public Task<bool> ExisteCorreoAsync(string correo, CancellationToken ct) =>
        db.Usuarios.AnyAsync(u => u.Correo == correo.Trim().ToLowerInvariant(), ct);

    public Task<bool> ExisteIdentificacionAsync(string identificacion, CancellationToken ct)
    {
        var buscada = Identificacion.DesdePersistencia(identificacion);
        return db.Usuarios.AnyAsync(u => u.Identificacion == buscada, ct);
    }

    public void Agregar(Usuario usuario) => db.Usuarios.Add(usuario);

    public Task RegistrarIntentoAsync(IntentoAcceso intento, CancellationToken ct)
    {
        db.IntentosAcceso.Add(intento);
        return Task.CompletedTask;
    }

    public Task AgregarRefreshTokenAsync(RefreshToken refreshToken, CancellationToken ct)
    {
        db.RefreshTokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> ObtenerRefreshTokenPorHashAsync(string tokenHash, CancellationToken ct) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    public async Task RevocarTodosRefreshTokensAsync(Guid usuarioId, DateTimeOffset ahora, CancellationToken ct)
    {
        var activos = await db.RefreshTokens
            .Where(t => t.UsuarioId == usuarioId && t.RevocadoEn == null)
            .ToListAsync(ct);

        foreach (var token in activos)
        {
            token.Revocar(ahora);
        }
    }

    public Task GuardarCambiosAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
