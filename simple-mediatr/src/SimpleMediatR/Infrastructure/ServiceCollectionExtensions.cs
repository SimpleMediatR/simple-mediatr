using Microsoft.Extensions.DependencyInjection.Extensions;
using SimpleMediatR;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Provides extension methods for registering SimpleMediatR services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers SimpleMediatR services with the dependency injection container.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">An optional configuration callback.</param>
    /// <returns>The service collection.</returns>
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

        return services;
    }
}
