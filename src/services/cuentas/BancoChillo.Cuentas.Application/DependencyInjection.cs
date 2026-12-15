using BancoChillo.BuildingBlocks.Application;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace BancoChillo.Cuentas.Application;

public static class DependencyInjection
{
    public static IServiceCollection AgregarAplicacionCuentas(this IServiceCollection services)
    {
        var ensamblado = typeof(DependencyInjection).Assembly;
        services.AddMediatR(c => c.RegisterServicesFromAssembly(ensamblado));
        services.AddValidatorsFromAssembly(ensamblado);
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ComportamientoValidacion<,>));
        return services;
    }
}
