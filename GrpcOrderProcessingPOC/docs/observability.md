# Observability Guide

## What's wired up
Both `OrderService.Server` and `OrderService.Client` register OpenTelemetry
distributed tracing so a gRPC call's spans are visible end-to-end:

- **Server** (`OrderService.Server/Program.cs`) instruments the ASP.NET Core
  gRPC host via `AddAspNetCoreInstrumentation()`.
- **Client** (`OrderService.Client/Program.cs`) instruments the gRPC channel
  via `AddGrpcClientInstrumentation()`.

Both sides currently export spans to the **console** (`AddConsoleExporter()`)
so the pattern works out of the box with no external collector — consistent
with this POC's "no production infra" scope (see root [`README.md`](../README.md)).

## Reading the output
Run the server and client as usual (see root README "Running locally"). Each
RPC call produces a span block written to each process's console, including
the operation name (e.g. `OrderService/CheckStock`), duration, and status.
Because both sides are instrumented, a single logical call produces a
client span and a server span that share the same trace ID — look for the
matching `TraceId` value in both consoles to correlate them.

## Moving beyond the console exporter
The console exporter is for local demos only — it isn't durable, searchable,
or useful for cross-service correlation in a real deployment. To adopt this
pattern in a real service, replace `AddConsoleExporter()` with an OTLP
exporter pointed at a collector:

```csharp
.AddOtlpExporter(options =>
{
	options.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"]!);
})
```

Common local/production collector targets: the
[.NET Aspire dashboard](https://learn.microsoft.com/dotnet/aspire/fundamentals/dashboard/overview)
for local development, or an OpenTelemetry Collector forwarding to your
team's existing tracing backend (Jaeger, Application Insights, etc.). Read
the collector endpoint from configuration (as above), not a hard-coded URL,
so each environment can point at its own collector.

## Extending this pattern
- **Metrics**: add `.WithMetrics(metrics => metrics.AddAspNetCoreInstrumentation()...)`
  following the same `AddOpenTelemetry()` builder shown in
  [`.ai/skills/grpc-observability.md`](../.ai/skills/grpc-observability.md).
- **Custom spans**: for logic worth tracing beyond the automatic RPC span
  (e.g. a slow in-memory lookup), wrap it with an `ActivitySource` created
  once per project and started around the code of interest.
- **Correlating with logs**: the existing `LoggingInterceptor` (see
  [`.ai/skills/grpc-interceptors.md`](../.ai/skills/grpc-interceptors.md))
  logs per-call status already; enriching those log lines with the current
  `Activity.Current?.TraceId` ties a log line back to its trace.
