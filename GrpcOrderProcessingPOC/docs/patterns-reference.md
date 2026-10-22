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
| Retry/resilience config | [`retry-resilience.md`](retry-resilience.md) + [`.ai/skills/grpc-retry-resilience.md`](../.ai/skills/grpc-retry-resilience.md) |
| Contract evolution rules | [`versioning-guide.md`](versioning-guide.md) |

> For running the project locally, see the root [`README.md`](../README.md#running-locally).

## Postman / grpcurl

A Postman collection demonstrating all RPCs (unary, server streaming, client
streaming, bidi streaming) is available in
`postman/GrpcOrderProcessingPOC.postman_collection.json`. Postman supports
gRPC requests natively (v9+) — import the collection and point it at
`localhost:5000` (or the port shown when the server starts).

> **Keeping this in sync:** when adding a new RPC, update this Postman
> collection and this table in the same change.

## AI assistant context

See [`CLAUDE.md`](../CLAUDE.md) and `.ai/skills/*.md` for machine-readable
summaries of each pattern, intended for use by Copilot/Claude when extending
this POC. See
[`.ai/agents/grpc-implementation-agent.md`](../.ai/agents/grpc-implementation-agent.md)
for the step-by-step checklist an AI assistant should follow when adding a
new gRPC method.
