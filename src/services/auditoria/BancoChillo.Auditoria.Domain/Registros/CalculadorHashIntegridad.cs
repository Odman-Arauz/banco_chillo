using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BancoChillo.BuildingBlocks.Domain;

namespace BancoChillo.Auditoria.Domain.Registros;

/// <summary>
/// Servicio de dominio puro para calcular el hash SHA-256 encadenado de un registro de auditoría.
/// El JSON canónico ordena las propiedades alfabéticamente (incluyendo las claves internas de
/// datos_antes y datos_despues), omite espacios y formatea fechas en ISO 8601 UTC.
/// </summary>
public static class CalculadorHashIntegridad
{
    public static readonly string HashGenesis = new('0', 64);

    public static string? NormalizarJson(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var documento = JsonDocument.Parse(json);
            using var flujo = new MemoryStream();
            using (var escritor = new Utf8JsonWriter(flujo, new JsonWriterOptions { Indented = false }))
            {
                EscribirElementoCanonico(escritor, documento.RootElement);
            }

            return Encoding.UTF8.GetString(flujo.ToArray());
        }
        catch (JsonException ex)
        {
            throw new ExcepcionDominio($"El payload JSON de auditoría no es válido: {ex.Message}");
        }
    }

    public static string SerializarJsonCanonico(
        Guid eventoId,
        string tipoOperacion,
        Guid usuarioId,
        string servicioOrigen,
        string? datosAntes,
        string? datosDespues,
        string? ipOrigen,
        DateTime fechaTimestampUtc)
    {
        var fechaNormalizada = TruncarAMicrosegundosUtc(fechaTimestampUtc);

        using var flujo = new MemoryStream();
        using (var escritor = new Utf8JsonWriter(flujo, new JsonWriterOptions { Indented = false }))
        {
            escritor.WriteStartObject();

            // Propiedades del registro ordenadas alfabéticamente (Ordinal)
            EscribirPropiedadJson(escritor, "datosAntes", datosAntes);
            EscribirPropiedadJson(escritor, "datosDespues", datosDespues);
            escritor.WriteString("eventoId", eventoId.ToString("D"));
            escritor.WriteString("fechaTimestamp", fechaNormalizada.ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ"));

            if (string.IsNullOrWhiteSpace(ipOrigen))
            {
                escritor.WriteNull("ipOrigen");
            }
            else
            {
                escritor.WriteString("ipOrigen", ipOrigen.Trim());
            }

            escritor.WriteString("servicioOrigen", servicioOrigen.Trim());
            escritor.WriteString("tipoOperacion", TipoOperacion.Normalizar(tipoOperacion));
            escritor.WriteString("usuarioId", usuarioId.ToString("D"));

            escritor.WriteEndObject();
        }

        return Encoding.UTF8.GetString(flujo.ToArray());
    }

    public static string Calcular(
        string? hashAnterior,
        Guid eventoId,
        string tipoOperacion,
        Guid usuarioId,
        string servicioOrigen,
        string? datosAntes,
        string? datosDespues,
        string? ipOrigen,
        DateTime fechaTimestampUtc)
    {
        var previo = string.IsNullOrWhiteSpace(hashAnterior)
            ? HashGenesis
            : hashAnterior.Trim().ToLowerInvariant();

        var jsonCanonico = SerializarJsonCanonico(
            eventoId,
            tipoOperacion,
            usuarioId,
            servicioOrigen,
            datosAntes,
            datosDespues,
            ipOrigen,
            fechaTimestampUtc);

        var entrada = string.Concat(previo, jsonCanonico);
        var bytesHash = SHA256.HashData(Encoding.UTF8.GetBytes(entrada));
        return Convert.ToHexString(bytesHash).ToLowerInvariant();
    }

    public static string Calcular(string? hashAnterior, RegistroAuditoria registro) =>
        Calcular(
            hashAnterior,
            registro.EventoId,
            registro.TipoOperacion,
            registro.UsuarioId,
            registro.ServicioOrigen,
            registro.DatosAntes,
            registro.DatosDespues,
            registro.IpOrigen,
            registro.FechaTimestamp);

    public static DateTime TruncarAMicrosegundosUtc(DateTime fecha)
    {
        var utc = fecha.Kind == DateTimeKind.Utc
            ? fecha
            : fecha.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
                : fecha.ToUniversalTime();

        var ticksTruncados = utc.Ticks - (utc.Ticks % 10);
        return new DateTime(ticksTruncados, DateTimeKind.Utc);
    }

    private static void EscribirPropiedadJson(Utf8JsonWriter escritor, string nombre, string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            escritor.WriteNull(nombre);
            return;
        }

        try
        {
            using var documento = JsonDocument.Parse(json);
            escritor.WritePropertyName(nombre);
            EscribirElementoCanonico(escritor, documento.RootElement);
        }
        catch (JsonException ex)
        {
            throw new ExcepcionDominio($"El campo '{nombre}' no contiene un JSON válido: {ex.Message}");
        }
    }

    private static void EscribirElementoCanonico(Utf8JsonWriter escritor, JsonElement elemento)
    {
        switch (elemento.ValueKind)
        {
            case JsonValueKind.Object:
                escritor.WriteStartObject();
                foreach (var propiedad in elemento.EnumerateObject()
                             .GroupBy(p => p.Name, StringComparer.Ordinal)
                             .Select(g => g.Last()) // jsonb conserva solo la última propiedad repetida
                             .OrderBy(p => p.Name, StringComparer.Ordinal))
                {
                    escritor.WritePropertyName(propiedad.Name);
                    EscribirElementoCanonico(escritor, propiedad.Value);
                }
                escritor.WriteEndObject();
                break;

            case JsonValueKind.Array:
                escritor.WriteStartArray();
                foreach (var item in elemento.EnumerateArray())
                {
                    EscribirElementoCanonico(escritor, item);
                }
                escritor.WriteEndArray();
                break;

            // PostgreSQL (jsonb) devuelve "\u00F3" como "ó" y 1e2 como 100: se normalizan aquí
            // para que el hash recalculado al leer de la base coincida con el original.
            case JsonValueKind.String:
                escritor.WriteStringValue(elemento.GetString());
                break;
            case JsonValueKind.Number when elemento.TryGetDecimal(out var numero):
                escritor.WriteNumberValue(numero);
                break;
            default:
                escritor.WriteRawValue(elemento.GetRawText(), skipInputValidation: true);
                break;
        }
    }
}
