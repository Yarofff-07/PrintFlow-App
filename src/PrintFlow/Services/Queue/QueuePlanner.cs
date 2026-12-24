using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;

namespace PrintFlow.Services.Queue;

/// <param name="Overrun">The job is printing longer than estimated, so its end is unknown and shown as now.</param>
public record PlannedJob(PrintJob Job, DateTime StartUtc, DateTime EndUtc, bool Overrun);

/// <summary>Works out when the jobs of one printer start and end, one after another.</summary>
public static class QueuePlanner
{
    /// <param name="openJobs">The printer's printing and queued jobs, loaded with their items.</param>
    public static List<PlannedJob> Plan(IEnumerable<PrintJob> openJobs, DateTime nowUtc)
    {
        var planned = new List<PlannedJob>();
        var next = nowUtc;

        foreach (var job in openJobs.Where(j => j.Status == PrintJobStatus.Printing).OrderBy(j => j.StartedAtUtc))
        {
            var start = job.StartedAtUtc ?? nowUtc;
            var end = start.AddMinutes(job.EstimatedMinutes);
            var overrun = end < nowUtc;
            planned.Add(new PlannedJob(job, start, overrun ? nowUtc : end, overrun));
            next = Max(next, overrun ? nowUtc : end);
        }

        foreach (var job in Ordered(openJobs.Where(j => j.Status == PrintJobStatus.Queued)))
        {
            var end = next.AddMinutes(job.EstimatedMinutes);
            planned.Add(new PlannedJob(job, next, end, false));
            next = end;
        }

        return planned;
    }

    public static IOrderedEnumerable<PrintJob> Ordered(IEnumerable<PrintJob> jobs) =>
        jobs.OrderBy(j => j.QueuePosition).ThenBy(j => j.Id);

    /// <summary>Expected material use: the slicer weight plus the waste share saved with the item's price.</summary>
    public static decimal EstimatedGrams(OrderItem item, int quantity) =>
        Math.Round(item.WeightGramsPerUnit * quantity * (1 + (item.Cost?.WastePercent ?? 0) / 100m), 1, MidpointRounding.AwayFromZero);

    private static DateTime Max(DateTime a, DateTime b) => a > b ? a : b;
}
