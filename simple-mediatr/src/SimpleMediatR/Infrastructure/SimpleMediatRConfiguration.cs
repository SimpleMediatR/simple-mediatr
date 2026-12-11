using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR;

/// <summary>
/// Provides configuration options for registering SimpleMediatR services.
/// </summary>
public sealed class SimpleMediatRConfiguration
{
    private readonly HashSet<Assembly> _assemblies = [];
    private readonly List<ServiceDescriptor> _behaviors = [];
    private ServiceLifetime _handlerLifetime = ServiceLifetime.Transient;

    internal IReadOnlyCollection<Assembly> Assemblies => _assemblies;
    internal IReadOnlyList<ServiceDescriptor> Behaviors => _behaviors;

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

    /// <summary>
    /// Registers an open generic pipeline behavior with the specified service lifetime.
    /// </summary>
    /// <param name="behaviorType">The open generic pipeline behavior type.</param>
    /// <param name="serviceLifetime">The lifetime of the pipeline behavior.</param>
    /// <returns>The current configuration instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="behaviorType"/> is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the specified type is not a valid open generic pipeline behavior.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when an unsupported service lifetime is specified.
    /// </exception>
    public SimpleMediatRConfiguration AddOpenBehavior(
        Type behaviorType,
        ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (!Enum.IsDefined(serviceLifetime))
            throw new ArgumentOutOfRangeException(
                nameof(serviceLifetime),
                serviceLifetime,
                "Invalid pipeline behavior service lifetime.");

        if (!IsValidOpenBehaviorType(behaviorType))
        {
            throw new ArgumentException(
                $"Type '{behaviorType}' must be a concrete open generic " +
                $"implementation of IPipelineBehavior<TRequest, TResponse>.",
                nameof(behaviorType));
        }

        _behaviors.Add(
            ServiceDescriptor.Describe(
                typeof(IPipelineBehavior<,>),
                behaviorType,
                serviceLifetime));

        return this;
    }

    /// <summary>
    /// Registers a closed generic pipeline behavior with the specified service lifetime.
    /// </summary>
    /// <typeparam name="TBehavior">The pipeline behavior implementation type.</typeparam>
    /// <param name="serviceLifetime">The lifetime of the pipeline behavior.</param>
    /// <returns>The current configuration instance.</returns>
    public SimpleMediatRConfiguration AddBehavior<TBehavior>(
        ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
        where TBehavior : class
        => AddBehavior(typeof(TBehavior), serviceLifetime);

    /// <summary>
    /// Registers a closed generic pipeline behavior with the specified service lifetime.
    /// </summary>
    /// <param name="behaviorType">The pipeline behavior implementation type.</param>
    /// <param name="serviceLifetime">The lifetime of the pipeline behavior.</param>
    /// <returns>The current configuration instance.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the behavior type is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the behavior type is invalid.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when an unsupported service lifetime is specified.
    /// </exception>
    public SimpleMediatRConfiguration AddBehavior(
        Type behaviorType,
        ServiceLifetime serviceLifetime = ServiceLifetime.Transient)
    {
        ArgumentNullException.ThrowIfNull(behaviorType);

        if (!Enum.IsDefined(serviceLifetime))
            throw new ArgumentOutOfRangeException(
                nameof(serviceLifetime),
                serviceLifetime,
                "Invalid pipeline behavior service lifetime.");

        if (!IsValidClosedBehaviorType(behaviorType))
            throw new ArgumentException(
                $"Type '{behaviorType}' must be a concrete closed generic " +
                $"implementation of IPipelineBehavior<TRequest, TResponse>.",
                nameof(behaviorType));

        var behaviorInterfaces = behaviorType.GetInterfaces()
            .Where(IsPipelineBehaviorInterface);

        foreach (var behaviorInterface in behaviorInterfaces)
            _behaviors.Add(ServiceDescriptor.Describe(
                behaviorInterface,
                behaviorType,
                serviceLifetime));

        return this;
    }

    private static bool IsValidOpenBehaviorType(Type behaviorType)
    {
        if (!behaviorType.IsClass ||
            behaviorType.IsAbstract ||
            !behaviorType.IsGenericTypeDefinition ||
            behaviorType.GetConstructors().Length == 0)
        {
            return false;
        }

        var genericArguments = behaviorType.GetGenericArguments();

        if (genericArguments.Length != 2)
            return false;

        return behaviorType.GetInterfaces().Any(interfaceType =>
            IsPipelineBehaviorInterface(interfaceType) &&
            interfaceType.GetGenericArguments().SequenceEqual(genericArguments));
    }

    private static bool IsValidClosedBehaviorType(Type behaviorType)
    => behaviorType.IsClass &&
       !behaviorType.IsAbstract &&
       !behaviorType.ContainsGenericParameters &&
       behaviorType.GetConstructors().Length > 0 &&
       behaviorType.GetInterfaces().Any(IsPipelineBehaviorInterface);

    private static bool IsPipelineBehaviorInterface(Type interfaceType)
        => interfaceType.IsGenericType &&
           interfaceType.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>);
}
