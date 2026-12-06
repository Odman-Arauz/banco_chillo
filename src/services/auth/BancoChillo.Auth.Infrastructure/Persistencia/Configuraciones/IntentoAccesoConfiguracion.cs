using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Configuraciones;

public sealed class IntentoAccesoConfiguracion : IEntityTypeConfiguration<IntentoAcceso>
{
    public void Configure(EntityTypeBuilder<IntentoAcceso> builder)
    {
        builder.ToTable("intentos_acceso");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).UseIdentityByDefaultColumn();
        builder.Property(i => i.UsuarioId);
        builder.Property(i => i.IdentificacionIngresada).HasMaxLength(13).IsRequired();
        builder.Property(i => i.Exitoso).IsRequired();
        builder.Property(i => i.Motivo).HasMaxLength(40).IsRequired();
        builder.Property(i => i.IpOrigen).HasMaxLength(45);
        builder.Property(i => i.CreadoEn).IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(i => i.UsuarioId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
