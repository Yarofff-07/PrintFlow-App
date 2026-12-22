using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Inventory;

namespace PrintFlow.Tests;

public sealed class InventoryServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Receiving_a_spool_records_its_full_weight()
    {
        var spoolId = await ReceiveAsync(await AddMaterialAsync(), 1000);

        var spool = await LoadAndCheckLedgerAsync(spoolId);
        Assert.Equal(1000, spool.RemainingGrams);
        Assert.Equal(StockTransactionType.Receipt, Assert.Single(spool.Transactions).Type);
        Assert.Equal(DateTimeKind.Utc, spool.Transactions[0].CreatedAtUtc.Kind);
    }

    [Fact]
    public async Task Cannot_receive_an_unknown_or_inactive_material()
    {
        var inactiveId = await AddMaterialAsync(isActive: false);

        Assert.Null(await Run(s => s.ReceiveAsync(ReceiveInput(inactiveId, 1000))));
        Assert.Null(await Run(s => s.ReceiveAsync(ReceiveInput(999, 1000))));
    }

    [Fact]
    public async Task Balance_matches_the_history_after_several_changes()
    {
        var spoolId = await ReceiveAsync(await AddMaterialAsync(), 1000);

        Assert.Equal(StockResult.Done, await Run(s => s.ConsumeAsync(spoolId, 33.3m, "print")));
        Assert.Equal(StockResult.Done, await Run(s => s.ConsumeAsync(spoolId, 0.1m, null)));
        Assert.Equal(StockResult.Done, await Run(s => s.AdjustAsync(spoolId, 950, "weighed")));
        Assert.Equal(StockResult.Done, await Run(s => s.AdjustAsync(spoolId, 960.55m, "weighed again")));

        var spool = await LoadAndCheckLedgerAsync(spoolId);
        Assert.Equal(960.55m, spool.RemainingGrams);
        Assert.Equal([10.55m, -16.6m, -0.1m, -33.3m, 1000m], spool.Transactions.Select(t => t.QuantityGrams));
    }

    [Fact]
    public async Task Can_use_exactly_what_is_left_but_not_more()
    {
        var spoolId = await ReceiveAsync(await AddMaterialAsync(), 100);

        Assert.Equal(StockResult.InsufficientStock, await Run(s => s.ConsumeAsync(spoolId, 100.01m, null)));
        Assert.Equal(100, (await LoadAndCheckLedgerAsync(spoolId)).RemainingGrams);

        Assert.Equal(StockResult.Done, await Run(s => s.ConsumeAsync(spoolId, 100, null)));
        Assert.Equal(0, (await LoadAndCheckLedgerAsync(spoolId)).RemainingGrams);
    }

    [Fact]
    public async Task Adjusting_to_the_same_weight_records_nothing()
    {
        var spoolId = await ReceiveAsync(await AddMaterialAsync(), 100);

        Assert.Equal(StockResult.NoChange, await Run(s => s.AdjustAsync(spoolId, 100, "weighed")));
        Assert.Single((await LoadAndCheckLedgerAsync(spoolId)).Transactions);
    }

    [Fact]
    public async Task Archived_spool_cannot_change_and_is_not_available()
    {
        var materialId = await AddMaterialAsync();
        var spoolId = await ReceiveAsync(materialId, 700);
        await ReceiveAsync(materialId, 200);
        Assert.Equal(900, await AvailableAsync(materialId));

        Assert.True(await Run(s => s.SetArchivedAsync(spoolId, true)));

        Assert.Equal(200, await AvailableAsync(materialId));
        Assert.Equal(StockResult.Archived, await Run(s => s.ConsumeAsync(spoolId, 1, null)));
        Assert.Equal(StockResult.Archived, await Run(s => s.AdjustAsync(spoolId, 1, "weighed")));
        await LoadAndCheckLedgerAsync(spoolId);
    }

    [Fact]
    public async Task Changing_an_unknown_spool_reports_not_found()
    {
        Assert.Equal(StockResult.NotFound, await Run(s => s.ConsumeAsync(999, 1, null)));
        Assert.Equal(StockResult.NotFound, await Run(s => s.AdjustAsync(999, 1, "weighed")));
        Assert.False(await Run(s => s.SetArchivedAsync(999, true)));
    }

    [Theory]
    [InlineData(499.99, true, true)]
    [InlineData(500, true, false)]
    [InlineData(100, false, false)]
    public async Task Stock_is_low_below_the_threshold_of_an_active_material(double grams, bool isActive, bool expected)
    {
        var materialId = await AddMaterialAsync(threshold: 500);
        await ReceiveAsync(materialId, (decimal)grams);
        await using (var db = _database.CreateContext())
        {
            await db.Materials.ExecuteUpdateAsync(u => u.SetProperty(m => m.IsActive, isActive));
        }

        Assert.Equal(expected, Assert.Single(await Run(s => s.GetStockAsync())).IsLow);
    }

    [Fact]
    public async Task Simultaneous_changes_do_not_overwrite_each_other()
    {
        var spoolId = await ReceiveAsync(await AddMaterialAsync(), 1000);

        // The first context has already read the balance when the second one changes it.
        await using var stale = _database.CreateContext();
        await stale.Spools.FindAsync(spoolId);
        Assert.Equal(StockResult.Done, await Run(s => s.ConsumeAsync(spoolId, 300, null)));

        Assert.Equal(StockResult.Conflict, await new InventoryService(stale).ConsumeAsync(spoolId, 100, null));
        Assert.Equal(700, (await LoadAndCheckLedgerAsync(spoolId)).RemainingGrams);
    }

    private async Task<T> Run<T>(Func<InventoryService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new InventoryService(db));
    }

    private async Task<int> AddMaterialAsync(bool isActive = true, int threshold = 0)
    {
        await using var db = _database.CreateContext();
        var material = new Material { Type = "PLA", Color = "Red", IsActive = isActive, LowStockThresholdGrams = threshold };
        db.Materials.Add(material);
        await db.SaveChangesAsync();
        return material.Id;
    }

    private static ReceiveSpoolInput ReceiveInput(int materialId, decimal grams) =>
        new() { MaterialId = materialId, Grams = grams, ReceivedOn = new DateOnly(2026, 12, 21) };

    private async Task<int> ReceiveAsync(int materialId, decimal grams) =>
        (await Run(s => s.ReceiveAsync(ReceiveInput(materialId, grams))))!.Id;

    private async Task<decimal> AvailableAsync(int materialId) =>
        (await Run(s => s.GetStockAsync())).Single(s => s.Material.Id == materialId).AvailableGrams;

    private async Task<MaterialSpool> LoadAndCheckLedgerAsync(int spoolId)
    {
        var spool = (await Run(s => s.FindSpoolAsync(spoolId)))!;
        Assert.Equal(spool.Transactions.Sum(t => t.QuantityGrams), spool.RemainingGrams);
        return spool;
    }
}
