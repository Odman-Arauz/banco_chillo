using BancoChillo.BuildingBlocks.Application;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Transacciones.Application;

public static class DependencyInjection
{
    public static IServiceCollection AgregarAplicacionTransacciones(this IServiceCollection services)
    {
        var ensamblado = typeof(DependencyInjection).Assembly;
        services.AddMediatR(configuracion => configuracion.RegisterServicesFromAssembly(ensamblado));
        services.AddValidatorsFromAssembly(ensamblado);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ComportamientoValidacion<,>));
        return services;
    }
}
