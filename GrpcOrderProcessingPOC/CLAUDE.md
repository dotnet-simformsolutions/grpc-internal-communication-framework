# Project Context: gRPC Order Processing Reference POC

This repository is a **reference implementation** for internal gRPC adoption.
It is not a production service — it demonstrates best practices that other
teams can copy when implementing gRPC in their own microservices.

## Structure
- `Protos/` — contract definitions (source of truth)
- `OrderService.Server/` — server-side implementation examples
- `OrderService.Client/` — client-side usage examples
- `docs/` — guides on versioning, resilience, observability, and streaming
  patterns
- `postman/` — Postman collection to exercise all RPCs without writing code
- `.ai/skills/` — reusable patterns described for AI coding assistants

## Conventions
- All proto changes must be backward-compatible (see docs/versioning-guide.md)
- Every new RPC example must include: proto definition, server impl, client
  usage, and a short doc note in `docs/`
- Cross-cutting concerns (logging, auth, retries) go through interceptors,
  never duplicated inside service methods
- Only retry idempotent RPCs (see docs/retry-resilience.md)

## When asked to add a new gRPC example
Follow the pattern in `.ai/skills/grpc-unary-rpc.md` or the relevant
streaming skill file depending on the RPC type requested, then update
`.ai/agents/grpc-implementation-agent.md` checklist items as needed.

## Explicitly out of scope
- No REST/JSON comparison code — this POC is gRPC-only by design.
- No production secrets, real infra, or external dependencies — in-memory
  data only.
