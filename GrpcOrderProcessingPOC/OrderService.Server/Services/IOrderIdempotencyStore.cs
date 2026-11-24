using System.Collections.Concurrent;
using GrpcOrderProcessingPOC.Order.V1;

namespace GrpcOrderProcessingPOC.Server.Services;

/// <summary>
/// Deduplicates <c>CreateOrder</c> calls by client-supplied idempotency key,
/// so a client-side retry (e.g. after a DEADLINE_EXCEEDED/UNAVAILABLE where
/// the caller cannot tell whether the first attempt actually landed) returns
/// the original order instead of creating a duplicate. See
/// docs/retry-resilience.md.
/// </summary>
public interface IOrderIdempotencyStore
{
    /// <summary>
    /// Returns the response already stored for <paramref name="idempotencyKey"/>,
    /// or atomically creates and stores one via <paramref name="createResponse"/>
    /// if this is the first time the key has been seen.
    /// </summary>
    CreateOrderResponse GetOrAdd(string idempotencyKey, Func<CreateOrderResponse> createResponse);
}

/// <summary>
/// In-memory implementation, sufficient for this single-instance reference
/// POC. A production, multi-instance deployment should back this with a
/// shared store (e.g. Redis, or a database table with a unique constraint
/// on idempotency_key) and an expiration/TTL policy so the store doesn't
/// grow unbounded.
/// </summary>
public sealed class InMemoryOrderIdempotencyStore : IOrderIdempotencyStore
{
    // Values are Lazy<T> rather than CreateOrderResponse directly. ConcurrentDictionary.GetOrAdd's
    // factory delegate is NOT guaranteed atomic: under concurrent calls for the same new key, .NET
    // may invoke the factory more than once (only one result is kept, but every invocation still
    // runs its side effects - here, actually creating the order). Wrapping in Lazy with
    // ExecutionAndPublication ensures createResponse() runs at most once per key, even when two
    // requests race on the same idempotency key.
    private readonly ConcurrentDictionary<string, Lazy<CreateOrderResponse>> _responsesByKey = new();

    public CreateOrderResponse GetOrAdd(string idempotencyKey, Func<CreateOrderResponse> createResponse) =>
        _responsesByKey.GetOrAdd(
            idempotencyKey,
            _ => new Lazy<CreateOrderResponse>(createResponse, LazyThreadSafetyMode.ExecutionAndPublication)).Value;
}
