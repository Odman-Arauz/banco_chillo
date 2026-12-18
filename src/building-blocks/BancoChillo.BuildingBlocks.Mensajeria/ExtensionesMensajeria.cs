using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.BuildingBlocks.Mensajeria;

public static class ExtensionesMensajeria
{
    /// <summary>
    /// Registra la mensajería con Outbox para un servicio. Uso en DependencyInjection.cs de Infrastructure:
    /// <code>services.AgregarMensajeria&lt;CajerosDbContext&gt;(configuracion);</code>
    /// Requisitos: la tabla outbox_mensajes en el esquema del servicio (script SQL) y
    /// modelBuilder.AplicarOutbox() en OnModelCreating. Guía: docs/guias/13-eventos-rabbitmq.md
    /// </summary>
    public static IServiceCollection AgregarMensajeria<TContexto>(this IServiceCollection services, IConfiguration configuracion)
        where TContexto : DbContext
    {
        services.Configure<OpcionesMensajeria>(configuracion.GetSection(OpcionesMensajeria.Seccion));

        services.AddSingleton<IEmisorEventos, EmisorRabbitMq>();
        services.AddScoped<IPublicadorEventos, PublicadorEventos<TContexto>>();
        services.AddScoped<ProcesadorOutbox<TContexto>>();
        services.AddHostedService<DespachadorOutbox<TContexto>>();

        return services;
    }
}
