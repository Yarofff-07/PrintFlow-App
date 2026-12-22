using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;

namespace PrintFlow.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser>(options)
{
    public DbSet<Printer> Printers => Set<Printer>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<PricingSettings> PricingSettings => Set<PricingSettings>();
    public DbSet<MaterialSpool> Spools => Set<MaterialSpool>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration) =>
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>().Property(u => u.FullName).HasMaxLength(100);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
