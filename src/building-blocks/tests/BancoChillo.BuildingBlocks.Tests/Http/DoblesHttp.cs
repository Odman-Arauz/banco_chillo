using System.Net;
using BancoChillo.BuildingBlocks.Infrastructure.Http;
using BancoChillo.BuildingBlocks.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace BancoChillo.BuildingBlocks.Tests.Http;

/// <summary>
/// Microservicio falso: responde lo que le programemos y guarda cada petición que recibe.
/// Reemplaza la red: así las pruebas no dependen de Docker.
/// </summary>
public sealed class ServidorFalso : HttpMessageHandler
{
    private readonly Queue<HttpStatusCode> _respuestas = new();

    public List<HttpRequestMessage> Recibidas { get; } = [];

    /// <summary>Código que se devuelve cuando ya no quedan respuestas programadas.</summary>
    public HttpStatusCode PorDefecto { get; set; } = HttpStatusCode.OK;

    /// <summary>Si es mayor a cero, el servidor tarda eso en responder (para probar timeouts).</summary>
    public TimeSpan Demora { get; set; } = TimeSpan.Zero;

    public ServidorFalso Responder(params HttpStatusCode[] codigos)
    {
        foreach (var codigo in codigos)
        {
            _respuestas.Enqueue(codigo);
        }

        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage peticion, CancellationToken ct)
    {
        lock (Recibidas)
        {
            Recibidas.Add(peticion);
        }

        if (Demora > TimeSpan.Zero)
        {
            await Task.Delay(Demora, ct);
        }

        var codigo = _respuestas.TryDequeue(out var programado) ? programado : PorDefecto;
        return new HttpResponseMessage(codigo) { RequestMessage = peticion };
    }
}

/// <summary>Cliente tipado de prueba, como lo sería ClienteCuentas en Cajeros.</summary>
public sealed class ClientePrueba(HttpClient http)
{
    public HttpClient Http { get; } = http;
}

/// <summary>Reloj que se adelanta a mano, para probar la renovación del token sin esperar 15 minutos.</summary>
public sealed class RelojPrueba : TimeProvider
{
    public DateTimeOffset Ahora { get; set; } = new(2026, 12, 18, 8, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Ahora;
}

internal sealed class EntornoPrueba : IHostEnvironment
{
    public string EnvironmentName { get; set; } = "Pruebas";
    public string ApplicationName { get; set; } = "BancoChillo.Pruebas";
    public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}

internal static class FabricaClientes
{
    /// <summary>
    /// Arma el contenedor de dependencias como en un servicio real y devuelve el cliente listo.
    /// Los tiempos son cortos (milisegundos) para que las pruebas terminen rápido; las reglas son las mismas.
    /// </summary>
    public static (ClientePrueba Cliente, ServidorFalso Servidor, ServiceProvider Proveedor) Crear(
        Dictionary<string, string?>? ajustes = null, TimeProvider? reloj = null)
    {
        var valores = new Dictionary<string, string?>
        {
            ["Jwt:Secreto"] = "secreto-solo-para-pruebas-de-resiliencia-0052", // ficticio
            ["Servicios:Prueba"] = "http://prueba.local",
            ["Resiliencia:TiempoPorIntento"] = "00:00:01",
            ["Resiliencia:TiempoTotal"] = "00:00:05",
            ["Resiliencia:EsperaBase"] = "00:00:00.010",
        };
        foreach (var (clave, valor) in ajustes ?? [])
        {
            valores[clave] = valor;
        }

        var configuracion = new ConfigurationBuilder().AddInMemoryCollection(valores).Build();
        var servidor = new ServidorFalso();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuracion);
        services.AddSingleton<IHostEnvironment>(new EntornoPrueba());
        services.Configure<OpcionesJwt>(configuracion.GetSection(OpcionesJwt.Seccion));
        services.AddSingleton<IGeneradorTokenJwt, GeneradorTokenJwt>();
        if (reloj is not null)
        {
            services.AddSingleton(reloj);
        }

        services.AgregarClienteServicio<ClientePrueba, ClientePrueba>("Prueba")
            .ConfigurePrimaryHttpMessageHandler(() => servidor);

        var proveedor = services.BuildServiceProvider();
        return (proveedor.GetRequiredService<ClientePrueba>(), servidor, proveedor);
    }
}
