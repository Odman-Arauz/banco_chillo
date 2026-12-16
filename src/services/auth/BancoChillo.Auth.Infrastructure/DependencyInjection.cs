using BancoChillo.Auth.Application.Servicios;
using BancoChillo.Auth.Domain.Usuarios;
using BancoChillo.Auth.Infrastructure.Mensajeria;
using BancoChillo.Auth.Infrastructure.Persistencia;
using BancoChillo.Auth.Infrastructure.Persistencia.Repositorios;
using BancoChillo.Auth.Infrastructure.Seguridad;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Auth.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructuraAuth(this IServiceCollection services, IConfiguration configuracion)
    {
        var cadena = configuracion.GetConnectionString("BancoChillo")
                     ?? throw new InvalidOperationException(
                         "Falta ConnectionStrings:BancoChillo. Ver docs/guias/03-levantar-proyecto-local.md");

        services.AddDbContext<AuthDbContext>(o => o
            .UseNpgsql(cadena)
            .UseSnakeCaseNamingConvention());

        services.AddDataProtection().SetApplicationName("BancoChillo.Auth");

        services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        services.AddScoped<IConsultasAuthRepositorio, ConsultasAuthRepositorio>();
        services.AddScoped<IPublicadorEventos, PublicadorEventosOutbox>();
        services.AddSingleton<IHashContrasena, HashContrasenaBCrypt>();
        services.AddSingleton<IServicioTotp, ServicioTotpOtpNet>();
        services.AddSingleton<ICifradorSecretos, CifradorSecretosDataProtection>();
        services.AddSingleton<IGeneradorTokensSesion, GeneradorTokensSesionJwt>();

        services.AddHealthChecks().AddDbContextCheck<AuthDbContext>("postgres");

        return services;
    }
}
