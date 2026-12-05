using System.Collections.Concurrent;
using System.Linq.Expressions;
using SimpleMediatR.Pipeline;

namespace SimpleMediatR.Internal;

/// <summary>
/// Caches compiled delegates for request handler invocation
/// and pipeline execution.
/// </summary>
internal static class DispatcherCache
{
    private static readonly ConcurrentDictionary<
        (Type RequestType, Type ResponseType),
        Func<object, object, CancellationToken, object>> s_genericInvokers = new();

    private static readonly ConcurrentDictionary<
        Type,
        Func<object, object, CancellationToken, object>> s_nonGenericInvokers = new();

    private static readonly ConcurrentDictionary<
         (Type RequestType, Type ResponseType),
         Func<IServiceProvider, Func<object>, object, CancellationToken, object>>
         s_genericPipelineInvokers = new();

    private static readonly ConcurrentDictionary<
        Type,
        Func<IServiceProvider, Func<object>, object, CancellationToken, object>>
        s_nonGenericPipelineInvokers = new();

    public static Func<object, object, CancellationToken, object> GetGenericInvoker(
        Type requestType,
        Type responseType)
        => s_genericInvokers.GetOrAdd(
            (requestType, responseType),
            static key => CreateGenericInvoker(key.RequestType, key.ResponseType));

    public static Func<IServiceProvider, Func<object>, object, CancellationToken, object>
        GetGenericPipelineInvoker(
            Type requestType,
            Type responseType)
        => s_genericPipelineInvokers.GetOrAdd(
            (requestType, responseType),
            static key => CreateGenericPipelineInvoker(
                key.RequestType,
                key.ResponseType));

    public static Func<IServiceProvider, Func<object>, object, CancellationToken, object>
        GetNonGenericPipelineInvoker(Type requestType)
        => s_nonGenericPipelineInvokers.GetOrAdd(
            requestType,
            static type => CreateNonGenericPipelineInvoker(type));

    public static Func<object, object, CancellationToken, object> GetNonGenericInvoker(
        Type requestType)
        => s_nonGenericInvokers.GetOrAdd(
            requestType,
            static type => CreateNonGenericInvoker(type));

    private static Func<object, object, CancellationToken, object> CreateGenericInvoker(
        Type requestType,
        Type responseType)
    {
        var handlerType = typeof(IRequestHandler<,>)
            .MakeGenericType(requestType, responseType);

        return CreateInvoker(handlerType, requestType);
    }

    private static Func<IServiceProvider, Func<object>, object, CancellationToken, object>
    CreateGenericPipelineInvoker(
        Type requestType,
        Type responseType)
    {
        var serviceProviderParameter = Expression.Parameter(
            typeof(IServiceProvider),
            "serviceProvider");

        var handlerFactoryParameter = Expression.Parameter(
            typeof(Func<object>),
            "handlerFactory");

        var requestParameter = Expression.Parameter(
            typeof(object),
            "request");

        var cancellationTokenParameter = Expression.Parameter(
            typeof(CancellationToken),
            "cancellationToken");

        var executeMethod = typeof(PipelineExecutor)
            .GetMethod(nameof(PipelineExecutor.ExecuteAsync))
            ?.MakeGenericMethod(requestType, responseType)
            ?? throw new InvalidOperationException(
                "The pipeline execution method could not be resolved.");

        var handlerInvoker = GetGenericInvoker(requestType, responseType);

        var tokenParameter = Expression.Parameter(
            typeof(CancellationToken),
            "token");

        var effectiveToken = Expression.Condition(
            Expression.Equal(
                tokenParameter,
                Expression.Default(typeof(CancellationToken))),
            cancellationTokenParameter,
            tokenParameter);

        var handlerResolution = Expression.Invoke(
            handlerFactoryParameter);

        var handlerCall = Expression.Invoke(
            Expression.Constant(handlerInvoker),
            handlerResolution,
            requestParameter,
            effectiveToken);

        var handlerDelegate = Expression.Lambda(
            typeof(RequestHandlerDelegate<>).MakeGenericType(responseType),
            Expression.Convert(
                handlerCall,
                typeof(Task<>).MakeGenericType(responseType)),
            tokenParameter);

        var pipelineCall = Expression.Call(
            executeMethod,
            serviceProviderParameter,
            Expression.Convert(requestParameter, requestType),
            handlerDelegate,
            cancellationTokenParameter);

        return Expression.Lambda<
            Func<IServiceProvider, Func<object>, object, CancellationToken, object>>(
            Expression.Convert(pipelineCall, typeof(object)),
            serviceProviderParameter,
            handlerFactoryParameter,
            requestParameter,
            cancellationTokenParameter).Compile();
    }

