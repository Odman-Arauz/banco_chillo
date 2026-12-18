using BancoChillo.Cajeros.Domain.Denominaciones;
using BancoChillo.Cajeros.Domain.Sesiones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class AperturaDenominacionConfiguracion : IEntityTypeConfiguration<AperturaDenominacion>
{
    public void Configure(EntityTypeBuilder<AperturaDenominacion> builder)
    {
        builder.ToTable("apertura_denominaciones");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).UseIdentityByDefaultColumn();
        builder.Property(a => a.SesionCajaId).IsRequired();
        builder.Property(a => a.DenominacionId).IsRequired();
        builder.Property(a => a.ValorUnitario).HasPrecision(6, 2).IsRequired();
        builder.Property(a => a.Cantidad).IsRequired();
        builder.Property(a => a.Subtotal).HasPrecision(14, 2).ValueGeneratedOnAddOrUpdate();
        builder.HasOne<SesionCaja>()
            .WithMany()
            .HasForeignKey(a => a.SesionCajaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Denominacion>()
            .WithMany()
            .HasForeignKey(a => new { a.DenominacionId, a.ValorUnitario })
            .HasPrincipalKey(d => new { d.Id, d.Valor })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.SesionCajaId, a.DenominacionId }).IsUnique();
    }
}
