using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace BancoChillo.BuildingBlocks.Infrastructure.Http;

public static class ExtensionesClienteServicio
{
    /// <summary>
    /// Registra un cliente HTTP hacia otro microservicio con todo incluido (spec-0052):
    /// token ROLE_SERVICIO, X-Correlacion-Id, timeouts, reintentos y circuit breaker.
    /// La URL se lee de "Servicios:{nombreServicio}" (en Docker: variable Servicios__Cuentas=http://cuentas:8080).
    /// Uso: services.AgregarClienteServicio&lt;IClienteCuentas, ClienteCuentas&gt;("Cuentas");
    /// </summary>
    public static IHttpClientBuilder AgregarClienteServicio<TCliente, TImplementacion>(
        this IServiceCollection services, string nombreServicio)
        where TCliente : class
        where TImplementacion : class, TCliente
    {
        services.AddOptions<OpcionesResiliencia>().BindConfiguration(OpcionesResiliencia.Seccion);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ProveedorTokenServicio>();
        services.TryAddTransient<TokenServicioHandler>();
        services.TryAddTransient<PropagadorCorrelacionHandler>();

        var cliente = services
            .AddHttpClient<TCliente, TImplementacion>((proveedor, http) =>
            {
                var url = proveedor.GetRequiredService<IConfiguration>()[$"Servicios:{nombreServicio}"];
                if (string.IsNullOrWhiteSpace(url))
                {
                    throw new InvalidOperationException(
                        $"Falta la URL Servicios:{nombreServicio}. Configúrala en appsettings.Development.json " +
                        $"o con la variable de entorno Servicios__{nombreServicio}.");
                }

                http.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            })
            .AddHttpMessageHandler<TokenServicioHandler>()
            .AddHttpMessageHandler<PropagadorCorrelacionHandler>();

        cliente.AddResilienceHandler("resiliencia", (pipeline, contexto) =>
            PoliticaResiliencia.Configurar(
                pipeline,
                contexto.ServiceProvider.GetRequiredService<IOptions<OpcionesResiliencia>>().Value));

        return cliente;
    }
}
