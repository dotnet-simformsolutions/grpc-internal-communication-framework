using Grpc.Net.Client;
using GrpcOrderProcessingPOC.Common.V1;
using GrpcOrderProcessingPOC.Order.V1;

namespace GrpcOrderProcessingPOC.Client.GrpcClientExamples;

/// <summary>
/// Demonstrates: client streaming — upload many items, get one summary response.
/// </summary>
public static class ClientStreamingExample
{
    public static async Task RunAsync(string serverAddress)
    {
        using var channel = GrpcChannel.ForAddress(serverAddress);
        var client = new OrderService.OrderServiceClient(channel);

        using var call = client.UploadOrderItems(deadline: DateTime.UtcNow.AddSeconds(10));

        var items = new[]
        {
            new OrderItem { Sku = "SKU-001", Quantity = 2, UnitPrice = new Money { CurrencyCode = "USD", Units = 10 } },
            new OrderItem { Sku = "SKU-002", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 25 } }
        };

        foreach (var item in items)
        {
            await call.RequestStream.WriteAsync(item);
        }

        await call.RequestStream.CompleteAsync();

        var response = await call;
        Console.WriteLine($"Items received: {response.ItemsReceived}, Total: {response.RunningTotal.Units} {response.RunningTotal.CurrencyCode}");
    }
}