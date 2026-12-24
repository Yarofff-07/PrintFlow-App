using PrintFlow.Models.Enums;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Statistics;

/// <summary>A range of whole local days, both ends included.</summary>
public record StatPeriod(DateOnly From, DateOnly To)
{
    public DateTime FromUtc => From.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();

    /// <summary>The start of the day after <see cref="To"/>.</summary>
    public DateTime ToUtc => To.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();

    public static StatPeriod Month(DateOnly day) => new(new DateOnly(day.Year, day.Month, 1), new DateOnly(day.Year, day.Month, 1).AddMonths(1).AddDays(-1));
}

/// <param name="Revenue">The fixed prices of the completed orders.</param>
/// <param name="OnTime">Completed orders finished on or before their due date, or without one.</param>
public record OrderStats(int Completed, int Cancelled, decimal Revenue, int OnTime)
{
    public decimal? AverageOrder => Completed > 0 ? Math.Round(Revenue / Completed, 2) : null;

    public decimal? OnTimeShare => Completed > 0 ? (decimal)OnTime / Completed : null;
}

/// <param name="UsedGrams">All write-offs from the stock ledger, including failed prints and manual ones.</param>
/// <param name="FailedGrams">The part of <paramref name="UsedGrams"/> used by failed print jobs.</param>
/// <param name="Cost">The used grams at the material's current price per kilogram.</param>
public record MaterialUse(Material Material, decimal UsedGrams, decimal FailedGrams, decimal Cost);

/// <param name="PrintHours">Printing time inside the period, including jobs still printing.</param>
/// <param name="Utilization">Print hours as a share of the period's hours up to now.</param>
public record PrinterUse(Printer Printer, decimal PrintHours, decimal Utilization, int DoneJobs, int FailedJobs);

/// <param name="FailedShare">Failed jobs as a share of the jobs finished in the period.</param>
public record FailureStats(int DoneJobs, int FailedJobs, decimal FailedGrams, decimal UsedGrams)
{
    public decimal? FailedShare => DoneJobs + FailedJobs > 0 ? (decimal)FailedJobs / (DoneJobs + FailedJobs) : null;

    public decimal? FailedGramsShare => UsedGrams > 0 ? FailedGrams / UsedGrams : null;
}

public record StatisticsReport(StatPeriod Period, OrderStats Orders, List<MaterialUse> Materials, List<PrinterUse> Printers, FailureStats Failures);

/// <param name="Printing">The job printing now, with its item and order, or null.</param>
public record PrinterNow(Printer Printer, PrintJob? Printing, DateTime? EndsUtc, int QueuedJobs);

/// <param name="ActiveOrders">Orders that are not closed, by status.</param>
/// <param name="Overdue">Open orders past their due date, the most overdue first.</param>
public record Dashboard(IReadOnlyDictionary<OrderStatus, int> ActiveOrders, List<Order> Overdue, List<PrinterNow> Printers);
