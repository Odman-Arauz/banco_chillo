namespace BancoChillo.Gateway.Middlewares;

/// <summary>
/// Da a cada petición un identificador de correlación (spec-0052, regla RC-01).
/// - Si llega la cabecera X-Correlacion-Id con un UUID válido, se conserva.
/// - Si no llega o no es un UUID (ej. "hola&lt;script&gt;"), se genera uno nuevo: nunca se reutiliza texto inválido,
///   así nadie puede meter basura en los logs.
/// El id se escribe en la petición (YARP la reenvía tal cual al microservicio) y en la respuesta.
/// </summary>
public sealed class CorrelacionMiddleware(RequestDelegate siguiente)
{
    public const string Cabecera = "X-Correlacion-Id";
    private const string ClaveItems = "CorrelacionId";

    public async Task InvokeAsync(HttpContext contexto)
    {
        var id = Normalizar(contexto.Request.Headers[Cabecera].ToString());

        contexto.Items[ClaveItems] = id;
        contexto.Request.Headers[Cabecera] = id;

        // Se escribe justo antes de enviar la respuesta: así queda nuestro valor aunque
        // el microservicio también devuelva la cabecera.
        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers[Cabecera] = id;
            return Task.CompletedTask;
        });

        await siguiente(contexto);
    }

    /// <summary>Devuelve el UUID recibido en formato estándar, o uno nuevo si no es válido.</summary>
    public static string Normalizar(string? valor) =>
        Guid.TryParse(valor, out var guid) && guid != Guid.Empty
            ? guid.ToString()
            : Guid.NewGuid().ToString();

    /// <summary>Id de la petición actual (lo usa el registro de peticiones).</summary>
    public static string? Obtener(HttpContext contexto) =>
        contexto.Items.TryGetValue(ClaveItems, out var id) ? id as string : null;
}
