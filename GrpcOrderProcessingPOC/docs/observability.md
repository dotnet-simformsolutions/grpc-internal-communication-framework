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

## Quiet mode for demo recordings

The per-call console trace dump (`Activity.TraceId`, `SpanId`, tags, etc.) is
useful for showing the tracing pattern itself, but it's a lot of text to
scroll past if you're recording a demo of the RPC behavior rather than the
tracing. **The default `launchSettings.json` profiles for both projects
(`http`/`https` on the server, `OrderService.Client` on the client) already
run in quiet mode** — so pressing F5 in Visual Studio, or running
`dotnet run` with no extra arguments, silences the trace dump automatically.

To see the full trace dump again (e.g. for a dedicated observability segment
of the recording showing a client/server `TraceId` pair correlate), either:

- In Visual Studio, pick the **"https (with tracing)"** / **"OrderService.Client
  (with tracing)"** profile from the debug target dropdown for each project
  before pressing F5, or
- From the command line:

```powershell
dotnet run --project OrderService.Server --launch-profile "https (with tracing)"
dotnet run --project OrderService.Client --launch-profile "OrderService.Client (with tracing)"
```

Both profile sets set the same `Observability__ConsoleExporter` environment
variable that the quiet-mode `false` value above also uses — editing or
adding more profiles in each project's `Properties/launchSettings.json` is
the reliable way to control this for Visual Studio debug sessions, since
plain `$env:` variables set in an external terminal do not reach a process
launched by Visual Studio's debugger.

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
