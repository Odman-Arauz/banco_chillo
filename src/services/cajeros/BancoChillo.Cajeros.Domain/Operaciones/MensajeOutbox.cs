using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Cajeros.Domain.Operaciones;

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

    public static MensajeOutbox Crear(Guid id, string tipo, string contenido, DateTimeOffset ahora)
    {
        if (id == Guid.Empty || string.IsNullOrWhiteSpace(tipo) || string.IsNullOrWhiteSpace(contenido))
        {
            throw new ExcepcionDominio("Los datos del mensaje outbox son obligatorios.");
        }

        return new MensajeOutbox
        {
            Id = id,
            Tipo = tipo.Trim(),
            Contenido = contenido,
            CreadoEn = ahora,
            Intentos = 0,
        };
    }

    public void RegistrarFallo(string error)
    {
        Intentos++;
        UltimoError = error.Length > 1000 ? error[..1000] : error;
    }

    public void MarcarPublicado(DateTimeOffset ahora)
    {
        PublicadoEn = ahora;
        UltimoError = null;
    }
}
