# Skill: Authentication as a gRPC Interceptor

## When to use
Use whenever an RPC needs to reject unauthenticated callers. Never check
credentials inside individual service methods — that duplicates logic and
is easy to forget on a new method. Authentication is a cross-cutting
concern and belongs in the interceptor pipeline alongside logging and error
translation (see `.ai/skills/grpc-interceptors.md`).

## Pattern
Implement `Interceptor` and override all four handler shapes (unary,
client-streaming, server-streaming, duplex) so every RPC type is covered —
overriding only `UnaryServerHandler` silently leaves streaming methods
unauthenticated. Read the expected credential from `IConfiguration` so the
interceptor can be disabled (no-op) when unconfigured, and register it
between the logging interceptor (outermost) and the exception-handling
interceptor (innermost) so:

- a rejected call is still logged with its real `Unauthenticated` status by
  `LoggingInterceptor`, and
- the `RpcException` thrown for a rejected call passes through
  `ExceptionHandlingInterceptor` unchanged (it already has a pass-through
  case for `RpcException`), instead of being remapped to `Internal`.

```csharp
options.Interceptors.Add<LoggingInterceptor>();
options.Interceptors.Add<ApiKeyAuthInterceptor>(); // runs before business logic
options.Interceptors.Add<ExceptionHandlingInterceptor>();
```

On the client, send the credential as request metadata (a gRPC header), not
as part of the request message body:

```csharp
var headers = new Metadata { { ApiKeyAuthInterceptor.ApiKeyHeader, apiKey } };
var response = await client.CheckStockAsync(request, headers, deadline: ...);
```

## Reference implementation
- `OrderService.Server/Interceptors/ApiKeyAuthInterceptor.cs` — server-side
  shared-key check, disabled unless `Auth:ApiKey` configuration is set.
- `OrderService.Server/appsettings.json` — `Auth:ApiKey` configuration key
  (empty by default — see README "Scope and security model").
- `OrderService.Client/GrpcClientExamples/AuthenticatedCallExample.cs` —
  client sending the `x-api-key` metadata header.
- Registered in `OrderService.Server/Program.cs`.

## Checklist
- [ ] Interceptor overrides all four handler shapes, not just unary
- [ ] Credential comes from request metadata/headers, never the request body
- [ ] Registered before business-logic-sensitive interceptors, after logging
- [ ] A missing/invalid credential throws `RpcException(StatusCode.Unauthenticated, ...)`
- [ ] For production: replace the shared-key comparison with a real identity
  provider (e.g. JWT bearer validation) and use constant-time comparison for
  any remaining secret checks
