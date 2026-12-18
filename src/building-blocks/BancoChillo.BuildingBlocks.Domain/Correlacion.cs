namespace BancoChillo.BuildingBlocks.Domain;

/// <summary>
/// Identificador de correlación de la operación actual (spec-0052).
/// Vive en Domain porque no depende de ASP.NET: lo leen el manejador de errores, los eventos del Outbox
/// y los clientes HTTP. AsyncLocal = cada petición tiene su propio valor, aunque se atiendan muchas a la vez.
/// </summary>
public static class Correlacion
{
    public const string Cabecera = "X-Correlacion-Id";

    private static readonly AsyncLocal<string?> ValorActual = new();

    /// <summary>Id de la petición en curso, o null si no hay ninguna (ej. un proceso en segundo plano).</summary>
    public static string? Actual
    {
        get => ValorActual.Value;
        set => ValorActual.Value = value;
    }

    /// <summary>
    /// Devuelve el UUID recibido en formato estándar, o uno nuevo si no llegó o no es válido (regla RC-01).
    /// Nunca se reutiliza texto inválido: así nadie puede meter basura en los logs.
    /// </summary>
    public static string Normalizar(string? valor) =>
        Guid.TryParse(valor, out var guid) && guid != Guid.Empty
            ? guid.ToString()
            : Guid.NewGuid().ToString();
}
