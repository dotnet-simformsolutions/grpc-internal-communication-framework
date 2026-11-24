using Grpc.Core;

namespace OrderService.Tests.TestDoubles;

/// <summary>
/// Minimal <see cref="ServerCallContext"/> implementation for unit-testing
/// gRPC service methods and interceptors without a live Kestrel host.
/// </summary>
public sealed class FakeServerCallContext : ServerCallContext
{
    private readonly CancellationTokenSource _cts = new();

    public static FakeServerCallContext Create(string method = "test.Method", Metadata? requestHeaders = null) =>
        new(method, requestHeaders ?? new Metadata());

    private readonly string _method;
    private readonly Metadata _requestHeaders;

    private FakeServerCallContext(string method, Metadata requestHeaders)
    {
        _method = method;
        _requestHeaders = requestHeaders;
    }

    public void Cancel() => _cts.Cancel();

    protected override string MethodCore => _method;

    protected override string HostCore => "localhost";
    protected override string PeerCore => "test-peer";
    protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(5);
    protected override Metadata RequestHeadersCore => _requestHeaders;
    protected override CancellationToken CancellationTokenCore => _cts.Token;
    protected override Metadata ResponseTrailersCore => new();
    protected override Status StatusCore { get; set; }
    protected override WriteOptions? WriteOptionsCore { get; set; }
    protected override AuthContext AuthContextCore => new("none", new Dictionary<string, List<AuthProperty>>());

    protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) => null!;

    protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
}
