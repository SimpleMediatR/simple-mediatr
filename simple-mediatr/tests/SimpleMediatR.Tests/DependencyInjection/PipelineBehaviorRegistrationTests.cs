using Microsoft.Extensions.DependencyInjection;
using SimpleMediatR.Tests.Fixtures.Requests;
using SimpleMediatR.Tests.Fixtures.Handlers;

namespace SimpleMediatR.Tests.DependencyInjection;

public sealed class PipelineBehaviorRegistrationTests
{
    [Fact]
    public void AddSimpleMediatRShouldRegisterOpenGenericBehavior()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.AddOpenBehavior(typeof(FirstOpenBehavior<,>)));

        using var provider = services.BuildServiceProvider();

        var behavior = provider.GetRequiredService<
            IPipelineBehavior<TestQuery, string>>();

        // Assert
        Assert.IsType<FirstOpenBehavior<TestQuery, string>>(behavior);
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterClosedBehaviorUsingGenericMethod()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.AddBehavior<ClosedBehavior>());

        using var provider = services.BuildServiceProvider();

        var behavior = provider.GetRequiredService<
            IPipelineBehavior<TestQuery, string>>();

        // Assert
        Assert.IsType<ClosedBehavior>(behavior);
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterClosedBehaviorUsingType()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.AddBehavior(typeof(ClosedBehavior)));

        using var provider = services.BuildServiceProvider();

        var behavior = provider.GetRequiredService<
            IPipelineBehavior<TestQuery, string>>();

        // Assert
        Assert.IsType<ClosedBehavior>(behavior);
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterMultipleOpenBehaviorsInOrder()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.AddOpenBehavior(typeof(FirstOpenBehavior<,>));
            cfg.AddOpenBehavior(typeof(SecondOpenBehavior<,>));
        });

        using var provider = services.BuildServiceProvider();

        var behaviors = provider.GetServices<
            IPipelineBehavior<TestQuery, string>>();

        // Assert
        Assert.Collection(
            behaviors,
            behavior => Assert.IsType<
                FirstOpenBehavior<TestQuery, string>>(behavior),
            behavior => Assert.IsType<
                SecondOpenBehavior<TestQuery, string>>(behavior));
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterMixedBehaviorsInOrder()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.AddOpenBehavior(typeof(FirstOpenBehavior<,>));
            cfg.AddBehavior<ClosedBehavior>();
            cfg.AddOpenBehavior(typeof(SecondOpenBehavior<,>));
        });

        using var provider = services.BuildServiceProvider();

        var behaviors = provider.GetServices<
            IPipelineBehavior<TestQuery, string>>();

        // Assert
        Assert.Collection(
            behaviors,
            behavior => Assert.IsType<
                FirstOpenBehavior<TestQuery, string>>(behavior),
            behavior => Assert.IsType<ClosedBehavior>(behavior),
            behavior => Assert.IsType<
                SecondOpenBehavior<TestQuery, string>>(behavior));
    }

    [Fact]
    public async Task SendShouldExecuteConfiguredBehaviorsInRegistrationOrderAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new ExecutionTracker();

        services.AddSingleton(tracker);

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.AddOpenBehavior(typeof(FirstTrackingBehavior<,>));
            cfg.AddOpenBehavior(typeof(SecondTrackingBehavior<,>));
        });

        using var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();
        var request = new TestQuery();

        // Act
        var response = await sender.Send(request);

        // Assert
        Assert.Equal("Test response", response);

        Assert.Equal(
            [
                "First:Before",
            "Second:Before",
            "Second:After",
            "First:After"
            ],
            tracker.Entries);
    }


    [Fact]
    public void AddSimpleMediatRShouldResolveBehaviorConstructorDependencies()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new ExecutionTracker();

        services.AddSingleton(tracker);

        services.AddSimpleMediatR(cfg =>
            cfg.AddOpenBehavior(typeof(DependencyBehavior<,>)));

        using var provider = services.BuildServiceProvider();

        // Act
        var behavior = provider.GetRequiredService<
            IPipelineBehavior<TestQuery, string>>();

        // Assert
        var dependencyBehavior = Assert.IsType<
            DependencyBehavior<TestQuery, string>>(behavior);

        Assert.Same(tracker, dependencyBehavior.Tracker);
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterBehaviorsAsTransientByDefault()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.AddOpenBehavior(typeof(FirstOpenBehavior<,>));
            cfg.AddBehavior<ClosedBehavior>();
            cfg.AddBehavior(typeof(ClosedBehavior));
        });

        var descriptors = services
            .Where(service =>
                service.ServiceType == typeof(IPipelineBehavior<,>) ||
                service.ServiceType == typeof(IPipelineBehavior<TestQuery, string>))
            .ToArray();

        // Assert
        Assert.Equal(3, descriptors.Length);

        Assert.All(descriptors, descriptor =>
            Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime));
    }

    [Theory]
    [InlineData(ServiceLifetime.Transient)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Singleton)]
    public void AddSimpleMediatRShouldRespectConfiguredBehaviorLifetime(
    ServiceLifetime lifetime)
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.AddOpenBehavior(typeof(FirstOpenBehavior<,>), lifetime);
            cfg.AddBehavior<ClosedBehavior>(lifetime);
            cfg.AddBehavior(typeof(ClosedBehavior), lifetime);
        });

        var descriptors = services
            .Where(service =>
                service.ServiceType == typeof(IPipelineBehavior<,>) ||
                service.ServiceType == typeof(IPipelineBehavior<TestQuery, string>))
            .ToArray();

        // Assert
        Assert.Equal(3, descriptors.Length);

        Assert.All(descriptors, descriptor =>
            Assert.Equal(lifetime, descriptor.Lifetime));
    }

    [Theory]
    [InlineData(ServiceLifetime.Transient, false, false)]
    [InlineData(ServiceLifetime.Scoped, true, false)]
    [InlineData(ServiceLifetime.Singleton, true, true)]
    public void AddSimpleMediatRShouldRespectBehaviorInstanceLifetime(
    ServiceLifetime lifetime,
    bool sameWithinScope,
    bool sameAcrossScopes)
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR(cfg =>
            cfg.AddOpenBehavior(typeof(FirstOpenBehavior<,>), lifetime));

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        // Act
        var firstBehavior = firstScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestQuery, string>>();

        var secondBehavior = firstScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestQuery, string>>();

        var thirdBehavior = secondScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestQuery, string>>();

        // Assert
        Assert.Equal(
            sameWithinScope,
            ReferenceEquals(firstBehavior, secondBehavior));

        Assert.Equal(
            sameAcrossScopes,
            ReferenceEquals(firstBehavior, thirdBehavior));
    }

    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(ClosedBehavior))]
    [InlineData(typeof(IPipelineBehavior<,>))]
    [InlineData(typeof(InvalidOpenBehavior<,>))]
    [InlineData(typeof(AbstractOpenBehavior<,>))]
    [InlineData(typeof(FirstOpenBehavior<TestQuery, string>))]
    public void AddOpenBehaviorShouldThrowWhenBehaviorTypeIsInvalid(
    Type behaviorType)
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();

        // Act
        var exception = Assert.Throws<ArgumentException>(() =>
            configuration.AddOpenBehavior(behaviorType));

        // Assert
        Assert.Equal("behaviorType", exception.ParamName);

        Assert.Contains(
            "must be a concrete open generic",
            exception.Message);

        Assert.Empty(configuration.Behaviors);
    }

    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(FirstOpenBehavior<,>))]
    [InlineData(typeof(IPipelineBehavior<TestQuery, string>))]
    [InlineData(typeof(AbstractClosedBehavior))]
    [InlineData(typeof(PrivateConstructorBehavior))]
    public void AddBehaviorShouldThrowWhenBehaviorTypeIsInvalid(
    Type behaviorType)
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();

        // Act
        var exception = Assert.Throws<ArgumentException>(() =>
            configuration.AddBehavior(behaviorType));

        // Assert
        Assert.Equal("behaviorType", exception.ParamName);

        Assert.Contains(
            "must be a concrete closed generic",
            exception.Message);

        Assert.Empty(configuration.Behaviors);
    }

    [Fact]
    public void BehaviorRegistrationShouldThrowWhenBehaviorTypeIsNull()
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();

        // Act
        var openException = Assert.Throws<ArgumentNullException>(() =>
            configuration.AddOpenBehavior(null!));

        var closedException = Assert.Throws<ArgumentNullException>(() =>
            configuration.AddBehavior(null!));

        // Assert
        Assert.Equal("behaviorType", openException.ParamName);
        Assert.Equal("behaviorType", closedException.ParamName);

        Assert.Empty(configuration.Behaviors);
    }

    [Fact]
    public void BehaviorRegistrationShouldThrowWhenServiceLifetimeIsInvalid()
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();
        var invalidLifetime = (ServiceLifetime)999;

        // Act
        var openException = Assert.Throws<ArgumentOutOfRangeException>(() =>
            configuration.AddOpenBehavior(
                typeof(FirstOpenBehavior<,>),
                invalidLifetime));

        var genericException = Assert.Throws<ArgumentOutOfRangeException>(() =>
            configuration.AddBehavior<ClosedBehavior>(invalidLifetime));

        var closedException = Assert.Throws<ArgumentOutOfRangeException>(() =>
            configuration.AddBehavior<ClosedBehavior>(invalidLifetime));

        // Assert
        Assert.Equal("serviceLifetime", openException.ParamName);
        Assert.Equal("serviceLifetime", genericException.ParamName);
        Assert.Equal("serviceLifetime", closedException.ParamName);

        Assert.Equal(invalidLifetime, openException.ActualValue);
        Assert.Equal(invalidLifetime, genericException.ActualValue);
        Assert.Equal(invalidLifetime, closedException.ActualValue);

        Assert.Empty(configuration.Behaviors);
    }

    [Fact]
    public void BehaviorRegistrationShouldSupportMethodChaining()
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();

        // Act
        var result = configuration
            .AddOpenBehavior(typeof(FirstOpenBehavior<,>))
            .AddBehavior<ClosedBehavior>()
            .AddBehavior(typeof(ClosedBehavior))
            .AddOpenBehavior(typeof(SecondOpenBehavior<,>));

        // Assert
        Assert.Same(configuration, result);

        Assert.Collection(
            configuration.Behaviors,
            descriptor => Assert.Equal(
                typeof(FirstOpenBehavior<,>),
                descriptor.ImplementationType),
            descriptor => Assert.Equal(
                typeof(ClosedBehavior),
                descriptor.ImplementationType),
            descriptor => Assert.Equal(
                typeof(ClosedBehavior),
                descriptor.ImplementationType),
            descriptor => Assert.Equal(
                typeof(SecondOpenBehavior<,>),
                descriptor.ImplementationType));
    }

    private sealed class FirstOpenBehavior<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
            => next();
    }

    private sealed class SecondOpenBehavior<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
            => next();
    }

    private sealed class ClosedBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
            => next();
    }

    private sealed class ExecutionTracker
    {
        public List<string> Entries { get; } = [];
    }

    private sealed class FirstTrackingBehavior<TRequest, TResponse>(
        ExecutionTracker tracker)
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            tracker.Entries.Add("First:Before");

            var response = await next();

            tracker.Entries.Add("First:After");

            return response;
        }
    }

    private sealed class SecondTrackingBehavior<TRequest, TResponse>(
        ExecutionTracker tracker)
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            tracker.Entries.Add("Second:Before");

            var response = await next();

            tracker.Entries.Add("Second:After");

            return response;
        }
    }

    private sealed class DependencyBehavior<TRequest, TResponse>(
    ExecutionTracker tracker)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IBaseRequest
    {
        public ExecutionTracker Tracker { get; } = tracker;

        public Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
            => next();
    }

    private sealed class InvalidOpenBehavior<TRequest, TResponse>
    {
    }

    private abstract class AbstractOpenBehavior<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public abstract Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken);
    }

    private abstract class AbstractClosedBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public abstract Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken);
    }

    private sealed class PrivateConstructorBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        private PrivateConstructorBehavior()
        {
        }

        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
            => next();
    }
}
