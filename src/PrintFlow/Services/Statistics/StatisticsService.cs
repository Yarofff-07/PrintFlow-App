using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;

namespace PrintFlow.Services.Statistics;

/// <summary>
/// Figures for a period, each counted by the date of its event: orders by the day they were
/// completed or cancelled, material by the day it was written off, printer time by when it ran.
/// </summary>
public class StatisticsService(AppDbContext db)
{
    public async Task<StatisticsReport> GetReportAsync(StatPeriod period, DateTime nowUtc)
    {
        var (from, to) = (period.FromUtc, period.ToUtc);
        return new StatisticsReport(
            period,
            await GetOrderStatsAsync(from, to),
            await GetMaterialUseAsync(from, to),
            await GetPrinterUseAsync(from, to, nowUtc),
            await GetFailureStatsAsync(from, to));
    }

    /// <summary>What needs attention now: open orders, overdue ones and what each printer is doing.</summary>
    public async Task<Dashboard> GetDashboardAsync(DateTime nowUtc)
    {
        var open = await db.Orders.AsNoTracking()
            .Where(o => o.Status != OrderStatus.Completed && o.Status != OrderStatus.Cancelled)
            .Include(o => o.Customer)
            .ToListAsync();
        var today = DateOnly.FromDateTime(nowUtc.ToLocalTime());
        var counts = new[] { OrderStatus.New, OrderStatus.Scheduled, OrderStatus.InProgress }
            .ToDictionary(s => s, s => open.Count(o => o.Status == s));
        var overdue = open.Where(o => o.IsOverdue(today)).OrderBy(o => o.DueDate).ThenBy(o => o.Id).ToList();

        var printers = await db.Printers.AsNoTracking().Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();
        var jobs = await db.PrintJobs.AsNoTracking()
            .Where(j => j.Status == PrintJobStatus.Printing || j.Status == PrintJobStatus.Queued)
            .Include(j => j.OrderItem)
            .ToListAsync();
        var now = printers.Select(p =>
        {
            var printing = jobs.FirstOrDefault(j => j.PrinterId == p.Id && j.Status == PrintJobStatus.Printing);
            return new PrinterNow(
                p,
                printing,
                printing?.StartedAtUtc?.AddMinutes(printing.EstimatedMinutes),
                jobs.Count(j => j.PrinterId == p.Id && j.Status == PrintJobStatus.Queued));
        }).ToList();

        return new Dashboard(counts, overdue, now);
    }

    /// <summary>The hours of [start, end) that fall inside [from, to).</summary>
    public static decimal OverlapHours(DateTime start, DateTime end, DateTime from, DateTime to)
    {
        var overlap = (end < to ? end : to) - (start > from ? start : from);
        return overlap > TimeSpan.Zero ? (decimal)overlap.TotalHours : 0;
    }

    private async Task<OrderStats> GetOrderStatsAsync(DateTime from, DateTime to)
    {
        var closings = await db.OrderStatusChanges.AsNoTracking()
            .Where(c => (c.ToStatus == OrderStatus.Completed || c.ToStatus == OrderStatus.Cancelled)
                && c.ChangedAtUtc >= from && c.ChangedAtUtc < to)
            .Select(c => new { c.OrderId, c.ToStatus, c.ChangedAtUtc })
            .ToListAsync();

        var completedIds = closings.Where(c => c.ToStatus == OrderStatus.Completed).Select(c => c.OrderId).ToList();
        var completed = await db.Orders.AsNoTracking()
            .Where(o => completedIds.Contains(o.Id))
            .Include(o => o.Items)
            .ToListAsync();

        var onTime = completed.Count(o =>
            o.DueDate is not { } due
            || DateOnly.FromDateTime(closings.First(c => c.OrderId == o.Id && c.ToStatus == OrderStatus.Completed).ChangedAtUtc.ToLocalTime()) <= due);

        return new OrderStats(
            completed.Count,
            closings.Count(c => c.ToStatus == OrderStatus.Cancelled),
            completed.Sum(o => o.TotalPrice ?? 0),
            onTime);
    }

