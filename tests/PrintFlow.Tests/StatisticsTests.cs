using Microsoft.EntityFrameworkCore;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Queue;
using PrintFlow.Services.Statistics;

namespace PrintFlow.Tests;

public sealed class StatisticsTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestFileStorage _files = new();
    private int _materialId, _printerId, _spoolId, _customerId;

    public void Dispose()
    {
        _database.Dispose();
        _files.Dispose();
    }

    [Fact]
    public void Overlap_counts_only_the_hours_inside_the_period()
    {
        var from = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = from.AddDays(1);

        Assert.Equal(5m, StatisticsService.OverlapHours(from.AddHours(-3), from.AddHours(5), from, to));
        Assert.Equal(2m, StatisticsService.OverlapHours(to.AddHours(-2), to.AddHours(4), from, to));
        Assert.Equal(0m, StatisticsService.OverlapHours(to.AddHours(1), to.AddHours(4), from, to));
    }

    [Fact]
    public async Task Report_counts_orders_material_and_failures_of_the_period()
    {
        await SetUpAsync();
        var orderId = await CreateScheduledOrderAsync(quantity: 2);
        var itemId = (await FindOrderAsync(orderId)).Items[0].Id;
        await PrintAsync(itemId, 1, grams: 100, printed: true);
        await PrintAsync(itemId, 1, grams: 20, printed: false);
        await PrintAsync(itemId, 1, grams: 50, printed: true);
        Assert.Equal(OrderResult.Done, await Orders(s => s.ChangeStatusAsync(orderId, OrderStatus.Completed, null)));
        var cancelledId = await CreateScheduledOrderAsync(quantity: 1);
        await Orders(s => s.ChangeStatusAsync(cancelledId, OrderStatus.Cancelled, null));
        await using (var db = _database.CreateContext())
        {
            await new InventoryService(db).ConsumeAsync(_spoolId, 30, "test piece");
        }

        var report = await ReportAsync(StatPeriod.Month(DateOnly.FromDateTime(DateTime.Today)));

        var order = await FindOrderAsync(orderId);
        Assert.Equal(1, report.Orders.Completed);
        Assert.Equal(1, report.Orders.Cancelled);
        Assert.Equal(order.TotalPrice, report.Orders.Revenue);
        Assert.Equal(1m, report.Orders.OnTimeShare);

        var material = Assert.Single(report.Materials);
        Assert.Equal(200m, material.UsedGrams);
        Assert.Equal(20m, material.FailedGrams);
        Assert.Equal(160m, material.Cost);

        Assert.Equal(2, report.Failures.DoneJobs);
        Assert.Equal(1, report.Failures.FailedJobs);
        Assert.Equal(20m / 170m, report.Failures.FailedGramsShare);
        var printer = Assert.Single(report.Printers);
        Assert.Equal(2, printer.DoneJobs);
        Assert.Equal(1, printer.FailedJobs);
    }

    [Fact]
    public async Task Another_period_does_not_include_todays_events()
    {
        await SetUpAsync();
        var orderId = await CreateScheduledOrderAsync(quantity: 1);
        await PrintAsync((await FindOrderAsync(orderId)).Items[0].Id, 1, grams: 40, printed: true);
        await Orders(s => s.ChangeStatusAsync(orderId, OrderStatus.Completed, null));

        var report = await ReportAsync(StatPeriod.Month(DateOnly.FromDateTime(DateTime.Today).AddMonths(-1)));

        Assert.Equal(0, report.Orders.Completed);
        Assert.Empty(report.Materials);
        Assert.Null(report.Failures.FailedShare);
        Assert.Equal(0m, Assert.Single(report.Printers).PrintHours);
    }

    [Fact]
    public async Task Utilization_is_print_time_over_the_period()
    {
        await SetUpAsync();
        var orderId = await CreateScheduledOrderAsync(quantity: 2);
        var itemId = (await FindOrderAsync(orderId)).Items[0].Id;
        await PrintAsync(itemId, 1, grams: 10, printed: true);
        await PrintAsync(itemId, 1, grams: 10, printed: true);

        // Move the two jobs into November: one fully inside, one started the evening before.
        var period = new StatPeriod(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        await using (var db = _database.CreateContext())
        {
            var jobs = await db.PrintJobs.OrderBy(j => j.Id).ToListAsync();
            jobs[0].StartedAtUtc = period.FromUtc.AddDays(3);
            jobs[0].FinishedAtUtc = period.FromUtc.AddDays(3).AddHours(10);
            jobs[1].StartedAtUtc = period.FromUtc.AddHours(-3);
            jobs[1].FinishedAtUtc = period.FromUtc.AddHours(5);
            await db.SaveChangesAsync();
        }

        var report = await ReportAsync(period);

        var use = Assert.Single(report.Printers);
        Assert.Equal(15m, use.PrintHours);
        Assert.Equal(15m / (decimal)(period.ToUtc - period.FromUtc).TotalHours, use.Utilization);
        Assert.Equal(2, use.DoneJobs);
    }

    [Fact]
    public async Task Dashboard_shows_open_orders_overdue_ones_and_printing_jobs()
    {
        await SetUpAsync();
        var printing = await CreateScheduledOrderAsync(quantity: 1, due: DateOnly.FromDateTime(DateTime.Today).AddDays(-2));
        await CreateScheduledOrderAsync(quantity: 1);
        var itemId = (await FindOrderAsync(printing)).Items[0].Id;
        await Jobs(s => s.CreateAsync(itemId, new PrintJobInput { PrinterId = _printerId, SpoolId = _spoolId, Quantity = 1 }));
        await Jobs(async s => await s.StartAsync((await s.GetBoardAsync(DateTime.UtcNow)).Printers[0].Jobs[0].Job.Id));

        var dashboard = await Stats(s => s.GetDashboardAsync(DateTime.UtcNow));

        Assert.Equal(1, dashboard.ActiveOrders[OrderStatus.Scheduled]);
        Assert.Equal(1, dashboard.ActiveOrders[OrderStatus.InProgress]);
        Assert.Equal(printing, Assert.Single(dashboard.Overdue).Id);
        var printer = Assert.Single(dashboard.Printers);
        Assert.Equal(itemId, printer.Printing!.OrderItemId);
        Assert.NotNull(printer.EndsUtc);
    }

    private async Task SetUpAsync()
    {
        await using var db = _database.CreateContext();
        var material = new Material { Type = "PLA", Color = "Black", PricePerKg = 800 };
        var printer = new Printer { Name = "Prusa", Model = "MK4", PowerWatts = 200, HourlyRate = 20, BuildWidthMm = 250, BuildDepthMm = 210, BuildHeightMm = 220 };
        var customer = new Customer { FullName = "Test customer", CreatedAtUtc = DateTime.UtcNow };
        db.AddRange(material, printer, customer);
        await db.SaveChangesAsync();
        (_materialId, _printerId, _customerId) = (material.Id, printer.Id, customer.Id);
        var spool = await new InventoryService(db).ReceiveAsync(new ReceiveSpoolInput { MaterialId = material.Id, Grams = 1000, ReceivedOn = DateOnly.FromDateTime(DateTime.Today) });
        _spoolId = spool!.Id;
    }

    private async Task<int> CreateScheduledOrderAsync(int quantity, DateOnly? due = null)
    {
        var orderId = (await Orders(s => s.CreateAsync(new OrderInput { CustomerId = _customerId, DueDate = due })))!.Id;
        await Orders(s => s.SaveItemAsync(orderId, null, new OrderItemInput
        {
            Name = "Bracket", MaterialId = _materialId, PrinterId = _printerId, Quantity = quantity,
            PrintHours = 1, PrintMinutes = 0, WeightGrams = 40, LaborMinutes = 0, ExtraCost = 0,
            SizeXMm = 10, SizeYMm = 10, SizeZMm = 10,
        }));
        Assert.Equal(OrderResult.Done, await Orders(s => s.ChangeStatusAsync(orderId, OrderStatus.Scheduled, null)));
        return orderId;
    }

    /// <summary>Queues, starts and finishes one job.</summary>
    private async Task PrintAsync(int itemId, int quantity, decimal grams, bool printed)
    {
        Assert.Equal(QueueResult.Done, await Jobs(s => s.CreateAsync(itemId, new PrintJobInput { PrinterId = _printerId, SpoolId = _spoolId, Quantity = quantity })));
        int jobId;
        await using (var db = _database.CreateContext())
        {
            jobId = await db.PrintJobs.Where(j => j.Status == PrintJobStatus.Queued).MaxAsync(j => j.Id);
        }

        Assert.Equal(QueueResult.Done, await Jobs(s => s.StartAsync(jobId)));
        Assert.Equal(QueueResult.Done, await Jobs(s => s.FinishAsync(jobId, printed, new FinishJobInput { UsedGrams = grams, Requeue = false })));
    }

    private Task<StatisticsReport> ReportAsync(StatPeriod period) => Stats(s => s.GetReportAsync(period, DateTime.UtcNow));

    private async Task<Order> FindOrderAsync(int id) => (await Orders(s => s.FindAsync(id)))!;

    private async Task<T> Stats<T>(Func<StatisticsService, Task<T>> action)
    {
        await using var db = _database.CreateContext();
        return await action(new StatisticsService(db));
    }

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
