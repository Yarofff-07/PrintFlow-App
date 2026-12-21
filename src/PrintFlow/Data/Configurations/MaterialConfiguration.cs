using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintFlow.Models.Entities;

namespace PrintFlow.Data.Configurations;

public class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> builder)
    {
        builder.Property(m => m.Type).HasMaxLength(50);
        builder.Property(m => m.Color).HasMaxLength(50);
        builder.Property(m => m.Brand).HasMaxLength(100);
        builder.HasIndex(m => new { m.Type, m.Color, m.Brand }).IsUnique();
    }
}
