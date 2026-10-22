# Skill: gRPC Retry & Resilience Configuration

## When to use
Use when a gRPC client needs to automatically recover from transient
failures (network blips, pod restarts, deadline exceeded).

## Rules
- Only apply automatic retries to **idempotent** methods.
- Always set `MaxAttempts`, exponential backoff, and `RetryableStatusCodes`.
- Never retry on `InvalidArgument`, `PermissionDenied`, `AlreadyExists`, etc.
- Pair with a circuit breaker for sustained (non-transient) failures.

## Reference implementation
`GrpcClientExamples/UnaryCallExample.cs` — retry policy wired via
`ServiceConfig` on the gRPC channel.

## Checklist
- [ ] Confirm method is idempotent or uses an idempotency key
- [ ] Explicit per-call deadline set
- [ ] Logging interceptor present to observe retry attempts
- [ ] Circuit breaker added if failures are sustained, not transient
