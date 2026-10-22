# Skill: gRPC Interceptors for Cross-Cutting Concerns

## When to use
Use whenever logic needs to apply to all (or many) RPCs: logging, error
translation, auth, metrics. Never duplicate this logic inside individual
service methods.

## Pattern
Implement `Interceptor` and override `UnaryServerHandler` (or the streaming
equivalents). Register via `AddGrpc(options => options.Interceptors.Add<T>())`.

## Reference implementation
- `Interceptors/LoggingInterceptor.cs`
- `Interceptors/ExceptionHandlingInterceptor.cs`
- Registered in `Program.cs`

## Checklist
- [ ] Interceptor registered globally in `Program.cs`, not per-service
- [ ] Exceptions translated to meaningful `StatusCode`s, not left as `Internal`
- [ ] Logging includes method name, duration, and resulting status
