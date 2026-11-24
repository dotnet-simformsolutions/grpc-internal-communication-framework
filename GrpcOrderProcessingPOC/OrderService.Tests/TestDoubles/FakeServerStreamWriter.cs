using Grpc.Core;

namespace OrderService.Tests.TestDoubles;

/// <summary>
/// In-memory <see cref="IServerStreamWriter{T}"/> that captures every
/// message written by a server-streaming/bidi RPC for later assertions.
/// </summary>
public sealed class FakeServerStreamWriter<T> : IServerStreamWriter<T>
{
    public List<T> Written { get; } = new();

    public WriteOptions? WriteOptions { get; set; }

    public Task WriteAsync(T message)
    {
        Written.Add(message);
        return Task.CompletedTask;
    }
}
