using GrpcOrderProcessingPOC.Server.Interceptors;
using GrpcOrderProcessingPOC.Server.Services;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc(options =>
{
    // Logging is registered first so it is the outermost interceptor and
    // observes the final translated RpcException/status code produced by
    // ExceptionHandlingInterceptor, instead of the raw pre-translation
    // exception (which would make failed calls log an inaccurate status).
    options.Interceptors.Add<LoggingInterceptor>();
    // Auth runs next so unauthenticated calls are rejected before reaching
    // business logic. It is a no-op unless Auth:ApiKey is configured — see
    // ApiKeyAuthInterceptor for why this POC leaves it disabled by default.
    options.Interceptors.Add<ApiKeyAuthInterceptor>();
    options.Interceptors.Add<ExceptionHandlingInterceptor>();
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

builder.Services.AddGrpcHealthChecks()
    .AddCheck("Server", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

// Distributed tracing: exports spans to the console so the demo shows end-to-end
// request flow (ASP.NET Core request -> gRPC method) without standing up a real
// backend such as Jaeger or an OTLP collector. Swap AddConsoleExporter() for
// AddOtlpExporter() to ship spans to a real collector — see docs/observability.md.
// Set Observability:ConsoleExporter=false (or env var Observability__ConsoleExporter=false)
// to silence the per-call trace dump, e.g. for a clean demo recording.
var enableConsoleTracing = builder.Configuration.GetValue("Observability:ConsoleExporter", defaultValue: true);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(serviceName: "OrderService.Server"))
    .WithTracing(tracing =>
    {
        tracing.AddAspNetCoreInstrumentation();
        if (enableConsoleTracing)
        {
            tracing.AddConsoleExporter();
        }
    });

builder.Services.AddSingleton<IOrderIdempotencyStore, InMemoryOrderIdempotencyStore>();
builder.Services.AddSingleton<IInventoryStore, InMemoryInventoryStore>();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddGrpcReflection();
}

var app = builder.Build();

app.MapGrpcService<OrderGrpcService>();
app.MapGrpcService<InventoryGrpcService>();
app.MapGrpcHealthChecksService();

if (app.Environment.IsDevelopment())
{
    app.MapGrpcReflectionService();
}

app.MapGet("/", () => "gRPC Order Processing POC server. Use a gRPC client to connect.");

app.Run();