using Grpc.Core;
using Grpc.Net.Client;
using GrpcOrderProcessingPOC.Inventory.V1;

namespace GrpcOrderProcessingPOC.Client.GrpcClientExamples;

/// <summary>
/// Demonstrates: bidirectional streaming — client sends reservation requests
/// while concurrently reading server responses (negotiation pattern).
/// </summary>
public static class BidiStreamingExample
{
    public static async Task RunAsync(string serverAddress)
    {
        using var channel = GrpcChannel.ForAddress(serverAddress);
        var client = new InventoryService.InventoryServiceClient(channel);

        using var call = client.ReserveStock(deadline: DateTime.UtcNow.AddSeconds(10));

        var readTask = Task.Run(async () =>
        {
            await foreach (var response in call.ResponseStream.ReadAllAsync())
            {
                Console.WriteLine($"Reserved {response.ReservedQuantity} of {response.Sku} (full={response.FullyReserved})");
            }
        });

        await call.RequestStream.WriteAsync(new ReserveStockRequest { Sku = "SKU-001", RequestedQuantity = 10 });
        await call.RequestStream.WriteAsync(new ReserveStockRequest { Sku = "SKU-002", RequestedQuantity = 10 });
        await call.RequestStream.CompleteAsync();

        await readTask;
    }
}