using Microsoft.Extensions.DependencyInjection.Extensions;
using SimpleMediatR;
using SimpleMediatR.Infrastructure;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides extension methods for registering SimpleMediatR services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers SimpleMediatR services, request handlers and configured
    /// pipeline behaviors in the dependency injection container.
    /// </summary>
    /// <param name="services">
    /// The service collection to register services in.
    /// </param>
    /// <param name="configure">
    /// An optional callback used to configure assembly scanning,
    /// handler lifetimes and pipeline behavior registrations.
    /// </param>
    /// <returns>
    /// The service collection for method chaining.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the service collection is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when conflicting request handler registrations are detected
    /// or assembly types cannot be loaded.
    /// </exception>
    /// <remarks>
    /// Pipeline behaviors are registered in configuration order.
    /// Their instances and constructor dependencies are resolved
    /// by the dependency injection container.
    /// </remarks>
    public static IServiceCollection AddSimpleMediatR(
    this IServiceCollection services,
    Action<SimpleMediatRConfiguration>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var configuration = new SimpleMediatRConfiguration();

        configure?.Invoke(configuration);

        services.TryAddTransient<SimpleMediator>();

        services.TryAddTransient<ISender>(provider =>
            provider.GetRequiredService<SimpleMediator>());

        ServiceRegistrar.RegisterServices(services, configuration);
        ServiceRegistrar.RegisterBehaviors(services, configuration);

        return services;
    }
}
