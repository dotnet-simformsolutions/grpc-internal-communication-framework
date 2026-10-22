# gRPC Order Processing — Reference POC

> **New to gRPC? Start here.** This repo is a reference implementation for
> internal gRPC adoption — it is not a production service. It demonstrates
> every major gRPC pattern (unary, streaming, interceptors, retries,
> versioning) so any team can copy working examples instead of starting
> from scratch.

## What is gRPC, in 60 seconds

- A contract-first RPC framework that uses **Protocol Buffers** (a compact,
  typed binary format) instead of JSON over REST.
- You define a `.proto` file once — it generates **client and server code**
  automatically (no hand-written DTOs or HTTP routing).
- Runs over **HTTP/2**, which allows multiplexed, long-lived connections and
  true bidirectional streaming — things REST/JSON can't do natively.
- Four call shapes, all defined in the same `.proto` file:

  | Shape | Example | Use case |
  |---|---|---|
  | **Unary** | request → response | Simple lookups, creates (like a normal REST call) |
  | **Server streaming** | request → stream of responses | Subscribing to status updates |
  | **Client streaming** | stream of requests → response | Bulk upload, aggregation |
  | **Bidirectional streaming** | both sides stream concurrently | Real-time negotiation, chat-like protocols |

## Prerequisites

- .NET 10 SDK
- (Optional) [Postman](https://www.postman.com/) v9+ — supports gRPC natively, lets you call RPCs with no code

## Recommended reading order (first time only)

1. **This file** — concepts (you're here)
2. `Protos/order.proto` — read top to bottom; this is the "API shape," like an OpenAPI spec but compiled
3. `.ai/skills/grpc-proto-design.md` — why the proto is structured the way it is
4. `OrderService.Server/Services/InventoryGrpcService.cs` — simplest unary RPC example
5. `OrderService.Client/GrpcClientExamples/UnaryCallExample.cs` — calling that RPC from a client
6. **Run it** (below) and watch a real request/response
7. Once unary makes sense, read `.ai/skills/grpc-streaming-rpc.md` for the streaming patterns

## Running locally

Terminal 1 (server):
```
cd OrderService.Server
dotnet run
```

Terminal 2 (client):
```
cd OrderService.Client
dotnet run
```

The client runs through unary, client-streaming, and bidi examples
automatically and prints results to the console.

> For the Postman collection and how to exercise RPCs without writing code,
> see [`docs/patterns-reference.md`](docs/patterns-reference.md#postman--grpcurl).

## Glossary

| Term | Meaning |
|---|---|
| `.proto` file | Contract defining messages + services — the source of truth for the API |
| Stub / generated code | Auto-generated client and server classes compiled from the `.proto` |
| Unary RPC | One request → one response |
| Streaming RPC | One or both sides send multiple messages over a single connection |
| Interceptor | Middleware wrapping every RPC call (logging, error translation, auth) |
| Deadline | Client-side timeout for an RPC — always set one |
| Channel | Long-lived connection to a gRPC server — create once, reuse across calls |

## Learning paths by role

| I am a... | Start here |
|---|---|
| Complete gRPC beginner | This file → run the demo → `.ai/skills/grpc-unary-rpc.md` |
| Familiar with REST, new to gRPC | `Protos/order.proto` → `.ai/skills/grpc-proto-design.md` |
| Building a new service using this as a template | `.ai/agents/grpc-implementation-agent.md` |
| Just need to call an existing RPC | `postman/` collection — no code needed |

## Repository structure

| Path | Purpose |
|---|---|
| `Protos/` | Contract definitions (source of truth) |
| `OrderService.Server/` | Server-side implementation examples |
| `OrderService.Client/` | Client-side usage examples |
| `docs/` | Pattern reference, versioning, and resilience guides |
| `postman/` | Postman collection to exercise all RPCs without writing code |
| `.ai/` | Machine-readable pattern summaries for AI coding assistants |

## What to look at next (pattern reference)

Once you're comfortable with the basics, see
[`docs/patterns-reference.md`](docs/patterns-reference.md) for a full table
of patterns (streaming, retries, interceptors, versioning) with pointers to
working code for each.

## AI assistant context

See [`CLAUDE.md`](CLAUDE.md) and `.ai/skills/*.md` for machine-readable
summaries of each pattern, intended for use by Copilot/Claude when extending
this POC.
