using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Infrastructure;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Inventory;

namespace PrintFlow.Services.Queue;

/// <summary>Plans, starts and finishes print jobs, and writes off the material they use.</summary>
public class PrintJobService(AppDbContext db)
{
    /// <summary>Jobs can be planned for these orders only.</summary>
    public static bool AcceptsJobs(OrderStatus status) => status is OrderStatus.Scheduled or OrderStatus.InProgress;

    public async Task<QueueBoard> GetBoardAsync(DateTime nowUtc)
    {
        var printers = await db.Printers.AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        var openJobs = await db.PrintJobs.AsNoTracking()
            .Where(j => j.Status == PrintJobStatus.Queued || j.Status == PrintJobStatus.Printing)
            .Include(j => j.OrderItem).ThenInclude(i => i.Order).ThenInclude(o => o.Customer)
            .Include(j => j.OrderItem).ThenInclude(i => i.Material)
            .Include(j => j.Spool)
            .ToListAsync();

        var queues = printers
            .Where(p => p.IsActive || openJobs.Any(j => j.PrinterId == p.Id))
            .Select(p => BuildQueue(p, openJobs.Where(j => j.PrinterId == p.Id).ToList(), nowUtc))
            .ToList();

        var stock = await GetStockAsync();
        var shortages = openJobs
            .GroupBy(j => j.OrderItem.MaterialId)
            .Select(g => new MaterialShortage(
                g.First().OrderItem.Material,
                g.Sum(j => QueuePlanner.EstimatedGrams(j.OrderItem, j.Quantity)),
                stock.GetValueOrDefault(g.Key)))
            .Where(s => s.NeededGrams > s.AvailableGrams)
            .ToList();

        var activeItems = await db.OrderItems.AsNoTracking()
            .Where(i => i.Order.Status == OrderStatus.Scheduled || i.Order.Status == OrderStatus.InProgress)
            .Include(i => i.Order).ThenInclude(o => o.Customer)
            .Include(i => i.Material)
            .Include(i => i.PrintJobs)
            .ToListAsync();
        var unplanned = activeItems
            .Where(i => i.UnplannedQuantity > 0)
            .OrderBy(i => i.Order.DueDate ?? DateOnly.MaxValue).ThenBy(i => i.OrderId).ThenBy(i => i.Id)
            .ToList();

        return new QueueBoard(queues, shortages, unplanned);
    }

    public Task<PrintJob?> FindAsync(int id) =>
        db.PrintJobs.AsNoTrackingWithIdentityResolution()
            .Include(j => j.OrderItem).ThenInclude(i => i.Order).ThenInclude(o => o.Customer)
            .Include(j => j.OrderItem).ThenInclude(i => i.Material)
            .Include(j => j.OrderItem).ThenInclude(i => i.PrintJobs)
            .Include(j => j.Printer)
            .Include(j => j.Spool)
            .FirstOrDefaultAsync(j => j.Id == id);

    /// <summary>Returns the item with its order, material and jobs, for planning a new job.</summary>
    public Task<OrderItem?> FindItemAsync(int itemId) =>
        db.OrderItems.AsNoTracking()
            .Include(i => i.Order).ThenInclude(o => o.Customer)
            .Include(i => i.Material)
            .Include(i => i.PrintJobs)
            .FirstOrDefaultAsync(i => i.Id == itemId);

    /// <summary>Spools of the material that are not archived and not empty, plus <paramref name="currentSpoolId"/>.</summary>
    public Task<List<MaterialSpool>> GetSpoolsAsync(int materialId, int? currentSpoolId) =>
        db.Spools.AsNoTracking()
            .Where(s => s.MaterialId == materialId && ((!s.IsArchived && s.RemainingGrams > 0) || s.Id == currentSpoolId))
            .OrderBy(s => s.ReceivedOn).ThenBy(s => s.Id)
            .ToListAsync();

