# Retry & Resilience Guide

## Rule of thumb
Only retry **idempotent** operations. `CheckStock` (read-only) is safe.
`CreateOrder` is NOT safe to retry blindly — duplicate orders could be created
unless an idempotency key is used.

## Idempotency key example (CreateOrder)
`CreateOrderRequest` carries an optional `idempotency_key` field. The client
generates one value (e.g. a GUID) per logical "create this order" intent and
sends the same value on every retry of that same attempt:

- Client: see `CreateOrderExample.RunAsync` in
  `OrderService.Client/GrpcClientExamples/CreateOrderExample.cs`, which sends
  the identical request (including `idempotency_key`) twice to simulate a
  client-side retry.
- Server: see `OrderGrpcService.CreateOrder` in
  `OrderService.Server/Services/OrderGrpcService.cs`, which checks
  `IOrderIdempotencyStore` before creating a new order. If the key was seen
  before, the original `CreateOrderResponse` is returned instead of creating
  a duplicate.
- The POC's `InMemoryOrderIdempotencyStore` is single-instance and has no
  expiration — fine for this demo, but a real service should back this with
  a shared store (Redis, or a DB table with a unique constraint on the key)
  and a TTL so it doesn't grow unbounded.
- If a client omits `idempotency_key`, the server falls back to the original
  "always create a new order" behavior — so retrying a request without a key
  can still create duplicates. Callers that need retry-safety must set it.

## Recommended retry policy for idempotent RPCs
- MaxAttempts: 3
- InitialBackoff: 100ms, BackoffMultiplier: 2, MaxBackoff: 1s
- RetryableStatusCodes: `UNAVAILABLE`, `DEADLINE_EXCEEDED`

## Always set deadlines
Never make a gRPC call without an explicit deadline — an unresponsive
downstream service should not hang the caller indefinitely.

## Circuit breaking
For sustained failures (not just transient blips), pair retries with a
circuit breaker (e.g., via Polly) to avoid overwhelming a struggling
downstream service with repeated retries.
