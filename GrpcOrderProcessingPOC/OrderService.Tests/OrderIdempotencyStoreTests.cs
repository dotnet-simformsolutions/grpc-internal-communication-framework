using GrpcOrderProcessingPOC.Common.V1;
using GrpcOrderProcessingPOC.Order.V1;
using GrpcOrderProcessingPOC.Server.Services;

namespace OrderService.Tests;

/// <summary>
/// Regression test for POC-001: <see cref="InMemoryOrderIdempotencyStore"/>
/// must invoke the <c>createResponse</c> factory at most once per
/// idempotency key, even when multiple requests race on the same key.
/// <see cref="System.Collections.Concurrent.ConcurrentDictionary{TKey,TValue}.GetOrAdd(TKey,System.Func{TKey,TValue})"/>
/// alone does not guarantee this - its factory delegate can run more than
/// once concurrently for a brand-new key.
/// </summary>
public class OrderIdempotencyStoreTests
{
    [Fact]
    public async Task GetOrAdd_ConcurrentCallsWithSameKey_InvokesFactoryExactlyOnce()
    {
        var store = new InMemoryOrderIdempotencyStore();
        const string idempotencyKey = "race-key";
        const int concurrentCallers = 50;

        // Ensure the ThreadPool already has enough worker threads so all
        // concurrentCallers tasks can start running (and reach the barrier)
        // immediately. Without this, the ThreadPool's default thread-injection
        // throttling (new worker threads are added gradually, roughly one
        // every few hundred milliseconds once the minimum is exceeded) makes
        // this test take ~30 seconds instead of under a second, because
        // Barrier.SignalAndWait blocks until every participant is running.
        ThreadPool.GetMinThreads(out _, out var minCompletionPortThreads);
        ThreadPool.SetMinThreads(concurrentCallers + 4, minCompletionPortThreads);

        var factoryInvocations = 0;
        var barrier = new Barrier(concurrentCallers);

        CreateOrderResponse Factory()
        {
            Interlocked.Increment(ref factoryInvocations);
            // Simulate real order-creation work so overlapping GetOrAdd calls
            // have a realistic window to race on the same key.
            Thread.Sleep(10);
            return new CreateOrderResponse
            {
                OrderId = Guid.NewGuid().ToString(),
                Status = OrderStatus.Pending
            };
        }

        var tasks = Enumerable.Range(0, concurrentCallers).Select(_ => Task.Run(() =>
        {
            // Line every caller up so GetOrAdd is invoked for the same new
            // key at effectively the same instant, maximizing the chance of
            // triggering the race the Lazy<T> wrapper closes.
            barrier.SignalAndWait();
            return store.GetOrAdd(idempotencyKey, Factory);
        }));

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, factoryInvocations);
        Assert.All(results, r => Assert.Equal(results[0].OrderId, r.OrderId));
    }
}