    public async Task<QueueResult> CreateAsync(int itemId, PrintJobInput input)
    {
        var item = await db.OrderItems.Include(i => i.Order).Include(i => i.PrintJobs).FirstOrDefaultAsync(i => i.Id == itemId);
        if (item is null)
        {
            return QueueResult.NotFound;
        }

        if (!AcceptsJobs(item.Order.Status))
        {
            return QueueResult.OrderNotActive;
        }

        if (input.Quantity > item.UnplannedQuantity)
        {
            return QueueResult.TooMany;
        }

        if (await CheckPrinterAndSpoolAsync(item, input, keptSpoolId: null) is { } problem)
        {
            return problem;
        }

        db.PrintJobs.Add(new PrintJob
        {
            OrderItemId = item.Id,
            PrinterId = input.PrinterId!.Value,
            SpoolId = input.SpoolId,
            Quantity = input.Quantity!.Value,
            Status = PrintJobStatus.Queued,
            QueuePosition = await NextPositionAsync(input.PrinterId.Value),
            CreatedAtUtc = DateTime.UtcNow,
            Note = Clean(input.Note),
        });
        return await SaveAsync();
    }

    /// <summary>Changes a queued job. Moving it to another printer puts it at the end of that queue.</summary>
    public async Task<QueueResult> UpdateAsync(int id, PrintJobInput input)
    {
        var job = await db.PrintJobs.Include(j => j.OrderItem).ThenInclude(i => i.PrintJobs).FirstOrDefaultAsync(j => j.Id == id);
        if (job is null)
        {
            return QueueResult.NotFound;
        }

        if (job.Status != PrintJobStatus.Queued)
        {
            return QueueResult.WrongState;
        }

        if (input.Quantity > job.OrderItem.UnplannedQuantity + job.Quantity)
        {
            return QueueResult.TooMany;
        }

        if (await CheckPrinterAndSpoolAsync(job.OrderItem, input, job.SpoolId) is { } problem)
        {
            return problem;
        }

        if (job.PrinterId != input.PrinterId)
        {
            job.PrinterId = input.PrinterId!.Value;
            job.QueuePosition = await NextPositionAsync(job.PrinterId);
        }

        job.Quantity = input.Quantity!.Value;
        job.SpoolId = input.SpoolId;
        job.Note = Clean(input.Note);
        return await SaveAsync(job);
    }

    /// <summary>Moves a queued job one place earlier (<paramref name="up"/>) or later in its printer's queue.</summary>
    public async Task<QueueResult> MoveAsync(int id, bool up)
    {
        var job = await db.PrintJobs.FindAsync(id);
        if (job is null)
        {
            return QueueResult.NotFound;
        }

        if (job.Status != PrintJobStatus.Queued)
        {
            return QueueResult.WrongState;
        }

        var queue = QueuePlanner.Ordered(await db.PrintJobs
            .Where(j => j.PrinterId == job.PrinterId && j.Status == PrintJobStatus.Queued)
            .ToListAsync()).ToList();
        var index = queue.IndexOf(job);
        var target = up ? index - 1 : index + 1;
        if (target < 0 || target >= queue.Count)
        {
            return QueueResult.Done;
        }

        (queue[index], queue[target]) = (queue[target], queue[index]);
        for (var i = 0; i < queue.Count; i++)
        {
            queue[i].QueuePosition = i + 1;
        }

        return await SaveAsync(job);
    }

