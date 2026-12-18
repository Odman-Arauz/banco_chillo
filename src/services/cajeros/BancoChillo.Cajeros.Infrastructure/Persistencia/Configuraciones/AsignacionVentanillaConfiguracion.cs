using BancoChillo.Cajeros.Domain.Ventanillas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class AsignacionVentanillaConfiguracion : IEntityTypeConfiguration<AsignacionVentanilla>
{
    public void Configure(EntityTypeBuilder<AsignacionVentanilla> builder)
    {
        builder.ToTable("asignaciones_ventanilla", tabla =>
            tabla.HasCheckConstraint("chk_asignaciones_vigencia", "vigente_hasta IS NULL OR vigente_hasta >= vigente_desde"));
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.VentanillaId).IsRequired();
        builder.Property(a => a.CajeroId).IsRequired();
        builder.Property(a => a.AsignadoPor).IsRequired();
        builder.Property(a => a.VigenteDesde).IsRequired();
        builder.HasOne<Ventanilla>()
            .WithMany()
            .HasForeignKey(a => a.VentanillaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => a.VentanillaId)
            .IsUnique()
            .HasFilter("vigente_hasta IS NULL");
        builder.HasIndex(a => a.CajeroId)
            .IsUnique()
            .HasFilter("vigente_hasta IS NULL");
        builder.HasIndex(a => new { a.CajeroId, a.VigenteDesde });
    }
}
