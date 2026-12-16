using BancoChillo.Auth.Domain.Usuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Auth.Infrastructure.Persistencia.Configuraciones;

public sealed class MensajeOutboxConfiguracion : IEntityTypeConfiguration<MensajeOutbox>
{
    public void Configure(EntityTypeBuilder<MensajeOutbox> builder)
    {
        builder.ToTable("outbox_mensajes");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Tipo).HasMaxLength(100).IsRequired();
        builder.Property(m => m.Contenido).HasColumnType("jsonb").IsRequired();
        builder.Property(m => m.CreadoEn).IsRequired();
        builder.Property(m => m.PublicadoEn);
        builder.Property(m => m.Intentos).IsRequired();
        builder.Property(m => m.UltimoError);
    }
}
