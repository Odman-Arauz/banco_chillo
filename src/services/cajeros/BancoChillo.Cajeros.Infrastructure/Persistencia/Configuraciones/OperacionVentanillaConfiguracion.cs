using BancoChillo.Cajeros.Domain.Operaciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class OperacionVentanillaConfiguracion : IEntityTypeConfiguration<OperacionVentanilla>
{
    public void Configure(EntityTypeBuilder<OperacionVentanilla> builder)
    {
        builder.ToTable("operaciones_ventanilla");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.SesionCajaId).IsRequired();
        builder.Property(o => o.Tipo).HasMaxLength(10).IsRequired();
        builder.Property(o => o.NumeroCuenta).HasMaxLength(20).IsRequired();
        builder.Property(o => o.Monto).HasPrecision(14, 2).IsRequired();
        builder.Property(o => o.ClaveIdempotencia).IsRequired();
        builder.HasIndex(o => o.ClaveIdempotencia).IsUnique();
        builder.Property(o => o.RequiereAutorizacion).IsRequired();
        builder.Property(o => o.SupervisorId);
        builder.Property(o => o.AutorizacionId);
        builder.HasIndex(o => o.AutorizacionId).IsUnique();
        builder.Property(o => o.Referencia).HasMaxLength(100);
        builder.Property(o => o.NumeroComprobante).HasMaxLength(30).IsRequired();
        builder.HasIndex(o => o.NumeroComprobante).IsUnique();
        builder.Property(o => o.DeclaracionFondos).HasColumnType("jsonb");
        builder.Property(o => o.CajeroId).IsRequired();
        builder.Property(o => o.CreadoEn).IsRequired();
        builder.Property(o => o.OperacionReversadaId);
        builder.HasIndex(o => o.OperacionReversadaId)
            .IsUnique()
            .HasFilter("operacion_reversada_id IS NOT NULL")
            .HasDatabaseName("uq_operaciones_ventanilla_reversada");
        builder.Property(o => o.MotivoReverso).HasMaxLength(300);
    }
}
