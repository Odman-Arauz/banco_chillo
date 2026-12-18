using BancoChillo.Transacciones.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Transacciones.Infrastructure.Persistencia;

public sealed class TransaccionesDbContext(DbContextOptions<TransaccionesDbContext> options)
    : DbContext(options)
{
    public const string Esquema = "transacciones_bc";

    public DbSet<Transferencia> Transferencias => Set<Transferencia>();
    public DbSet<ClaveIdempotencia> ClavesIdempotencia => Set<ClaveIdempotencia>();
    public DbSet<EventoOutbox> EventosOutbox => Set<EventoOutbox>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Esquema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TransaccionesDbContext).Assembly);
    }
}
