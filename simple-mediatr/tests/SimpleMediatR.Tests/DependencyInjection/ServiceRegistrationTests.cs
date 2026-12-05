using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.DependencyInjection;

public sealed class ServiceRegistrationTests
{
    [Fact]
    public void AddSimpleMediatRShouldRegisterConcreteMediator()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR();

        using var provider = services.BuildServiceProvider();

        var mediator = provider.GetRequiredService<SimpleMediator>();

        // Assert
        Assert.NotNull(mediator);
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterSender()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR();

        using var provider = services.BuildServiceProvider();

        var sender = provider.GetRequiredService<ISender>();

        // Assert
        Assert.IsType<SimpleMediator>(sender);
    }

    [Fact]
    public void AddSimpleMediatRShouldInvokeConfigurationCallback()
    {
        // Arrange
        var services = new ServiceCollection();
        SimpleMediatRConfiguration? configuration = null;

        // Act
        services.AddSimpleMediatR(cfg => configuration = cfg);

        // Assert
        Assert.NotNull(configuration);
    }

    [Fact]
    public void AddSimpleMediatRShouldNotRegisterDuplicateServices()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR();
        services.AddSimpleMediatR();

        // Assert
        Assert.Single(services, service =>
            service.ServiceType == typeof(SimpleMediator));

        Assert.Single(services, service =>
            service.ServiceType == typeof(ISender));
    }

    [Fact]
    public void AddSimpleMediatRShouldRegisterServicesAsTransient()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        services.AddSimpleMediatR();

        // Assert
        var mediatorDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(SimpleMediator));

        var senderDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(ISender));

        Assert.Equal(ServiceLifetime.Transient, mediatorDescriptor.Lifetime);
        Assert.Equal(ServiceLifetime.Transient, senderDescriptor.Lifetime);
    }

    [Fact]
    public void AddSimpleMediatRShouldResolveNewInstances()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR();

        using var provider = services.BuildServiceProvider();

        // Act
        var firstMediator = provider.GetRequiredService<SimpleMediator>();
        var secondMediator = provider.GetRequiredService<SimpleMediator>();

        var firstSender = provider.GetRequiredService<ISender>();
        var secondSender = provider.GetRequiredService<ISender>();

        // Assert
        Assert.NotSame(firstMediator, secondMediator);
        Assert.NotSame(firstSender, secondSender);
    }

    [Fact]
    public async Task AddSimpleMediatRShouldRespectActiveScopeAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddSimpleMediatR();
        services.AddScoped<ScopedDependency>();
        services.AddTransient<IRequestHandler<ScopedQuery, Guid>, ScopedQueryHandler>();

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });

        using var firstScope = provider.CreateScope();
        using var secondScope = provider.CreateScope();

        var firstSender = firstScope.ServiceProvider.GetRequiredService<ISender>();
        var secondSender = secondScope.ServiceProvider.GetRequiredService<ISender>();

        var firstDependency = firstScope.ServiceProvider
            .GetRequiredService<ScopedDependency>();

        var secondDependency = secondScope.ServiceProvider
            .GetRequiredService<ScopedDependency>();

        // Act
        var firstResult = await firstSender.Send(new ScopedQuery());
        var secondResult = await secondSender.Send(new ScopedQuery());

        // Assert
        Assert.Equal(firstDependency.Id, firstResult);
        Assert.Equal(secondDependency.Id, secondResult);
        Assert.NotEqual(firstResult, secondResult);
    }

    [Fact]
    public void AddSimpleMediatRShouldPreserveExistingRegistrations()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddScoped<SimpleMediator>();
        services.AddScoped<ISender, SimpleMediator>();

        // Act
        services.AddSimpleMediatR();

        // Assert
        var mediatorDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(SimpleMediator));

        var senderDescriptor = Assert.Single(services, service =>
            service.ServiceType == typeof(ISender));

        Assert.Equal(ServiceLifetime.Scoped, mediatorDescriptor.Lifetime);
        Assert.Equal(ServiceLifetime.Scoped, senderDescriptor.Lifetime);
    }

    [Fact]
    public void AddSimpleMediatRShouldReturnServiceCollection()
    {
        // Arrange
        var services = new ServiceCollection();

        // Act
        var result = services.AddSimpleMediatR();

        // Assert
        Assert.Same(services, result);
    }

    [Fact]
    public void AddSimpleMediatRShouldThrowWhenServicesAreNull()
    {
        // Arrange
        IServiceCollection services = null!;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() =>
            services.AddSimpleMediatR());

        // Assert
        Assert.Equal(nameof(services), exception.ParamName);
    }

    private sealed record ScopedQuery : IRequest<Guid>;

    private sealed class ScopedDependency
    {
        public Guid Id { get; } = Guid.NewGuid();
    }

    private sealed class ScopedQueryHandler(
        ScopedDependency dependency) : IRequestHandler<ScopedQuery, Guid>
    {
        public Task<Guid> Handle(
            ScopedQuery request,
            CancellationToken cancellationToken)
            => Task.FromResult(dependency.Id);
    }
}
