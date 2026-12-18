using System.Diagnostics;
using System.Text.RegularExpressions;
using BancoChillo.BuildingBlocks.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace BancoChillo.BuildingBlocks.Infrastructure;

/// <summary>
/// Identificador de correlación en los microservicios .NET (spec-0052, reglas RC-01 y RC-02).
/// 1. Lee X-Correlacion-Id (lo pone el Gateway); si falta o no es válido, crea uno.
///    Así también funciona cuando se llama al servicio directo, sin Gateway.
/// 2. Lo guarda en Correlacion.Actual para el resto de la petición y lo devuelve en la respuesta.
/// 3. Escribe una línea de log por petición con el id, igual que el Gateway:
///    "POST /api/v1/cajeros/depositos -> 201 en 85 ms [correlacion 3f2a...]".
///    Sin cuerpos, cabeceras ni query strings; los números de 6 o más dígitos de la ruta se ocultan.
/// </summary>
public sealed partial class CorrelacionMiddleware(RequestDelegate siguiente, ILogger<CorrelacionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        var id = Correlacion.Normalizar(contexto.Request.Headers[Correlacion.Cabecera].ToString());
        Correlacion.Actual = id;
        contexto.Response.OnStarting(() =>
        {
            contexto.Response.Headers[Correlacion.Cabecera] = id;
            return Task.CompletedTask;
        });

        var cronometro = Stopwatch.StartNew();
        try
        {
            await siguiente(contexto);
        }
        finally
        {
            cronometro.Stop();

            // /health lo consulta Docker cada pocos segundos: registrarlo solo llenaría el log.
            if (!contexto.Request.Path.StartsWithSegments("/health"))
            {
                var estado = contexto.Response.StatusCode;
                var nivel = estado >= StatusCodes.Status500InternalServerError ? LogLevel.Warning : LogLevel.Information;
                logger.Log(nivel, "{Metodo} {Ruta} -> {Estado} en {Milisegundos} ms [correlacion {CorrelacionId}]",
                    contexto.Request.Method, EnmascararRuta(contexto.Request.Path.Value), estado,
                    cronometro.ElapsedMilliseconds, id);
            }
        }
    }

    /// <summary>Reemplaza secuencias de 6 o más dígitos por "***" (cédulas, números de cuenta).</summary>
    public static string EnmascararRuta(string? ruta) =>
        string.IsNullOrEmpty(ruta) ? "/" : DigitosLargos().Replace(ruta, "***");

    [GeneratedRegex(@"\d{6,}")]
    private static partial Regex DigitosLargos();
}
