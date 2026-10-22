using Grpc.Core;
using GrpcOrderProcessingPOC.Inventory.V1;

namespace GrpcOrderProcessingPOC.Server.Services;

public class InventoryGrpcService : InventoryService.InventoryServiceBase
{
    private static readonly Dictionary<string, int> _stock = new()
    {
        ["SKU-001"] = 50,
        ["SKU-002"] = 5
    };

    public override Task<CheckStockResponse> CheckStock(
        CheckStockRequest request, ServerCallContext context)
    {
        _stock.TryGetValue(request.Sku, out var available);

        return Task.FromResult(new CheckStockResponse
        {
            InStock = available >= request.Quantity,
            AvailableQuantity = available
        });
    }

    public override async Task ReserveStock(
        IAsyncStreamReader<ReserveStockRequest> requestStream,
        IServerStreamWriter<ReserveStockResponse> responseStream,
        ServerCallContext context)
    {
        await foreach (var req in requestStream.ReadAllAsync())
        {
            _stock.TryGetValue(req.Sku, out var available);
            var reserved = Math.Min(available, req.RequestedQuantity);
            _stock[req.Sku] = available - reserved;

            await responseStream.WriteAsync(new ReserveStockResponse
            {
                Sku = req.Sku,
                ReservedQuantity = reserved,
                FullyReserved = reserved == req.RequestedQuantity
            });
        }
    }
}