using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Infrastructure;

internal static class ServiceRegistrar
{
    internal static void RegisterServices(
        IServiceCollection services,
        SimpleMediatRConfiguration configuration)
    {
        foreach (var assembly in configuration.Assemblies)
        {
            var handlerTypes = GetAssemblyTypes(assembly)
                .Where(IsValidHandlerType);

            foreach (var handlerType in handlerTypes)
            {
                var handlerInterfaces = handlerType.GetInterfaces()
                    .Where(interfaceType =>
                        interfaceType.IsGenericType &&
                        IsRequestHandlerInterface(interfaceType));

                foreach (var handlerInterface in handlerInterfaces)
                {
                    RegisterHandler(
                        services,
                        handlerInterface,
                        handlerType,
                        configuration.HandlerLifetime);
                }
            }
        }
    }

    /// <summary>
    /// Registers configured pipeline behaviors in their registration order.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The SimpleMediatR configuration.</param>
    internal static void RegisterBehaviors(
        IServiceCollection services,
        SimpleMediatRConfiguration configuration)
    {
        foreach (var behavior in configuration.Behaviors)
            services.Add(behavior);
    }

    private static void RegisterHandler(
        IServiceCollection services,
        Type handlerInterface,
        Type handlerType,
        ServiceLifetime lifetime)
    {
        var existingRegistrations = services
            .Where(service =>
                service.ServiceType == handlerInterface &&
                !service.IsKeyedService)
            .ToArray();

        if (existingRegistrations.Length > 0)
        {
            if (existingRegistrations.All(service =>
                service.ImplementationType == handlerType))
            {
                return;
            }

            throw new InvalidOperationException(
                $"Conflicting handler registration for " +
                $"'{handlerInterface.FullName}'. " +
                $"Cannot register '{handlerType.FullName}' because " +
                $"another registration already exists.");
        }

        services.Add(
            ServiceDescriptor.Describe(
                handlerInterface,
                handlerType,
                lifetime));
    }

    private static bool IsValidHandlerType(Type type)
    => type.IsClass &&
       !type.IsAbstract &&
       !type.ContainsGenericParameters &&
       type.GetConstructors().Length > 0;

    private static bool IsRequestHandlerInterface(Type interfaceType)
    {
        var definition = interfaceType.GetGenericTypeDefinition();

        return definition == typeof(IRequestHandler<,>) ||
               definition == typeof(IRequestHandler<>);
    }

    private static Type[] GetAssemblyTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            throw new InvalidOperationException(
                $"Failed to load types from assembly '{assembly.FullName}'.",
                exception);
        }
    }
}
