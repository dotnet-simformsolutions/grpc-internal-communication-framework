# Skill: Distributed Tracing for gRPC Calls

## When to use
Use whenever you need to see a gRPC call's actual request flow — client
call -> network -> server handler -> response — especially across the
streaming shapes where a single logical operation spans many messages.
Prefer this over scattering `Console.WriteLine`/log statements by hand: the
OpenTelemetry gRPC/ASP.NET Core instrumentation packages generate spans
automatically from the existing interceptor pipeline, with no per-method
code changes required.

## Pattern
Register OpenTelemetry tracing once at startup on each side, instrumenting
the transport the project already uses (ASP.NET Core on the server,
`HttpClient`-backed gRPC channel on the client). Start with the console
exporter for local demos; swap it for an OTLP exporter pointed at a real
collector (Jaeger, Aspire Dashboard, etc.) for anything beyond a demo.

**Server** (DI host — register as a hosted service via `IServiceCollection`):

```csharp
builder.Services.AddOpenTelemetry()
	.ConfigureResource(resource => resource.AddService(serviceName: "OrderService.Server"))
	.WithTracing(tracing => tracing
		.AddAspNetCoreInstrumentation()
		.AddConsoleExporter());
```

**Client** (no DI host — build and hold the `TracerProvider` manually, and
dispose it before the process exits so buffered spans are flushed):

```csharp
using var tracerProvider = Sdk.CreateTracerProviderBuilder()
	.ConfigureResource(resource => resource.AddService(serviceName: "OrderService.Client"))
	.AddGrpcClientInstrumentation()
	.AddConsoleExporter()
	.Build();
```

## Reference implementation
- `OrderService.Server/Program.cs` — `AddOpenTelemetry().WithTracing(...)`
  registration alongside the other service registrations.
- `OrderService.Client/Program.cs` — `Sdk.CreateTracerProviderBuilder()`
  built near the top of `Main`, before any RPCs are made.
- `docs/observability.md` — how to read the console span output and how to
  point this at a real collector.

## Checklist
- [ ] Server uses `AddAspNetCoreInstrumentation()`; client uses
  `AddGrpcClientInstrumentation()` — these are different packages for
  different transports, not interchangeable
- [ ] `ConfigureResource(...).AddService(serviceName: ...)` is set on both
  sides so spans are identifiable per process in a real backend
- [ ] The client's `TracerProvider` is disposed (`using var`) before the
  process exits so buffered spans are flushed
- [ ] `AddConsoleExporter()` is swapped for a real exporter (e.g.
  `AddOtlpExporter()`) before this pattern is copied into a service that
  isn't just a local demo
