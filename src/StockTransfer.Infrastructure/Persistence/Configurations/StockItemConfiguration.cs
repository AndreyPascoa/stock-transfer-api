using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Infrastructure.Persistence.Configurations
{
    public class StockItemConfiguration : IEntityTypeConfiguration<StockItem>
    {
        public void Configure(EntityTypeBuilder<StockItem> builder)
        {
            builder.ToTable("StockItems");
            builder.HasIndex(item => new { item.StoreId, item.ProductId }).IsUnique();

            builder.HasOne<Store>().WithMany().HasForeignKey(item => item.StoreId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Product>().WithMany().HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.Restrict);

            // Optimistic concurrency: the UPDATE only succeeds if nobody changed the row since it was read.
            builder.Property(item => item.Version).IsConcurrencyToken();

            builder.Ignore(item => item.Available);
            builder.Ignore(item => item.Surplus);
            builder.Ignore(item => item.IsBelowMinimum);
        }
    }
}
