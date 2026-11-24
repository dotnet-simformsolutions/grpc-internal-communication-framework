using Grpc.Core;
using Grpc.Core.Interceptors;

namespace GrpcOrderProcessingPOC.Server.Interceptors;

/// <summary>
/// Reference pattern for authentication as a cross-cutting interceptor
/// instead of per-method checks. Validates a shared API key sent as the
/// "x-api-key" request header against <c>Auth:ApiKey</c> configuration.
///
/// Disabled by default: this POC intentionally ships with no authentication
/// enforced (see README "Scope and security model"). Enforcement only turns
/// on if a team sets <c>Auth:ApiKey</c> (appsettings, user-secrets, or the
/// ASPNETCORE_Auth__ApiKey environment variable) to a non-empty value, so the
/// default demo experience is unaffected. See .ai/skills/grpc-auth-interceptor.md
/// and GrpcClientExamples/AuthenticatedCallExample.cs for the client side.
///
/// For production use, replace the shared-key comparison with a real
/// identity provider (e.g. JWT bearer validation via Microsoft.AspNetCore.Authentication.JwtBearer)
/// and use constant-time comparison for any remaining secret checks.
/// </summary>
public class ApiKeyAuthInterceptor : Interceptor
{
    public const string ApiKeyHeader = "x-api-key";

    private readonly string? _expectedApiKey;
    private readonly ILogger<ApiKeyAuthInterceptor> _logger;

    public ApiKeyAuthInterceptor(IConfiguration configuration, ILogger<ApiKeyAuthInterceptor> logger)
    {
        _expectedApiKey = configuration["Auth:ApiKey"];
        _logger = logger;
    }

    public override Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        EnsureAuthorized(context);
        return continuation(request, context);
    }

    public override Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        EnsureAuthorized(context);
        return continuation(requestStream, context);
    }

    public override Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        EnsureAuthorized(context);
        return continuation(request, responseStream, context);
    }

    public override Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context, DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        EnsureAuthorized(context);
        return continuation(requestStream, responseStream, context);
    }

    private void EnsureAuthorized(ServerCallContext context)
    {
        if (string.IsNullOrEmpty(_expectedApiKey))
        {
            // No key configured: enforcement is opt-in, so allow the call
            // through unchanged (matches the documented default POC scope).
            return;
        }

        var suppliedKey = context.RequestHeaders.FirstOrDefault(e => e.Key == ApiKeyHeader)?.Value;
        if (!IsExpectedApiKey(suppliedKey))
        {
            _logger.LogWarning("Rejected {Method}: missing or invalid {Header} header", context.Method, ApiKeyHeader);
            throw new RpcException(new Status(StatusCode.Unauthenticated, "Missing or invalid API key."));
        }
    }

    // Plain string/== comparison short-circuits on the first mismatching byte, so the time taken
    // leaks how many leading characters of a guess were correct (a timing side-channel). Compare
    // using a fixed-time routine so comparison time does not depend on where the keys first differ.
    private bool IsExpectedApiKey(string? suppliedKey)
    {
        if (suppliedKey is null || _expectedApiKey is null)
        {
            return false;
        }

        var suppliedBytes = System.Text.Encoding.UTF8.GetBytes(suppliedKey);
        var expectedBytes = System.Text.Encoding.UTF8.GetBytes(_expectedApiKey);

        // Lengths necessarily differ when the keys differ in length; FixedTimeEquals requires
        // equal-length spans, so this length check is a prerequisite, not a shortcut back to a
        // variable-time comparison (key length is not a secret worth hiding here).
        return suppliedBytes.Length == expectedBytes.Length
            && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(suppliedBytes, expectedBytes);
    }
}
