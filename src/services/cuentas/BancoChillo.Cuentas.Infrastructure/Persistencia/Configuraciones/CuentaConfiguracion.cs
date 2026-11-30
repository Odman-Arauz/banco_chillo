using BancoChillo.Cuentas.Domain.Cuentas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Configuraciones;

public sealed class CuentaConfiguracion : IEntityTypeConfiguration<Cuenta>
{
    public void Configure(EntityTypeBuilder<Cuenta> builder)
    {
        builder.ToTable("cuentas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).UseIdentityByDefaultColumn();
        builder.Property(x => x.Numero).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Numero).IsUnique();
        builder.Property(x => x.Tipo).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Moneda).HasMaxLength(3).IsRequired();
        builder.Property(x => x.SaldoDisponible).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.SaldoContable).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.Activa).IsRequired();
    }
}
