using Grpc.Core;
using GrpcOrderProcessingPOC.Order.V1;

namespace GrpcOrderProcessingPOC.Server.Services;

public class OrderGrpcService : OrderService.OrderServiceBase
{
    private readonly ILogger<OrderGrpcService> _logger;

    public OrderGrpcService(ILogger<OrderGrpcService> logger) => _logger = logger;

    public override Task<CreateOrderResponse> CreateOrder(
        CreateOrderRequest request, ServerCallContext context)
    {
        var orderId = Guid.NewGuid().ToString();
        _logger.LogInformation("Created order {OrderId} for customer {CustomerId}",
            orderId, request.CustomerId);

        return Task.FromResult(new CreateOrderResponse
        {
            OrderId = orderId,
            Status = OrderStatus.Pending
        });
    }

    public override async Task StreamOrderStatus(
        StreamOrderStatusRequest request,
        IServerStreamWriter<OrderStatusUpdate> responseStream,
        ServerCallContext context)
    {
        var statuses = new[]
        {
            OrderStatus.Pending,
            OrderStatus.Confirmed,
            OrderStatus.Shipped
        };

        foreach (var status in statuses)
        {
            if (context.CancellationToken.IsCancellationRequested) break;

            await responseStream.WriteAsync(new OrderStatusUpdate
            {
                OrderId = request.OrderId,
                Status = status,
                Message = $"Order moved to {status}"
            });

            await Task.Delay(1000, context.CancellationToken);
        }
    }

    public override async Task<UploadOrderItemsResponse> UploadOrderItems(
        IAsyncStreamReader<OrderItem> requestStream, ServerCallContext context)
    {
        int count = 0;
        long totalUnits = 0;

        await foreach (var item in requestStream.ReadAllAsync())
        {
            count++;
            totalUnits += item.UnitPrice.Units * item.Quantity;
        }

        return new UploadOrderItemsResponse
        {
            ItemsReceived = count,
            RunningTotal = new Common.V1.Money { CurrencyCode = "USD", Units = totalUnits }
        };
    }
}