    /// <summary>Starts printing. The first job of a scheduled order moves the order to In Progress.</summary>
    public async Task<QueueResult> StartAsync(int id)
    {
        var job = await db.PrintJobs
            .Include(j => j.Printer)
            .Include(j => j.Spool)
            .Include(j => j.OrderItem).ThenInclude(i => i.Order)
            .FirstOrDefaultAsync(j => j.Id == id);
        if (job is null)
        {
            return QueueResult.NotFound;
        }

        if (job.Status != PrintJobStatus.Queued || !AcceptsJobs(job.OrderItem.Order.Status))
        {
            return QueueResult.WrongState;
        }

        if (!job.Printer.IsActive || job.Printer.Status != PrinterStatus.Available)
        {
            return QueueResult.PrinterUnavailable;
        }

        if (await db.PrintJobs.AnyAsync(j => j.PrinterId == job.PrinterId && j.Status == PrintJobStatus.Printing))
        {
            return QueueResult.PrinterBusy;
        }

        if (job.Spool is null)
        {
            return QueueResult.NoSpool;
        }

        if (job.Spool.IsArchived)
        {
            return QueueResult.InvalidSpool;
        }

        var now = DateTime.UtcNow;
        job.Status = PrintJobStatus.Printing;
        job.StartedAtUtc = now;

        var order = job.OrderItem.Order;
        if (order.Status == OrderStatus.Scheduled)
        {
            order.StatusHistory.Add(new OrderStatusChange
            {
                FromStatus = order.Status,
                ToStatus = OrderStatus.InProgress,
                ChangedAtUtc = now,
                Note = $"Почато друк: {job.OrderItem.Name}",
            });
            order.Status = OrderStatus.InProgress;
        }

        return await SaveAsync();
    }

    /// <summary>
    /// Ends a printing job as printed or failed and writes off the material used. After a failure
    /// the units return to the item, and a new job for them can be put first in the same queue.
    /// </summary>
    public async Task<QueueResult> FinishAsync(int id, bool printed, FinishJobInput input)
    {
        var job = await db.PrintJobs.Include(j => j.Spool).Include(j => j.OrderItem).FirstOrDefaultAsync(j => j.Id == id);
        if (job is null)
        {
            return QueueResult.NotFound;
        }

        if (job.Status != PrintJobStatus.Printing)
        {
            return QueueResult.WrongState;
        }

        var grams = input.UsedGrams!.Value;
        if (grams > 0)
        {
            var note = $"Завдання друку №{job.Id}: {job.OrderItem.Name}{(printed ? "" : ", брак")}";
            switch (InventoryService.Consume(job.Spool!, grams, note))
            {
                case StockResult.InsufficientStock:
                    return QueueResult.InsufficientStock;
                case { }:
                    return QueueResult.InvalidSpool;
            }
        }

        job.Status = printed ? PrintJobStatus.Done : PrintJobStatus.Failed;
        job.FinishedAtUtc = DateTime.UtcNow;
        job.UsedGrams = grams;
        job.Note = Clean(input.Note) ?? job.Note;

        if (!printed && input.Requeue)
        {
            var first = await db.PrintJobs
                .Where(j => j.PrinterId == job.PrinterId && j.Status == PrintJobStatus.Queued)
                .MinAsync(j => (int?)j.QueuePosition) ?? 1;
            db.PrintJobs.Add(new PrintJob
            {
                OrderItemId = job.OrderItemId,
                PrinterId = job.PrinterId,
                SpoolId = job.Spool is { IsArchived: false, RemainingGrams: > 0 } ? job.SpoolId : null,
                Quantity = job.Quantity,
                Status = PrintJobStatus.Queued,
                QueuePosition = first - 1,
                CreatedAtUtc = DateTime.UtcNow,
                Note = $"Повтор після браку завдання №{job.Id}",
            });
        }

        return await SaveAsync();
    }

    /// <summary>Removes a queued job from the queue. Its units return to the item.</summary>
    public async Task<QueueResult> CancelAsync(int id)
    {
        var job = await db.PrintJobs.FindAsync(id);
        if (job is null)
        {
            return QueueResult.NotFound;
        }

        if (job.Status != PrintJobStatus.Queued)
        {
            return QueueResult.WrongState;
        }

        job.Status = PrintJobStatus.Cancelled;
        job.FinishedAtUtc = DateTime.UtcNow;
        return await SaveAsync();
    }

