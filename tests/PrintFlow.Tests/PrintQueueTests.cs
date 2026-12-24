using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Queue;

namespace PrintFlow.Tests;

public sealed class PrintQueueTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestFileStorage _files = new();

    public void Dispose()
    {
        _database.Dispose();
        _files.Dispose();
    }

    [Fact]
    public void Planner_puts_queued_jobs_after_the_printing_one()
    {
        var now = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var item = new OrderItem { PrintMinutesPerUnit = 30 };
        var printing = new PrintJob { Id = 1, OrderItem = item, Quantity = 2, Status = PrintJobStatus.Printing, StartedAtUtc = now.AddMinutes(-20) };
        var second = new PrintJob { Id = 2, OrderItem = item, Quantity = 1, Status = PrintJobStatus.Queued, QueuePosition = 2 };
        var first = new PrintJob { Id = 3, OrderItem = item, Quantity = 1, Status = PrintJobStatus.Queued, QueuePosition = 1 };

        var plan = QueuePlanner.Plan([second, printing, first], now);

        Assert.Equal([1, 3, 2], plan.Select(p => p.Job.Id));
        Assert.Equal(now.AddMinutes(40), plan[0].EndUtc);
        Assert.Equal(now.AddMinutes(40), plan[1].StartUtc);
        Assert.Equal(now.AddMinutes(100), plan[2].EndUtc);
        Assert.DoesNotContain(plan, p => p.Overrun);
    }

    [Fact]
    public void Planner_marks_a_job_printing_longer_than_estimated()
    {
        var now = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var item = new OrderItem { PrintMinutesPerUnit = 30 };
        var late = new PrintJob { OrderItem = item, Quantity = 1, Status = PrintJobStatus.Printing, StartedAtUtc = now.AddHours(-2) };
        var next = new PrintJob { OrderItem = item, Quantity = 1, Status = PrintJobStatus.Queued };

        var plan = QueuePlanner.Plan([late, next], now);

        Assert.True(plan[0].Overrun);
        Assert.Equal(now, plan[1].StartUtc);
    }

    [Fact]
    public void Model_may_be_turned_on_the_bed_but_not_on_its_side()
    {
        var printer = new Printer { BuildWidthMm = 250, BuildDepthMm = 210, BuildHeightMm = 220 };

        Assert.True(new OrderItem { SizeXMm = 200, SizeYMm = 240, SizeZMm = 100 }.FitsIn(printer));
        Assert.False(new OrderItem { SizeXMm = 260, SizeYMm = 100, SizeZMm = 100 }.FitsIn(printer));
        Assert.False(new OrderItem { SizeXMm = 100, SizeYMm = 100, SizeZMm = 230 }.FitsIn(printer));
    }

    [Fact]
    public async Task Order_goes_from_scheduled_to_completed_through_the_queue()
    {
        var w = await SetUpAsync(quantity: 2);

        Assert.Equal(QueueResult.Done, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 2))));
        var jobId = await SingleJobIdAsync();
        Assert.Equal(QueueResult.Done, await Jobs(s => s.StartAsync(jobId)));

        var order = await FindOrderAsync(w.OrderId);
        Assert.Equal(OrderStatus.InProgress, order.Status);
        Assert.StartsWith("Почато друк", order.StatusHistory[0].Note);
        Assert.Equal(OrderResult.NotPrinted, await Orders(s => s.ChangeStatusAsync(w.OrderId, OrderStatus.Completed, null)));

        Assert.Equal(QueueResult.Done, await Jobs(s => s.FinishAsync(jobId, true, new FinishJobInput { UsedGrams = 105 })));
        Assert.Equal(OrderResult.Done, await Orders(s => s.ChangeStatusAsync(w.OrderId, OrderStatus.Completed, null)));

        var spool = await SpoolAsync(w.SpoolId);
        Assert.Equal(1000m - 105m, spool.RemainingGrams);
        var consumption = Assert.Single(spool.Transactions, t => t.Type == StockTransactionType.Consumption);
        Assert.Equal(-105m, consumption.QuantityGrams);
        Assert.Contains($"№{jobId}", consumption.Note);
        Assert.Equal(2, Assert.Single((await FindOrderAsync(w.OrderId)).Items).PrintedQuantity);
    }

    [Fact]
    public async Task Item_can_be_split_but_not_over_planned()
    {
        var w = await SetUpAsync(quantity: 10);

        Assert.Equal(QueueResult.Done, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 6))));
        Assert.Equal(QueueResult.TooMany, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 5))));
        Assert.Equal(QueueResult.Done, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 4))));

        var item = Assert.Single((await FindOrderAsync(w.OrderId)).Items);
        Assert.Equal(0, item.UnplannedQuantity);
        var jobs = await AllJobsAsync();
        Assert.Equal([1, 2], jobs.Select(j => j.QueuePosition));
    }

    [Fact]
    public async Task Jobs_are_refused_for_new_orders_wrong_printers_and_spools()
    {
        var w = await SetUpAsync(schedule: false);
        Assert.Equal(QueueResult.OrderNotActive, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1))));

        await Orders(s => s.ChangeStatusAsync(w.OrderId, OrderStatus.Scheduled, null));
        var small = await AddPrinterAsync("Small", 50);
        var otherMaterialSpool = await AddSpoolAsync(await AddMaterialAsync("PETG"));

        Assert.Equal(QueueResult.DoesNotFit, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1, printerId: small))));
        Assert.Equal(QueueResult.InvalidPrinter, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1, printerId: 999))));
        Assert.Equal(QueueResult.InvalidSpool, await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1, spoolId: otherMaterialSpool))));
        Assert.Empty(await AllJobsAsync());
    }

    [Fact]
    public async Task Start_needs_a_spool_and_a_free_available_printer()
    {
        var w = await SetUpAsync(quantity: 3);
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1, spoolId: 0)));
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        var ids = (await AllJobsAsync()).Select(j => j.Id).ToList();

        Assert.Equal(QueueResult.NoSpool, await Jobs(s => s.StartAsync(ids[0])));
        Assert.Equal(QueueResult.Done, await Jobs(s => s.StartAsync(ids[1])));
        Assert.Equal(QueueResult.PrinterBusy, await Jobs(s => s.StartAsync(ids[2])));
        Assert.Equal(QueueResult.WrongState, await Jobs(s => s.StartAsync(ids[1])));

        await using (var db = _database.CreateContext())
        {
            await db.Printers.ExecuteUpdateAsync(u => u.SetProperty(p => p.Status, PrinterStatus.Maintenance));
        }

        await Jobs(s => s.FinishAsync(ids[1], true, new FinishJobInput { UsedGrams = 0 }));
        Assert.Equal(QueueResult.PrinterUnavailable, await Jobs(s => s.StartAsync(ids[2])));
    }

    [Fact]
    public async Task Failed_job_writes_off_material_and_can_be_printed_again_first()
    {
        var w = await SetUpAsync(quantity: 2);
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        var failing = (await AllJobsAsync())[0].Id;
        await Jobs(s => s.StartAsync(failing));

        Assert.Equal(QueueResult.Done, await Jobs(s => s.FinishAsync(failing, false, new FinishJobInput { UsedGrams = 20, Requeue = true })));

        var jobs = await AllJobsAsync();
        Assert.Equal(PrintJobStatus.Failed, jobs.Single(j => j.Id == failing).Status);
        var queued = QueuePlanner.Ordered(jobs.Where(j => j.Status == PrintJobStatus.Queued)).ToList();
        Assert.Equal(2, queued.Count);
        Assert.Contains($"№{failing}", queued[0].Note);
        Assert.Equal(w.SpoolId, queued[0].SpoolId);
        Assert.Equal(980m, (await SpoolAsync(w.SpoolId)).RemainingGrams);
        Assert.Equal(0, Assert.Single((await FindOrderAsync(w.OrderId)).Items).UnplannedQuantity);
    }

    [Fact]
    public async Task Using_more_than_the_spool_holds_changes_nothing()
    {
        var w = await SetUpAsync();
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        var jobId = await SingleJobIdAsync();
        await Jobs(s => s.StartAsync(jobId));

        Assert.Equal(QueueResult.InsufficientStock, await Jobs(s => s.FinishAsync(jobId, true, new FinishJobInput { UsedGrams = 1500 })));

        Assert.Equal(PrintJobStatus.Printing, (await AllJobsAsync())[0].Status);
        Assert.Equal(1000m, (await SpoolAsync(w.SpoolId)).RemainingGrams);
    }

    [Fact]
    public async Task Queue_order_can_be_changed()
    {
        var w = await SetUpAsync(quantity: 3);
        for (var i = 0; i < 3; i++)
        {
            await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        }

        var ids = (await AllJobsAsync()).Select(j => j.Id).ToList();
        Assert.Equal(QueueResult.Done, await Jobs(s => s.MoveAsync(ids[2], up: true)));
        Assert.Equal(QueueResult.Done, await Jobs(s => s.MoveAsync(ids[0], up: true)));

        var order = QueuePlanner.Ordered(await AllJobsAsync()).Select(j => j.Id);
        Assert.Equal([ids[0], ids[2], ids[1]], order);
    }

    [Fact]
    public async Task Queued_items_are_locked_and_cancelling_the_order_clears_the_queue()
    {
        var w = await SetUpAsync(quantity: 2);
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        var item = Assert.Single((await FindOrderAsync(w.OrderId)).Items);

        Assert.Equal(OrderResult.HasJobs, await Orders(s => s.SaveItemAsync(w.OrderId, w.ItemId, OrderItemInput.From(item))));
        Assert.Equal(OrderResult.HasJobs, await Orders(s => s.DeleteItemAsync(w.OrderId, w.ItemId)));
        Assert.Equal(OrderResult.HasJobs, await Orders(s => s.ChangeStatusAsync(w.OrderId, OrderStatus.New, null)));

        Assert.Equal(OrderResult.Done, await Orders(s => s.ChangeStatusAsync(w.OrderId, OrderStatus.Cancelled, null)));
        Assert.All(await AllJobsAsync(), j => Assert.Equal(PrintJobStatus.Cancelled, j.Status));
    }

    [Fact]
    public async Task Order_cannot_be_cancelled_while_printing()
    {
        var w = await SetUpAsync();
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 1)));
        var jobId = await SingleJobIdAsync();
        await Jobs(s => s.StartAsync(jobId));

        Assert.Equal(OrderResult.PrintingNow, await Orders(s => s.ChangeStatusAsync(w.OrderId, OrderStatus.Cancelled, null)));
    }

    [Fact]
    public async Task Board_warns_about_shortage_and_due_date_and_lists_unplanned_units()
    {
        var w = await SetUpAsync(quantity: 30, dueDate: DateOnly.FromDateTime(DateTime.Today));
        await Jobs(s => s.CreateAsync(w.ItemId, JobInput(w, 25)));

        var board = await Jobs(s => s.GetBoardAsync(DateTime.UtcNow));

        var shortage = Assert.Single(board.Shortages);
        Assert.Equal(1250m, shortage.NeededGrams);
        Assert.Equal(1000m, shortage.AvailableGrams);
        var queue = Assert.Single(board.Printers);
        var warnings = queue.JobWarnings[queue.Jobs[0].Job.Id];
        Assert.Contains(warnings, x => x.StartsWith("На котушці"));
        Assert.Contains(warnings, x => x.StartsWith("Завершиться після терміну"));
        Assert.Equal(5, Assert.Single(board.Unplanned).UnplannedQuantity);
    }

    private record Workshop(int OrderId, int ItemId, int PrinterId, int SpoolId);

    /// <param name="spoolId">0 for no spool; null for the workshop spool.</param>
    private static PrintJobInput JobInput(Workshop w, int quantity, int? printerId = null, int? spoolId = null) => new()
    {
        PrinterId = printerId ?? w.PrinterId,
        SpoolId = spoolId == 0 ? null : spoolId ?? w.SpoolId,
        Quantity = quantity,
    };

    /// <summary>A printer, a 1 kg spool and an order with one item of 50 g and 10 hours per unit.</summary>
    private async Task<Workshop> SetUpAsync(int quantity = 1, bool schedule = true, DateOnly? dueDate = null)
    {
        var materialId = await AddMaterialAsync("PLA");
        var printerId = await AddPrinterAsync("Prusa", 250);
        var spoolId = await AddSpoolAsync(materialId);
        int customerId;
        await using (var db = _database.CreateContext())
        {
            var customer = new Customer { FullName = "Test customer", CreatedAtUtc = DateTime.UtcNow };
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            customerId = customer.Id;
        }

        var orderId = (await Orders(s => s.CreateAsync(new OrderInput { CustomerId = customerId, DueDate = dueDate })))!.Id;
        var input = new OrderItemInput
        {
            Name = "Bracket",
            MaterialId = materialId,
            PrinterId = printerId,
            Quantity = quantity,
            PrintHours = 10,
            PrintMinutes = 0,
            WeightGrams = 50,
            LaborMinutes = 0,
            ExtraCost = 0,
            SizeXMm = 100,
            SizeYMm = 100,
            SizeZMm = 100,
        };
        Assert.Equal(OrderResult.Done, await Orders(s => s.SaveItemAsync(orderId, null, input)));
        if (schedule)
        {
            Assert.Equal(OrderResult.Done, await Orders(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null)));
        }

        var itemId = Assert.Single((await FindOrderAsync(orderId)).Items).Id;
        return new Workshop(orderId, itemId, printerId, spoolId);
    }

    private async Task<int> AddMaterialAsync(string type)
    {
        await using var db = _database.CreateContext();
        var material = new Material { Type = type, Color = $"Color {Guid.NewGuid()}", PricePerKg = 800 };
        db.Materials.Add(material);
        await db.SaveChangesAsync();
        return material.Id;
    }

    private async Task<int> AddPrinterAsync(string name, int size)
    {
        await using var db = _database.CreateContext();
        var printer = new Printer
        {
            Name = $"{name} {Guid.NewGuid()}", Model = "Test", PowerWatts = 200, HourlyRate = 10,
            BuildWidthMm = size, BuildDepthMm = size, BuildHeightMm = size,
        };
        db.Printers.Add(printer);
        await db.SaveChangesAsync();
        return printer.Id;
    }

    private async Task<int> AddSpoolAsync(int materialId)
    {
        await using var db = _database.CreateContext();
        var spool = await new InventoryService(db).ReceiveAsync(new ReceiveSpoolInput
        {
            MaterialId = materialId,
            Grams = 1000,
            ReceivedOn = DateOnly.FromDateTime(DateTime.Today),
        });
        return spool!.Id;
    }

    private async Task<MaterialSpool> SpoolAsync(int id)
    {
        await using var db = _database.CreateContext();
        return (await new InventoryService(db).FindSpoolAsync(id))!;
    }

    private async Task<List<PrintJob>> AllJobsAsync()
    {
        await using var db = _database.CreateContext();
        return await db.PrintJobs.AsNoTracking().OrderBy(j => j.Id).ToListAsync();
    }

    private async Task<int> SingleJobIdAsync() => Assert.Single(await AllJobsAsync()).Id;

    private async Task<Order> FindOrderAsync(int id) => (await Orders(s => s.FindAsync(id)))!;

    private async Task<T> Jobs<T>(Func<PrintJobService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new PrintJobService(db));
    }

    private async Task<T> Orders<T>(Func<OrderService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new OrderService(db, _files.Storage));
    }
}
