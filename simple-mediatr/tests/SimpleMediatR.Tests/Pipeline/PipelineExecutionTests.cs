using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.Pipeline;

public sealed class PipelineExecutionTests
{
    [Fact]
    public async Task SendShouldExecuteHandlerWithoutBehaviorsAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, TestQueryHandler>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Test response", result);
    }

    [Fact]
    public async Task SendShouldExecuteRegisteredBehaviorAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, TestQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ResponsePipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Modified: Test response", result);
    }

    [Fact]
    public async Task SendShouldExecuteBehaviorsInRegistrationOrderAsync()
    {
        // Arrange
        var executionOrder = new List<string>();
        var services = new ServiceCollection();

        services.AddSingleton(executionOrder);

        services.AddTransient<IRequestHandler<TestQuery, string>, ExecutionOrderQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, FirstPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, SecondPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal("Test response", result);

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
    public async Task SendShouldPreserveRequestInstanceThroughPipelineAsync()
    {
        // Arrange
        var receivedRequests = new List<TestQuery>();
        var services = new ServiceCollection();

        services.AddSingleton(receivedRequests);

        services.AddTransient<IRequestHandler<TestQuery, string>, RequestTrackingQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, RequestTrackingPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, RequestTrackingPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        await mediator.Send(request);

        // Assert
        Assert.Equal(3, receivedRequests.Count);

        Assert.All(
            receivedRequests,
            receivedRequest => Assert.Same(request, receivedRequest));
    }

    [Fact]
    public async Task SendShouldAwaitAsynchronousPipelineExecutionAsync()
    {
        // Arrange
        var pendingResponse = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddSingleton(pendingResponse);

        services.AddTransient<IRequestHandler<TestQuery, string>, AsyncQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ResponsePipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var responseTask = mediator.Send(request);

        Assert.False(responseTask.IsCompleted);

        pendingResponse.SetResult("Test response");

        var result = await responseTask;

        // Assert
        Assert.Equal("Modified: Test response", result);
    }

    [Fact]
    public async Task SendShouldPropagateCancellationTokenThroughPipelineAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        var receivedTokens = new List<CancellationToken>();
        var services = new ServiceCollection();

        services.AddSingleton(receivedTokens);

        services.AddTransient<IRequestHandler<TestQuery, string>, CancellationTokenQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, CancellationTokenPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, CancellationTokenPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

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

        services.AddTransient<IRequestHandler<TestQuery, string>, CancellationTokenQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ImplicitCancellationTokenPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ImplicitCancellationTokenPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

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

        services.AddTransient<IRequestHandler<TestQuery, string>, CancellationTokenQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, AlternativeCancellationTokenPipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, CancellationTokenPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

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
    public async Task SendShouldRespectScopedBehaviorLifetimeAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, TestQueryHandler>();
        services.AddScoped<IPipelineBehavior<TestQuery, string>, ScopedPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });

        using var scope = serviceProvider.CreateScope();

        var mediator = new SimpleMediator(scope.ServiceProvider);
        var request = new TestQuery();

        // Act
        var firstResult = await mediator.Send(request);
        var secondResult = await mediator.Send(request);

        // Assert
        Assert.Equal("1: Test response", firstResult);
        Assert.Equal("2: Test response", secondResult);
    }

    [Fact]
    public async Task SendShouldIsolateScopedBehaviorsBetweenScopesAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, TestQueryHandler>();
        services.AddScoped<IPipelineBehavior<TestQuery, string>, ScopedPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true
            });

        using var firstScope = serviceProvider.CreateScope();
        using var secondScope = serviceProvider.CreateScope();

        var firstMediator = new SimpleMediator(firstScope.ServiceProvider);
        var secondMediator = new SimpleMediator(secondScope.ServiceProvider);

        var request = new TestQuery();

        // Act
        var firstResult = await firstMediator.Send(request);
        var secondResult = await secondMediator.Send(request);
        var thirdResult = await firstMediator.Send(request);

        // Assert
        Assert.Equal("1: Test response", firstResult);
        Assert.Equal("1: Test response", secondResult);
        Assert.Equal("2: Test response", thirdResult);
    }

    [Fact]
    public async Task SendShouldExecuteHandlerExactlyOnceAsync()
    {
        // Arrange
        var handler = new CountingQueryHandler();
        var services = new ServiceCollection();

        services.AddSingleton<IRequestHandler<TestQuery, string>>(handler);
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ResponsePipelineBehavior>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ResponsePipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);
        var request = new TestQuery();

        // Act
        var result = await mediator.Send(request);

        // Assert
        Assert.Equal(1, handler.ExecutionCount);
        Assert.Equal("Modified: Modified: Test response", result);
    }

    [Fact]
    public async Task SendShouldRespectTransientBehaviorLifetimeAsync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTransient<IRequestHandler<TestQuery, string>, TestQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, ScopedPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();

        var mediator = new SimpleMediator(scope.ServiceProvider);
        var request = new TestQuery();

        // Act
        var firstResult = await mediator.Send(request);
        var secondResult = await mediator.Send(request);
        var thirdResult = await mediator.Send(request);

        // Assert
        Assert.Equal("1: Test response", firstResult);
        Assert.Equal("1: Test response", secondResult);
        Assert.Equal("1: Test response", thirdResult);
    }

    private sealed record TestQuery : IRequest<string>;

    private sealed class TestQueryHandler
        : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
            => Task.FromResult("Test response");
    }

    private sealed class ResponsePipelineBehavior
    : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            var response = await next(cancellationToken);

            return $"Modified: {response}";
        }
    }

    private sealed class ExecutionOrderQueryHandler(
    List<string> executionOrder)
    : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
        {
            executionOrder.Add("Handler");

            return Task.FromResult("Test response");
        }
    }

    private sealed class FirstPipelineBehavior(
    List<string> executionOrder)
    : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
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
    : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            executionOrder.Add("Second: Before");

            var response = await next(cancellationToken);

            executionOrder.Add("Second: After");

            return response;
        }
    }

    private sealed class RequestTrackingQueryHandler(
    List<TestQuery> receivedRequests)
    : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
        {
            receivedRequests.Add(request);

            return Task.FromResult("Test response");
        }
    }

    private sealed class RequestTrackingPipelineBehavior(
    List<TestQuery> receivedRequests)
    : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            receivedRequests.Add(request);

            return next(cancellationToken);
        }
    }

    private sealed class AsyncQueryHandler(
    TaskCompletionSource<string> pendingResponse)
    : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
            => pendingResponse.Task;
    }

    private sealed class CancellationTokenQueryHandler(
    List<CancellationToken> receivedTokens)
    : IRequestHandler<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

            return Task.FromResult("Test response");
        }
    }

    private sealed class CancellationTokenPipelineBehavior(
    List<CancellationToken> receivedTokens)
    : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

            return next(cancellationToken);
        }
    }

    private sealed class ImplicitCancellationTokenPipelineBehavior(
    List<CancellationToken> receivedTokens)
    : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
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
    : IPipelineBehavior<TestQuery, string>
    {
        public Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            receivedTokens.Add(cancellationToken);

            return next(alternativeTokenSource.Token);
        }
    }

    private sealed class ScopedPipelineBehavior
    : IPipelineBehavior<TestQuery, string>
    {
        private int _executionCount;

        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            _executionCount++;

            var response = await next(cancellationToken);

            return $"{_executionCount}: {response}";
        }
    }

    private sealed class CountingQueryHandler
    : IRequestHandler<TestQuery, string>
    {
        public int ExecutionCount { get; private set; }

        public Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
        {
            ExecutionCount++;

            return Task.FromResult("Test response");
        }
    }
}