    private PrinterQueue BuildQueue(Printer printer, List<PrintJob> jobs, DateTime nowUtc)
    {
        var printerWarning = !printer.IsActive
            ? "Принтер неактивний: перенесіть його завдання на інший."
            : printer.Status != PrinterStatus.Available
                ? $"Принтер має стан «{printer.Status.GetDisplayName()}»: завдання не почнуться."
                : null;

        var planned = QueuePlanner.Plan(jobs, nowUtc);
        var warnings = planned.ToDictionary(p => p.Job.Id, p => JobWarnings(p, printer));
        return new PrinterQueue(printer, printerWarning, planned, warnings);
    }

    private static List<string> JobWarnings(PlannedJob planned, Printer printer)
    {
        var job = planned.Job;
        var item = job.OrderItem;
        var warnings = new List<string>();

        if (!item.FitsIn(printer))
        {
            warnings.Add("Модель більша за камеру принтера.");
        }

        if (job.Spool is null)
        {
            warnings.Add("Не вибрано котушку.");
        }
        else if (job.Spool.IsArchived)
        {
            warnings.Add($"Котушка №{job.Spool.Id} в архіві.");
        }
        else if (job.Status == PrintJobStatus.Queued && job.Spool.RemainingGrams < QueuePlanner.EstimatedGrams(item, job.Quantity))
        {
            warnings.Add($"На котушці №{job.Spool.Id} {Formats.Grams(job.Spool.RemainingGrams)}, потрібно близько {Formats.Grams(QueuePlanner.EstimatedGrams(item, job.Quantity))}.");
        }

        if (item.Order.DueDate is { } due && DateOnly.FromDateTime(planned.EndUtc.ToLocalTime()) > due)
        {
            warnings.Add($"Завершиться після терміну замовлення ({due:d}).");
        }

        if (planned.Overrun)
        {
            warnings.Add("Друк триває довше, ніж оцінено.");
        }

        return warnings;
    }

    private async Task<QueueResult?> CheckPrinterAndSpoolAsync(OrderItem item, PrintJobInput input, int? keptSpoolId)
    {
        var printer = await db.Printers.FindAsync(input.PrinterId);
        if (printer is not { IsActive: true })
        {
            return QueueResult.InvalidPrinter;
        }

        if (!item.FitsIn(printer))
        {
            return QueueResult.DoesNotFit;
        }

        if (input.SpoolId is { } spoolId
            && !await db.Spools.AnyAsync(s => s.Id == spoolId && s.MaterialId == item.MaterialId && (!s.IsArchived || s.Id == keptSpoolId)))
        {
            return QueueResult.InvalidSpool;
        }

        return null;
    }

    private async Task<Dictionary<int, decimal>> GetStockAsync()
    {
        // Summed here because SQLite has no exact decimal type.
        var balances = await db.Spools.Where(s => !s.IsArchived).Select(s => new { s.MaterialId, s.RemainingGrams }).ToListAsync();
        return balances.GroupBy(b => b.MaterialId).ToDictionary(g => g.Key, g => g.Sum(b => b.RemainingGrams));
    }

    private async Task<int> NextPositionAsync(int printerId) =>
        (await db.PrintJobs
            .Where(j => j.PrinterId == printerId && j.Status == PrintJobStatus.Queued)
            .MaxAsync(j => (int?)j.QueuePosition) ?? 0) + 1;

    private static string? Clean(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();

    /// <param name="checkedJob">A job whose status did not change, but which must still not have changed meanwhile.</param>
    private async Task<QueueResult> SaveAsync(PrintJob? checkedJob = null)
    {
        if (checkedJob is not null)
        {
            db.Entry(checkedJob).Property(j => j.Status).IsModified = true;
        }

        try
        {
            await db.SaveChangesAsync();
            return QueueResult.Done;
        }
        catch (DbUpdateConcurrencyException)
        {
            return QueueResult.Conflict;
        }
    }
}
