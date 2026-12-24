using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PrintFlow.Data;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Files;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Pricing;
using PrintFlow.Services.Queue;
using PrintFlow.Services.Statistics;

namespace PrintFlow.Tests;

public sealed class DemoDataTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestFileStorage _files = new();
    private readonly ServiceProvider _services;

    public DemoDataTests()
    {
        _services = new ServiceCollection()
            .AddLogging()
            .AddScoped(_ => _database.CreateContext())
            .AddSingleton(_files.Storage)
            .AddScoped<OrderService>()
            .AddScoped<PrintJobService>()
            .AddScoped<InventoryService>()
            .AddScoped<PricingSettingsService>()
            .BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();
        _database.Dispose();
        _files.Dispose();
    }

    [Fact]
    public async Task Demo_data_meets_the_acceptance_minimum_and_is_added_only_once()
    {
        Assert.StartsWith("Демонстраційні дані додано", await DemoData.SeedAsync(_services));
        Assert.StartsWith("У базі вже є дані", await DemoData.SeedAsync(_services));

        await using var db = _database.CreateContext();
        Assert.True(await db.Printers.CountAsync() >= 3);
        Assert.True(await db.Materials.CountAsync() >= 5);
        Assert.True(await db.Orders.CountAsync() >= 10);
        var statuses = await db.Orders.Select(o => o.Status).Distinct().ToListAsync();
        Assert.Equal(Enum.GetValues<OrderStatus>().Order(), statuses.Order());

        // Every spool balance still matches its ledger.
        foreach (var spool in await db.Spools.Include(s => s.Transactions).ToListAsync())
        {
            Assert.Equal(spool.Transactions.Sum(t => t.QuantityGrams), spool.RemainingGrams);
        }

        var report = await new StatisticsService(db).GetReportAsync(
            new StatPeriod(DateOnly.FromDateTime(DateTime.Today).AddDays(-60), DateOnly.FromDateTime(DateTime.Today)), DateTime.UtcNow);
        Assert.Equal(3, report.Orders.Completed);
        Assert.Equal(1, report.Failures.FailedJobs);
        Assert.True(report.Printers.Sum(p => p.PrintHours) > 10);
    }
}
