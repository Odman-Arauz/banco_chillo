using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auth.Domain.Usuarios;

/// <summary>
/// Mensaje de integración pendiente o publicado en la tabla outbox (auth_bc.outbox_mensajes).
/// </summary>
public sealed class MensajeOutbox : Entidad<Guid>
{
    public string Tipo { get; private set; } = string.Empty;
    public string Contenido { get; private set; } = string.Empty;
    public DateTimeOffset CreadoEn { get; private set; }
    public DateTimeOffset? PublicadoEn { get; private set; }
    public int Intentos { get; private set; }
    public string? UltimoError { get; private set; }

    private MensajeOutbox()
    {
    }

    public static MensajeOutbox Crear(Guid id, string tipo, string contenidoJson, DateTimeOffset ahora)
    {
        if (string.IsNullOrWhiteSpace(tipo))
        {
            throw new ExcepcionDominio("El tipo de evento outbox es obligatorio.");
        }

        return new MensajeOutbox
        {
            Id = id,
            Tipo = tipo.Trim(),
            Contenido = contenidoJson,
            CreadoEn = ahora,
            Intentos = 0,
        };
    }
}
