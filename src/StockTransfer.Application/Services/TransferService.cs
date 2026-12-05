using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Abstractions;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Exceptions;
using StockTransfer.Domain.Entities;
using StockTransfer.Domain.Exceptions;

namespace StockTransfer.Application.Services
{
    public class TransferService
    {
        private readonly IStockTransferDbContext _db;
        private readonly TimeProvider _clock;

        public TransferService(IStockTransferDbContext db, TimeProvider clock)
        {
            _db = db;
            _clock = clock;
        }

        public async Task<TransferResponse> CreateAsync(CreateTransferRequest request, CancellationToken cancellationToken)
        {
            await EnsureExistsAsync(_db.Products, request.ProductId, "Product", cancellationToken);
            await EnsureExistsAsync(_db.Stores, request.OriginStoreId, "Store", cancellationToken);
            await EnsureExistsAsync(_db.Stores, request.DestinationStoreId, "Store", cancellationToken);

            StockItem? originStock = await FindStockAsync(request.OriginStoreId, request.ProductId, cancellationToken);
            int available = originStock?.Available ?? 0;

            if (request.Quantity > available)
                throw new InsufficientStockException(request.Quantity, available);

            TransferRequest transfer = new TransferRequest(
                request.ProductId,
                request.OriginStoreId,
                request.DestinationStoreId,
                request.Quantity,
                _clock.GetUtcNow(),
                request.Note);

            _db.Transfers.Add(transfer);
            await _db.SaveChangesAsync(cancellationToken);

            return await ToResponseAsync(transfer, cancellationToken);
        }

        public async Task<TransferResponse> GetAsync(int id, CancellationToken cancellationToken)
        {
            TransferRequest transfer = await FindTransferAsync(id, cancellationToken);
            return await ToResponseAsync(transfer, cancellationToken);
        }

        public async Task<IReadOnlyList<TransferResponse>> ListAsync(TransferStatus? status, int? storeId, CancellationToken cancellationToken)
        {
            IQueryable<TransferRequest> query = _db.Transfers.AsNoTracking().Include(transfer => transfer.History);

            if (status is not null)
                query = query.Where(transfer => transfer.Status == status);

            if (storeId is not null)
                query = query.Where(transfer => transfer.OriginStoreId == storeId || transfer.DestinationStoreId == storeId);

            List<TransferRequest> transfers = await query.OrderByDescending(transfer => transfer.Id).ToListAsync(cancellationToken);
            Names names = await LoadNamesAsync(cancellationToken);

            return transfers.Select(transfer => ToResponse(transfer, names)).ToList();
        }

        /// <summary>Reserves the units in the origin store so no other transfer can promise them.</summary>
        public async Task<TransferResponse> ApproveAsync(int id, CancellationToken cancellationToken)
        {
            TransferRequest transfer = await FindTransferAsync(id, cancellationToken);
            StockItem originStock = await FindStockAsync(transfer.OriginStoreId, transfer.ProductId, cancellationToken)
                ?? throw new InsufficientStockException(transfer.Quantity, 0);

            transfer.Approve(originStock, _clock.GetUtcNow());
            return await SaveAsync(transfer, cancellationToken);
        }

        /// <summary>The units leave the origin store.</summary>
        public async Task<TransferResponse> ShipAsync(int id, CancellationToken cancellationToken)
        {
            TransferRequest transfer = await FindTransferAsync(id, cancellationToken);
            StockItem originStock = await FindStockAsync(transfer.OriginStoreId, transfer.ProductId, cancellationToken)
                ?? throw new DomainException("The origin store has no stock of this product.");

            transfer.Ship(originStock, _clock.GetUtcNow());
            return await SaveAsync(transfer, cancellationToken);
        }

