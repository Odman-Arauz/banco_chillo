namespace BancoChillo.BuildingBlocks.Mensajeria;

/// <summary>
/// Sección "RabbitMq" de la configuración. En Docker llega como variable de entorno RabbitMq__Url.
/// Si Url está vacía, los eventos se guardan en outbox_mensajes pero no se envían (el servicio sigue funcionando).
/// </summary>
public sealed class OpcionesMensajeria
{
    public const string Seccion = "RabbitMq";

    /// <summary>Ej.: amqp://guest:guest@rabbitmq:5672. Nunca la escribas con una clave real en el repositorio.</summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>Cada cuánto el despachador revisa la tabla outbox.</summary>
    public int IntervaloSegundos { get; set; } = 2;

    /// <summary>Máximo de mensajes que se envían en cada vuelta.</summary>
    public int TamanoLote { get; set; } = 50;
}
