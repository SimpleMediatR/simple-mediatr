using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.Pipeline;

public sealed class PipelineShortCircuitingTests
{
    [Fact]
    public async Task SendShouldReturnShortCircuitedResponseAsync()
    {
        // Arrange
        var handler = new TestQueryHandler();
        var services = new ServiceCollection();

        services.AddSingleton<IRequestHandler<TestQuery, string>>(handler);
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ShortCircuitingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Short-circuited response", result);
        Assert.False(handler.WasInvoked);
    }

    [Fact]
    public async Task SendShouldSkipSubsequentBehaviorsWhenShortCircuitedAsync()
    {
        // Arrange
        var handler = new TestQueryHandler();
        var trackingBehavior = new TrackingPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton<IRequestHandler<TestQuery, string>>(handler);
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ShortCircuitingPipelineBehavior>();
        services.AddSingleton<IPipelineBehavior<TestQuery, string>>(trackingBehavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Short-circuited response", result);
        Assert.False(trackingBehavior.WasInvoked);
        Assert.False(handler.WasInvoked);
    }

    [Fact]
    public async Task SendShouldNotResolveHandlerWhenShortCircuitedAsync()
    {
        // Arrange
        var wasHandlerResolved = false;
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>>(_ =>
        {
            wasHandlerResolved = true;

            return new TestQueryHandler();
        });

        services.AddTransient<IPipelineBehavior<TestQuery, string>, ShortCircuitingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Short-circuited response", result);
        Assert.False(wasHandlerResolved);
    }

    [Fact]
    public async Task SendShouldShortCircuitNonGenericRequestAsync()
    {
        // Arrange
        var wasHandlerResolved = false;
        var behavior = new NonGenericShortCircuitingPipelineBehavior();
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestCommand>>(_ =>
        {
            wasHandlerResolved = true;

            return new TestCommandHandler();
        });

        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(behavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.True(behavior.WasInvoked);
        Assert.False(wasHandlerResolved);
    }

    private sealed record TestQuery : IRequest<string>;

    private sealed record TestCommand : IRequest;

    private sealed class TestQueryHandler
        : IRequestHandler<TestQuery, string>
    {
        public bool WasInvoked { get; private set; }

        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
        {
            WasInvoked = true;

            return Task.FromResult("Handler response");
        }
    }

    private sealed class TestCommandHandler
        : IRequestHandler<TestCommand>
    {
        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class ShortCircuitingPipelineBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
            => Task.FromResult("Short-circuited response");
    }

    private sealed class TrackingPipelineBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public bool WasInvoked { get; private set; }

        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            WasInvoked = true;

            return next(cancellationToken);
        }
    }

    private sealed class NonGenericShortCircuitingPipelineBehavior
        : IPipelineBehavior<TestCommand, Unit>
    {
        public bool WasInvoked { get; private set; }

        public Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            WasInvoked = true;

            return Unit.Task;
        }
    }
}
