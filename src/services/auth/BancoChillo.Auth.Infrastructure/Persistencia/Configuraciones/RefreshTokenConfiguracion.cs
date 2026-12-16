using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Configuraciones;

public sealed class RefreshTokenConfiguracion : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.UsuarioId).IsRequired();
        builder.Property(t => t.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(t => t.TokenHash).IsUnique();

        builder.Property(t => t.ExpiraEn).IsRequired();
        builder.Property(t => t.RevocadoEn);
        builder.Property(t => t.IpOrigen).HasMaxLength(45);
        builder.Property(t => t.AgenteUsuario);
        builder.Property(t => t.CreadoEn).IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(t => t.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
