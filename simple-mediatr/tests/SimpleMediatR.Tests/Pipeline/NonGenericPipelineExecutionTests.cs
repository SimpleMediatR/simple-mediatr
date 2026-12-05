using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.Pipeline;

public sealed class NonGenericPipelineExecutionTests
{
    [Fact]
    public async Task SendShouldExecuteHandlerWithoutBehaviorsAsync()
    {
        // Arrange
        var handler = new TestCommandHandler();
        var services = new ServiceCollection();

        services.AddSingleton<IRequestHandler<TestCommand>>(handler);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.True(handler.WasInvoked);
    }

    [Fact]
    public async Task SendShouldExecuteRegisteredBehaviorAsync()
    {
        // Arrange
        var handler = new TestCommandHandler();
        var behavior = new TrackingPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton<IRequestHandler<TestCommand>>(handler);
        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(behavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.True(behavior.WasInvokedBefore);
        Assert.True(handler.WasInvoked);
        Assert.True(behavior.WasInvokedAfter);
    }

    [Fact]
    public async Task SendShouldExecuteBehaviorsInRegistrationOrderAsync()
    {
        // Arrange
        var executionOrder = new List<string>();
        var services = new ServiceCollection();

        services.AddSingleton(executionOrder);

        services.AddTransient<IRequestHandler<TestCommand>, ExecutionOrderCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, FirstPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, SecondPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.Equal(
            [
                "First: Before",
                "Second: Before",
                "Handler",
                "Second: After",
                "First: After"
            ],
            executionOrder);
    }

    [Fact]
    public async Task SendShouldAwaitAsynchronousPipelineExecutionAsync()
    {
        // Arrange
        var pendingCompletion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var behavior = new TrackingPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton(pendingCompletion);
        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(behavior);
        services.AddTransient<IRequestHandler<TestCommand>, AsyncCommandHandler>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        var responseTask = mediator.Send(request);

        Assert.False(responseTask.IsCompleted);
        Assert.True(behavior.WasInvokedBefore);
        Assert.False(behavior.WasInvokedAfter);

        pendingCompletion.SetResult();

        await responseTask;

        // Assert
        Assert.True(behavior.WasInvokedAfter);
        Assert.True(responseTask.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task SendShouldPropagateCancellationTokenThroughPipelineAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        var receivedTokens = new List<CancellationToken>();
        var services = new ServiceCollection();

        services.AddSingleton(receivedTokens);

        services.AddTransient<IRequestHandler<TestCommand>, CancellationTokenCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, CancellationTokenPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, CancellationTokenPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request, cancellationTokenSource.Token);

        // Assert
        Assert.Equal(3, receivedTokens.Count);

        Assert.All(
            receivedTokens,
            token => Assert.Equal(cancellationTokenSource.Token, token));
    }

    [Fact]
    public async Task SendShouldPropagateCancellationTokenWhenNextIsInvokedWithoutArgumentsAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        var receivedTokens = new List<CancellationToken>();
        var services = new ServiceCollection();

        services.AddSingleton(receivedTokens);

        services.AddTransient<IRequestHandler<TestCommand>, CancellationTokenCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, ImplicitCancellationTokenPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, ImplicitCancellationTokenPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request, cancellationTokenSource.Token);

        // Assert
        Assert.Equal(3, receivedTokens.Count);

