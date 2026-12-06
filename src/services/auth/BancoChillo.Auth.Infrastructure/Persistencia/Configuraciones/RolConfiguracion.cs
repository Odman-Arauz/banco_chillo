using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Configuraciones;

public sealed class RolConfiguracion : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).UseIdentityByDefaultColumn();
        builder.Property(r => r.Codigo).HasMaxLength(50).IsRequired();
        builder.HasIndex(r => r.Codigo).IsUnique();
        builder.Property(r => r.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Descripcion);
        builder.Property(r => r.CreadoEn).IsRequired();
    }
}
