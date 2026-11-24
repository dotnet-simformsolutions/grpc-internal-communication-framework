# gRPC Order Processing — Reference POC

> **New to gRPC? Start here.** This repo is a reference implementation for
> internal gRPC adoption — it is not a production service. It demonstrates
> every major gRPC pattern (unary, streaming, interceptors, retries,
> versioning) so any team can copy working examples instead of starting
> from scratch.

## Table of Contents

1. [Project Overview](#project-overview)
2. [Introduction to gRPC](#introduction-to-grpc)
3. [Objectives and Scope of the POC](#objectives-and-scope-of-the-poc)
4. [Why gRPC? – Benefits and Use Cases](#why-grpc--benefits-and-use-cases)
5. [gRPC Architecture and Core Components](#grpc-architecture-and-core-components)
6. [How gRPC Works – End-to-End Communication Flow](#how-grpc-works--end-to-end-communication-flow)
7. [Understanding Protocol Buffers (Protobuf)](#understanding-protocol-buffers-protobuf)
8. [Understanding .proto Files and Service Definitions](#understanding-proto-files-and-service-definitions)
9. [Types of gRPC Communication](#types-of-grpc-communication)
10. [gRPC vs REST API – Comparison](#grpc-vs-rest-api--comparison)
11. [HTTP/2 Communication Protocol](#http2-communication-protocol)
12. [Serialization and Deserialization](#serialization-and-deserialization)
13. [Project Architecture and Folder Structure](#project-architecture-and-folder-structure)
14. [Technology Stack and Dependencies](#technology-stack-and-dependencies)
15. [Implementation Details](#implementation-details)
16. [Client and Server Configuration](#client-and-server-configuration)
17. [Error Handling and Status Codes](#error-handling-and-status-codes)
18. [Authentication and Security](#authentication-and-security)
19. [Advantages and Disadvantages](#advantages-and-disadvantages)
20. [Limitations and Challenges](#limitations-and-challenges)

## Project Overview

This repository (`GrpcOrderProcessingPOC`) is a small order-processing
domain modeled with gRPC to demonstrate the full set of patterns a team
would need when adopting gRPC internally. It contains:

- **`OrderService.Server`** — an ASP.NET Core gRPC server exposing
  `OrderService` (order creation/streaming) and `InventoryService`
  (stock checks/reservations).
- **`OrderService.Client`** — a console client exercising unary,
  client-streaming, and bidirectional-streaming calls against the server.
- **`Protos/`** — the `.proto` contracts shared by both projects.
- **`docs/`** and **`.ai/`** — supporting guides for patterns, versioning,
  retries, and AI-assistant context.

## Introduction to gRPC

gRPC (gRPC Remote Procedure Calls) is a contract-first, high-performance
RPC framework originally developed by Google. Instead of hand-rolling REST
endpoints and JSON DTOs, you define services and messages once in a
`.proto` file, and gRPC's tooling generates strongly-typed client and
server code in the target language (C# in this repo). It runs on top of
HTTP/2 and uses Protocol Buffers as its default serialization format.

## Objectives and Scope of the POC

- Demonstrate all four gRPC call shapes (unary, server streaming, client
  streaming, bidirectional streaming) with working, runnable code.
- Show cross-cutting concerns done correctly: centralized exception
  handling, logging interceptors, health checks, and reflection.
- Provide a reference for contract design (`Protos/*.proto`) and
  versioning rules for evolving those contracts safely.
- Document retry/resilience guidance for calling gRPC services reliably.
- **Out of scope:** this is **not** a production-ready service — there is
  no persistence layer, no authentication/authorization implementation,
  and no deployment pipeline. It exists purely to teach and showcase
  patterns that other teams can copy.

## Why gRPC? – Benefits and Use Cases

- **Strong contracts** — the `.proto` file is the single source of truth;
  client and server can never drift on field names/types since both are
  generated from the same definition.
- **Performance** — compact binary serialization (Protobuf) and
  multiplexed HTTP/2 connections outperform text-based JSON/REST for
  high-throughput, low-latency service-to-service communication.
- **Native streaming** — server, client, and bidirectional streaming are
  first-class, unlike REST which typically needs WebSockets/SSE bolted on.
- **Polyglot code generation** — the same `.proto` can generate clients
  and servers in many languages, useful in multi-language microservice
  environments.
- **Typical use cases**: internal service-to-service (east-west) traffic,
  real-time status/telemetry streaming, bulk data ingestion, and
  low-latency microservice meshes.

## gRPC Architecture and Core Components

| Component | Role |
|---|---|
| `.proto` file | Defines messages and services — the contract |
| Protobuf compiler (`protoc` / `Grpc.Tools`) | Generates client stubs and server base classes |
| Generated stub (client) | Strongly-typed proxy used to call remote methods as if local |
| Generated service base (server) | Abstract class the service implementation overrides |
| Channel | Long-lived HTTP/2 connection between client and server |
| Interceptor | Middleware wrapping every call (logging, exception translation, auth) |
| HTTP/2 transport | Underlying protocol providing multiplexing and streaming |

In this repo: `Protos/order.proto`, `Protos/inventory.proto`, and
`Protos/common.proto` define the contracts; `OrderService.Server/Services/`
contains the generated-service implementations; `OrderService.Client/GrpcClientExamples/`
contains the client-side stub usage; and
`OrderService.Server/Interceptors/` contains the server interceptors.

## How gRPC Works – End-to-End Communication Flow

1. The `.proto` contract is compiled into generated C# code for both the
   server (`GrpcServices="Server"`) and client (`GrpcServices="Client"`)
   projects, via the `<Protobuf>` MSBuild items in each `.csproj`.
2. The client creates a `GrpcChannel` pointed at the server address
   (e.g. `https://localhost:7064`) and constructs a generated client
   (e.g. `OrderService.OrderServiceClient`) from it.
3. The client invokes a method on the stub as if it were a local method
   call; under the hood this serializes the request message to Protobuf
   and sends it as an HTTP/2 request.
4. The server's ASP.NET Core gRPC endpoint routes the request through the
   registered interceptor pipeline (`LoggingInterceptor` →
   `ExceptionHandlingInterceptor` → service method), deserializes the
   request, and invokes the actual service implementation.
5. The response (or stream of responses) is serialized back to Protobuf
   and returned to the client over the same HTTP/2 connection, where the
   stub deserializes it into a strongly-typed response object.

## Understanding Protocol Buffers (Protobuf)

Protocol Buffers are a language-neutral, binary serialization format. Each
field in a message is assigned a unique number (e.g. `string customer_id = 1;`)
that is used on the wire instead of field names, making messages compact
and fast to parse. Protobuf also enforces a schema, which — combined with
careful field-numbering rules — allows contracts to evolve without
breaking existing clients (see `docs/versioning-guide.md`).

## Understanding .proto Files and Service Definitions

The `Protos/` folder is the source of truth for all contracts:

- `common.proto` — shared messages (`Money`, `Address`) reused across services.
- `order.proto` — defines `OrderService` with `CreateOrder` (unary),
  `StreamOrderStatus` (server streaming), and `UploadOrderItems` (client
  streaming), plus the request/response/enum messages they use.
- `inventory.proto` — defines `InventoryService`, including the
  bidirectional-streaming `ReserveStock` method.

Example from `Protos/order.proto`:

```protobuf
service OrderService {
  rpc CreateOrder (CreateOrderRequest) returns (CreateOrderResponse);
  rpc StreamOrderStatus (StreamOrderStatusRequest) returns (stream OrderStatusUpdate);
  rpc UploadOrderItems (stream OrderItem) returns (UploadOrderItemsResponse);
}
```

Each project references the same `.proto` files via `<Protobuf>` items in
its `.csproj`, with `GrpcServices` set to `Server` or `Client` to control
which side of the stub is generated. See `.ai/skills/grpc-proto-design.md`
for the rationale behind the contract structure.

## Types of gRPC Communication

| Shape | Example | Use case |
|---|---|---|
| **Unary** | request → response | Simple lookups, creates (like a normal REST call) |
| **Server streaming** | request → stream of responses | Subscribing to status updates |
| **Client streaming** | stream of requests → response | Bulk upload, aggregation |
| **Bidirectional streaming** | both sides stream concurrently | Real-time negotiation, chat-like protocols |

### Unary RPC

One request, one response — functionally similar to a typical REST call.
Example: `InventoryService.CheckStock` and `OrderService.CreateOrder`.
See `OrderService.Server/Services/InventoryGrpcService.cs` (`CheckStock`)
and `OrderService.Client/GrpcClientExamples/UnaryCallExample.cs`.

### Server Streaming

Client sends one request; server returns a stream of responses over the
same connection. Example: `OrderService.StreamOrderStatus`, implemented in
`OrderService.Server/Services/OrderGrpcService.cs` and called from
`OrderService.Client/GrpcClientExamples/ServerStreamingExample.cs`.

### Client Streaming

Client sends a stream of requests; server returns a single response once
the stream completes. Example: `OrderService.UploadOrderItems`,
implemented in `OrderService.Server/Services/OrderGrpcService.cs` and
called from `OrderService.Client/GrpcClientExamples/ClientStreamingExample.cs`.

### Bidirectional Streaming

Both client and server stream messages concurrently over a single
long-lived connection. Example: `InventoryService.ReserveStock`,
implemented in `OrderService.Server/Services/InventoryGrpcService.cs` and
called from `OrderService.Client/GrpcClientExamples/BidiStreamingExample.cs`.

See `.ai/skills/grpc-streaming-rpc.md` for a deeper dive into streaming
patterns.

## gRPC vs REST API – Comparison

| Aspect | gRPC | REST (JSON/HTTP) |
|---|---|---|
| Contract | `.proto` file, strongly typed, code-generated | Usually OpenAPI/Swagger, often hand-maintained |
| Payload format | Binary Protobuf (compact) | Text-based JSON (larger, human-readable) |
| Transport | HTTP/2 (multiplexed, bidirectional) | Typically HTTP/1.1, HTTP/2 optional |
| Streaming | Native (server, client, bidi) | Requires WebSockets/SSE as an add-on |
| Browser support | Limited (needs grpc-web/proxy) | Native |
| Tooling | Generated stubs, less boilerplate | Hand-written clients or generated from OpenAPI |
| Best fit | Internal service-to-service calls, low-latency/high-throughput | Public APIs, browser clients, simple CRUD |

## HTTP/2 Communication Protocol

gRPC is built on HTTP/2, which provides:

- **Multiplexing** — many concurrent requests/streams over a single TCP
  connection, avoiding head-of-line blocking seen in HTTP/1.1.
- **Full-duplex streaming** — both client and server can send data
  concurrently on the same stream, which is what makes bidirectional
  streaming (e.g. `ReserveStock`) possible.
- **Header compression (HPACK)** and binary framing, reducing overhead
  compared to text-based HTTP/1.1 headers.
- **Long-lived connections (channels)** — a `GrpcChannel` is created once
  and reused across many RPCs instead of opening a new connection per call.

## Serialization and Deserialization

Messages are serialized to/from Protobuf's compact binary wire format using
the generated message classes (via the `Google.Protobuf` library). On the
wire, each field is written as a `(field number, wire type, value)` tuple
rather than a named key, which keeps messages small and parsing fast
compared to JSON. Serialization/deserialization is fully handled by the
generated code produced from the `.proto` files — application code never
manually encodes or decodes Protobuf bytes.

## Project Architecture and Folder Structure

| Path | Purpose |
|---|---|
| `Protos/` | Contract definitions (source of truth): `common.proto`, `order.proto`, `inventory.proto` |
| `OrderService.Server/` | Server-side implementation (ASP.NET Core gRPC host) |
| `OrderService.Server/Services/` | Generated-service implementations (`OrderGrpcService`, `InventoryGrpcService`) |
| `OrderService.Server/Interceptors/` | Server interceptors (`LoggingInterceptor`, `ExceptionHandlingInterceptor`) |
| `OrderService.Client/` | Console client exercising all RPC shapes |
| `OrderService.Client/GrpcClientExamples/` | One example class per call shape |
| `docs/` | Pattern reference, versioning, and resilience guides |
| `postman/` | Postman collection to exercise all RPCs without writing code |
| `.ai/` | Machine-readable pattern summaries for AI coding assistants |

## Technology Stack and Dependencies

- **.NET 10** (`net10.0`) for both server and client projects.
- **ASP.NET Core gRPC** (`Grpc.AspNetCore` 2.84.0) — hosts the gRPC
  services in `OrderService.Server`.
- **`Grpc.AspNetCore.HealthChecks`** — exposes a gRPC health-check service.
- **`Grpc.AspNetCore.Server.Reflection`** — enables gRPC server reflection
  in Development (used by tools like Postman/grpcurl to discover services).
- **`Grpc.Net.Client`** (2.66.0) — the gRPC client channel/stub runtime
  used by `OrderService.Client`.
- **`Google.Protobuf`** (3.28.2) — Protobuf message runtime.
- **`Grpc.Tools`** — the `protoc` build-time code generator wired up via
  `<Protobuf>` items in each `.csproj`.

## Implementation Details

- Server services (`OrderGrpcService`, `InventoryGrpcService`) inherit from
  the generated `*.Base` classes and override the RPC methods defined in
  the `.proto` contracts.
- Cross-cutting concerns are implemented as **interceptors** rather than
  duplicated in each service method:
  - `LoggingInterceptor` logs each incoming call.
  - `ExceptionHandlingInterceptor` maps exceptions to gRPC status codes
    (see [Error Handling and Status Codes](#error-handling-and-status-codes)).
- The client project contains one example class per call shape under
  `GrpcClientExamples/`, each taking the server address and demonstrating
  how to construct a channel, build a stub, and invoke the RPC.
- Both projects reference the same `.proto` files directly from `Protos/`
  (rather than duplicating or packaging them), ensuring client and server
  are always compiled from an identical contract.

## Client and Server Configuration

**Server (`OrderService.Server/Program.cs`)**:

```csharp
builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<ExceptionHandlingInterceptor>();
    options.Interceptors.Add<LoggingInterceptor>();
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

builder.Services.AddGrpcHealthChecks()
    .AddCheck("Server", () => HealthCheckResult.Healthy());

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddGrpcReflection();
}
```

- Interceptors are registered globally, so every RPC goes through logging
  and exception handling.
- `EnableDetailedErrors` is only turned on in Development, to avoid
  leaking internal exception details in other environments.
- gRPC reflection and health checks are mapped as separate endpoints
  (`MapGrpcReflectionService`, `MapGrpcHealthChecksService`) alongside the
  two gRPC services (`MapGrpcService<OrderGrpcService>()`,
  `MapGrpcService<InventoryGrpcService>()`).

**Client (`OrderService.Client/Program.cs`)**:

```csharp
const string serverAddress = "https://localhost:7064";

await UnaryCallExample.RunAsync(serverAddress);
await ClientStreamingExample.RunAsync(serverAddress);
await BidiStreamingExample.RunAsync(serverAddress);
```

- The client creates a `GrpcChannel` per example pointed at the server
  address and builds the generated stub from it.
- Per `docs/retry-resilience.md`, callers should always set an explicit
  deadline on RPCs and should only configure retries for idempotent
  operations (e.g. `CheckStock`), using retryable status codes like
  `UNAVAILABLE` and `DEADLINE_EXCEEDED` with exponential backoff.

## Error Handling and Status Codes

All unhandled exceptions are translated into gRPC status codes centrally
by `OrderService.Server/Interceptors/ExceptionHandlingInterceptor.cs`,
rather than being handled ad hoc in each service method:

```csharp
catch (ArgumentException ex)
{
    throw new RpcException(new Status(StatusCode.InvalidArgument, ex.Message));
}
catch (KeyNotFoundException ex)
{
    throw new RpcException(new Status(StatusCode.NotFound, ex.Message));
}
catch (RpcException)
{
    throw; // already a proper gRPC status — pass through
}
catch (Exception ex)
{
    _logger.LogError(ex, "Unhandled exception in {Method}", context.Method);
    throw new RpcException(new Status(StatusCode.Internal, "An internal error occurred."));
}
```

- `ArgumentException` → `INVALID_ARGUMENT`
- `KeyNotFoundException` → `NOT_FOUND`
- Any other unexpected exception → `INTERNAL`, with the real exception
  logged server-side but not leaked to the client.
- Clients should treat `UNAVAILABLE`/`DEADLINE_EXCEEDED` as retryable
  (see `docs/retry-resilience.md`) and all other status codes as
  terminal failures.

## Authentication and Security

This POC does **not** implement authentication/authorization or transport
hardening — it focuses purely on demonstrating RPC patterns, and the
client connects over plain HTTPS/TLS using ASP.NET Core's development
certificate. For a production gRPC service, the recommended additions
(not present in this repo) would be:

- **Transport security** — TLS is required for gRPC in production;
  Kestrel's default HTTPS endpoint already provides this in development.
- **Call credentials** — attach bearer tokens (e.g. JWT via
  `Microsoft.AspNetCore.Authentication.JwtBearer`) or API keys as gRPC
  metadata, validated with an authentication/authorization interceptor
  similar in structure to `ExceptionHandlingInterceptor`.
- **mTLS** for service-to-service trust in a mesh/internal network.
- **`[Authorize]`** attributes on gRPC service classes/methods, same as
  any other ASP.NET Core endpoint.

## Advantages and Disadvantages

**Advantages**

- Compact, fast binary serialization and HTTP/2 multiplexing improve
  throughput and latency versus JSON/REST.
- Strongly-typed, generated client/server code eliminates a class of
  integration bugs (mismatched field names/types).
- First-class support for all four streaming shapes.
- Centralized cross-cutting concerns via interceptors (logging, error
  mapping, auth) keep service implementations clean.

**Disadvantages**

- Binary payloads are not human-readable, making ad hoc debugging harder
  than with JSON (mitigated here via gRPC reflection + Postman/grpcurl).
- Native browser support is limited — public/browser-facing APIs
  typically still need REST or a grpc-web proxy.
- Requires a build step (protoc code generation) and tooling awareness
  that teams used to plain REST may need to learn.

## Limitations and Challenges

- No browser-native support without an additional proxy layer (grpc-web).
- Contract changes must follow Protobuf's field-numbering rules to remain
  backward compatible (see `docs/versioning-guide.md`); breaking this
  silently corrupts data for existing clients.
- This POC omits authentication, persistence, and deployment concerns —
  teams adopting these patterns will need to add those layers themselves.
- Debugging and tooling (proxies, load balancers, API gateways) for gRPC
  are less ubiquitous than for REST/JSON, though this gap continues to
  close.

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

## What to look at next (pattern reference)

Once you're comfortable with the basics, see
[`docs/patterns-reference.md`](docs/patterns-reference.md) for a full table
of patterns (streaming, retries, interceptors, versioning) with pointers to
working code for each.

## AI assistant context

See [`CLAUDE.md`](CLAUDE.md) and `.ai/skills/*.md` for machine-readable
summaries of each pattern, intended for use by Copilot/Claude when extending
this POC.
