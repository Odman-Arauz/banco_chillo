using BancoChillo.Cajeros.Application.Operaciones;
using BancoChillo.Cajeros.Domain.Agencias;
using BancoChillo.Cajeros.Domain.Operaciones;
using BancoChillo.Cajeros.Infrastructure.Persistencia;
using BancoChillo.Cajeros.Infrastructure.Persistencia.Repositorios;
using BancoChillo.Cajeros.Infrastructure.Servicios;
using BancoChillo.Cajeros.Infrastructure.Mensajeria;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Cajeros.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructuraCajeros(this IServiceCollection services, IConfiguration configuracion)
    {
        // Local: appsettings.Development.json. Render/Supabase: variable de entorno ConnectionStrings__BancoChillo.
        var cadena = configuracion.GetConnectionString("BancoChillo")
                     ?? throw new InvalidOperationException(
                         "Falta ConnectionStrings:BancoChillo. Ver docs/guias/03-levantar-proyecto-local.md");

        services.AddDbContext<CajerosDbContext>(o => o
            .UseNpgsql(cadena)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IAgenciaRepositorio, AgenciaRepositorio>();
        services.AddScoped<IOperacionVentanillaRepositorio, OperacionVentanillaRepositorio>();
        services.AddScoped<IPublicadorEventos, PublicadorEventosCajeros>();
        services.AddHostedService<DespachadorOutboxCajeros>();

        var urlCuentas = configuracion["Servicios:Cuentas"] ?? "http://localhost:5003";
        services.AddHttpClient<IClienteCuentas, ClienteCuentas>(cliente =>
        {
            cliente.BaseAddress = new Uri(urlCuentas.TrimEnd('/') + "/");
            cliente.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHealthChecks().AddDbContextCheck<CajerosDbContext>("postgres");

        return services;
    }
}
