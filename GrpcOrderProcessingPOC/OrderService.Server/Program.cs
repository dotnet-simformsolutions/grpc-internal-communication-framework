using GrpcOrderProcessingPOC.Server.Interceptors;
using GrpcOrderProcessingPOC.Server.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc(options =>
{
    options.Interceptors.Add<ExceptionHandlingInterceptor>();
    options.Interceptors.Add<LoggingInterceptor>();
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

builder.Services.AddGrpcHealthChecks()
    .AddCheck("Server", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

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