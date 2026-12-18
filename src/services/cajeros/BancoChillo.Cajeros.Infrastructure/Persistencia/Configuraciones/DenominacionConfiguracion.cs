using BancoChillo.Cajeros.Domain.Denominaciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class DenominacionConfiguracion : IEntityTypeConfiguration<Denominacion>
{
    public void Configure(EntityTypeBuilder<Denominacion> builder)
    {
        builder.ToTable("denominaciones");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).UseIdentityByDefaultColumn();
        builder.Property(d => d.Tipo).HasMaxLength(10).IsRequired();
        builder.Property(d => d.Valor).HasPrecision(6, 2).IsRequired();
        builder.Property(d => d.Activa).IsRequired();
        builder.HasAlternateKey(d => new { d.Id, d.Valor }).HasName("uq_denominaciones_id_valor");
        builder.HasIndex(d => new { d.Tipo, d.Valor }).IsUnique();
    }
}
