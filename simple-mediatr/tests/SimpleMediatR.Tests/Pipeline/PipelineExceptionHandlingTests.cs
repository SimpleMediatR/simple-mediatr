using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.Pipeline;

public sealed class PipelineExceptionHandlingTests
{
    [Fact]
    public async Task SendShouldPropagateGenericHandlerExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler failed.");
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);

        services.AddTransient<IRequestHandler<TestQuery, string>, FailingQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, PassThroughPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
    }

    [Fact]
    public async Task SendShouldPropagateBehaviorExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Behavior failed.");
        var handler = new TestQueryHandler();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);
        services.AddSingleton<IRequestHandler<TestQuery, string>>(handler);

        services.AddTransient<IPipelineBehavior<TestQuery, string>, PassThroughPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, FailingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
        Assert.False(handler.WasInvoked);
    }

    [Fact]
    public async Task SendShouldPropagateNonGenericHandlerExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Command handler failed.");
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);

        services.AddTransient<IRequestHandler<TestCommand>, FailingCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, NonGenericPassThroughPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
    }

    [Fact]
    public async Task SendShouldPreserveHandlerExceptionStackTraceAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, ThrowingQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, PassThroughPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Equal("Handler failed.", exception.Message);
        Assert.NotNull(exception.StackTrace);
        Assert.Contains(nameof(ThrowingQueryHandler), exception.StackTrace);
    }

    [Fact]
    public async Task SendShouldAllowBehaviorToRecoverFromHandlerExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler failed.");
        var recoveryBehavior = new RecoveryPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);

        services.AddTransient<IRequestHandler<TestQuery, string>, FailingQueryHandler>();
        services.AddSingleton<IPipelineBehavior<TestQuery, string>>(recoveryBehavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Recovered response", result);
        Assert.Same(expectedException, recoveryBehavior.CaughtException);
    }

    [Fact]
    public async Task SendShouldAllowOuterBehaviorToRecoverFromInnerBehaviorExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Behavior failed.");
        var recoveryBehavior = new RecoveryPipelineBehavior();
        var handler = new TestQueryHandler();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);
        services.AddSingleton<IRequestHandler<TestQuery, string>>(handler);
        services.AddSingleton<IPipelineBehavior<TestQuery, string>>(recoveryBehavior);
        services.AddTransient<IPipelineBehavior<TestQuery, string>, FailingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Recovered response", result);
        Assert.Same(expectedException, recoveryBehavior.CaughtException);
        Assert.False(handler.WasInvoked);
    }

    [Fact]
    public async Task SendShouldAllowNonGenericBehaviorToRecoverFromHandlerExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler failed.");
        var recoveryBehavior = new NonGenericRecoveryPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);

        services.AddTransient<IRequestHandler<TestCommand>, FailingCommandHandler>();
        services.AddSingleton<IPipelineBehavior<TestCommand, Unit>>(recoveryBehavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.Same(expectedException, recoveryBehavior.CaughtException);
    }

    [Fact]
    public async Task SendShouldAllowBehaviorToRecoverFromHandlerResolutionExceptionAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler resolution failed.");
        var recoveryBehavior = new RecoveryPipelineBehavior();
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>>(
            _ => throw expectedException);

        services.AddSingleton<IPipelineBehavior<TestQuery, string>>(recoveryBehavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Recovered response", result);
        Assert.Same(expectedException, recoveryBehavior.CaughtException);
    }

    [Fact]
    public async Task SendShouldPropagateCancellationExceptionAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        await cancellationTokenSource.CancelAsync();

        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, CancelledQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, RecoveryPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => mediator.Send(request, cancellationTokenSource.Token));

        // Assert
        Assert.Equal(cancellationTokenSource.Token, exception.CancellationToken);
    }

    [Fact]
    public async Task SendShouldPropagateNonGenericCancellationExceptionAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        await cancellationTokenSource.CancelAsync();

        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestCommand>, CancelledCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, NonGenericRecoveryPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestCommand();

        // Act
        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => mediator.Send(request, cancellationTokenSource.Token));

        // Assert
        Assert.Equal(cancellationTokenSource.Token, exception.CancellationToken);
    }

    [Fact]
    public async Task SendShouldExecuteFinallyWhenHandlerThrowsAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler failed.");
        var behavior = new FinallyPipelineBehavior();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);
        services.AddTransient<IRequestHandler<TestQuery, string>, FailingQueryHandler>();
        services.AddSingleton<IPipelineBehavior<TestQuery, string>>(behavior);

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
        Assert.True(behavior.WasFinallyExecuted);
    }

    [Fact]
    public async Task SendShouldExecuteFinallyWhenInnerBehaviorThrowsAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Behavior failed.");
        var behavior = new FinallyPipelineBehavior();
        var handler = new TestQueryHandler();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);
        services.AddSingleton<IRequestHandler<TestQuery, string>>(handler);
        services.AddSingleton<IPipelineBehavior<TestQuery, string>>(behavior);
        services.AddTransient<IPipelineBehavior<TestQuery, string>, FailingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
        Assert.True(behavior.WasFinallyExecuted);
        Assert.False(handler.WasInvoked);
    }

    [Fact]
    public async Task SendShouldDisposeAsyncResourceWhenHandlerThrowsAsync()
    {
        // Arrange
        var expectedException = new InvalidOperationException("Handler failed.");
        var resource = new AsyncDisposableResource();
        var services = new ServiceCollection();

        services.AddSingleton(expectedException);
        services.AddSingleton(resource);

        services.AddTransient<IRequestHandler<TestQuery, string>, FailingQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, AsyncDisposalPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => mediator.Send(request));

        // Assert
        Assert.Same(expectedException, exception);
        Assert.True(resource.WasDisposed);
    }

    [Fact]
    public async Task SendShouldAllowScopedDependencyDisposalAfterShortCircuitingAsync()
    {
        // Arrange
        var wasHandlerResolved = false;
        var services = new ServiceCollection();

        services.AddScoped<ScopedDisposableResource>();

        services.AddTransient<IRequestHandler<TestQuery, string>>(_ =>
        {
            wasHandlerResolved = true;

            return new TestQueryHandler();
        });

        services.AddScoped<
            IPipelineBehavior<TestQuery, string>,
            ScopedShortCircuitingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });

        ScopedDisposableResource resource;

        // Act
        using (var scope = serviceProvider.CreateScope())
        {
            resource = scope.ServiceProvider
                .GetRequiredService<ScopedDisposableResource>();

            var mediator = new SimpleMediator(scope.ServiceProvider);
            var request = new TestQuery();

            var result = await mediator.Send(request);

            Assert.Equal("Short-circuited response", result);
            Assert.False(resource.WasDisposed);
            Assert.False(wasHandlerResolved);
            Assert.Equal(1, resource.ExecutionCount);
        }

        // Assert
        Assert.True(resource.WasDisposed);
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

    private sealed class FailingQueryHandler(
        InvalidOperationException expectedException)
        : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
            => Task.FromException<string>(expectedException);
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

    private sealed class ThrowingQueryHandler
        : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
            => throw new InvalidOperationException("Handler failed.");
    }

    private sealed class PassThroughPipelineBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
            => await next(cancellationToken);
    }

    private sealed class NonGenericPassThroughPipelineBehavior
        : IPipelineBehavior<TestCommand, Unit>
    {
        public async Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
            => await next(cancellationToken);
    }

    private sealed class FailingPipelineBehavior(
        InvalidOperationException expectedException)
        : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
            => Task.FromException<string>(expectedException);
    }

    private sealed class RecoveryPipelineBehavior
    : IPipelineBehavior<TestQuery, string>
    {
        public Exception? CaughtException { get; private set; }

        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            try
            {
                return await next(cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                CaughtException = exception;

                return "Recovered response";
            }
        }
    }

    private sealed class NonGenericRecoveryPipelineBehavior
        : IPipelineBehavior<TestCommand, Unit>
    {
        public Exception? CaughtException { get; private set; }

        public async Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            try
            {
                return await next(cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                CaughtException = exception;

                return Unit.Value;
            }
        }
    }

    private sealed class CancelledQueryHandler
    : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
            => Task.FromCanceled<string>(cancellationToken);
    }

    private sealed class CancelledCommandHandler
        : IRequestHandler<TestCommand>
    {
        public Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
            => Task.FromCanceled(cancellationToken);
    }

    private sealed class FinallyPipelineBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public bool WasFinallyExecuted { get; private set; }

        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            try
            {
                return await next(cancellationToken);
            }
            finally
            {
                WasFinallyExecuted = true;
            }
        }
    }

    private sealed class ScopedDisposableResource : IDisposable
    {
        public bool WasDisposed { get; private set; }

        public int ExecutionCount { get; private set; }

        public void TrackExecution() => ExecutionCount++;

        public void Dispose() => WasDisposed = true;
    }

    private sealed class ScopedShortCircuitingPipelineBehavior(
        ScopedDisposableResource resource)
        : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            resource.TrackExecution();

            return Task.FromResult("Short-circuited response");
        }
    }

    private sealed class AsyncDisposableResource : IAsyncDisposable
    {
        public bool WasDisposed { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await Task.Yield();

            WasDisposed = true;
        }
    }

    private sealed class AsyncDisposalPipelineBehavior(
        AsyncDisposableResource resource)
        : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            await using var disposableResource = resource;

            return await next(cancellationToken);
        }
    }
}
