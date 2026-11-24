using System.Collections.Concurrent;

namespace GrpcOrderProcessingPOC.Server.Services;

/// <summary>
/// Backing store for <see cref="InventoryGrpcService"/>. Extracted behind an
/// interface and registered via DI (rather than a <c>static</c> field on the
/// gRPC service) so that every <see cref="InventoryGrpcService"/> instance
/// sees the same, intentionally-shared stock pool, while tests can construct
/// independent, isolated instances instead of sharing process-wide state. See
/// docs for the GRPC-001 race-condition fix this store's atomic operations
/// preserve.
/// </summary>
public interface IInventoryStore
{
    /// <summary>Looks up the current available quantity for a SKU.</summary>
    bool TryGetQuantity(string sku, out int available);

    /// <summary>Returns whether the SKU exists in the store.</summary>
    bool ContainsSku(string sku);

    /// <summary>
    /// Atomically reserves up to <paramref name="requestedQuantity"/> units of
    /// <paramref name="sku"/>, returning however many were actually reserved
    /// (which may be less than requested if stock is insufficient).
    /// Throws <see cref="KeyNotFoundException"/> if the SKU is unknown.
    /// </summary>
    int Reserve(string sku, int requestedQuantity);

    /// <summary>
    /// Atomically returns a previously reserved quantity back to the pool
    /// (used to roll back partially-failed multi-item reservations).
    /// </summary>
    void Compensate(string sku, int quantity);
}

/// <summary>
/// In-memory implementation, sufficient for this single-instance reference
/// POC. A production, multi-instance deployment should back this with a
/// shared store (e.g. a database table or a distributed cache) so stock
/// levels are consistent across instances.
/// </summary>
public sealed class InMemoryInventoryStore : IInventoryStore
{
    // ConcurrentDictionary alone does not make check-then-reserve atomic; the
    // actual atomicity comes from using AddOrUpdate's update-value-factory
    // below to perform the read-modify-write in one atomic step, closing the
    // race that existed with the previous TryGetValue + indexer-assignment.
    private readonly ConcurrentDictionary<string, int> _stock = new()
    {
        ["SKU-001"] = 50,
        ["SKU-002"] = 5
    };

    public bool TryGetQuantity(string sku, out int available) => _stock.TryGetValue(sku, out available);

    public bool ContainsSku(string sku) => _stock.ContainsKey(sku);

    public int Reserve(string sku, int requestedQuantity)
    {
        if (!_stock.ContainsKey(sku))
        {
            throw new KeyNotFoundException($"Unknown SKU '{sku}'.");
        }

        // Atomic read-modify-write: the updateValueFactory is guaranteed
        // to observe the latest value and the write is applied without a
        // lost update. 'reserved' is captured from the successful
        // invocation of the factory.
        var reserved = 0;
        _stock.AddOrUpdate(
            sku,
            addValueFactory: _ => throw new KeyNotFoundException($"Unknown SKU '{sku}'."),
            updateValueFactory: (_, available) =>
            {
                reserved = Math.Min(available, requestedQuantity);
                return available - reserved;
            });
        return reserved;
    }

    public void Compensate(string sku, int quantity)
    {
        _stock.AddOrUpdate(sku, quantity, (_, available) => available + quantity);
    }
}
