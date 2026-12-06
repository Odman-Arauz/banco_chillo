using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Repositorios;

public sealed class UsuarioRepositorio(AuthDbContext db) : IUsuarioRepositorio
{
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

    public Task GuardarCambiosAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
