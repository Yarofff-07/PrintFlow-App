using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Pricing;

namespace PrintFlow.Tests;

public sealed class PricingTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestFileStorage _files = new();

    public void Dispose()
    {
        _database.Dispose();
        _files.Dispose();
    }

    [Fact]
    public void Calculator_adds_every_part_of_the_cost()
    {
        var item = new OrderItem { Quantity = 2, PrintMinutesPerUnit = 90, WeightGramsPerUnit = 50, LaborMinutesPerUnit = 15, ExtraCostPerUnit = 10 };

        var cost = PriceCalculator.Calculate(item, Material(), Printer(), Settings(), DateTime.UtcNow);

        Assert.Equal(88.00m, cost.Material);      // 0.1 kg × 800 × 1.10
        Assert.Equal(2.59m, cost.Electricity);    // 3 h × 0.2 kW × 4.32 = 2.592
        Assert.Equal(60.00m, cost.PrinterTime);   // 3 h × 20
        Assert.Equal(150.00m, cost.Labor);        // 0.5 h × 300
        Assert.Equal(20.00m, cost.Extra);         // 2 × 10
        Assert.Equal(16.03m, cost.FailureRisk);   // 320.59 × 5 % = 16.0295
        Assert.Equal(336.62m, cost.Cost);
        Assert.Equal(100.99m, cost.Markup);       // 336.62 × 30 % = 100.986
        Assert.Equal(437.61m, cost.Price);
        Assert.Equal(800m, cost.MaterialPricePerKg);
        Assert.Equal(200, cost.PrinterPowerWatts);
    }

    [Fact]
    public void Calculator_with_zero_rates_charges_only_material_and_extras()
    {
        var item = new OrderItem { Quantity = 1, PrintMinutesPerUnit = 60, WeightGramsPerUnit = 100, ExtraCostPerUnit = 5 };

        var cost = PriceCalculator.Calculate(item, Material(), Printer(), new PricingSettings(), DateTime.UtcNow);

        Assert.Equal(80m + 20m + 5m, cost.Price);
        Assert.Equal(0m, cost.Electricity);
    }

    [Fact]
    public async Task Saved_item_gets_a_price_that_later_tariff_changes_do_not_touch()
    {
        await SaveSettingsAsync(Settings());
        var (orderId, _) = await CreateOrderWithItemAsync();
        var before = Assert.Single((await FindAsync(orderId)).Items).Cost!;

        await SaveSettingsAsync(Settings(markup: 100));

        var after = Assert.Single((await FindAsync(orderId)).Items).Cost!;
        Assert.Equal(before.Price, after.Price);
        Assert.Equal(30m, after.MarkupPercent);
    }

    [Fact]
    public async Task Recalculation_uses_the_current_tariffs_while_the_order_is_new()
    {
        await SaveSettingsAsync(Settings());
        var (orderId, _) = await CreateOrderWithItemAsync();
        await SaveSettingsAsync(Settings(markup: 100));

        Assert.Equal(OrderResult.Done, await Run(s => s.RecalculateAsync(orderId)));

        Assert.Equal(100m, Assert.Single((await FindAsync(orderId)).Items).Cost!.MarkupPercent);
    }

    [Fact]
    public async Task Scheduling_recalculates_once_more_and_then_fixes_the_price()
    {
        await SaveSettingsAsync(Settings());
        var (orderId, _) = await CreateOrderWithItemAsync();
        await SaveSettingsAsync(Settings(markup: 50));

        Assert.Equal(OrderResult.Done, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null)));
        var fixedPrice = Assert.Single((await FindAsync(orderId)).Items).Cost!;
        Assert.Equal(50m, fixedPrice.MarkupPercent);

        await SaveSettingsAsync(Settings(markup: 200));
        Assert.Equal(OrderResult.Locked, await Run(s => s.RecalculateAsync(orderId)));
        await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.InProgress, null));
        Assert.Equal(fixedPrice.Price, Assert.Single((await FindAsync(orderId)).Items).Cost!.Price);
    }

    [Fact]
    public async Task Minimum_order_price_applies_to_small_orders()
    {
        await SaveSettingsAsync(Settings(minimum: 1000));
        var (orderId, _) = await CreateOrderWithItemAsync();

        var order = await FindAsync(orderId);
        Assert.True(order.ItemsPrice < 1000);
        Assert.Equal(1000m, order.TotalPrice);
    }

    [Fact]
    public async Task Item_without_a_printer_blocks_scheduling_and_recalculation()
    {
        var (orderId, itemId) = await CreateOrderWithItemAsync();
        await using (var db = _database.CreateContext())
        {
            await db.OrderItems.Where(i => i.Id == itemId).ExecuteUpdateAsync(u => u.SetProperty(i => i.PrinterId, (int?)null));
        }

        Assert.Equal(OrderResult.NoPrinter, await Run(s => s.RecalculateAsync(orderId)));
        Assert.Equal(OrderResult.NoPrinter, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null)));
        Assert.Equal(OrderStatus.New, (await FindAsync(orderId)).Status);
    }

    [Fact]
    public async Task Inactive_printer_cannot_be_chosen_but_an_item_may_keep_it()
    {
        var (orderId, itemId) = await CreateOrderWithItemAsync();
        var item = Assert.Single((await FindAsync(orderId)).Items);
        await using (var db = _database.CreateContext())
        {
            await db.Printers.ExecuteUpdateAsync(u => u.SetProperty(p => p.IsActive, false));
        }

        var input = OrderItemInput.From(item);
        Assert.Equal(OrderResult.Done, await Run(s => s.SaveItemAsync(orderId, itemId, input)));
        Assert.Equal(OrderResult.InvalidPrinter, await Run(s => s.SaveItemAsync(orderId, null, input)));
        input.PrinterId = 999;
        Assert.Equal(OrderResult.InvalidPrinter, await Run(s => s.SaveItemAsync(orderId, itemId, input)));
    }

    [Fact]
    public async Task Order_without_items_has_no_price()
    {
        var (orderId, itemId) = await CreateOrderWithItemAsync();
        await Run(s => s.DeleteItemAsync(orderId, itemId));

        Assert.Null((await FindAsync(orderId)).TotalPrice);
    }

    private static Material Material() => new() { Type = "PLA", Color = $"Color {Guid.NewGuid()}", PricePerKg = 800 };

    private static Printer Printer() => new() { Name = $"Printer {Guid.NewGuid()}", Model = "Test", PowerWatts = 200, HourlyRate = 20 };

    private static PricingSettings Settings(decimal markup = 30, decimal minimum = 0) => new()
    {
        ElectricityPricePerKwh = 4.32m,
        LaborRatePerHour = 300,
        WastePercent = 10,
        FailureRiskPercent = 5,
        MarkupPercent = markup,
        MinimumOrderPrice = minimum,
    };

    private async Task SaveSettingsAsync(PricingSettings values)
    {
        await using var db = _database.CreateContext();
        var settings = await db.PricingSettings.FindAsync(PricingSettings.SingleId);
        if (settings is null)
        {
            db.PricingSettings.Add(values);
        }
        else
        {
            db.Entry(settings).CurrentValues.SetValues(values);
        }

        await db.SaveChangesAsync();
    }

    private async Task<(int OrderId, int ItemId)> CreateOrderWithItemAsync()
    {
        int customerId, materialId, printerId;
        await using (var db = _database.CreateContext())
        {
            var customer = new Customer { FullName = "Test customer", CreatedAtUtc = DateTime.UtcNow };
            var material = Material();
            var printer = Printer();
            db.AddRange(customer, material, printer);
            await db.SaveChangesAsync();
            (customerId, materialId, printerId) = (customer.Id, material.Id, printer.Id);
        }

        var orderId = (await Run(s => s.CreateAsync(new OrderInput { CustomerId = customerId })))!.Id;
        var input = new OrderItemInput
        {
            Name = "Bracket",
            MaterialId = materialId,
            PrinterId = printerId,
            Quantity = 2,
            PrintHours = 1,
            PrintMinutes = 30,
            WeightGrams = 50,
            LaborMinutes = 15,
            ExtraCost = 10,
            SizeXMm = 10,
            SizeYMm = 10,
            SizeZMm = 10,
        };
        Assert.Equal(OrderResult.Done, await Run(s => s.SaveItemAsync(orderId, null, input)));
        return (orderId, Assert.Single((await FindAsync(orderId)).Items).Id);
    }

    private async Task<T> Run<T>(Func<OrderService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new OrderService(db, _files.Storage));
    }

    private async Task<Order> FindAsync(int orderId) => (await Run(s => s.FindAsync(orderId)))!;
}
