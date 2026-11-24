using Grpc.Core;
using GrpcOrderProcessingPOC.Server.Interceptors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using OrderService.Tests.TestDoubles;

namespace OrderService.Tests;

/// <summary>
/// Regression tests for GRPC-007/GRPC-004 (interceptors now cover streaming
/// RPCs) and GRPC-008 (logging interceptor reports the real outcome instead
/// of always logging "OK").
/// </summary>
public class ExceptionHandlingInterceptorTests
{
    private sealed record DummyRequest;
    private sealed record DummyResponse;

    [Fact]
    public async Task ClientStreamingServerHandler_ArgumentException_MapsToInvalidArgument()
    {
        var interceptor = new ExceptionHandlingInterceptor(NullLogger<ExceptionHandlingInterceptor>.Instance);
        var context = FakeServerCallContext.Create();
        var requestStream = new FakeAsyncStreamReader<DummyRequest>(new[] { new DummyRequest() });

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.ClientStreamingServerHandler<DummyRequest, DummyResponse>(
                requestStream, context,
                (_, _) => throw new ArgumentException("bad input")));

        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
    }

    [Fact]
    public async Task ServerStreamingServerHandler_KeyNotFoundException_MapsToNotFound()
    {
        var interceptor = new ExceptionHandlingInterceptor(NullLogger<ExceptionHandlingInterceptor>.Instance);
        var context = FakeServerCallContext.Create();
        var responseStream = new FakeServerStreamWriter<DummyResponse>();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.ServerStreamingServerHandler<DummyRequest, DummyResponse>(
                new DummyRequest(), responseStream, context,
                (_, _, _) => throw new KeyNotFoundException("missing")));

        Assert.Equal(StatusCode.NotFound, ex.StatusCode);
    }

    [Fact]
    public async Task DuplexStreamingServerHandler_UnexpectedException_MapsToInternal()
    {
        var interceptor = new ExceptionHandlingInterceptor(NullLogger<ExceptionHandlingInterceptor>.Instance);
        var context = FakeServerCallContext.Create();
        var requestStream = new FakeAsyncStreamReader<DummyRequest>(new[] { new DummyRequest() });
        var responseStream = new FakeServerStreamWriter<DummyResponse>();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.DuplexStreamingServerHandler<DummyRequest, DummyResponse>(
                requestStream, responseStream, context,
                (_, _, _) => throw new InvalidOperationException("boom")));

        Assert.Equal(StatusCode.Internal, ex.StatusCode);
    }
}

public class LoggingInterceptorTests
{
    private sealed record DummyRequest;
    private sealed record DummyResponse;

    private sealed class CapturingLogger : ILogger<LoggingInterceptor>
    {
        public List<string> Messages { get; } = new();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
            => Messages.Add(formatter(state, exception));
    }

    [Fact]
    public async Task UnaryServerHandler_HandlerThrowsArgumentException_LogsUnknownNotOk()
    {
        var logger = new CapturingLogger();
        var interceptor = new LoggingInterceptor(logger);
        var context = FakeServerCallContext.Create();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
                new DummyRequest(), context,
                (_, _) => throw new ArgumentException("bad input")));

        Assert.Single(logger.Messages);
        Assert.DoesNotContain("status OK", logger.Messages[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnaryServerHandler_HandlerThrowsRpcException_LogsThatStatusCode()
    {
        var logger = new CapturingLogger();
        var interceptor = new LoggingInterceptor(logger);
        var context = FakeServerCallContext.Create();

        await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
                new DummyRequest(), context,
                (_, _) => throw new RpcException(new Status(StatusCode.NotFound, "missing"))));

        Assert.Single(logger.Messages);
        Assert.Contains("NotFound", logger.Messages[0], StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnaryServerHandler_Success_LogsOk()
    {
        var logger = new CapturingLogger();
        var interceptor = new LoggingInterceptor(logger);
        var context = FakeServerCallContext.Create();

        await interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
            new DummyRequest(), context,
            (_, _) => Task.FromResult(new DummyResponse()));

        Assert.Single(logger.Messages);
        Assert.Contains("OK", logger.Messages[0], StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Regression tests for the opt-in <see cref="ApiKeyAuthInterceptor"/>: must
/// stay a no-op when <c>Auth:ApiKey</c> is unset (default POC scope), and
/// must enforce the shared key once configured.
/// </summary>
public class ApiKeyAuthInterceptorTests
{
    private sealed record DummyRequest;
    private sealed record DummyResponse;

    private static ApiKeyAuthInterceptor CreateInterceptor(string? configuredApiKey)
    {
        var configValues = configuredApiKey is null
            ? new Dictionary<string, string?>()
            : new Dictionary<string, string?> { ["Auth:ApiKey"] = configuredApiKey };

        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        return new ApiKeyAuthInterceptor(configuration, NullLogger<ApiKeyAuthInterceptor>.Instance);
    }

    [Fact]
    public async Task UnaryServerHandler_NoApiKeyConfigured_AllowsCallThrough()
    {
        var interceptor = CreateInterceptor(configuredApiKey: null);
        var context = FakeServerCallContext.Create();
        var expected = new DummyResponse();

        var actual = await interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
            new DummyRequest(), context,
            (_, _) => Task.FromResult(expected));

        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task UnaryServerHandler_ApiKeyConfigured_MissingHeader_ThrowsUnauthenticated()
    {
        var interceptor = CreateInterceptor(configuredApiKey: "expected-key");
        var context = FakeServerCallContext.Create();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
                new DummyRequest(), context,
                (_, _) => Task.FromResult(new DummyResponse())));

        Assert.Equal(StatusCode.Unauthenticated, ex.StatusCode);
    }

    [Fact]
    public async Task UnaryServerHandler_ApiKeyConfigured_WrongHeaderValue_ThrowsUnauthenticated()
    {
        var interceptor = CreateInterceptor(configuredApiKey: "expected-key");
        var headers = new Metadata { { ApiKeyAuthInterceptor.ApiKeyHeader, "wrong-key" } };
        var context = FakeServerCallContext.Create(requestHeaders: headers);

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
                new DummyRequest(), context,
                (_, _) => Task.FromResult(new DummyResponse())));

        Assert.Equal(StatusCode.Unauthenticated, ex.StatusCode);
    }

    [Fact]
    public async Task UnaryServerHandler_ApiKeyConfigured_CorrectHeaderValue_AllowsCallThrough()
    {
        var interceptor = CreateInterceptor(configuredApiKey: "expected-key");
        var headers = new Metadata { { ApiKeyAuthInterceptor.ApiKeyHeader, "expected-key" } };
        var context = FakeServerCallContext.Create(requestHeaders: headers);
        var expected = new DummyResponse();

        var actual = await interceptor.UnaryServerHandler<DummyRequest, DummyResponse>(
            new DummyRequest(), context,
            (_, _) => Task.FromResult(expected));

        Assert.Same(expected, actual);
    }

    [Fact]
    public async Task ServerStreamingServerHandler_ApiKeyConfigured_MissingHeader_ThrowsUnauthenticated()
    {
        var interceptor = CreateInterceptor(configuredApiKey: "expected-key");
        var context = FakeServerCallContext.Create();
        var responseStream = new FakeServerStreamWriter<DummyResponse>();

        var ex = await Assert.ThrowsAsync<RpcException>(() =>
            interceptor.ServerStreamingServerHandler<DummyRequest, DummyResponse>(
                new DummyRequest(), responseStream, context,
                (_, _, _) => Task.CompletedTask));

        Assert.Equal(StatusCode.Unauthenticated, ex.StatusCode);
    }
}
