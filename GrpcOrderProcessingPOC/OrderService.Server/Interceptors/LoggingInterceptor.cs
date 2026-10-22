using Grpc.Core;
using Grpc.Core.Interceptors;

namespace GrpcOrderProcessingPOC.Server.Interceptors;

/// <summary>
/// Cross-cutting logging for all RPCs. Register once in Program.cs instead
/// of adding logging calls inside each service method.
/// </summary>
public class LoggingInterceptor : Interceptor
{
    private readonly ILogger<LoggingInterceptor> _logger;

    public LoggingInterceptor(ILogger<LoggingInterceptor> logger) => _logger = logger;

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            return await continuation(request, context);
        }
        finally
        {
            _logger.LogInformation(
                "RPC {Method} completed in {ElapsedMs}ms with status {Status}",
                context.Method, sw.ElapsedMilliseconds, context.Status.StatusCode);
        }
    }
}