    private static Func<object, object, CancellationToken, object> CreateNonGenericInvoker(
        Type requestType)
    {
        var handlerType = typeof(IRequestHandler<>)
            .MakeGenericType(requestType);

        return CreateInvoker(handlerType, requestType);
    }

    private static Func<IServiceProvider, Func<object>, object, CancellationToken, object>
CreateNonGenericPipelineInvoker(Type requestType)
    {
        var serviceProviderParameter = Expression.Parameter(
            typeof(IServiceProvider),
            "serviceProvider");

        var handlerFactoryParameter = Expression.Parameter(
            typeof(Func<object>),
            "handlerFactory");

        var requestParameter = Expression.Parameter(
            typeof(object),
            "request");

        var cancellationTokenParameter = Expression.Parameter(
            typeof(CancellationToken),
            "cancellationToken");

        var executeMethod = typeof(PipelineExecutor)
            .GetMethod(nameof(PipelineExecutor.ExecuteNonGenericAsync))
            ?.MakeGenericMethod(requestType)
            ?? throw new InvalidOperationException(
                "The non-generic pipeline execution method could not be resolved.");

        var handlerInvoker = GetNonGenericInvoker(requestType);

        var tokenParameter = Expression.Parameter(
            typeof(CancellationToken),
            "token");

        var handlerResolution = Expression.Invoke(
            handlerFactoryParameter);

        var handlerCall = Expression.Invoke(
            Expression.Constant(handlerInvoker),
            handlerResolution,
            requestParameter,
            tokenParameter);

        var handlerDelegate = Expression.Lambda<Func<CancellationToken, Task>>(
            Expression.Convert(handlerCall, typeof(Task)),
            tokenParameter);

        var pipelineCall = Expression.Call(
            executeMethod,
            serviceProviderParameter,
            Expression.Convert(requestParameter, requestType),
            handlerDelegate,
            cancellationTokenParameter);

        return Expression.Lambda<
            Func<IServiceProvider, Func<object>, object, CancellationToken, object>>(
            Expression.Convert(pipelineCall, typeof(object)),
            serviceProviderParameter,
            handlerFactoryParameter,
            requestParameter,
            cancellationTokenParameter).Compile();
    }

    private static Func<object, object, CancellationToken, object> CreateInvoker(
        Type handlerType,
        Type requestType)
    {
        var handlerParameter = Expression.Parameter(typeof(object), "handler");
        var requestParameter = Expression.Parameter(typeof(object), "request");
        var cancellationTokenParameter = Expression.Parameter(
            typeof(CancellationToken),
            "cancellationToken");

        var handleMethod = handlerType.GetMethod("Handle")
            ?? throw new InvalidOperationException(
                $"The handler '{handlerType.FullName}' does not contain a Handle method.");

        var call = Expression.Call(
            Expression.Convert(handlerParameter, handlerType),
            handleMethod,
            Expression.Convert(requestParameter, requestType),
            cancellationTokenParameter);

        var body = Expression.Convert(call, typeof(object));

        return Expression.Lambda<Func<object, object, CancellationToken, object>>(
            body,
            handlerParameter,
            requestParameter,
            cancellationTokenParameter).Compile();
    }
}