        Assert.All(
            receivedTokens,
            token => Assert.Equal(cancellationTokenSource.Token, token));
    }

    [Fact]
    public async Task SendShouldSupportAlternativeCancellationTokenAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();
        using var alternativeTokenSource = new CancellationTokenSource();

        var receivedTokens = new List<CancellationToken>();
        var services = new ServiceCollection();

        services.AddSingleton(receivedTokens);
        services.AddSingleton(alternativeTokenSource);

        services.AddTransient<IRequestHandler<TestCommand>, CancellationTokenCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, AlternativeCancellationTokenPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, CancellationTokenPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request, cancellationTokenSource.Token);

        // Assert
        Assert.Equal(
            [
                cancellationTokenSource.Token,
            alternativeTokenSource.Token,
            alternativeTokenSource.Token
            ],
            receivedTokens);
    }

    [Fact]
    public async Task SendShouldPropagateHandlerExceptionThroughPipelineAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler failed.");
        var behavior = new TrackingPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);
        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(behavior);
        services.AddTransient<IRequestHandler<TestCommand>, FailingCommandHandler>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
        Assert.True(behavior.WasInvokedBefore);
        Assert.False(behavior.WasInvokedAfter);
    }

    [Fact]
    public async Task SendShouldIsolateScopedBehaviorsBetweenScopesAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestCommand>, TestCommandHandler>();
        services.AddScoped<IPipelineBehavior<TestCommand, Unit>, ScopedPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });

        using var firstScope = serviceProvider.CreateScope();
        using var secondScope = serviceProvider.CreateScope();

        var firstMediator = new SimpleMediator(firstScope.ServiceProvider);
        var secondMediator = new SimpleMediator(secondScope.ServiceProvider);

        var firstBehavior = (ScopedPipelineBehavior)firstScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestCommand, Unit>>();

        var secondBehavior = (ScopedPipelineBehavior)secondScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestCommand, Unit>>();

        var request = new TestCommand();

        // Act
        await firstMediator.Send(request);
        await secondMediator.Send(request);
        await firstMediator.Send(request);

        // Assert
        Assert.NotSame(firstBehavior, secondBehavior);
        Assert.Equal(2, firstBehavior.ExecutionCount);
        Assert.Equal(1, secondBehavior.ExecutionCount);
    }

    [Fact]
    public async Task SendShouldExecuteHandlerExactlyOnceAsync()
    {
        // Arrange
        var handler = new CountingCommandHandler();
        var firstBehavior = new TrackingPipelineBehavior();
        var secondBehavior = new TrackingPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton<IRequestHandler<TestCommand>>(handler);
        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(firstBehavior);
        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(secondBehavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.Equal(1, handler.ExecutionCount);

        Assert.True(firstBehavior.WasInvokedBefore);
        Assert.True(firstBehavior.WasInvokedAfter);

        Assert.True(secondBehavior.WasInvokedBefore);
        Assert.True(secondBehavior.WasInvokedAfter);
    }

    [Fact]
    public async Task SendShouldRespectTransientBehaviorLifetimeAsync()
    {
        // Arrange
        var behaviorInstances = new List<ScopedPipelineBehavior>();
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestCommand>, TestCommandHandler>();

        services.AddTransient<IPipelineBehavior<TestCommand, Unit>>(_ =>
        {
            var behavior = new ScopedPipelineBehavior();

            behaviorInstances.Add(behavior);

            return behavior;
        });

        using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();

        var mediator = new SimpleMediator(scope.ServiceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);
        await mediator.Send(request);
        await mediator.Send(request);

        // Assert
        Assert.Equal(3, behaviorInstances.Count);

        Assert.NotSame(behaviorInstances[0], behaviorInstances[1]);
        Assert.NotSame(behaviorInstances[0], behaviorInstances[2]);
        Assert.NotSame(behaviorInstances[1], behaviorInstances[2]);

        Assert.All(
            behaviorInstances,
            behavior => Assert.Equal(1, behavior.ExecutionCount));
    }

    private sealed record TestCommand : IRequest;

    private sealed class TestCommandHandler
        : IRequestHandler<TestCommand>
    {
        public bool WasInvoked { get; private set; }

        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
        {
            WasInvoked = true;

            return Task.CompletedTask;
        }
    }

    private sealed class TrackingPipelineBehavior
    : IPipelineBehavior<TestCommand, Unit>
    {
        public bool WasInvokedBefore { get; private set; }

        public bool WasInvokedAfter { get; private set; }

        public async Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            WasInvokedBefore = true;

            var response = await next(cancellationToken);

            WasInvokedAfter = true;

            return response;
        }
    }

    private sealed class ExecutionOrderCommandHandler(
    List<string> executionOrder)
    : IRequestHandler<TestCommand>
    {
        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
        {
            executionOrder.Add("Handler");

            return Task.CompletedTask;
        }
    }

    private sealed class FirstPipelineBehavior(
        List<string> executionOrder)
        : IPipelineBehavior<TestCommand, Unit>
    {
        public async Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            executionOrder.Add("First: Before");

            var response = await next(cancellationToken);

            executionOrder.Add("First: After");

            return response;
        }
    }

    private sealed class SecondPipelineBehavior(
        List<string> executionOrder)
        : IPipelineBehavior<TestCommand, Unit>
    {
        public async Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            executionOrder.Add("Second: Before");

            var response = await next(cancellationToken);

            executionOrder.Add("Second: After");

            return response;
        }
    }

    private sealed class AsyncCommandHandler(
    TaskCompletionSource pendingCompletion)
    : IRequestHandler<TestCommand>
    {
        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
            => pendingCompletion.Task;
    }

    private sealed class CancellationTokenCommandHandler(
    List<CancellationToken> receivedTokens)
    : IRequestHandler<TestCommand>
    {
        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

            return Task.CompletedTask;
        }
    }

    private sealed class CancellationTokenPipelineBehavior(
        List<CancellationToken> receivedTokens)
        : IPipelineBehavior<TestCommand, Unit>
    {
        public Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

            return next(cancellationToken);
        }
    }

    private sealed class ImplicitCancellationTokenPipelineBehavior(
    List<CancellationToken> receivedTokens)
    : IPipelineBehavior<TestCommand, Unit>
    {
        public Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

#pragma warning disable CA2016
            return next();
#pragma warning restore CA2016
        }
    }

    private sealed class AlternativeCancellationTokenPipelineBehavior(
    List<CancellationToken> receivedTokens,
    CancellationTokenSource alternativeTokenSource)
    : IPipelineBehavior<TestCommand, Unit>
    {
        public Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

            return next(alternativeTokenSource.Token);
        }
    }

    private sealed class FailingCommandHandler(
    InvalidOperationException expectedException)
    : IRequestHandler<TestCommand>
    {
        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
            => Task.FromException(expectedException);
    }

    private sealed class ScopedPipelineBehavior
    : IPipelineBehavior<TestCommand, Unit>
    {
        public int ExecutionCount { get; private set; }

        public Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            ExecutionCount++;

            return next(cancellationToken);
        }
    }

    private sealed class CountingCommandHandler
    : IRequestHandler<TestCommand>
    {
        public int ExecutionCount { get; private set; }

        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
        {
            ExecutionCount++;

            return Task.CompletedTask;
        }
    }
}
