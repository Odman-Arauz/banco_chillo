using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Fila de la tabla &lt;esquema&gt;.outbox_mensajes: un evento guardado junto con la operación de negocio,
/// pendiente de publicar en RabbitMQ mientras <see cref="PublicadoEn"/> sea null.
/// </summary>
public sealed class MensajeOutbox
{
    private const int LargoMaximoError = 2000;

    public Guid Id { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Contenido { get; private set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? PublicadoEn { get; private set; }
    public int Intentos { get; private set; }
    public string? UltimoError { get; private set; }

    private MensajeOutbox() { } // EF Core

    public static MensajeOutbox Crear(EventoIntegracion evento) => new()
    {
        Id = evento.EventoId,
        Tipo = evento.Tipo,
        Contenido = evento.AJson(),
        CreadoEn = DateTimeOffset.UtcNow,
    };

    public void MarcarPublicado(DateTimeOffset momento)
    {
        Intentos++;
        PublicadoEn = momento;
        UltimoError = null;
    }

    public void RegistrarFallo(string error)
    {
        Intentos++;
        UltimoError = error.Length > LargoMaximoError ? error[..LargoMaximoError] : error;
    }
}

/// <summary>
/// Mapeo a la tabla creada por el script SQL de cada servicio (ej. database/schema/03-cajeros/05-outbox.sql).
/// Los nombres de columna van explícitos para no depender de la convención de nombres de cada servicio.
/// </summary>
public sealed class MensajeOutboxConfiguracion : IEntityTypeConfiguration<MensajeOutbox>
{
    public const string Tabla = "outbox_mensajes";

    public void Configure(EntityTypeBuilder<MensajeOutbox> builder)
    {
        builder.ToTable(Tabla);
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(m => m.Tipo).HasColumnName("tipo").HasMaxLength(120).IsRequired();
        builder.Property(m => m.Contenido).HasColumnName("contenido").HasColumnType("jsonb").IsRequired();
        builder.Property(m => m.CreadoEn).HasColumnName("creado_en");
        builder.Property(m => m.PublicadoEn).HasColumnName("publicado_en");
        builder.Property(m => m.Intentos).HasColumnName("intentos");
        builder.Property(m => m.UltimoError).HasColumnName("ultimo_error");
    }
}

public static class ExtensionesModeloOutbox
{
    /// <summary>
    /// Agrega la tabla outbox_mensajes al modelo del DbContext. Llámalo en OnModelCreating,
    /// después de HasDefaultSchema, para que la tabla quede en el esquema del servicio.
    /// </summary>
    public static ModelBuilder AplicarOutbox(this ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfiguration(new MensajeOutboxConfiguracion());
}
