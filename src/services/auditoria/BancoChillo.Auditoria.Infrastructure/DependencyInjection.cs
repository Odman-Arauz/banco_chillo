using BancoChillo.Auditoria.Domain.Registros;
using BancoChillo.Auditoria.Infrastructure.Persistencia;
using BancoChillo.Auditoria.Infrastructure.Persistencia.Repositorios;
using BancoChillo.Auditoria.Infrastructure.Mensajeria;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Auditoria.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructuraAuditoria(
        this IServiceCollection services,
        IConfiguration configuracion)
    {
        var cadena = configuracion.GetConnectionString("BancoChillo")
                     ?? throw new InvalidOperationException(
                         "Falta ConnectionStrings:BancoChillo. Ver docs/guias/03-levantar-proyecto-local.md");

        services.AddDbContext<AuditoriaDbContext>(o => o
            .UseNpgsql(cadena)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IRegistroAuditoriaRepositorio, RegistroAuditoriaRepositorio>();

        services.AddHostedService<ConsumidorEventos>();

        services.AddHealthChecks().AddDbContextCheck<AuditoriaDbContext>("postgres");

        return services;
    }
}
