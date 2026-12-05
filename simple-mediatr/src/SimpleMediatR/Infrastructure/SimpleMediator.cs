
using SimpleMediatR.Internal;

namespace SimpleMediatR;

/// <summary>
/// Dispatches requests to their corresponding handlers
/// through the configured pipeline behaviors.
/// </summary>
/// <param name="serviceProvider">
/// The service provider used to resolve request handlers
/// and pipeline behaviors.
/// </param>
public sealed class SimpleMediator(IServiceProvider serviceProvider) : ISender
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly HandlerResolver _handlerResolver = new(serviceProvider);

    /// <inheritdoc />
    public Task<TResponse> Send<TResponse>(
        IRequest<TResponse> request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();

        Func<object> handlerFactory = () => _handlerResolver.Resolve(request);

        var invoker = DispatcherCache.GetGenericPipelineInvoker(
            requestType,
            typeof(TResponse));

        return (Task<TResponse>)invoker(
            _serviceProvider,
            handlerFactory,
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task Send<TRequest>(
        TRequest request,
        CancellationToken cancellationToken = default)
        where TRequest : IRequest
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();

        Func<object> handlerFactory = () => _handlerResolver.Resolve((IRequest)request);

        var invoker = DispatcherCache.GetNonGenericPipelineInvoker(requestType);

        return (Task)invoker(
            _serviceProvider,
            handlerFactory,
            request,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<object?> Send(
        object request,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}
