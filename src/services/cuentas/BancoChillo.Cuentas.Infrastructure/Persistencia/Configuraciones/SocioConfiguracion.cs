using BancoChillo.Cuentas.Domain.Socios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cuentas.Infrastructure.Persistencia.Configuraciones;

public sealed class SocioConfiguracion : IEntityTypeConfiguration<Socio>
{
    public void Configure(EntityTypeBuilder<Socio> builder)
    {
        builder.ToTable("socios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Identificacion).HasMaxLength(13).IsRequired();
        builder.HasIndex(x => x.Identificacion).IsUnique();
        builder.Property(x => x.Nombres).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Apellidos).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Correo).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Telefono).HasMaxLength(20);
        builder.Property(x => x.FechaNacimiento).IsRequired();
        builder.Property(x => x.Estado).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.UsuarioId)
            .IsUnique()
            .HasDatabaseName("ux_socios_usuario_id");
    }
}
