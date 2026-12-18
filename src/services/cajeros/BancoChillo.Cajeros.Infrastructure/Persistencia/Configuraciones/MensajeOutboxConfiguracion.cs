using BancoChillo.Cajeros.Domain.Operaciones;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.Cajeros.Infrastructure.Persistencia.Configuraciones;

public sealed class MensajeOutboxConfiguracion : IEntityTypeConfiguration<MensajeOutbox>
{
    public void Configure(EntityTypeBuilder<MensajeOutbox> builder)
    {
        builder.ToTable("outbox_mensajes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Tipo).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Contenido).HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.CreadoEn).IsRequired();
        builder.Property(x => x.PublicadoEn);
        builder.Property(x => x.Intentos).IsRequired();
        builder.Property(x => x.UltimoError);
    }
}
