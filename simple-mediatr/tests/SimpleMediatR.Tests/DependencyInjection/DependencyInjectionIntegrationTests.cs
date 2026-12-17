using Microsoft.Extensions.DependencyInjection;
using SimpleMediatR.Tests.Fixtures.Handlers;
using SimpleMediatR.Tests.Fixtures.Requests;
using SimpleMediatR.Tests.AdditionalFixtures.Handlers;
using SimpleMediatR.Tests.AdditionalFixtures.Requests;

namespace SimpleMediatR.Tests.DependencyInjection;

public sealed class DependencyInjectionIntegrationTests
{

    [Fact]
    public async Task SendShouldDispatchGenericRequestThroughConfiguredPipelineAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new ExecutionTracker();

        services.AddSingleton(tracker);

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.AddOpenBehavior(typeof(TrackingBehavior<,>));
        });

        using var provider = BuildServiceProvider(services);

        var sender = provider.GetRequiredService<ISender>();
        var request = new TestQuery();

        // Act
        var response = await sender.Send(request);

        // Assert
        Assert.Equal("Test response", response);

        Assert.Equal(
            ["Open:Before", "Open:After"],
            tracker.Entries);
    }

    [Fact]
    public async Task SendShouldDispatchNonGenericRequestThroughConfiguredPipelineAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new ExecutionTracker();

        services.AddSingleton(tracker);

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestCommandHandler>();
            cfg.AddOpenBehavior(typeof(TrackingBehavior<,>));
        });

        using var provider = BuildServiceProvider(services);

        var sender = provider.GetRequiredService<ISender>();
        var request = new TestCommand();

        // Act
        await sender.Send(request);

        // Assert
        Assert.Equal(
            ["Open:Before", "Open:After"],
            tracker.Entries);
    }

    [Fact]
    public async Task SendShouldExecuteMixedBehaviorsInRegistrationOrderAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new ExecutionTracker();

        services.AddSingleton(tracker);

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.AddOpenBehavior(typeof(TrackingBehavior<,>));
            cfg.AddBehavior<ClosedTrackingBehavior>();
        });

        using var provider = BuildServiceProvider(services);

        var sender = provider.GetRequiredService<ISender>();

        // Act
        var response = await sender.Send(new TestQuery());

        // Assert
        Assert.Equal("Test response", response);

        Assert.Equal(
            [
                "Open:Before",
                "Closed:Before",
                "Closed:After",
                "Open:After"
            ],
            tracker.Entries);
    }

    [Fact]
    public async Task SendShouldDispatchRequestsFromMultipleScannedAssembliesAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.RegisterServicesFromAssemblyContaining<AdditionalQueryHandler>();
        });

        using var provider = BuildServiceProvider(services);

        var sender = provider.GetRequiredService<ISender>();

        // Act
        var firstResponse = await sender.Send(new TestQuery());
        var secondResponse = await sender.Send(new AdditionalQuery());

        // Assert
        Assert.Equal("Test response", firstResponse);
        Assert.Equal(42, secondResponse);
    }

    [Fact]
    public async Task SendShouldDispatchRequestAfterRepeatedServiceRegistrationAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        using var provider = BuildServiceProvider(services);

        var senders = provider.GetServices<ISender>();
        var mediators = provider.GetServices<SimpleMediator>();

        var handlers = provider.GetServices<
            IRequestHandler<TestQuery, string>>();

        var sender = provider.GetRequiredService<ISender>();

        // Act
        var response = await sender.Send(new TestQuery());

        // Assert
        Assert.Single(senders);
        Assert.Single(mediators);
        Assert.Single(handlers);

        Assert.Equal("Test response", response);
    }

    [Fact]
    public async Task SendShouldReuseScopedDependenciesWithinSameScopeAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new DependencyTracker();

        services.AddSingleton(tracker);
        services.AddScoped<TestDependency>();

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.AddOpenBehavior(typeof(DependencyTrackingBehavior<,>));
        });

        using var provider = BuildServiceProvider(services);

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var firstSender = firstScope.ServiceProvider
            .GetRequiredService<ISender>();

        var secondSender = secondScope.ServiceProvider
            .GetRequiredService<ISender>();

        // Act
        await firstSender.Send(new TestQuery());
        await firstSender.Send(new TestQuery());
        await secondSender.Send(new TestQuery());

        // Assert
        Assert.Equal(3, tracker.Dependencies.Count);

        Assert.Same(
            tracker.Dependencies[0],
            tracker.Dependencies[1]);

        Assert.NotSame(
            tracker.Dependencies[0],
            tracker.Dependencies[2]);
    }

    [Fact]
    public async Task SendShouldResolveNewTransientDependenciesForEachRequestAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new DependencyTracker();

        services.AddSingleton(tracker);
        services.AddTransient<TestDependency>();

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.AddOpenBehavior(typeof(DependencyTrackingBehavior<,>));
        });

        using var provider = BuildServiceProvider(services);
        using var scope = provider.CreateScope();

        var sender = scope.ServiceProvider
            .GetRequiredService<ISender>();

        // Act
        await sender.Send(new TestQuery());
        await sender.Send(new TestQuery());
        await sender.Send(new TestQuery());

        // Assert
        Assert.Equal(3, tracker.Dependencies.Count);

        Assert.NotSame(
            tracker.Dependencies[0],
            tracker.Dependencies[1]);

        Assert.NotSame(
            tracker.Dependencies[0],
            tracker.Dependencies[2]);

        Assert.NotSame(
            tracker.Dependencies[1],
            tracker.Dependencies[2]);
    }

    [Fact]
    public async Task SendShouldReuseSingletonDependenciesAcrossScopesAsync()
    {
        // Arrange
        var services = new ServiceCollection();
        var tracker = new DependencyTracker();

        services.AddSingleton(tracker);
        services.AddSingleton<TestDependency>();

        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.AddOpenBehavior(typeof(DependencyTrackingBehavior<,>));
        });

        using var provider = BuildServiceProvider(services);

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var firstSender = firstScope.ServiceProvider
            .GetRequiredService<ISender>();

        var secondSender = secondScope.ServiceProvider
            .GetRequiredService<ISender>();

        // Act
        await firstSender.Send(new TestQuery());
        await firstSender.Send(new TestQuery());
        await secondSender.Send(new TestQuery());

        // Assert
        Assert.Equal(3, tracker.Dependencies.Count);

        Assert.Same(
            tracker.Dependencies[0],
            tracker.Dependencies[1]);

        Assert.Same(
            tracker.Dependencies[0],
            tracker.Dependencies[2]);
    }

    [Fact]
    public async Task SendShouldThrowWhenGenericHandlerIsMissingAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        using var provider = BuildServiceProvider(services);

        var sender = provider.GetRequiredService<ISender>();
        var request = new MissingQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.Send(request));

        // Assert
        Assert.Contains(
            nameof(MissingQuery),
            exception.Message);
    }

    [Fact]
    public async Task SendShouldThrowWhenNonGenericHandlerIsMissingAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestCommandHandler>());

        using var provider = BuildServiceProvider(services);

        var sender = provider.GetRequiredService<ISender>();
        var request = new MissingCommand();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.Send(request));

        // Assert
        Assert.Contains(
            nameof(MissingCommand),
            exception.Message);
    }

    private sealed class ExecutionTracker
    {
        public List<string> Entries { get; } = [];
    }

    private sealed class TrackingBehavior<TRequest, TResponse>(
        ExecutionTracker tracker)
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            tracker.Entries.Add("Open:Before");

            var response = await next();

            tracker.Entries.Add("Open:After");

            return response;
        }
    }

    private sealed class ClosedTrackingBehavior(
        ExecutionTracker tracker)
        : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            tracker.Entries.Add("Closed:Before");

            var response = await next();

            tracker.Entries.Add("Closed:After");

            return response;
        }
    }

    private static ServiceProvider BuildServiceProvider(
        IServiceCollection services)
        => services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });

    private sealed class TestDependency
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    private sealed class DependencyTracker
    {
        public List<TestDependency> Dependencies { get; } = [];
    }

    private sealed class DependencyTrackingBehavior<TRequest, TResponse>(
        TestDependency dependency,
        DependencyTracker tracker)
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : IBaseRequest
    {
        public Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            tracker.Dependencies.Add(dependency);

            return next();
        }
    }

    private sealed record MissingQuery : IRequest<string>;

    private sealed record MissingCommand : IRequest;
}
