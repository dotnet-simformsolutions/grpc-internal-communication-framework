using Grpc.Core;
using GrpcOrderProcessingPOC.Common.V1;
using GrpcOrderProcessingPOC.Order.V1;
using GrpcOrderProcessingPOC.Server.Services;
using Microsoft.Extensions.Logging.Abstractions;
using OrderService.Tests.TestDoubles;

namespace OrderService.Tests;

/// <summary>
/// Regression tests for GRPC-004 (request validation) and GRPC-005
/// (Money.Nanos-aware total calculation) fixes in
/// <see cref="OrderGrpcService"/>.
/// </summary>
public class OrderGrpcServiceTests
{
    private static OrderGrpcService CreateService() =>
        new(NullLogger<OrderGrpcService>.Instance, new InMemoryOrderIdempotencyStore());

    [Fact]
    public async Task CreateOrder_EmptyCustomerId_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1 } }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateOrder(request, context));
    }

    [Fact]
    public async Task CreateOrder_NoItems_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest { CustomerId = "customer-1" };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateOrder(request, context));
    }

    [Fact]
    public async Task CreateOrder_ValidRequest_ReturnsPendingOrder()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 1 } } }
        };

        var response = await service.CreateOrder(request, context);

        Assert.False(string.IsNullOrWhiteSpace(response.OrderId));
        Assert.Equal(OrderStatus.Pending, response.Status);
    }

    [Fact]
    public async Task CreateOrder_NoIdempotencyKey_CreatesDistinctOrdersEachCall()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 1 } } }
        };

        var first = await service.CreateOrder(request, context);
        var second = await service.CreateOrder(request, context);

        Assert.NotEqual(first.OrderId, second.OrderId);
    }

    [Fact]
    public async Task CreateOrder_SameIdempotencyKeyTwice_ReturnsSameOrderWithoutDuplicating()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            IdempotencyKey = "retry-key-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 1 } } }
        };

        var first = await service.CreateOrder(request, context);
        var retried = await service.CreateOrder(request, context);

        Assert.Equal(first.OrderId, retried.OrderId);
        Assert.Equal(first.Status, retried.Status);
    }

    [Fact]
    public async Task CreateOrder_DifferentIdempotencyKeys_CreatesDistinctOrders()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requestA = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            IdempotencyKey = "key-a",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 1 } } }
        };
        var requestB = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            IdempotencyKey = "key-b",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 1 } } }
        };

        var responseA = await service.CreateOrder(requestA, context);
        var responseB = await service.CreateOrder(requestB, context);

        Assert.NotEqual(responseA.OrderId, responseB.OrderId);
    }

    [Fact]
    public async Task CreateOrder_ItemMissingUnitPrice_ThrowsArgumentException()
    {
        // POC-007 regression: CreateOrder previously validated only
        // CustomerId and Items.Count, so an item with no unit_price (or a
        // non-positive quantity) was silently accepted and only rejected
        // much later, in UploadOrderItems.
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1 } }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateOrder(request, context));
    }

    [Fact]
    public async Task CreateOrder_ItemNonPositiveQuantity_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 0, UnitPrice = new Money { CurrencyCode = "USD", Units = 1 } } }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateOrder(request, context));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(1, -1)]
    public async Task CreateOrder_NegativeUnitPrice_ThrowsArgumentException(long units, int nanos)
    {
        // ORD-001/ORD-002 regression: a negative unit_price (negative units
        // or negative nanos) must be rejected at the API boundary instead of
        // silently accepted.
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = units, Nanos = nanos } } }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateOrder(request, context));
    }

    [Fact]
    public async Task CreateOrder_UnitPriceNanosOutOfRange_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var request = new CreateOrderRequest
        {
            CustomerId = "customer-1",
            Items = { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 1, Nanos = 1_000_000_000 } } }
        };

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateOrder(request, context));
    }

    [Fact]
    public async Task UploadOrderItems_NegativeUnitPrice_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requests = new FakeAsyncStreamReader<OrderItem>(
            new[] { new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = -1 } } });

        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadOrderItems(requests, context));
    }

    [Fact]
    public async Task UploadOrderItems_MissingUnitPrice_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requests = new FakeAsyncStreamReader<OrderItem>(
            new[] { new OrderItem { Sku = "SKU-001", Quantity = 1 } });

        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadOrderItems(requests, context));
    }

    [Fact]
    public async Task UploadOrderItems_EmptyStream_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requests = new FakeAsyncStreamReader<OrderItem>(Array.Empty<OrderItem>());

        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadOrderItems(requests, context));
    }

    [Fact]
    public async Task UploadOrderItems_MixedCurrencies_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requests = new FakeAsyncStreamReader<OrderItem>(new[]
        {
            new OrderItem { Sku = "SKU-001", Quantity = 1, UnitPrice = new Money { CurrencyCode = "USD", Units = 10 } },
            new OrderItem { Sku = "SKU-002", Quantity = 1, UnitPrice = new Money { CurrencyCode = "EUR", Units = 10 } }
        });

        await Assert.ThrowsAsync<ArgumentException>(() => service.UploadOrderItems(requests, context));
    }

    [Fact]
    public async Task UploadOrderItems_FractionalPrice_IncludesNanosInTotal()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        // 9.99 * 1 == 9.99 -> Units=9, Nanos=990_000_000
        var requests = new FakeAsyncStreamReader<OrderItem>(new[]
        {
            new OrderItem
            {
                Sku = "SKU-001",
                Quantity = 1,
                UnitPrice = new Money { CurrencyCode = "USD", Units = 9, Nanos = 990_000_000 }
            }
        });

        var response = await service.UploadOrderItems(requests, context);

        Assert.Equal(1, response.ItemsReceived);
        Assert.Equal(9, response.RunningTotal.Units);
        Assert.Equal(990_000_000, response.RunningTotal.Nanos);
    }

    [Fact]
    public async Task UploadOrderItems_MultipleFractionalItems_CarriesIntoUnits()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        // 0.60 * 3 == 1.80 -> Units=1, Nanos=800_000_000 (nanos must carry into units)
        var requests = new FakeAsyncStreamReader<OrderItem>(new[]
        {
            new OrderItem
            {
                Sku = "SKU-001",
                Quantity = 3,
                UnitPrice = new Money { CurrencyCode = "USD", Units = 0, Nanos = 600_000_000 }
            }
        });

        var response = await service.UploadOrderItems(requests, context);

        Assert.Equal(1, response.RunningTotal.Units);
        Assert.Equal(800_000_000, response.RunningTotal.Nanos);
    }
}
