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

        RequestHandlerDelegate<object?> next = _ =>
        {
            wasInvoked = true;

            return Task.FromResult<object?>(null);
        };

        // Act
        var result = await behavior.Handle(
            request,
            next,
            CancellationToken.None);

        // Assert
        Assert.True(wasInvoked);
        Assert.Null(result);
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
        : IPipelineBehavior<NonGenericTestRequest, object?>
    {
        public Task<object?> Handle(
            NonGenericTestRequest request,
            RequestHandlerDelegate<object?> next,
            CancellationToken cancellationToken) => next();
    }
}
