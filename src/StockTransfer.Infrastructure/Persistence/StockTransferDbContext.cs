using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Abstractions;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Infrastructure.Persistence
{
    public class StockTransferDbContext : DbContext, IStockTransferDbContext
    {
        public StockTransferDbContext(DbContextOptions<StockTransferDbContext> options) : base(options)
        {
        }

        public DbSet<Store> Stores => Set<Store>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<StockItem> StockItems => Set<StockItem>();
        public DbSet<TransferRequest> Transfers => Set<TransferRequest>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(StockTransferDbContext).Assembly);
        }
    }
}
