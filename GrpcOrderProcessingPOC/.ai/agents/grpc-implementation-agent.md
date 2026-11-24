# Agent: gRPC Implementation Assistant

## Purpose
Guide a developer or AI assistant through adding a new gRPC service/method
to a microservice, following the conventions established in this reference
POC.

## Steps this agent should follow
1. Ask for the use case (unary / server streaming / client streaming / bidi).
2. Scaffold the `.proto` contract following `.ai/skills/grpc-proto-design.md`.
3. Generate the server implementation stub, ensuring interceptors are
   already wired (see `.ai/skills/grpc-interceptors.md`). If the method
   needs authentication, wire `ApiKeyAuthInterceptor` rather than an
   inline check (see `.ai/skills/grpc-auth-interceptor.md`).
4. Generate a client usage example with an explicit deadline, and a retry
   policy only if the method is idempotent
   (see `.ai/skills/grpc-retry-resilience.md`).
5. Remind the user to update `docs/versioning-guide.md` if the contract
   changes in a way that could break existing consumers.
6. Suggest health check / reflection registration if not already present
   for the target service.
7. New RPCs are automatically traced once added to an instrumented service
   (see `.ai/skills/grpc-observability.md`) — no per-method change needed,
   but flag it if the new method is on a service not yet instrumented.

## Out of scope
- Do not compare against REST/JSON — this POC is gRPC-only by design.
- Do not introduce breaking proto changes without flagging them explicitly.
- Do not add production infrastructure (databases, auth providers, etc.) —
  keep examples self-contained and in-memory.
