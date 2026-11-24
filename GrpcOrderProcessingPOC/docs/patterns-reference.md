# gRPC Pattern Reference

> New here? Start with the root [`README.md`](../README.md) first — this
> page assumes you already understand gRPC basics and are looking for a
> specific pattern and its working code.

This is a **reference implementation**, not a production service. It exists
so any team adopting gRPC internally has a working example of every major
pattern: unary, server streaming, client streaming, bidirectional streaming,
interceptors, retries, health checks, and reflection.

## Pattern lookup

| If you want to learn... | Look at |
|---|---|
| How to define contracts | `Protos/*.proto` + [`.ai/skills/grpc-proto-design.md`](../.ai/skills/grpc-proto-design.md) |
| Unary RPC pattern | `OrderService.Server/Services/InventoryGrpcService.cs` (`CheckStock`) + `OrderService.Client/GrpcClientExamples/UnaryCallExample.cs` + [`.ai/skills/grpc-unary-rpc.md`](../.ai/skills/grpc-unary-rpc.md) |
| Server streaming | `OrderService.Server/Services/OrderGrpcService.cs` (`StreamOrderStatus`) + `OrderService.Client/GrpcClientExamples/ServerStreamingExample.cs` |
| Client streaming | `OrderService.Server/Services/OrderGrpcService.cs` (`UploadOrderItems`) + `OrderService.Client/GrpcClientExamples/ClientStreamingExample.cs` |
| Bidi streaming | `OrderService.Server/Services/InventoryGrpcService.cs` (`ReserveStock`) + `OrderService.Client/GrpcClientExamples/BidiStreamingExample.cs` |
| Streaming patterns overview | [`.ai/skills/grpc-streaming-rpc.md`](../.ai/skills/grpc-streaming-rpc.md) |
| Cross-cutting concerns (logging, error handling) | `OrderService.Server/Interceptors/` + [`.ai/skills/grpc-interceptors.md`](../.ai/skills/grpc-interceptors.md) |
| Authentication as an interceptor (opt-in) | `OrderService.Server/Interceptors/ApiKeyAuthInterceptor.cs` + `OrderService.Client/GrpcClientExamples/AuthenticatedCallExample.cs` + [`.ai/skills/grpc-auth-interceptor.md`](../.ai/skills/grpc-auth-interceptor.md) |
| Distributed tracing / observability | `OrderService.Server/Program.cs` + `OrderService.Client/Program.cs` + [`observability.md`](observability.md) + [`.ai/skills/grpc-observability.md`](../.ai/skills/grpc-observability.md) |
| Retry/resilience config | [`retry-resilience.md`](retry-resilience.md) + [`.ai/skills/grpc-retry-resilience.md`](../.ai/skills/grpc-retry-resilience.md) |
| Contract evolution rules | [`versioning-guide.md`](versioning-guide.md) |

> For running the project locally, see the root [`README.md`](../README.md#running-locally).

## Postman / grpcurl

A Postman collection demonstrating all RPCs (unary, server streaming, client
streaming, bidi streaming) is available in
`postman/GrpcOrderProcessingPOC.postman_collection.json`. Postman supports
gRPC requests natively (v9+) — import the collection and point it at
`localhost:7064` (the `https` profile in
`OrderService.Server/Properties/launchSettings.json`, or the port shown when
the server starts).

> **Keeping this in sync:** when adding a new RPC, update this Postman
> collection and this table in the same change.

## Guardrails not demonstrated in this POC

This reference intentionally keeps the happy-path patterns front and center,
but a few production hardening concerns are **not** wired up here and teams
copying this POC should add them before going to production:

- **Message size limits** — neither the server (`MaxReceiveMessageSize` /
  `MaxSendMessageSize` on `AddGrpc()`) nor the client
  (`GrpcChannelOptions.MaxReceiveMessageSize`) configure explicit caps, so
  both sides fall back to the gRPC defaults (4 MiB receive on the server).
  Set explicit limits sized to your largest expected payload so an
  unexpectedly large request/response fails fast instead of silently
  consuming memory.
- **Rate limiting / quota** — there's no ASP.NET Core rate limiting
  middleware or per-client quota in front of the services, so a
  misbehaving or abusive caller can call any RPC (including
  `UploadOrderItems`'s unbounded client stream) without restriction. Add
  [ASP.NET Core rate limiting](https://learn.microsoft.com/aspnet/core/performance/rate-limiting)
  or an API gateway policy in front of the gRPC endpoints for a
  production deployment.
- **`shipping_address` is unvalidated** — `CreateOrderRequest.shipping_address`
  (`common.v1.Address`) is accepted and stored as-is; the server does not
  require any subfield (e.g. `line1`, `country_code`) to be present, nor
  does it validate format (e.g. postal code shape per country). Teams
  copying this pattern should add explicit required-field/format
  validation for `Address` (likely country-aware) before relying on it in
  production.

## AI assistant context

See [`CLAUDE.md`](../CLAUDE.md) and `.ai/skills/*.md` for machine-readable
summaries of each pattern, intended for use by Copilot/Claude when extending
this POC. See
[`.ai/agents/grpc-implementation-agent.md`](../.ai/agents/grpc-implementation-agent.md)
for the step-by-step checklist an AI assistant should follow when adding a
new gRPC method.
