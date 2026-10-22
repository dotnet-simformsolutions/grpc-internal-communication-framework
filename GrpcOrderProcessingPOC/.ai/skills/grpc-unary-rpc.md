# Skill: Unary RPC Implementation

## When to use
Use for simple request/response operations, e.g., lookups or single-entity
creates (`CheckStock`, `CreateOrder`).

## Server pattern
Override the generated base class method; return a `Task<TResponse>`.
Throw `RpcException` with an appropriate `StatusCode` for expected failures.

## Client pattern
Always set an explicit deadline. Apply a retry policy only if the method is
idempotent (see `.ai/skills/grpc-retry-resilience.md`).

## Reference implementation
- Server: `Services/InventoryGrpcService.cs` (`CheckStock`)
- Client: `GrpcClientExamples/UnaryCallExample.cs`

## Checklist
- [ ] Deadline set on every client call
- [ ] Appropriate `StatusCode` thrown for validation/not-found errors
- [ ] Retry policy applied only if idempotent
