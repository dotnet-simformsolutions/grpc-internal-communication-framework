using Grpc.Core;
using Grpc.Net.Client;
using Grpc.Net.Client.Configuration;
using GrpcOrderProcessingPOC.Inventory.V1;

namespace GrpcOrderProcessingPOC.Client.GrpcClientExamples;

/// <summary>
/// Demonstrates: unary call + explicit deadline + retry policy.
/// Retry is safe here because CheckStock is a read-only, idempotent call.
/// </summary>
public static class UnaryCallExample
{
    public static async Task RunAsync(string serverAddress)
    {
        var retryPolicy = new RetryPolicy
        {
            MaxAttempts = 3,
            InitialBackoff = TimeSpan.FromMilliseconds(100),
            MaxBackoff = TimeSpan.FromSeconds(1),
            BackoffMultiplier = 2,
            RetryableStatusCodes = { StatusCode.Unavailable, StatusCode.DeadlineExceeded }
        };

        var channel = GrpcChannel.ForAddress(serverAddress, new GrpcChannelOptions
        {
            ServiceConfig = new ServiceConfig
            {
                MethodConfigs = { new MethodConfig { Names = { MethodName.Default }, RetryPolicy = retryPolicy } }
            }
        });

        var client = new InventoryService.InventoryServiceClient(channel);

        var response = await client.CheckStockAsync(
            new CheckStockRequest { Sku = "SKU-001", Quantity = 10 },
            deadline: DateTime.UtcNow.AddSeconds(5));

        Console.WriteLine($"InStock={response.InStock}, Available={response.AvailableQuantity}");
    }
}