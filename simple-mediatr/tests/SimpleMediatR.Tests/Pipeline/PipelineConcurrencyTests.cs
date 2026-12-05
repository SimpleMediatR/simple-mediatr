using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace SimpleMediatR.Tests.Pipeline;

public sealed class PipelineConcurrencyTests
{

    [Fact]
    public async Task SendShouldIsolateConcurrentGenericRequestsAsync()
    {
        // Arrange
        var pendingCompletion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddSingleton(pendingCompletion);

        services.AddTransient<IRequestHandler<TestQuery, string>, TestQueryHandler>();
        services.AddTransient<IPipelineBehavior<TestQuery, string>, GenericPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);

        var requests = Enumerable.Range(1, 100)
            .Select(id => new TestQuery(id))
            .ToArray();

        // Act
        var tasks = requests
            .Select(request => mediator.Send(request))
            .ToArray();

        Assert.All(tasks, task => Assert.False(task.IsCompleted));

        pendingCompletion.SetResult();

        var results = await Task.WhenAll(tasks);

        // Assert
        var expectedResults = requests
            .Select(request => $"Behavior: Response {request.Id}")
            .ToArray();

        Assert.Equal(expectedResults, results);
    }

    [Fact]
    public async Task SendShouldIsolateConcurrentNonGenericRequestsAsync()
    {
        // Arrange
        var pendingCompletion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var handledRequests = new ConcurrentBag<int>();
        var processedRequests = new ConcurrentBag<int>();
        var services = new ServiceCollection();

        services.AddSingleton(pendingCompletion);
        services.AddSingleton(new RequestTracker(
            handledRequests,
            processedRequests));

        services.AddTransient<IRequestHandler<TestCommand>, TestCommandHandler>();
        services.AddTransient<IPipelineBehavior<TestCommand, Unit>, NonGenericPipelineBehavior>();

        using var serviceProvider = services.BuildServiceProvider();

        var mediator = new SimpleMediator(serviceProvider);

        var requests = Enumerable.Range(1, 100)
            .Select(id => new TestCommand(id))
            .ToArray();

        // Act
        var tasks = requests
            .Select(request => mediator.Send(request))
            .ToArray();

        Assert.All(tasks, task => Assert.False(task.IsCompleted));

        pendingCompletion.SetResult();

        await Task.WhenAll(tasks);

        // Assert
        var expectedIds = requests
            .Select(request => request.Id)
            .Order()
            .ToArray();

        Assert.Equal(expectedIds, handledRequests.Order().ToArray());
        Assert.Equal(expectedIds, processedRequests.Order().ToArray());
    }

    [Fact]
    public async Task SendShouldIsolateConcurrentRequestsAcrossScopesAsync()
    {
        // Arrange
        var pendingCompletion = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();

        services.AddSingleton(pendingCompletion);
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

        var firstBehavior = (ScopedPipelineBehavior)firstScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestQuery, string>>();

        var secondBehavior = (ScopedPipelineBehavior)secondScope.ServiceProvider
            .GetRequiredService<IPipelineBehavior<TestQuery, string>>();

        // Act
        var firstTask = firstMediator.Send(new TestQuery(1));
        var secondTask = secondMediator.Send(new TestQuery(2));

        Assert.False(firstTask.IsCompleted);
        Assert.False(secondTask.IsCompleted);

        pendingCompletion.SetResult();

        var results = await Task.WhenAll(firstTask, secondTask);

        // Assert
        Assert.NotSame(firstBehavior, secondBehavior);
        Assert.Equal(1, firstBehavior.ExecutionCount);
        Assert.Equal(1, secondBehavior.ExecutionCount);

        Assert.Equal("1: Response 1", results[0]);
        Assert.Equal("1: Response 2", results[1]);
    }

    private sealed record TestQuery(int Id) : IRequest<string>;

    private sealed class TestQueryHandler(
        TaskCompletionSource pendingCompletion)
        : IRequestHandler<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            CancellationToken cancellationToken)
        {
            await pendingCompletion.Task.WaitAsync(cancellationToken);

            return $"Response {request.Id}";
        }
    }

    private sealed class GenericPipelineBehavior
        : IPipelineBehavior<TestQuery, string>
    {
        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            var response = await next(cancellationToken);

            return $"Behavior: {response}";
        }
    }

    private sealed record TestCommand(int Id) : IRequest;

    private sealed record RequestTracker(
        ConcurrentBag<int> HandledRequests,
        ConcurrentBag<int> ProcessedRequests);

    private sealed class TestCommandHandler(
        TaskCompletionSource pendingCompletion,
        RequestTracker requestTracker)
        : IRequestHandler<TestCommand>
    {
        public async Task Handle(
            TestCommand request,
            CancellationToken cancellationToken)
        {
            await pendingCompletion.Task.WaitAsync(cancellationToken);

            requestTracker.HandledRequests.Add(request.Id);
        }
    }

    private sealed class NonGenericPipelineBehavior(
        RequestTracker requestTracker)
        : IPipelineBehavior<TestCommand, Unit>
    {
        public async Task<Unit> Handle(
            TestCommand request,
            RequestHandlerDelegate<Unit> next,
            CancellationToken cancellationToken)
        {
            var response = await next(cancellationToken);

            requestTracker.ProcessedRequests.Add(request.Id);

            return response;
        }
    }

    private sealed class ScopedPipelineBehavior
    : IPipelineBehavior<TestQuery, string>
    {
        public int ExecutionCount { get; private set; }

        public async Task<string> Handle(
            TestQuery request,
            RequestHandlerDelegate<string> next,
            CancellationToken cancellationToken)
        {
            ExecutionCount++;

            var response = await next(cancellationToken);

            return $"{ExecutionCount}: {response}";
        }
    }
}
