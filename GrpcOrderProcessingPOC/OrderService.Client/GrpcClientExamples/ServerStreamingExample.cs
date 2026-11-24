using Grpc.Core;
using Grpc.Net.Client;
using GrpcOrderProcessingPOC.Order.V1;

namespace GrpcOrderProcessingPOC.Client.GrpcClientExamples;

/// <summary>
/// Demonstrates: server streaming — subscribe to a sequence of updates
/// from a single request (e.g., order status changes).
/// </summary>
public static class ServerStreamingExample
{
    public static async Task RunAsync(string serverAddress, string orderId)
    {
        using var channel = GrpcChannel.ForAddress(serverAddress);
        var client = new OrderService.OrderServiceClient(channel);

        using var call = client.StreamOrderStatus(
            new StreamOrderStatusRequest { OrderId = orderId },
            deadline: DateTime.UtcNow.AddSeconds(10));

        await foreach (var update in call.ResponseStream.ReadAllAsync())
        {
            Console.WriteLine($"[{update.OrderId}] {update.Status}: {update.Message}");
        }
    }
}