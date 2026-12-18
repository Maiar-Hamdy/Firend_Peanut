using System;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Application;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Auto-register all ICommandHandler and IQueryHandler implementations
        var handlerTypes = assembly.GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsPublic)
            .SelectMany(t => t.GetInterfaces(), (t, i) => new { Type = t, Interface = i })
            .Where(x => 
                (x.Interface.IsGenericType && x.Interface.GetGenericTypeDefinition() == typeof(ICommandHandler<,>)) ||
                (x.Interface.IsGenericType && x.Interface.GetGenericTypeDefinition() == typeof(IQueryHandler<,>))
            );

        foreach (var handler in handlerTypes)
        {
            services.AddTransient(handler.Interface, handler.Type);
        }

        return services;
    }
}




