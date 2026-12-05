using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Infrastructure.Persistence.Configurations
{
    public class TransferRequestConfiguration : IEntityTypeConfiguration<TransferRequest>
    {
        public void Configure(EntityTypeBuilder<TransferRequest> builder)
        {
            builder.ToTable("TransferRequests");
            builder.Property(transfer => transfer.Status).HasConversion<string>().HasMaxLength(20);
            builder.Property(transfer => transfer.Version).IsConcurrencyToken();
            builder.HasIndex(transfer => transfer.Status);

            builder.HasOne<Product>().WithMany().HasForeignKey(transfer => transfer.ProductId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Store>().WithMany().HasForeignKey(transfer => transfer.OriginStoreId).OnDelete(DeleteBehavior.Restrict);
            builder.HasOne<Store>().WithMany().HasForeignKey(transfer => transfer.DestinationStoreId).OnDelete(DeleteBehavior.Restrict);

            builder.HasMany(transfer => transfer.History)
                .WithOne()
                .HasForeignKey(step => step.TransferRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Navigation(transfer => transfer.History).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Ignore(transfer => transfer.IsOpen);
        }
    }
}
