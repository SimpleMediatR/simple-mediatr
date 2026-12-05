using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.Compatibility;

public sealed class PipelineBehaviorCompatibilityTests
{
    [Fact]
    public async Task HandleShouldSupportMediatRCompatibleBehaviorAsync()
    {
        // Arrange
        var behavior = new TestPipelineBehavior();
        var request = new TestRequest();
        var expectedResponse = "Test response";

        RequestHandlerDelegate<string> next =
            _ => Task.FromResult(expectedResponse);

        // Act
        var result = await behavior.Handle(
            request,
            next,
            CancellationToken.None);

        // Assert
        Assert.Equal(expectedResponse, result);
    }

    [Fact]
    public async Task HandleShouldSupportCancellationTokenForwardingAsync()
    {
        // Arrange
        using var cancellationTokenSource = new CancellationTokenSource();

        var behavior = new CancellationTokenPipelineBehavior();
        var request = new TestRequest();
        var receivedCancellationToken = CancellationToken.None;

        RequestHandlerDelegate<string> next = cancellationToken =>
        {
            receivedCancellationToken = cancellationToken;

            return Task.FromResult("Test response");
        };

        // Act
        await behavior.Handle(
            request,
            next,
            cancellationTokenSource.Token);

        // Assert
        Assert.Equal(
            cancellationTokenSource.Token,
            receivedCancellationToken);
    }

    [Fact]
    public async Task HandleShouldSupportNonGenericRequestAsync()
    {
        // Arrange
        var behavior = new NonGenericRequestPipelineBehavior();
        var request = new NonGenericTestRequest();
        var wasInvoked = false;

        RequestHandlerDelegate<Unit> next = _ =>
        {
            wasInvoked = true;

            return Unit.Task;
        };

        // Act
        var result = await behavior.Handle(
            request,
            next,
            CancellationToken.None);

        // Assert
        Assert.True(wasInvoked);
        Assert.Equal(Unit.Value, result);
    }

    [Fact]
    public async Task SendShouldSupportOpenGenericPipelineBehaviorsAsync()
    {
        // Arrange
        var receivedRequestTypes = new List<Type>();
        var services = new ServiceCollection();

        services.AddSingleton(receivedRequestTypes);

        services.AddTransient<IRequestHandler<TestRequest, string>, TestRequestHandler>();
        services.AddTransient<IRequestHandler<NonGenericTestRequest>, NonGenericTestRequestHandler>();

        services.AddTransient(
            typeof(IPipelineBehavior<,>),
            typeof(OpenGenericPipelineBehavior<,>));

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);

        // Act
        var result = await mediator.Send(new TestRequest());

        await mediator.Send(new NonGenericTestRequest());

        // Assert
        Assert.Equal("Test response", result);

        Assert.Equal(
            [
                typeof(TestRequest),
            typeof(NonGenericTestRequest)
            ],
            receivedRequestTypes);
    }

    private sealed record TestRequest : IRequest<string>;
    private sealed record NonGenericTestRequest : IRequest;

#pragma warning disable CA2016
    private sealed class TestPipelineBehavior
        : IPipelineBehavior<TestRequest, string>
    {
        public Task<string> Handle(
            TestRequest request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken) => next();
    }
#pragma warning disable CA2016

    private sealed class CancellationTokenPipelineBehavior
        : IPipelineBehavior<TestRequest, string>
    {
        public Task<string> Handle(
            TestRequest request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken) => next(cancellationToken);
    }

    private sealed class NonGenericRequestPipelineBehavior
    : IPipelineBehavior<NonGenericTestRequest, Unit>
    {
#pragma warning disable CA2016
        public Task<Unit> Handle(
            NonGenericTestRequest request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken) => next();
#pragma warning restore CA2016
    }

    private sealed class TestRequestHandler
    : IRequestHandler<TestRequest, string>
    {
        public Task<string> Handle(
            TestRequest request,
            CancellationToken cancellationToken)
            => Task.FromResult("Test response");
    }

    private sealed class NonGenericTestRequestHandler
        : IRequestHandler<NonGenericTestRequest>
    {
        public Task Handle(
            NonGenericTestRequest request,
            CancellationToken cancellationToken)
            => Task.CompletedTask;
    }

    private sealed class OpenGenericPipelineBehavior<TRequest, TResponse>(
        List<Type> receivedRequestTypes)
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        public Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            receivedRequestTypes.Add(typeof(TRequest));

            return next(cancellationToken);
        }
    }
}
