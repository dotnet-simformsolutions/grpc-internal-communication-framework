# Retry & Resilience Guide

## Rule of thumb
Only retry **idempotent** operations. `CheckStock` (read-only) is safe.
`CreateOrder` is NOT safe to retry blindly — duplicate orders could be created
unless an idempotency key is used.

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