    private async Task<List<MaterialUse>> GetMaterialUseAsync(DateTime from, DateTime to)
    {
        var writeOffs = await db.StockTransactions.AsNoTracking()
            .Where(t => t.Type == StockTransactionType.Consumption && t.CreatedAtUtc >= from && t.CreatedAtUtc < to)
            .Select(t => new { t.Spool.MaterialId, t.QuantityGrams })
            .ToListAsync();
        var failed = await db.PrintJobs.AsNoTracking()
            .Where(j => j.Status == PrintJobStatus.Failed && j.FinishedAtUtc >= from && j.FinishedAtUtc < to)
            .Select(j => new { j.OrderItem.MaterialId, j.UsedGrams })
            .ToListAsync();

        var materialIds = writeOffs.Select(w => w.MaterialId).Distinct().ToList();
        var materials = await db.Materials.AsNoTracking().Where(m => materialIds.Contains(m.Id)).ToDictionaryAsync(m => m.Id);

        // Summed here because SQLite has no exact decimal type.
        return writeOffs
            .GroupBy(w => w.MaterialId)
            .Select(g =>
            {
                var material = materials[g.Key];
                var used = -g.Sum(w => w.QuantityGrams);
                return new MaterialUse(
                    material,
                    used,
                    failed.Where(f => f.MaterialId == g.Key).Sum(f => f.UsedGrams ?? 0),
                    Math.Round(used / 1000m * material.PricePerKg, 2));
            })
            .OrderByDescending(m => m.UsedGrams)
            .ToList();
    }

    private async Task<List<PrinterUse>> GetPrinterUseAsync(DateTime from, DateTime to, DateTime nowUtc)
    {
        var printers = await db.Printers.AsNoTracking().OrderBy(p => p.Name).ToListAsync();
        var jobs = await db.PrintJobs.AsNoTracking()
            .Where(j => j.StartedAtUtc != null && j.StartedAtUtc < to && (j.FinishedAtUtc == null || j.FinishedAtUtc > from))
            .Select(j => new { j.PrinterId, j.Status, Start = j.StartedAtUtc!.Value, j.FinishedAtUtc })
            .ToListAsync();

        // Hours that have already passed: a period ending in the future is measured only up to now.
        var periodEnd = to < nowUtc ? to : nowUtc;
        var periodHours = periodEnd > from ? (decimal)(periodEnd - from).TotalHours : 0;

        return printers
            .Select(p =>
            {
                var own = jobs.Where(j => j.PrinterId == p.Id).ToList();
                var hours = own.Sum(j => OverlapHours(j.Start, j.FinishedAtUtc ?? nowUtc, from, periodEnd));
                bool FinishedIn(DateTime? at) => at >= from && at < to;
                return new PrinterUse(
                    p,
                    Math.Round(hours, 1),
                    periodHours > 0 ? Math.Min(1, hours / periodHours) : 0,
                    own.Count(j => j.Status == PrintJobStatus.Done && FinishedIn(j.FinishedAtUtc)),
                    own.Count(j => j.Status == PrintJobStatus.Failed && FinishedIn(j.FinishedAtUtc)));
            })
            .Where(p => p.Printer.IsActive || p.PrintHours > 0)
            .ToList();
    }

    private async Task<FailureStats> GetFailureStatsAsync(DateTime from, DateTime to)
    {
        var finished = await db.PrintJobs.AsNoTracking()
            .Where(j => (j.Status == PrintJobStatus.Done || j.Status == PrintJobStatus.Failed) && j.FinishedAtUtc >= from && j.FinishedAtUtc < to)
            .Select(j => new { j.Status, j.UsedGrams })
            .ToListAsync();

        return new FailureStats(
            finished.Count(j => j.Status == PrintJobStatus.Done),
            finished.Count(j => j.Status == PrintJobStatus.Failed),
            finished.Where(j => j.Status == PrintJobStatus.Failed).Sum(j => j.UsedGrams ?? 0),
            finished.Sum(j => j.UsedGrams ?? 0));
    }
}
