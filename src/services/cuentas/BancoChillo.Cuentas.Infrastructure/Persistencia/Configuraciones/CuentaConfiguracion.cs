using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Configuraciones;

public sealed class CuentaConfiguracion : IEntityTypeConfiguration<Cuenta>
{
    public void Configure(EntityTypeBuilder<Cuenta> builder)
    {
        builder.ToTable("cuentas");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Numero).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.Numero).IsUnique();
        builder.Property(x => x.SaldoDisponible).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.SaldoContable).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.Estado).HasMaxLength(20).IsRequired();
        // Control de concurrencia optimista: dos operaciones simultáneas no pueden pisarse el saldo.
        builder.Property(x => x.Version).IsConcurrencyToken();
        builder.HasOne<Socio>().WithMany().HasForeignKey(x => x.SocioId);
        builder.HasOne(x => x.TipoCuenta).WithMany().HasForeignKey(x => x.TipoCuentaId);
    }
}

public sealed class TipoCuentaConfiguracion : IEntityTypeConfiguration<TipoCuenta>
{
    public void Configure(EntityTypeBuilder<TipoCuenta> builder)
    {
        builder.ToTable("tipos_cuenta");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Codigo).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.Codigo).IsUnique();
        builder.Property(x => x.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(x => x.TasaInteresAnual).HasPrecision(7, 4).IsRequired();
    }
}

public sealed class MovimientoCuentaConfiguracion : IEntityTypeConfiguration<MovimientoCuenta>
{
    public void Configure(EntityTypeBuilder<MovimientoCuenta> builder)
    {
        builder.ToTable("movimientos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Tipo).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Monto).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.SaldoResultante).HasPrecision(14, 2).IsRequired();
        builder.Property(x => x.Referencia).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Origen).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CreadoEn).IsRequired();
        builder.HasIndex(x => x.IdOperacionOrigen)
            .IsUnique()
            .HasDatabaseName("ux_movimientos_id_operacion_origen")
            .HasFilter("id_operacion_origen IS NOT NULL");
        builder.HasOne<Cuenta>().WithMany().HasForeignKey(x => x.CuentaId);
    }
}
