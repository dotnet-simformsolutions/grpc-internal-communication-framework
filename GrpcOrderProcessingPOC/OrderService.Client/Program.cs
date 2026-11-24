using GrpcOrderProcessingPOC.Client.GrpcClientExamples;
using OpenTelemetry;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

// Distributed tracing: exports spans to the console so the demo shows each gRPC
// call as a client span, matching the server-side setup in OrderService.Server's
// Program.cs. Swap AddConsoleExporter() for AddOtlpExporter() to ship spans to a
// real collector — see docs/observability.md. Disposed at the end of Main so
// buffered spans are flushed before the process exits.
// Set env var Observability__ConsoleExporter=false to silence the per-call trace
// dump (mirrors the server-side Observability:ConsoleExporter setting), e.g. for
// a clean demo recording.
var enableConsoleTracing = !string.Equals(
    Environment.GetEnvironmentVariable("Observability__ConsoleExporter"),
    "false",
    StringComparison.OrdinalIgnoreCase);

var tracerProviderBuilder = Sdk.CreateTracerProviderBuilder()
    .ConfigureResource(resource => resource.AddService(serviceName: "OrderService.Client"))
    .AddGrpcClientInstrumentation();

if (enableConsoleTracing)
{
    tracerProviderBuilder.AddConsoleExporter();
}

using var tracerProvider = tracerProviderBuilder.Build();

// Configurable so the client can target any running server instance:
// dotnet run -- https://my-host:7064   OR   set GRPC_ORDER_SERVER_ADDRESS
// Falls back to the default local dev Kestrel port so `dotnet run` with no
// arguments still works out of the box against OrderService.Server.
var serverAddress = args.Length > 0
    ? args[0]
    : Environment.GetEnvironmentVariable("GRPC_ORDER_SERVER_ADDRESS") ?? "https://localhost:7064";

Console.WriteLine($"Connecting to {serverAddress}");

Console.WriteLine("=== Create Order Example (idempotency key) ===");
var orderId = await CreateOrderExample.RunAsync(serverAddress);

Console.WriteLine("\n=== Unary Call Example ===");
await UnaryCallExample.RunAsync(serverAddress);

Console.WriteLine("\n=== Server Streaming Example ===");
await ServerStreamingExample.RunAsync(serverAddress, orderId);

Console.WriteLine("\n=== Client Streaming Example ===");
await ClientStreamingExample.RunAsync(serverAddress);

Console.WriteLine("\n=== Bidi Streaming Example ===");
await BidiStreamingExample.RunAsync(serverAddress);

Console.WriteLine("\n=== Authenticated Call Example (API key metadata) ===");
await AuthenticatedCallExample.RunAsync(serverAddress);

Console.WriteLine("\nDone.");