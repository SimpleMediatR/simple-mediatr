namespace SimpleMediatR.Pipeline;

/// <summary>
/// Composes and executes request pipeline behaviors around request handlers.
/// </summary>
internal static class PipelineExecutor
{
    public static Task<TResponse> ExecuteAsync<TRequest, TResponse>(
    IServiceProvider serviceProvider,
    TRequest request,
    RequestHandlerDelegate<TResponse> handler,
    CancellationToken cancellationToken)
    where TRequest : notnull
    {
        var behaviors = ResolveBehaviors<TRequest, TResponse>(serviceProvider);

        var pipeline = behaviors
            .Reverse()
            .Aggregate(
                handler,
                (next, behavior) => token => behavior.Handle(
                    request,
                    next,
                    token == default ? cancellationToken : token));

        return pipeline(cancellationToken);
    }

    public static Task ExecuteNonGenericAsync<TRequest>(
    IServiceProvider serviceProvider,
    TRequest request,
    Func<CancellationToken, Task> handler,
    CancellationToken cancellationToken)
    where TRequest : IRequest
    {
        Task<Unit> InvokeHandlerAsync(CancellationToken token)
        {
            var handlerTask = handler(
                token == default ? cancellationToken : token);

            return AwaitHandlerAsync(handlerTask);
        }

        static async Task<Unit> AwaitHandlerAsync(Task handlerTask)
        {
            await handlerTask;

            return Unit.Value;
        }

        return ExecuteAsync<TRequest, Unit>(
            serviceProvider,
            request,
            InvokeHandlerAsync,
            cancellationToken);
    }

    private static IEnumerable<IPipelineBehavior<TRequest, TResponse>>
        ResolveBehaviors<TRequest, TResponse>(
            IServiceProvider serviceProvider)
        where TRequest : notnull
        => serviceProvider.GetService(
            typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>))
            as IEnumerable<IPipelineBehavior<TRequest, TResponse>>
            ?? [];
}
