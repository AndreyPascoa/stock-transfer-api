using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Abstractions;
using StockTransfer.Application.Dtos;
using StockTransfer.Application.Exceptions;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Services
{
    public class StoreService
    {
        private readonly IStockTransferDbContext _db;

        public StoreService(IStockTransferDbContext db)
        {
            _db = db;
        }

        public async Task<StoreResponse> CreateAsync(CreateStoreRequest request, CancellationToken cancellationToken)
        {
            Store store = new Store(request.Code, request.Name, request.City);

            if (await _db.Stores.AnyAsync(existing => existing.Code == store.Code, cancellationToken))
                throw new ConflictException($"There is already a store with code {store.Code}.");

            _db.Stores.Add(store);
            await _db.SaveChangesAsync(cancellationToken);

            return StoreResponse.From(store);
        }

        public async Task<IReadOnlyList<StoreResponse>> ListAsync(CancellationToken cancellationToken)
        {
            List<Store> stores = await _db.Stores.AsNoTracking().OrderBy(store => store.Code).ToListAsync(cancellationToken);
            return stores.Select(StoreResponse.From).ToList();
        }
    }
}
