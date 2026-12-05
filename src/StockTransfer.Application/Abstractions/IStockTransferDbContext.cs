using Microsoft.EntityFrameworkCore;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Application.Abstractions
{
    public interface IStockTransferDbContext
    {
        DbSet<Store> Stores { get; }
        DbSet<Product> Products { get; }
        DbSet<StockItem> StockItems { get; }
        DbSet<TransferRequest> Transfers { get; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
