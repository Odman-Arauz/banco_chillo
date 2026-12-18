using BancoChillo.Transacciones.Application.Transferencias;
using BancoChillo.Transacciones.Domain.Repositories;
using BancoChillo.Transacciones.Infrastructure.Http;
using BancoChillo.Transacciones.Infrastructure.Persistencia;
using BancoChillo.Transacciones.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Transacciones.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructuraTransacciones(
        this IServiceCollection services,
        IConfiguration configuracion)
    {
        var cadena = configuracion.GetConnectionString("BancoChillo")
                     ?? throw new InvalidOperationException("Falta ConnectionStrings:BancoChillo.");
        services.AddDbContext<TransaccionesDbContext>(opciones => opciones
            .UseNpgsql(cadena)
            .UseSnakeCaseNamingConvention());
        services.AddScoped<ITransferenciaRepositorio, TransferenciaRepositorio>();
        services.AddHealthChecks().AddDbContextCheck<TransaccionesDbContext>("postgres");

        var urlCuentas = configuracion["Servicios:Cuentas:Url"];
        if (string.IsNullOrWhiteSpace(urlCuentas))
        {
            urlCuentas = string.Equals(
                Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
                "true",
                StringComparison.OrdinalIgnoreCase)
                ? "http://cuentas:8080"
                : "http://localhost:5003";
        }

        services.AddHttpClient<IClienteCuentas, ClienteCuentasHttp>(cliente =>
        {
            cliente.BaseAddress = new Uri(urlCuentas, UriKind.Absolute);
            cliente.Timeout = TimeSpan.FromSeconds(10);
        });
        return services;
    }
}
