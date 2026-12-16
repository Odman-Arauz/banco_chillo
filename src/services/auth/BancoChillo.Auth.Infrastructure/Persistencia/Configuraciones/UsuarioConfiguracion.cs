using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Configuraciones;

public sealed class UsuarioConfiguracion : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuarios");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.Identificacion)
            .HasConversion(v => v.Valor, v => Identificacion.DesdePersistencia(v))
            .HasMaxLength(13)
            .IsRequired();
        builder.HasIndex(u => u.Identificacion).IsUnique();

        builder.Property(u => u.Nombres).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Apellidos).HasMaxLength(150).IsRequired();

        builder.Property(u => u.Correo).HasMaxLength(150).IsRequired();
        builder.HasIndex(u => u.Correo).IsUnique();

        builder.Property(u => u.Telefono).HasMaxLength(20);
        builder.Property(u => u.PasswordHash).HasMaxLength(255).IsRequired();
        builder.Property(u => u.MfaHabilitado).IsRequired();
        builder.Property(u => u.MfaSecreto).HasMaxLength(255);
        builder.Property(u => u.MfaUltimoPaso);
        builder.Property(u => u.Estado).HasMaxLength(20).IsRequired();
        builder.Property(u => u.IntentosFallidos).IsRequired();
        builder.Property(u => u.BloqueadoHasta);
        builder.Property(u => u.UltimoAcceso);
        builder.Property(u => u.CreadoEn).IsRequired();
        builder.Property(u => u.ActualizadoEn).IsRequired();

        builder.Navigation(u => u.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(u => u.Roles)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "usuario_roles",
                j => j.HasOne<Rol>().WithMany().HasForeignKey("rol_id").OnDelete(DeleteBehavior.Cascade),
                j => j.HasOne<Usuario>().WithMany().HasForeignKey("usuario_id").OnDelete(DeleteBehavior.Cascade),
                j =>
                {
                    j.ToTable("usuario_roles");
                    j.HasKey("usuario_id", "rol_id");
                });
    }
}
