using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using Microsoft.EntityFrameworkCore;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia;

public sealed class CuentasDbContext(DbContextOptions<CuentasDbContext> options) : DbContext(options)
{
    public const string Esquema = "cuentas_bc";

    public DbSet<Socio> Socios => Set<Socio>();
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();
    public DbSet<TipoCuenta> TiposCuenta => Set<TipoCuenta>();
    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Esquema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CuentasDbContext).Assembly);
    }
}
