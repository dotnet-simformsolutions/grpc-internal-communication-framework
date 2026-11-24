using Grpc.Core;
using Grpc.Core.Interceptors;

namespace GrpcOrderProcessingPOC.Server.Interceptors;

/// <summary>
/// Cross-cutting logging for all RPCs. Register once in Program.cs instead
/// of adding logging calls inside each service method. Covers all four RPC
/// shapes (unary, client-streaming, server-streaming, duplex-streaming) and
/// logs the status that the call actually completed/failed with, rather than
/// the default "OK" that <see cref="ServerCallContext.Status"/> still holds
/// at the moment an exception is propagating through this interceptor.
/// </summary>
public class LoggingInterceptor : Interceptor
{
    private readonly ILogger<LoggingInterceptor> _logger;

    public LoggingInterceptor(ILogger<LoggingInterceptor> logger) => _logger = logger;

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
        => await LogAsync(context, () => continuation(request, context));

    public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
        => await LogAsync(context, () => continuation(requestStream, context));

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
        => await LogAsync(context, () => continuation(request, responseStream, context));

    public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context, DuplexStreamingServerMethod<TRequest, TResponse> continuation)
        => await LogAsync(context, () => continuation(requestStream, responseStream, context));

    private async Task LogAsync(ServerCallContext context, Func<Task> continuation)
    {
        await LogAsync(context, async () =>
        {
            await continuation();
            return true;
        });
    }

    private async Task<TResponse> LogAsync<TResponse>(ServerCallContext context, Func<Task<TResponse>> continuation)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var status = StatusCode.OK;
        try
        {
            return await continuation();
        }
        catch (RpcException ex)
        {
            status = ex.StatusCode;
            throw;
        }
        catch (OperationCanceledException) when (context.CancellationToken.IsCancellationRequested)
        {
            status = StatusCode.Cancelled;
            throw;
        }
        catch
        {
            status = StatusCode.Unknown;
            throw;
        }
        finally
        {
            _logger.LogInformation(
                "RPC {Method} completed in {ElapsedMs}ms with status {Status}",
                context.Method, sw.ElapsedMilliseconds, status);
        }
    }
}