        /// <summary>The units arrive at the destination store and join its stock.</summary>
        public async Task<TransferResponse> ReceiveAsync(int id, CancellationToken cancellationToken)
        {
            TransferRequest transfer = await FindTransferAsync(id, cancellationToken);
            StockItem? destinationStock = await FindStockAsync(transfer.DestinationStoreId, transfer.ProductId, cancellationToken);

            if (destinationStock is null)
            {
                destinationStock = StockItem.Empty(transfer.DestinationStoreId, transfer.ProductId);
                _db.StockItems.Add(destinationStock);
            }

            transfer.Receive(destinationStock, _clock.GetUtcNow());
            return await SaveAsync(transfer, cancellationToken);
        }

        public async Task<TransferResponse> RejectAsync(int id, RejectTransferRequest request, CancellationToken cancellationToken)
        {
            TransferRequest transfer = await FindTransferAsync(id, cancellationToken);

            transfer.Reject(request.Reason, _clock.GetUtcNow());
            return await SaveAsync(transfer, cancellationToken);
        }

        /// <summary>Cancels a transfer that has not shipped. Approved transfers give their reservation back.</summary>
        public async Task<TransferResponse> CancelAsync(int id, CancellationToken cancellationToken)
        {
            TransferRequest transfer = await FindTransferAsync(id, cancellationToken);
            StockItem? originStock = await FindStockAsync(transfer.OriginStoreId, transfer.ProductId, cancellationToken);

            transfer.Cancel(originStock, _clock.GetUtcNow());
            return await SaveAsync(transfer, cancellationToken);
        }

        private async Task<TransferResponse> SaveAsync(TransferRequest transfer, CancellationToken cancellationToken)
        {
            await _db.SaveChangesAsync(cancellationToken);
            return await ToResponseAsync(transfer, cancellationToken);
        }

        private async Task<TransferRequest> FindTransferAsync(int id, CancellationToken cancellationToken)
        {
            return await _db.Transfers
                .Include(transfer => transfer.History)
                .SingleOrDefaultAsync(transfer => transfer.Id == id, cancellationToken)
                ?? throw new NotFoundException("Transfer", id);
        }

        private Task<StockItem?> FindStockAsync(int storeId, int productId, CancellationToken cancellationToken)
        {
            return _db.StockItems.SingleOrDefaultAsync(item => item.StoreId == storeId && item.ProductId == productId, cancellationToken);
        }

        private static async Task EnsureExistsAsync<T>(DbSet<T> set, int id, string resource, CancellationToken cancellationToken)
            where T : class
        {
            if (await set.FindAsync(new object[] { id }, cancellationToken) is null)
                throw new NotFoundException(resource, id);
        }

        private async Task<TransferResponse> ToResponseAsync(TransferRequest transfer, CancellationToken cancellationToken)
        {
            Names names = await LoadNamesAsync(cancellationToken);
            return ToResponse(transfer, names);
        }

        private async Task<Names> LoadNamesAsync(CancellationToken cancellationToken)
        {
            Dictionary<int, string> stores = await _db.Stores.AsNoTracking().ToDictionaryAsync(store => store.Id, store => store.Name, cancellationToken);
            Dictionary<int, string> skus = await _db.Products.AsNoTracking().ToDictionaryAsync(product => product.Id, product => product.Sku, cancellationToken);
            return new Names(stores, skus);
        }

        private static TransferResponse ToResponse(TransferRequest transfer, Names names)
        {
            return new TransferResponse(
                transfer.Id,
                transfer.ProductId,
                names.Skus[transfer.ProductId],
                transfer.OriginStoreId,
                names.Stores[transfer.OriginStoreId],
                transfer.DestinationStoreId,
                names.Stores[transfer.DestinationStoreId],
                transfer.Quantity,
                transfer.Status,
                transfer.RequestedAt,
                transfer.UpdatedAt,
                transfer.History
                    .OrderBy(step => step.OccurredAt)
                    .ThenBy(step => step.Id)
                    .Select(step => new TransferEventResponse(step.Status, step.OccurredAt, step.Note))
                    .ToList());
        }

        private record Names(Dictionary<int, string> Stores, Dictionary<int, string> Skus);
    }
}
