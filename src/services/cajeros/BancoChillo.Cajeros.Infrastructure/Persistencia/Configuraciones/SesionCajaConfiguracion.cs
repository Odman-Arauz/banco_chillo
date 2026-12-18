using BancoChillo.Cajeros.Domain.Sesiones;
using BancoChillo.Cajeros.Domain.Ventanillas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class SesionCajaConfiguracion : IEntityTypeConfiguration<SesionCaja>
{
    public void Configure(EntityTypeBuilder<SesionCaja> builder)
    {
        builder.ToTable("sesiones_caja", tabla =>
            tabla.HasCheckConstraint("chk_sesiones_caja_estado", "estado IN ('ABIERTA', 'CERRADA', 'CUADRADA', 'DESCUADRADA')"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.VentanillaId).IsRequired();
        builder.Property(s => s.CajeroId).IsRequired();
        builder.Property(s => s.FechaApertura).IsRequired();
        builder.Property(s => s.SaldoInicial).HasPrecision(14, 2).IsRequired();
        builder.Property(s => s.Estado).HasMaxLength(20).IsRequired();
        builder.HasOne<Ventanilla>()
            .WithMany()
            .HasForeignKey(s => s.VentanillaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(s => s.VentanillaId)
            .IsUnique()
            .HasFilter("estado = 'ABIERTA'");
        builder.HasIndex(s => s.CajeroId)
            .IsUnique()
            .HasFilter("estado = 'ABIERTA'");
    }
}
