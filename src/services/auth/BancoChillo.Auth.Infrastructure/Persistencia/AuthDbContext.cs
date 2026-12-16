using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Auth.Infrastructure.Persistencia;

/// <summary>
/// DbContext del microservicio Auth. Solo opera sobre el esquema auth_bc.
/// </summary>
public sealed class AuthDbContext(DbContextOptions<AuthDbContext> options) : DbContext(options)
{
    public const string Esquema = "auth_bc";

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Rol> Roles => Set<Rol>();
    public DbSet<IntentoAcceso> IntentosAcceso => Set<IntentoAcceso>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<MensajeOutbox> OutboxMensajes => Set<MensajeOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Esquema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuthDbContext).Assembly);
    }
}
