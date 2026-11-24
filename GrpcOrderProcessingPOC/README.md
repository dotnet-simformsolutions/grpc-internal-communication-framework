# gRPC Order Processing POC

A small proof-of-concept demonstrating the four gRPC call shapes (unary,
server-streaming, client-streaming, and bidirectional streaming) in an
ASP.NET Core / .NET 10 server with a console client, plus cross-cutting
interceptors for logging, error-status translation, and opt-in API-key
authentication, and OpenTelemetry-based distributed tracing/observability
across the server and client.

## Projects

- `OrderService.Server` — Kestrel/ASP.NET Core gRPC host exposing
  `OrderService` (orders) and `InventoryService` (stock).
- `OrderService.Client` — console app that calls the server using each of
  the four RPC shapes.
- `OrderService.Tests` — xUnit tests covering request validation, the
  money-total calculation, and concurrent stock reservation.
- `Protos/` — shared `.proto` contracts (`common`, `order`, `inventory`).

## Running locally

```powershell
# Terminal 1 — start the server (binds the HTTPS dev profile)
dotnet run --project OrderService.Server --launch-profile https

# Terminal 2 — run the client against the server
dotnet run --project OrderService.Client
```

If this is the first time running an ASP.NET Core HTTPS endpoint on this
machine, trust the local dev certificate first:

```powershell
dotnet dev-certs https --trust
```

### Recording a demo / reducing console noise

The OpenTelemetry console exporter can print a verbose trace block for every
RPC call (see [`docs/observability.md`](docs/observability.md)). The default
launch profiles used above (`https` / `OrderService.Client`, which is what
F5 in Visual Studio and plain `dotnet run` both use) already silence this
trace dump, so the commands above give you clean output out of the box. To
turn the trace dump back on, pick the **"...(with tracing)"** profile for
each project (Visual Studio debug target dropdown, or
`--launch-profile "https (with tracing)"` /
`--launch-profile "OrderService.Client (with tracing)"` on the command
line) — see `docs/observability.md` for details.

## Scope and security model

**This is a local demonstration project, not a production service.** By
design, and consistent with that scope:

- There is **no authentication or authorization enforced by default** on
  any RPC — every method is reachable by any client that can open an
  HTTP/2 connection to the configured endpoint. An opt-in reference
  pattern for API-key authentication exists (`ApiKeyAuthInterceptor`) but
  stays disabled until a team configures `Auth:ApiKey` — see
  [`.ai/skills/grpc-auth-interceptor.md`](.ai/skills/grpc-auth-interceptor.md).
- There is **no persistent storage** — orders and stock live in memory for
  the lifetime of the server process.
- gRPC reflection and detailed error messages are enabled only when
  `ASPNETCORE_ENVIRONMENT=Development` (the default for the launch
  profiles in this repo).

Do not bind this server to a non-loopback address or expose it through a
reverse proxy/load balancer without first enabling real authentication
(the shared-key interceptor here is a pattern to copy, not a production
credential store — swap in JWT bearer or mTLS), authorization checks,
request-size/rate limits, and a persistent, concurrency-safe data store.

## Tests

```powershell
dotnet test OrderService.Tests
```

## Documentation

This README covers the quickstart. For pattern-specific detail, see:

- [`docs/patterns-reference.md`](docs/patterns-reference.md) — lookup table
  mapping every gRPC pattern (unary, streaming, interceptors, retries,
  versioning) to its working code.
- [`docs/versioning-guide.md`](docs/versioning-guide.md) — safe vs. breaking
  proto changes and the v1 -> v2 migration process.
- [`docs/retry-resilience.md`](docs/retry-resilience.md) — retry policy and
  idempotency guidance.
- [`docs/observability.md`](docs/observability.md) — distributed tracing
  setup (OpenTelemetry) and how to read it.
- [`CLAUDE.md`](CLAUDE.md) — project context and conventions for AI coding
  assistants (Copilot/Claude) extending this POC.
