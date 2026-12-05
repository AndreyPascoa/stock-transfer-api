using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Infrastructure.Persistence.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> builder)
        {
            builder.ToTable("Products");
            builder.Property(product => product.Sku).HasMaxLength(30).IsRequired();
            builder.Property(product => product.Name).HasMaxLength(150).IsRequired();
            builder.HasIndex(product => product.Sku).IsUnique();
        }
    }
}
