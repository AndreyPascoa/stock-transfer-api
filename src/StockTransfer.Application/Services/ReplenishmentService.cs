using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Abstractions;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Replenishment;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Services
{
    public class ReplenishmentService
    {
        private readonly IStockTransferDbContext _db;
        private readonly ReplenishmentPlanner _planner;

        public ReplenishmentService(IStockTransferDbContext db, ReplenishmentPlanner planner)
        {
            _db = db;
            _planner = planner;
        }

        public async Task<IReadOnlyList<ReplenishmentSuggestionResponse>> GetSuggestionsAsync(int? productId, CancellationToken cancellationToken)
        {
            IQueryable<StockItem> stockQuery = _db.StockItems.AsNoTracking();
            IQueryable<TransferRequest> transferQuery = _db.Transfers.AsNoTracking()
                .Where(transfer => transfer.Status == TransferStatus.Requested
                    || transfer.Status == TransferStatus.Approved
                    || transfer.Status == TransferStatus.InTransit);

            if (productId is not null)
            {
                stockQuery = stockQuery.Where(item => item.ProductId == productId);
                transferQuery = transferQuery.Where(transfer => transfer.ProductId == productId);
            }

            List<StockItem> stock = await stockQuery.ToListAsync(cancellationToken);
            List<TransferRequest> openTransfers = await transferQuery.ToListAsync(cancellationToken);
            Dictionary<int, Store> stores = await _db.Stores.AsNoTracking().ToDictionaryAsync(store => store.Id, cancellationToken);
            Dictionary<int, Product> products = await _db.Products.AsNoTracking().ToDictionaryAsync(product => product.Id, cancellationToken);

            IReadOnlyList<ReplenishmentSuggestion> suggestions = _planner.Plan(
                stock.Select(item => new StockPosition(item.StoreId, item.ProductId, item.Available, item.MinimumQuantity)).ToList(),
                stores.Values.Select(store => new StoreLocation(store.Id, store.City)).ToList(),
                openTransfers.Select(transfer => new OpenTransfer(
                    transfer.ProductId,
                    transfer.OriginStoreId,
                    transfer.DestinationStoreId,
                    transfer.Quantity,
                    transfer.Status != TransferStatus.Requested)).ToList());

            return suggestions.Select(suggestion => ToResponse(suggestion, stores, products)).ToList();
        }

        private static ReplenishmentSuggestionResponse ToResponse(
            ReplenishmentSuggestion suggestion,
            Dictionary<int, Store> stores,
            Dictionary<int, Product> products)
        {
            Product product = products[suggestion.ProductId];

            return new ReplenishmentSuggestionResponse(
                suggestion.ProductId,
                product.Sku,
                product.Name,
                suggestion.StoreId,
                stores[suggestion.StoreId].Name,
                suggestion.Available,
                suggestion.Incoming,
                suggestion.MinimumQuantity,
                suggestion.Shortage,
                suggestion.Sources
                    .Select(source => new SuggestedSourceResponse(
                        source.OriginStoreId,
                        stores[source.OriginStoreId].Name,
                        stores[source.OriginStoreId].City,
                        source.SameCity,
                        source.Quantity))
                    .ToList(),
                suggestion.Uncovered);
        }
    }
}
