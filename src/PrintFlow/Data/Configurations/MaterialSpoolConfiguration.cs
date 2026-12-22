using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintFlow.Models.Entities;

namespace PrintFlow.Data.Configurations;

public class MaterialSpoolConfiguration : IEntityTypeConfiguration<MaterialSpool>
{
    public void Configure(EntityTypeBuilder<MaterialSpool> builder)
    {
        // Two simultaneous changes must not overwrite each other's balance.
        builder.Property(s => s.RemainingGrams).IsConcurrencyToken();
        builder.HasOne(s => s.Material).WithMany().HasForeignKey(s => s.MaterialId).OnDelete(DeleteBehavior.Restrict);
    }
}
