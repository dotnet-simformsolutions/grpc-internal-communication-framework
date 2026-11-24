using Grpc.Core;
using Grpc.Net.Client;
using GrpcOrderProcessingPOC.Inventory.V1;

namespace GrpcOrderProcessingPOC.Client.GrpcClientExamples;

/// <summary>
/// Demonstrates: attaching a credential as request metadata so a server-side
/// auth interceptor can validate it (see
/// OrderService.Server/Interceptors/ApiKeyAuthInterceptor.cs). This call
/// always sends the header; the server only rejects it if the team has
/// opted in by setting the Auth:ApiKey configuration value, so this example
/// succeeds against the default (auth-disabled) server out of the box.
/// </summary>
public static class AuthenticatedCallExample
{
    public static async Task RunAsync(string serverAddress)
    {
        using var channel = GrpcChannel.ForAddress(serverAddress);
        var client = new InventoryService.InventoryServiceClient(channel);

        // In a real deployment this would come from configuration/a secret
        // store, never a literal in source. It is a placeholder here because
        // the reference server has no Auth:ApiKey configured by default.
        var headers = new Metadata
        {
            { ApiKeyHeaderName, Environment.GetEnvironmentVariable("GRPC_ORDER_API_KEY") ?? "demo-key" }
        };

        var response = await client.CheckStockAsync(
            new CheckStockRequest { Sku = "SKU-001", Quantity = 1 },
            headers: headers,
            deadline: DateTime.UtcNow.AddSeconds(5));

        Console.WriteLine($"Authenticated call succeeded. InStock={response.InStock}");
    }

    // Keep in sync with ApiKeyAuthInterceptor.ApiKeyHeader; duplicated here
    // because client and server are intentionally separate assemblies/processes.
    private const string ApiKeyHeaderName = "x-api-key";
}
