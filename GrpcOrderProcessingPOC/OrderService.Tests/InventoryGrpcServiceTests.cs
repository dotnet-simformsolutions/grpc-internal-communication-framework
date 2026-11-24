using Grpc.Core;
using GrpcOrderProcessingPOC.Common.V1;
using GrpcOrderProcessingPOC.Inventory.V1;
using GrpcOrderProcessingPOC.Server.Services;
using Microsoft.Extensions.Logging.Abstractions;
using OrderService.Tests.TestDoubles;

namespace OrderService.Tests;

/// <summary>
/// Regression tests for GRPC-001 (race condition fix) and the related
/// request-validation fixes added to <see cref="InventoryGrpcService"/>.
/// </summary>
public class InventoryGrpcServiceTests
{
    private static InventoryGrpcService CreateService() =>
        new(new InMemoryInventoryStore());

    [Fact]
    public async Task CheckStock_KnownSku_ReturnsAvailableQuantity()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();

        var response = await service.CheckStock(
            new CheckStockRequest { Sku = "SKU-001", Quantity = 1 }, context);

        Assert.True(response.AvailableQuantity >= 0);
    }

    [Fact]
    public async Task CheckStock_NegativeQuantity_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CheckStock(new CheckStockRequest { Sku = "SKU-001", Quantity = -1 }, context));
    }

    [Fact]
    public async Task CheckStock_UnknownSku_ThrowsKeyNotFoundException()
    {
        // ORD-003 regression: CheckStock used to silently return
        // AvailableQuantity=0/InStock=false for an unknown SKU, which is
        // indistinguishable from a known, out-of-stock SKU. It must raise
        // NOT_FOUND, matching ReserveStock's existing behavior.
        var service = CreateService();
        var context = FakeServerCallContext.Create();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.CheckStock(new CheckStockRequest { Sku = "SKU-DOES-NOT-EXIST", Quantity = 1 }, context));
    }

    [Fact]
    public async Task ReserveStock_NonPositiveQuantity_ThrowsArgumentException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requests = new FakeAsyncStreamReader<ReserveStockRequest>(
            new[] { new ReserveStockRequest { Sku = "SKU-001", RequestedQuantity = 0 } });
        var responses = new FakeServerStreamWriter<ReserveStockResponse>();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ReserveStock(requests, responses, context));
    }

    [Fact]
    public async Task ReserveStock_UnknownSku_ThrowsKeyNotFoundException()
    {
        var service = CreateService();
        var context = FakeServerCallContext.Create();
        var requests = new FakeAsyncStreamReader<ReserveStockRequest>(
            new[] { new ReserveStockRequest { Sku = "SKU-DOES-NOT-EXIST", RequestedQuantity = 1 } });
        var responses = new FakeServerStreamWriter<ReserveStockResponse>();

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            service.ReserveStock(requests, responses, context));
    }

    [Fact]
    public async Task ReserveStock_ConcurrentReservations_NeverExceedInitialStock()
    {
        // Seed a dedicated SKU for this test (via CheckStock first to confirm
        // the key exists; the service's static store starts with SKU-001=50).
        const string sku = "SKU-001";
        var service = CreateService();
        var checkContext = FakeServerCallContext.Create();
        var before = await service.CheckStock(new CheckStockRequest { Sku = sku, Quantity = 0 }, checkContext);
        var initialStock = before.AvailableQuantity;

        const int concurrentStreams = 20;
        const int requestedPerStream = 10; // total demand = 200, far exceeding initial stock

        var tasks = Enumerable.Range(0, concurrentStreams).Select(async _ =>
        {
            var context = FakeServerCallContext.Create();
            var requests = new FakeAsyncStreamReader<ReserveStockRequest>(
                new[] { new ReserveStockRequest { Sku = sku, RequestedQuantity = requestedPerStream } });
            var responses = new FakeServerStreamWriter<ReserveStockResponse>();

            await service.ReserveStock(requests, responses, context);
            return responses.Written.Sum(r => r.ReservedQuantity);
        });

        var reservedAmounts = await Task.WhenAll(tasks);
        var totalReserved = reservedAmounts.Sum();

        var after = await service.CheckStock(new CheckStockRequest { Sku = sku, Quantity = 0 }, FakeServerCallContext.Create());

        Assert.True(totalReserved <= initialStock,
            $"Oversold: reserved {totalReserved} but only {initialStock} were available.");
        Assert.Equal(initialStock - totalReserved, after.AvailableQuantity);
    }

    [Fact]
    public async Task ReserveStock_TwoIndependentServiceInstances_DoNotShareState()
    {
        // POC-008 regression: each InventoryGrpcService used to read/write a
        // static field, so independently constructed instances (e.g. one per
        // test) secretly shared stock. Two services backed by two distinct
        // IInventoryStore instances must not observe each other's mutations.
        var serviceA = CreateService();
        var serviceB = CreateService();

        var before = await serviceA.CheckStock(new CheckStockRequest { Sku = "SKU-001", Quantity = 0 }, FakeServerCallContext.Create());

        var requests = new FakeAsyncStreamReader<ReserveStockRequest>(
            new[] { new ReserveStockRequest { Sku = "SKU-001", RequestedQuantity = before.AvailableQuantity } });
        var responses = new FakeServerStreamWriter<ReserveStockResponse>();
        await serviceA.ReserveStock(requests, responses, FakeServerCallContext.Create());

        var afterA = await serviceA.CheckStock(new CheckStockRequest { Sku = "SKU-001", Quantity = 0 }, FakeServerCallContext.Create());
        Assert.Equal(0, afterA.AvailableQuantity);

        var afterB = await serviceB.CheckStock(new CheckStockRequest { Sku = "SKU-001", Quantity = 0 }, FakeServerCallContext.Create());
        Assert.Equal(before.AvailableQuantity, afterB.AvailableQuantity);
    }

    [Fact]
    public async Task ReserveStock_SharedStoreInstance_IsVisibleAcrossServiceInstances()
    {
        // Mirrors Program.cs's AddSingleton<IInventoryStore, ...> wiring: two
        // InventoryGrpcService instances backed by the SAME store instance
        // must still correctly share state, as they do today in the running host.
        var sharedStore = new InMemoryInventoryStore();
        var serviceA = new InventoryGrpcService(sharedStore);
        var serviceB = new InventoryGrpcService(sharedStore);

        var before = await serviceA.CheckStock(new CheckStockRequest { Sku = "SKU-001", Quantity = 0 }, FakeServerCallContext.Create());

        var requests = new FakeAsyncStreamReader<ReserveStockRequest>(
            new[] { new ReserveStockRequest { Sku = "SKU-001", RequestedQuantity = before.AvailableQuantity } });
        var responses = new FakeServerStreamWriter<ReserveStockResponse>();
        await serviceA.ReserveStock(requests, responses, FakeServerCallContext.Create());

        var afterB = await serviceB.CheckStock(new CheckStockRequest { Sku = "SKU-001", Quantity = 0 }, FakeServerCallContext.Create());
        Assert.Equal(0, afterB.AvailableQuantity);
    }
}
