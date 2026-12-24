using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PrintFlow.Models.Entities;

namespace PrintFlow.Data.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(c => c.FullName).HasMaxLength(100);
        builder.Property(c => c.Phone).HasMaxLength(30);
        builder.Property(c => c.Email).HasMaxLength(100);
        builder.Property(c => c.Notes).HasMaxLength(500);
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        // Two simultaneous status changes must not both succeed.
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
        builder.Property(o => o.Notes).HasMaxLength(500);
        builder.HasIndex(o => o.Status);
        builder.HasOne(o => o.Customer).WithMany(c => c.Orders).HasForeignKey(o => o.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.Property(i => i.Name).HasMaxLength(200);
        builder.Property(i => i.Notes).HasMaxLength(500);
        builder.HasOne(i => i.Order).WithMany(o => o.Items).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(i => i.Material).WithMany().HasForeignKey(i => i.MaterialId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(i => i.Printer).WithMany().HasForeignKey(i => i.PrinterId).OnDelete(DeleteBehavior.Restrict);
        builder.OwnsOne(i => i.Cost, cost =>
        {
            // A non-null calculation time tells EF that the item has a saved price.
            cost.Property(c => c.CalculatedAtUtc).IsRequired();
        });
        builder.Navigation(i => i.Cost).IsRequired(false);
    }
}

public class OrderStatusChangeConfiguration : IEntityTypeConfiguration<OrderStatusChange>
{
    public void Configure(EntityTypeBuilder<OrderStatusChange> builder)
    {
        builder.Property(c => c.FromStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.ToStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Note).HasMaxLength(200);
        builder.HasOne(c => c.Order).WithMany(o => o.StatusHistory).HasForeignKey(c => c.OrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ModelFileConfiguration : IEntityTypeConfiguration<ModelFile>
{
    public void Configure(EntityTypeBuilder<ModelFile> builder)
    {
        builder.Property(f => f.OriginalFileName).HasMaxLength(255);
        builder.Property(f => f.StoredFileName).HasMaxLength(50);
        builder.HasOne(f => f.OrderItem).WithOne(i => i.ModelFile).HasForeignKey<ModelFile>(f => f.OrderItemId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class PrintJobConfiguration : IEntityTypeConfiguration<PrintJob>
{
    public void Configure(EntityTypeBuilder<PrintJob> builder)
    {
        // Two simultaneous actions on a job, such as starting it twice, must not both succeed.
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
        builder.Property(j => j.Note).HasMaxLength(200);
        builder.HasIndex(j => new { j.PrinterId, j.Status });
        builder.HasOne(j => j.OrderItem).WithMany(i => i.PrintJobs).HasForeignKey(j => j.OrderItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(j => j.Printer).WithMany().HasForeignKey(j => j.PrinterId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(j => j.Spool).WithMany().HasForeignKey(j => j.SpoolId).OnDelete(DeleteBehavior.Restrict);
    }
}
