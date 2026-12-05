using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Infrastructure.Persistence.Configurations
{
    public class StoreConfiguration : IEntityTypeConfiguration<Store>
    {
        public void Configure(EntityTypeBuilder<Store> builder)
        {
            builder.ToTable("Stores");
            builder.Property(store => store.Code).HasMaxLength(10).IsRequired();
            builder.Property(store => store.Name).HasMaxLength(100).IsRequired();
            builder.Property(store => store.City).HasMaxLength(100).IsRequired();
            builder.HasIndex(store => store.Code).IsUnique();
        }
    }
}
