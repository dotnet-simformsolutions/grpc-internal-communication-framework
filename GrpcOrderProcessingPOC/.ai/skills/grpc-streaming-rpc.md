# Skill: Streaming RPC Implementation (Server / Client / Bidi)

## When to use
- **Server streaming**: one request, many responses over time
  (e.g., subscribing to status updates).
- **Client streaming**: many requests, one aggregated response
  (e.g., bulk upload).
- **Bidirectional streaming**: both sides stream concurrently
  (e.g., real-time negotiation).

## Server pattern
- Server streaming: write to `IServerStreamWriter<TResponse>` in a loop,
  respect `context.CancellationToken`.
- Client streaming: `await foreach` over `IAsyncStreamReader<TRequest>`,
  return one aggregated response at the end.
- Bidi: read and write concurrently; don't block one stream waiting on the
  other unless the protocol explicitly requires it.

## Client pattern
- Server streaming: `await foreach (var x in call.ResponseStream.ReadAllAsync())`
- Client streaming: write all requests, `CompleteAsync()`, then `await call`
- Bidi: run read loop in a separate `Task` alongside writes.

## Reference implementation
- Server streaming: `OrderGrpcService.StreamOrderStatus` /
  `GrpcClientExamples/ServerStreamingExample.cs`
- Client streaming: `OrderGrpcService.UploadOrderItems` /
  `GrpcClientExamples/ClientStreamingExample.cs`
- Bidi: `InventoryGrpcService.ReserveStock` /
  `GrpcClientExamples/BidiStreamingExample.cs`

## Checklist
- [ ] Correct streaming type chosen for the use case
- [ ] Cancellation token respected on the server side
- [ ] Client does not deadlock waiting on its own write/read loop
