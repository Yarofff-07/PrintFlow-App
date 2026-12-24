using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Orders;

namespace PrintFlow.Tests;

public sealed class OrderServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestFileStorage _files = new();
    private int _printerId;

    public void Dispose()
    {
        _database.Dispose();
        _files.Dispose();
    }

    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.Scheduled, true)]
    [InlineData(OrderStatus.New, OrderStatus.Cancelled, true)]
    [InlineData(OrderStatus.New, OrderStatus.InProgress, false)]
    [InlineData(OrderStatus.New, OrderStatus.Completed, false)]
    [InlineData(OrderStatus.Scheduled, OrderStatus.InProgress, true)]
    [InlineData(OrderStatus.Scheduled, OrderStatus.New, true)]
    [InlineData(OrderStatus.InProgress, OrderStatus.Completed, true)]
    [InlineData(OrderStatus.InProgress, OrderStatus.Scheduled, false)]
    [InlineData(OrderStatus.Completed, OrderStatus.Cancelled, false)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.New, false)]
    public void Only_allowed_transitions_are_possible(OrderStatus from, OrderStatus to, bool expected) =>
        Assert.Equal(expected, OrderStatusRules.CanChange(from, to));

    [Fact]
    public async Task New_order_starts_as_new_with_one_history_entry()
    {
        var orderId = await CreateOrderAsync();

        var order = await FindAsync(orderId);
        Assert.Equal(OrderStatus.New, order.Status);
        var entry = Assert.Single(order.StatusHistory);
        Assert.Null(entry.FromStatus);
        Assert.Equal(OrderStatus.New, entry.ToStatus);
    }

    [Fact]
    public async Task Cannot_create_an_order_for_an_unknown_customer()
    {
        Assert.Null(await Run(s => s.CreateAsync(new OrderInput { CustomerId = 999 })));
    }

    [Fact]
    public async Task Cannot_schedule_an_order_without_items()
    {
        var orderId = await CreateOrderAsync();

        Assert.Equal(OrderResult.NoItems, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null)));
        Assert.Equal(OrderStatus.New, (await FindAsync(orderId)).Status);
    }

    [Fact]
    public async Task Full_workflow_records_every_change_with_its_note()
    {
        var orderId = await CreateOrderAsync();
        await AddItemAsync(orderId, await AddMaterialAsync());

        Assert.Equal(OrderResult.Done, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, " printer 1 ")));
        Assert.Equal(OrderResult.Done, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.InProgress, null)));
        Assert.Equal(OrderResult.Done, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Completed, "")));

        var order = await FindAsync(orderId);
        Assert.Equal(OrderStatus.Completed, order.Status);
        Assert.Equal(
            [(OrderStatus.InProgress, OrderStatus.Completed, null), (OrderStatus.Scheduled, OrderStatus.InProgress, null),
             (OrderStatus.New, OrderStatus.Scheduled, "printer 1"), ((OrderStatus?)null, OrderStatus.New, (string?)null)],
            order.StatusHistory.Select(c => (c.FromStatus, c.ToStatus, c.Note)));
    }

    [Fact]
    public async Task Closed_order_cannot_change_status()
    {
        var orderId = await CreateOrderAsync();
        await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Cancelled, "customer changed their mind"));

        Assert.Equal(OrderResult.TransitionNotAllowed, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.New, null)));
        Assert.Equal(2, (await FindAsync(orderId)).StatusHistory.Count);
    }

    [Fact]
    public async Task Items_are_locked_once_printing_starts()
    {
        var materialId = await AddMaterialAsync();
        var orderId = await CreateOrderAsync();
        await AddItemAsync(orderId, materialId);
        var itemId = (await FindAsync(orderId)).Items[0].Id;
        await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null));
        await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.InProgress, null));

        Assert.Equal(OrderResult.Locked, await Run(s => s.SaveItemAsync(orderId, null, ItemInput(materialId))));
        Assert.Equal(OrderResult.Locked, await Run(s => s.SaveItemAsync(orderId, itemId, ItemInput(materialId))));
        Assert.Equal(OrderResult.Locked, await Run(s => s.DeleteItemAsync(orderId, itemId)));
        var customerId = (await FindAsync(orderId)).CustomerId;
        Assert.Equal(OrderResult.Locked, await Run(s => s.UpdateAsync(orderId, new OrderInput { CustomerId = customerId })));
        Assert.Single((await FindAsync(orderId)).Items);
    }

    [Fact]
    public async Task Deactivated_material_is_kept_by_its_item_but_not_offered_to_new_ones()
    {
        var materialId = await AddMaterialAsync();
        var orderId = await CreateOrderAsync();
        await AddItemAsync(orderId, materialId);
        var itemId = (await FindAsync(orderId)).Items[0].Id;
        await using (var db = _database.CreateContext())
        {
            await db.Materials.ExecuteUpdateAsync(u => u.SetProperty(m => m.IsActive, false));
        }

        Assert.Equal(OrderResult.Done, await Run(s => s.SaveItemAsync(orderId, itemId, ItemInput(materialId, quantity: 5))));
        Assert.Equal(OrderResult.InvalidMaterial, await Run(s => s.SaveItemAsync(orderId, null, ItemInput(materialId))));
        Assert.Equal(5, Assert.Single((await FindAsync(orderId)).Items).Quantity);
    }

    [Fact]
    public async Task Item_from_another_order_is_not_found()
    {
        var materialId = await AddMaterialAsync();
        var firstOrderId = await CreateOrderAsync();
        await AddItemAsync(firstOrderId, materialId);
        var itemId = (await FindAsync(firstOrderId)).Items[0].Id;
        var secondOrderId = await CreateOrderAsync();

        Assert.Equal(OrderResult.NotFound, await Run(s => s.SaveItemAsync(secondOrderId, itemId, ItemInput(materialId))));
        Assert.Equal(OrderResult.NotFound, await Run(s => s.DeleteItemAsync(secondOrderId, itemId)));
    }

    [Fact]
    public async Task Item_totals_multiply_by_quantity()
    {
        var orderId = await CreateOrderAsync();
        await AddItemAsync(orderId, await AddMaterialAsync(), quantity: 3);

        var order = await FindAsync(orderId);
        Assert.Equal(3 * 95, order.TotalPrintMinutes);
        Assert.Equal(3 * 12.5m, order.TotalWeightGrams);
    }

    [Fact]
    public async Task Simultaneous_status_changes_do_not_both_succeed()
    {
        var orderId = await CreateOrderAsync();

        await using var stale = _database.CreateContext();
        await stale.Orders.Include(o => o.Items).FirstAsync(o => o.Id == orderId);
        Assert.Equal(OrderResult.Done, await Run(s => s.ChangeStatusAsync(orderId, OrderStatus.Cancelled, null)));

        Assert.Equal(OrderResult.Conflict, await new OrderService(stale, _files.Storage).ChangeStatusAsync(orderId, OrderStatus.Cancelled, null));
        Assert.Equal(2, (await FindAsync(orderId)).StatusHistory.Count);
    }

    private async Task<T> Run<T>(Func<OrderService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new OrderService(db, _files.Storage));
    }

    private async Task<Order> FindAsync(int orderId) => (await Run(s => s.FindAsync(orderId)))!;

    private async Task<int> CreateOrderAsync()
    {
        int customerId;
        await using (var db = _database.CreateContext())
        {
            var customer = new Customer { FullName = "Test customer", CreatedAtUtc = DateTime.UtcNow };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            customerId = customer.Id;
        }

        return (await Run(s => s.CreateAsync(new OrderInput { CustomerId = customerId })))!.Id;
    }

    private async Task<int> AddMaterialAsync()
    {
        await using var db = _database.CreateContext();
        if (_printerId == 0)
        {
            var printer = new Printer { Name = "Printer", Model = "Test", PowerWatts = 200, HourlyRate = 10 };
            db.Printers.Add(printer);
            await db.SaveChangesAsync();
            _printerId = printer.Id;
        }

        var material = new Material { Type = "PLA", Color = $"Color {Guid.NewGuid()}" };
        db.Materials.Add(material);
        await db.SaveChangesAsync();
        return material.Id;
    }

    private OrderItemInput ItemInput(int materialId, int quantity = 1) => new()
    {
        Name = "Bracket",
        MaterialId = materialId,
        PrinterId = _printerId,
        Quantity = quantity,
        PrintHours = 1,
        PrintMinutes = 35,
        WeightGrams = 12.5m,
        SizeXMm = 40,
        SizeYMm = 20,
        SizeZMm = 10,
    };

    private async Task AddItemAsync(int orderId, int materialId, int quantity = 1) =>
        Assert.Equal(OrderResult.Done, await Run(s => s.SaveItemAsync(orderId, null, ItemInput(materialId, quantity))));
}
