using Grpc.Core;
using GrpcOrderProcessingPOC.Inventory.V1;

namespace GrpcOrderProcessingPOC.Server.Services;

public class InventoryGrpcService : InventoryService.InventoryServiceBase
{
    private readonly IInventoryStore _store;

    public InventoryGrpcService(IInventoryStore store)
    {
        _store = store;
    }

    public override Task<CheckStockResponse> CheckStock(
        CheckStockRequest request, ServerCallContext context)
    {
        if (request.Quantity < 0)
        {
            throw new ArgumentException("quantity must be >= 0.");
        }

        // Matches ReserveStock's error semantics: an unknown SKU is a NOT_FOUND,
        // not a silent "0 available" answer indistinguishable from a known,
        // out-of-stock SKU.
        if (!_store.ContainsSku(request.Sku))
        {
            throw new KeyNotFoundException($"Unknown SKU '{request.Sku}'.");
        }

        _store.TryGetQuantity(request.Sku, out var available);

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
        // Tracks what this call has already reserved, so that if a later item in the stream fails
        // (unknown SKU, invalid quantity, cancellation, etc.) the earlier successful reservations
        // from this same call can be rolled back instead of leaking stock that the caller never
        // got confirmation for. Without this, a partially-failed multi-item reservation would
        // permanently hold stock hostage with no compensating action.
        var reservationsToCompensate = new List<(string Sku, int Quantity)>();

        try
        {
            await foreach (var req in requestStream.ReadAllAsync())
            {
                if (req.RequestedQuantity <= 0)
                {
                    throw new ArgumentException(
                        $"requested_quantity must be > 0 (sku={req.Sku}).");
                }

                var reserved = _store.Reserve(req.Sku, req.RequestedQuantity);

                if (reserved > 0)
                {
                    reservationsToCompensate.Add((req.Sku, reserved));
                }

                await responseStream.WriteAsync(new ReserveStockResponse
                {
                    Sku = req.Sku,
                    ReservedQuantity = reserved,
                    FullyReserved = reserved == req.RequestedQuantity
                });
            }
        }
        catch
        {
            CompensateReservations(reservationsToCompensate);
            throw;
        }
    }

    // Returns previously-reserved quantities back to the stock pool. Compensation only needs to
    // add the quantity back atomically; it does not need to re-validate the SKU because it was
    // already reserved from it moments ago in this same call.
    private void CompensateReservations(IReadOnlyCollection<(string Sku, int Quantity)> reservations)
    {
        foreach (var (sku, quantity) in reservations)
        {
            _store.Compensate(sku, quantity);
        }
    }
}