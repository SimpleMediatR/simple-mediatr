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
    /// Registers SimpleMediatR core services and automatically discovers
    /// and registers request handlers from the configured assemblies.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">
    /// An optional callback used to configure SimpleMediatR service registration.
    /// </param>
    /// <returns>The service collection.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="services"/> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when conflicting request handler registrations are detected
    /// or types cannot be loaded from a configured assembly.
    /// </exception>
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

        return services;
    }
}
