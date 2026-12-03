namespace SimpleMediatR.Pipeline;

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

    private static IEnumerable<IPipelineBehavior<TRequest, TResponse>>
        ResolveBehaviors<TRequest, TResponse>(
            IServiceProvider serviceProvider)
        where TRequest : notnull
        => serviceProvider.GetService(
            typeof(IEnumerable<IPipelineBehavior<TRequest, TResponse>>))
            as IEnumerable<IPipelineBehavior<TRequest, TResponse>>
            ?? [];
}
