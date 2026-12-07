using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Abstractions;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Exceptions;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Services
{
    public class StockService
    {
        private readonly IStockTransferDbContext _db;

        public StockService(IStockTransferDbContext db)
        {
            _db = db;
        }

        public async Task<IReadOnlyList<StockItemResponse>> GetByStoreAsync(int storeId, CancellationToken cancellationToken)
        {
            await EnsureStoreExistsAsync(storeId, cancellationToken);

            List<StockItem> items = await _db.StockItems.AsNoTracking()
                .Where(item => item.StoreId == storeId)
                .ToListAsync(cancellationToken);

            Dictionary<int, Product> products = await _db.Products.AsNoTracking()
                .ToDictionaryAsync(product => product.Id, cancellationToken);

            return items
                .Select(item => StockItemResponse.From(item, products[item.ProductId]))
                .OrderBy(item => item.Sku)
                .ToList();
        }

        /// <summary>Creates or replaces the counted quantity and the minimum of a product in a store.</summary>
        public async Task<StockItemResponse> SetAsync(int storeId, int productId, SetStockRequest request, CancellationToken cancellationToken)
        {
            await EnsureStoreExistsAsync(storeId, cancellationToken);

            Product product = await _db.Products.FindAsync(new object[] { productId }, cancellationToken)
                ?? throw new NotFoundException("Product", productId);

            StockItem? stock = await _db.StockItems
                .SingleOrDefaultAsync(item => item.StoreId == storeId && item.ProductId == productId, cancellationToken);

            if (stock is null)
            {
                stock = new StockItem(storeId, productId, request.Quantity, request.MinimumQuantity);
                _db.StockItems.Add(stock);
            }
            else
            {
                stock.Adjust(request.Quantity, request.MinimumQuantity);
            }

            await _db.SaveChangesAsync(cancellationToken);
            return StockItemResponse.From(stock, product);
        }

        /// <summary>Stock of a product in every store, used to choose where a transfer comes from.</summary>
        public async Task<IReadOnlyList<ProductStockResponse>> GetByProductAsync(int productId, CancellationToken cancellationToken)
        {
            if (!await _db.Products.AnyAsync(product => product.Id == productId, cancellationToken))
                throw new NotFoundException("Product", productId);

            List<StockItem> items = await _db.StockItems.AsNoTracking()
                .Where(item => item.ProductId == productId)
                .ToListAsync(cancellationToken);

            List<TransferRequest> pending = await _db.Transfers.AsNoTracking()
                .Where(transfer => transfer.ProductId == productId && transfer.Status == TransferStatus.Requested)
                .ToListAsync(cancellationToken);

            Dictionary<int, Store> stores = await _db.Stores.AsNoTracking()
                .ToDictionaryAsync(store => store.Id, cancellationToken);

            return items
                .Select(item => ToProductStock(
                    item,
                    stores[item.StoreId],
                    pending.Where(transfer => transfer.OriginStoreId == item.StoreId).Sum(transfer => transfer.Quantity)))
                .OrderByDescending(item => item.Surplus)
                .ThenBy(item => item.Store)
                .ToList();
        }

        private static ProductStockResponse ToProductStock(StockItem item, Store store, int pendingOutgoing)
        {
            int canSend = Math.Max(0, item.Available - pendingOutgoing);
            int surplus = Math.Max(0, canSend - item.MinimumQuantity);

            return new ProductStockResponse(
                store.Id,
                store.Name,
                store.City,
                item.Quantity,
                item.Reserved,
                item.Available,
                item.MinimumQuantity,
                pendingOutgoing,
                canSend,
                surplus);
        }

        private async Task EnsureStoreExistsAsync(int storeId, CancellationToken cancellationToken)
        {
            if (!await _db.Stores.AnyAsync(store => store.Id == storeId, cancellationToken))
                throw new NotFoundException("Store", storeId);
        }
    }
}
