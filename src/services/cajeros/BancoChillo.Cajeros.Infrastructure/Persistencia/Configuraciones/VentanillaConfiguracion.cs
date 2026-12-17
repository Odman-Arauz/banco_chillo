using BancoChillo.Cajeros.Domain.Agencias;
using BancoChillo.Cajeros.Domain.Ventanillas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class VentanillaConfiguracion : IEntityTypeConfiguration<Ventanilla>
{
    public void Configure(EntityTypeBuilder<Ventanilla> builder)
    {
        builder.ToTable("ventanillas", tabla =>
        {
            tabla.HasCheckConstraint("chk_ventanillas_numero", "numero_ventanilla BETWEEN 1 AND 50");
            tabla.HasCheckConstraint("chk_ventanillas_tipo", "tipo IN ('GENERAL', 'PREFERENCIAL', 'EMPRESARIAL')");
            tabla.HasCheckConstraint("chk_ventanillas_estado", "estado IN ('DISPONIBLE', 'OCUPADA', 'INACTIVA')");
        });
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).UseIdentityByDefaultColumn();
        builder.Property(v => v.AgenciaId).IsRequired();
        builder.Property(v => v.NumeroVentanilla).IsRequired();
        builder.Property(v => v.Tipo).HasMaxLength(50).IsRequired();
        builder.Property(v => v.Estado).HasMaxLength(20).IsRequired();
        builder.HasIndex(v => new { v.AgenciaId, v.NumeroVentanilla }).IsUnique();
        builder.HasOne<Agencia>()
            .WithMany()
            .HasForeignKey(v => v.AgenciaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}