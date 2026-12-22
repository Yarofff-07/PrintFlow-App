using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintFlow.Models.Entities;

namespace PrintFlow.Data.Configurations;

public class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Note).HasMaxLength(200);
        builder.HasOne(t => t.Spool).WithMany(s => s.Transactions).HasForeignKey(t => t.SpoolId).OnDelete(DeleteBehavior.Restrict);
    }
}
