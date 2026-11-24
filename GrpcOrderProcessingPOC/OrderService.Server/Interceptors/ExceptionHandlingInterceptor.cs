using Grpc.Core;
using Grpc.Core.Interceptors;

namespace GrpcOrderProcessingPOC.Server.Interceptors;

/// <summary>
/// Converts unhandled exceptions into proper gRPC status codes instead of
/// letting them bubble up as opaque "Internal" errors with no context.
/// Applies to all four RPC shapes (unary, client-streaming, server-streaming,
/// duplex-streaming) so streaming RPCs get the same error-mapping behavior
/// as unary ones.
/// </summary>
public class ExceptionHandlingInterceptor : Interceptor
{
    private readonly ILogger<ExceptionHandlingInterceptor> _logger;

    public ExceptionHandlingInterceptor(ILogger<ExceptionHandlingInterceptor> logger)
        => _logger = logger;

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (Exception ex)
        {
            throw Translate(ex, context);
        }
    }

    public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(requestStream, context);
        }
        catch (Exception ex)
        {
            throw Translate(ex, context);
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(request, responseStream, context);
        }
        catch (Exception ex)
        {
            throw Translate(ex, context);
        }
    }

    public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context, DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(requestStream, responseStream, context);
        }
        catch (Exception ex)
        {
            throw Translate(ex, context);
        }
    }

    private RpcException Translate(Exception ex, ServerCallContext context) => ex switch
    {
        RpcException rpcEx => rpcEx,
        ArgumentException argEx => new RpcException(new Status(StatusCode.InvalidArgument, argEx.Message)),
        KeyNotFoundException keyEx => new RpcException(new Status(StatusCode.NotFound, keyEx.Message)),
        OperationCanceledException when context.CancellationToken.IsCancellationRequested
            => new RpcException(new Status(StatusCode.Cancelled, "Call cancelled by client.")),
        _ => LogAndWrap(ex, context)
    };

    private RpcException LogAndWrap(Exception ex, ServerCallContext context)
    {
        _logger.LogError(ex, "Unhandled exception in {Method}", context.Method);
        return new RpcException(new Status(StatusCode.Internal, "An internal error occurred."));
    }
}