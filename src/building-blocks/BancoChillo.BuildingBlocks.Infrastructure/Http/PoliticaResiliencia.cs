using System.Net;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Timeout;

namespace BancoChillo.BuildingBlocks.Infrastructure.Http;

/// <summary>
/// Números de la política (spec-0052, RR-01 a RR-04). Se pueden cambiar en la sección "Resiliencia" de appsettings;
/// los valores por defecto son los acordados en la spec.
/// </summary>
public sealed class OpcionesResiliencia
{
    public const string Seccion = "Resiliencia";

    /// <summary>Máximo por intento (RR-01).</summary>
    public TimeSpan TiempoPorIntento { get; set; } = TimeSpan.FromSeconds(3);

    /// <summary>Máximo para toda la llamada, sumando reintentos y esperas (RR-01).</summary>
    public TimeSpan TiempoTotal { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Reintentos después del primer intento (RR-02).</summary>
    public int Reintentos { get; set; } = 2;

    /// <summary>Espera antes del primer reintento; se duplica en el siguiente (exponencial).</summary>
    public TimeSpan EsperaBase { get; set; } = TimeSpan.FromMilliseconds(200);

    /// <summary>Proporción de fallos que abre el circuito: 0.5 = 50 % (RR-04).</summary>
    public double ProporcionFallosCircuito { get; set; } = 0.5;

    /// <summary>Mínimo de llamadas en la ventana antes de poder abrir el circuito (RR-04).</summary>
    public int MinimoLlamadasCircuito { get; set; } = 10;

    /// <summary>Ventana de tiempo en la que se cuentan los fallos.</summary>
    public TimeSpan VentanaCircuito { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Tiempo que el circuito queda abierto antes de probar otra vez (RR-04).</summary>
    public TimeSpan TiempoCircuitoAbierto { get; set; } = TimeSpan.FromSeconds(15);
}

/// <summary>
/// Arma la política de resiliencia de las llamadas entre microservicios. Las capas van de afuera hacia adentro:
///   1. Tiempo total (10 s)  2. Reintentos (2)  3. Circuit breaker  4. Tiempo por intento (3 s)
/// El circuit breaker va dentro de los reintentos: cada intento fallido cuenta para abrir el circuito.
/// </summary>
public static class PoliticaResiliencia
{
    public const string CabeceraIdempotencia = "Idempotency-Key";

    public static void Configurar(ResiliencePipelineBuilder<HttpResponseMessage> pipeline, OpcionesResiliencia o)
    {
        pipeline.AddTimeout(o.TiempoTotal);

        // Con Reintentos = 0 no se agrega la capa (Polly exige al menos 1 reintento si la capa existe).
        if (o.Reintentos > 0)
        {
            AgregarReintentos(pipeline, o);
        }

        pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = o.ProporcionFallosCircuito,
            MinimumThroughput = o.MinimoLlamadasCircuito,
            SamplingDuration = o.VentanaCircuito,
            BreakDuration = o.TiempoCircuitoAbierto,
            ShouldHandle = args => ValueTask.FromResult(EsFalloTemporal(args.Outcome)),
        });

        pipeline.AddTimeout(o.TiempoPorIntento);
    }

    private static void AgregarReintentos(ResiliencePipelineBuilder<HttpResponseMessage> pipeline, OpcionesResiliencia o) =>
        pipeline.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = o.Reintentos,
            BackoffType = DelayBackoffType.Exponential,
            Delay = o.EsperaBase,
            UseJitter = true, // pequeña variación al azar: evita que muchos clientes reintenten en el mismo instante
            ShouldHandle = args => ValueTask.FromResult(
                EsFalloTemporal(args.Outcome) && SePuedeRepetir(args.Context.GetRequestMessage())),
        });

    /// <summary>
    /// RR-02: fallo temporal = 5xx, 408 o error de red/timeout. Un 4xx (400, 401, 404, 409, 422) NO lo es:
    /// repetir la misma petición daría el mismo error.
    /// </summary>
    public static bool EsFalloTemporal(Outcome<HttpResponseMessage> resultado) =>
        resultado.Exception is HttpRequestException or TimeoutRejectedException
        || resultado.Result is { } respuesta
           && ((int)respuesta.StatusCode >= 500 || respuesta.StatusCode == HttpStatusCode.RequestTimeout);

    /// <summary>
    /// RR-03: GET, HEAD, PUT, DELETE y OPTIONS se pueden repetir sin efectos extra.
    /// Un POST solo si trae Idempotency-Key: sin ella, repetir un depósito podría duplicar el dinero.
    /// </summary>
    public static bool SePuedeRepetir(HttpRequestMessage? peticion)
    {
        if (peticion is null)
        {
            return false;
        }

        var metodo = peticion.Method;
        return metodo == HttpMethod.Get || metodo == HttpMethod.Head || metodo == HttpMethod.Put
               || metodo == HttpMethod.Delete || metodo == HttpMethod.Options
               || peticion.Headers.Contains(CabeceraIdempotencia);
    }

    /// <summary>
    /// Para el servicio que llama: true si el otro servicio "no está disponible" (no respondió a tiempo,
    /// falló la red o el circuito está abierto). Cajeros lo traduce a 503.
    /// </summary>
    public static bool EsServicioNoDisponible(Exception excepcion) =>
        excepcion is HttpRequestException or ExecutionRejectedException;
}
