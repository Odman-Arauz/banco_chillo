using BancoChillo.Auditoria.Domain.Registros;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Auditoria.Infrastructure.Persistencia;

/// <summary>
/// DbContext del microservicio Auditoría. Solo accede a su esquema propio (auditoria_bc).
/// </summary>
public sealed class AuditoriaDbContext(DbContextOptions<AuditoriaDbContext> options) : DbContext(options)
{
    public const string Esquema = "auditoria_bc";

    public DbSet<RegistroAuditoria> RegistrosAuditoria => Set<RegistroAuditoria>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Esquema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AuditoriaDbContext).Assembly);
    }
}
