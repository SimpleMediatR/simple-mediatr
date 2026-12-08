using Microsoft.Extensions.DependencyInjection;
using SimpleMediatR.Tests.Fixtures.Handlers;
using SimpleMediatR.Tests.Fixtures.Requests;
using SimpleMediatR.Tests.AdditionalFixtures.Handlers;
using SimpleMediatR.Tests.AdditionalFixtures.Requests;

namespace SimpleMediatR.Tests.DependencyInjection;

public sealed class HandlerRegistrationTests
{
    [Fact]
    public void AddSimpleMediatRShouldDiscoverGenericRequestHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(
                typeof(TestQueryHandler).Assembly));

        using var provider = services.BuildServiceProvider();

        var handler = provider.GetRequiredService<
            IRequestHandler<TestQuery, string>>();

        // Assert
        Assert.IsType<TestQueryHandler>(handler);
    }

    [Fact]
    public void AddSimpleMediatRShouldDiscoverNonGenericRequestHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(
                typeof(TestCommandHandler).Assembly));

        using var provider = services.BuildServiceProvider();

        var handler = provider.GetRequiredService<
            IRequestHandler<TestCommand>>();

        // Assert
        Assert.IsType<TestCommandHandler>(handler);
    }

    [Fact]
    public void AddSimpleMediatRShouldDiscoverHandlersFromContainingAssembly()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        using var provider = services.BuildServiceProvider();

        var queryHandler = provider.GetRequiredService<
            IRequestHandler<TestQuery, string>>();

        var commandHandler = provider.GetRequiredService<
            IRequestHandler<TestCommand>>();

        // Assert
        Assert.IsType<TestQueryHandler>(queryHandler);
        Assert.IsType<TestCommandHandler>(commandHandler);
    }

    [Fact]
    public async Task AddSimpleMediatRShouldDispatchAutomaticallyRegisteredHandlerAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        using var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();
        var request = new TestQuery();

        // Act
        var result = await sender.Send(request);

        // Assert
        Assert.Equal("Test response", result);
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterHandlersAsTransientByDefault()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        // Assert
        var descriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestQuery, string>));

        Assert.Equal(ServiceLifetime.Transient, descriptor.Lifetime);
    }

    [Theory]
    [InlineData(ServiceLifetime.Transient)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Singleton)]
    public void AddSimpleMediatRShouldRespectConfiguredHandlerLifetime(
    ServiceLifetime lifetime)
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.HandlerLifetime = lifetime;
        });

        // Assert
        var queryDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestQuery, string>));

        var commandDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestCommand>));

        Assert.Equal(lifetime, queryDescriptor.Lifetime);
        Assert.Equal(lifetime, commandDescriptor.Lifetime);
    }

    [Fact]
    public void AddSimpleMediatRShouldNotRegisterHandlersMultipleTimesFromSameAssembly()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.RegisterServicesFromAssemblyContaining<TestCommandHandler>();
            cfg.RegisterServicesFromAssembly(
                typeof(TestQueryHandler).Assembly);
        });

        // Assert
        Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestQuery, string>));

        Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestCommand>));
    }

    [Fact]
    public void AddSimpleMediatRShouldNotDuplicateHandlersOnRepeatedRegistration()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        // Assert
        Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestQuery, string>));

        Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestCommand>));
    }

    [Fact]
    public void AddSimpleMediatRShouldExcludeAbstractHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<AbstractQueryHandler>());

        // Assert
        Assert.DoesNotContain(services, service =>
            service.ImplementationType == typeof(AbstractQueryHandler));

        var descriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestQuery, string>));

        Assert.Equal(typeof(TestQueryHandler), descriptor.ImplementationType);
    }

    [Fact]
    public void AddSimpleMediatRShouldExcludeNonInstantiableHandlers()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>());

        // Assert
        Assert.DoesNotContain(services, service =>
            service.ImplementationType == typeof(PrivateConstructorQueryHandler));

        Assert.DoesNotContain(services, service =>
            service.ImplementationType == typeof(OpenGenericQueryHandler<>));

        var descriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(IRequestHandler<TestQuery, string>));

        Assert.Equal(typeof(TestQueryHandler), descriptor.ImplementationType);
    }

    [Fact]
    public void AddSimpleMediatRShouldDiscoverHandlersFromMultipleAssemblies()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>();
            cfg.RegisterServicesFromAssemblyContaining<AdditionalQueryHandler>();
        });

        using var provider = services.BuildServiceProvider();

        var firstHandler = provider.GetRequiredService<
            IRequestHandler<TestQuery, string>>();

        var secondHandler = provider.GetRequiredService<
            IRequestHandler<AdditionalQuery, int>>();

        // Assert
        Assert.IsType<TestQueryHandler>(firstHandler);
        Assert.IsType<AdditionalQueryHandler>(secondHandler);
    }

    [Fact]
    public void AddSimpleMediatRShouldThrowWhenHandlerRegistrationConflicts()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<
            IRequestHandler<TestQuery, string>,
            ConflictingQueryHandler>();

        // Act
        var exception = Assert.Throws<InvalidOperationException>(() =>
            services.AddSimpleMediatR(cfg =>
                cfg.RegisterServicesFromAssemblyContaining<TestQueryHandler>()));

        // Assert
        Assert.Contains(
            "Conflicting handler registration",
            exception.Message);

        Assert.Contains(
            nameof(TestQueryHandler),
            exception.Message);

        Assert.Contains(
            nameof(TestQuery),
            exception.Message);
    }

    [Fact]
    public void RegisterServicesFromAssemblyShouldThrowWhenAssemblyIsNull()
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() =>
            configuration.RegisterServicesFromAssembly(null!));

        // Assert
        Assert.Equal("assembly", exception.ParamName);
    }

    [Fact]
    public void HandlerLifetimeShouldThrowWhenLifetimeIsInvalid()
    {
        // Arrange
        var configuration = new SimpleMediatRConfiguration();
        var invalidLifetime = (ServiceLifetime)999;

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            configuration.HandlerLifetime = invalidLifetime;
        });

        // Assert
        Assert.Equal(invalidLifetime, exception.ActualValue);

        Assert.Contains(
            "Invalid request handler service lifetime",
            exception.Message);

        Assert.Equal(
            ServiceLifetime.Transient,
            configuration.HandlerLifetime);
    }

    private sealed class ConflictingQueryHandler
    : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
            => Task.FromResult("Conflicting response");
    }
}
