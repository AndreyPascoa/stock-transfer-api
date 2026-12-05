using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockTransfer.Domain.Entities;

namespace StockTransfer.Infrastructure.Persistence.Configurations
{
    public class TransferEventConfiguration : IEntityTypeConfiguration<TransferEvent>
    {
        public void Configure(EntityTypeBuilder<TransferEvent> builder)
        {
            builder.ToTable("TransferEvents");
            builder.Property(step => step.Status).HasConversion<string>().HasMaxLength(20);
            builder.Property(step => step.Note).HasMaxLength(500);
        }
    }
}
