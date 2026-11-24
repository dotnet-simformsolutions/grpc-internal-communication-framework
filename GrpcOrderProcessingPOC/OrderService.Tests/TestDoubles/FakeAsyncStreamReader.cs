using Grpc.Core;

namespace OrderService.Tests.TestDoubles;

/// <summary>
/// In-memory <see cref="IAsyncStreamReader{T}"/> that replays a fixed
/// sequence of items, simulating a client-streaming/bidi request stream.
/// </summary>
public sealed class FakeAsyncStreamReader<T> : IAsyncStreamReader<T>
    where T : class
{
    private readonly IEnumerator<T> _items;

    public FakeAsyncStreamReader(IEnumerable<T> items) => _items = items.GetEnumerator();

    public T Current { get; private set; } = default!;

    public Task<bool> MoveNext(CancellationToken cancellationToken)
    {
        if (_items.MoveNext())
        {
            Current = _items.Current;
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }
}
