using BancoChillo.Cuentas.Domain.Cuentas;
using BancoChillo.Cuentas.Domain.Socios;
using BancoChillo.Cuentas.Infrastructure.Persistencia;
using BancoChillo.Cuentas.Infrastructure.Persistencia.Repositorios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Cuentas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructuraCuentas(
        this IServiceCollection services,
        IConfiguration configuracion)
    {
        var cadena = configuracion.GetConnectionString("BancoChillo")
                     ?? throw new InvalidOperationException(
                         "Falta ConnectionStrings:BancoChillo.");

        services.AddDbContext<CuentasDbContext>(o => o
            .UseNpgsql(cadena)
            .UseSnakeCaseNamingConvention());
        services.AddScoped<ISocioRepositorio, SocioRepositorio>();
        services.AddScoped<ICuentaRepositorio, CuentaRepositorio>();
        services.AddHealthChecks().AddDbContextCheck<CuentasDbContext>("postgres");
        return services;
    }
}
