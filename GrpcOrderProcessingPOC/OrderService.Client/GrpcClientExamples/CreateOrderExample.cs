using Grpc.Net.Client;
using GrpcOrderProcessingPOC.Common.V1;
using GrpcOrderProcessingPOC.Order.V1;

namespace GrpcOrderProcessingPOC.Client.GrpcClientExamples;

/// <summary>
/// Demonstrates: unary call that creates a resource, using the
/// idempotency-key pattern that makes a client-side retry of CreateOrder
/// safe. Unlike CheckStock, CreateOrder is NOT naturally idempotent, so it
/// must not be retried blindly - see docs/retry-resilience.md. Here, the
/// same request (including the same idempotency_key) is sent twice to show
/// that the server returns the original order instead of creating a
/// duplicate.
/// </summary>
public static class CreateOrderExample
{
    public static async Task<string> RunAsync(string serverAddress)
    {
        using var channel = GrpcChannel.ForAddress(serverAddress);
        var client = new OrderService.OrderServiceClient(channel);

        var request = new CreateOrderRequest
        {
            CustomerId = "CUST-123",
            IdempotencyKey = Guid.NewGuid().ToString(),
            Items =
            {
                new OrderItem
                {
                    Sku = "SKU-001",
                    Quantity = 2,
                    UnitPrice = new Money { CurrencyCode = "USD", Units = 25 }
                }
            },
            ShippingAddress = new Address
            {
                Line1 = "123 Main St",
                City = "Seattle",
                State = "WA",
                PostalCode = "98101",
                CountryCode = "US"
            }
        };

        var response = await client.CreateOrderAsync(request, deadline: DateTime.UtcNow.AddSeconds(5));
        Console.WriteLine($"Created OrderId={response.OrderId}, Status={response.Status}");

        // Simulates a client-side retry after, say, a DEADLINE_EXCEEDED
        // where the caller cannot tell whether the first attempt landed.
        // Sending the *same* idempotency_key again must not create a
        // second order.
        var retryResponse = await client.CreateOrderAsync(request, deadline: DateTime.UtcNow.AddSeconds(5));
        Console.WriteLine(retryResponse.OrderId == response.OrderId
            ? $"Retry with the same idempotency_key returned the same OrderId={retryResponse.OrderId} (no duplicate order created)."
            : "WARNING: retry created a duplicate order - idempotency key was not honored.");

        return response.OrderId;
    }
}
