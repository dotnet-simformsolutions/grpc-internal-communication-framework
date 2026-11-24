using Grpc.Core;
using GrpcOrderProcessingPOC.Order.V1;

namespace GrpcOrderProcessingPOC.Server.Services;

public class OrderGrpcService : OrderService.OrderServiceBase
{
    private readonly ILogger<OrderGrpcService> _logger;
    private readonly IOrderIdempotencyStore _idempotencyStore;

    public OrderGrpcService(ILogger<OrderGrpcService> logger, IOrderIdempotencyStore idempotencyStore)
    {
        _logger = logger;
        _idempotencyStore = idempotencyStore;
    }

    public override Task<CreateOrderResponse> CreateOrder(
        CreateOrderRequest request, ServerCallContext context)
    {
        if (string.IsNullOrWhiteSpace(request.CustomerId))
        {
            throw new ArgumentException("customer_id is required.");
        }

        if (request.Items.Count == 0)
        {
            throw new ArgumentException("At least one item is required.");
        }

        foreach (var item in request.Items)
        {
            ValidateOrderItem(item);
        }

        // A client that supplied an idempotency_key (e.g. because it is
        // retrying after a DEADLINE_EXCEEDED/UNAVAILABLE and cannot tell
        // whether the first attempt landed) gets back the original order
        // instead of a duplicate. See docs/retry-resilience.md.
        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            return Task.FromResult(_idempotencyStore.GetOrAdd(request.IdempotencyKey, () => CreateNewOrder(request)));
        }

        return Task.FromResult(CreateNewOrder(request));
    }

    private CreateOrderResponse CreateNewOrder(CreateOrderRequest request)
    {
        var orderId = Guid.NewGuid().ToString();
        _logger.LogInformation("Created order {OrderId} for customer {CustomerId}",
            orderId, request.CustomerId);

        return new CreateOrderResponse
        {
            OrderId = orderId,
            Status = OrderStatus.Pending
        };
    }

    // Shared by CreateOrder and UploadOrderItems so both paths enforce the
    // same per-item invariants: a priced, positive-quantity line item.
    private static void ValidateOrderItem(OrderItem item)
    {
        if (item.UnitPrice is null)
        {
            throw new ArgumentException($"unit_price is required for sku '{item.Sku}'.");
        }

        if (item.Quantity <= 0)
        {
            throw new ArgumentException($"quantity must be > 0 for sku '{item.Sku}'.");
        }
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
        const int NanosPerUnit = 1_000_000_000;

        int count = 0;
        decimal total = 0m;
        string? currencyCode = null;

        await foreach (var item in requestStream.ReadAllAsync())
        {
            ValidateOrderItem(item);
            var unitPrice = item.UnitPrice!; // non-null: enforced by ValidateOrderItem above

            currencyCode ??= unitPrice.CurrencyCode;
            if (!string.Equals(unitPrice.CurrencyCode, currencyCode, StringComparison.Ordinal))
            {
                throw new ArgumentException("All items must use the same currency_code.");
            }

            // Combine units + nanos into a single decimal amount so fractional
            // prices (e.g. 9.99) are not silently truncated by integer-only math.
            var unitPriceAmount = unitPrice.Units + (unitPrice.Nanos / (decimal)NanosPerUnit);
            total += unitPriceAmount * item.Quantity;
            count++;
        }

        if (count == 0)
        {
            throw new ArgumentException("At least one item is required.");
        }

        var totalUnits = (long)decimal.Truncate(total);
        var totalNanos = (int)((total - totalUnits) * NanosPerUnit);

        return new UploadOrderItemsResponse
        {
            ItemsReceived = count,
            RunningTotal = new Common.V1.Money
            {
                CurrencyCode = currencyCode ?? "USD",
                Units = totalUnits,
                Nanos = totalNanos
            }
        };
    }
}