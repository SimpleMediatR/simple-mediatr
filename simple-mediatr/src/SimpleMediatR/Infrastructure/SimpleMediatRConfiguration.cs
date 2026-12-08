using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR;

/// <summary>
/// Provides configuration options for registering SimpleMediatR services.
/// </summary>
public sealed class SimpleMediatRConfiguration
{
    private readonly HashSet<Assembly> _assemblies = [];
    private ServiceLifetime _handlerLifetime = ServiceLifetime.Transient;

    internal IReadOnlyCollection<Assembly> Assemblies => _assemblies;

    /// <summary>
    /// Gets or sets the lifetime used when registering request handlers.
    /// Defaults to <see cref="ServiceLifetime.Transient"/>.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when an unsupported service lifetime is specified.
    /// </exception>
    public ServiceLifetime HandlerLifetime
    {
        get => _handlerLifetime;
        set
        {
            if (!Enum.IsDefined(value))
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Invalid request handler service lifetime.");

            _handlerLifetime = value;
        }
    }

    /// <summary>
    /// Registers an assembly for request handler discovery.
    /// </summary>
    /// <param name="assembly">The assembly to scan.</param>
    public void RegisterServicesFromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        _assemblies.Add(assembly);
    }

    /// <summary>
    /// Registers the assembly containing the specified type
    /// for request handler discovery.
    /// </summary>
    /// <typeparam name="T">
    /// A type contained in the assembly to scan.
    /// </typeparam>
    public void RegisterServicesFromAssemblyContaining<T>()
        => RegisterServicesFromAssembly(typeof(T).Assembly);
}
