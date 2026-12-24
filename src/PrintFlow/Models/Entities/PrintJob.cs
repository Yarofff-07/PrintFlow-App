using PrintFlow.Models.Enums;

namespace PrintFlow.Models.Entities;

/// <summary>Printing some or all units of one order item on one printer.</summary>
public class PrintJob
{
    public int Id { get; set; }
    public int OrderItemId { get; set; }
    public OrderItem OrderItem { get; set; } = null!;
    public int PrinterId { get; set; }
    public Printer Printer { get; set; } = null!;

    /// <summary>The spool to print from. It may be chosen later, but is required to start.</summary>
    public int? SpoolId { get; set; }
    public MaterialSpool? Spool { get; set; }

    public int Quantity { get; set; }
    public PrintJobStatus Status { get; set; }

    /// <summary>Order within the printer's queue; smaller prints first.</summary>
    public int QueuePosition { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }

    /// <summary>Material actually used, confirmed by the operator when the job ends.</summary>
    public decimal? UsedGrams { get; set; }
    public string? Note { get; set; }

    public int EstimatedMinutes => OrderItem.PrintMinutesPerUnit * Quantity;

    /// <summary>Jobs in these states hold their units: the units are planned, printing or printed.</summary>
    public bool HoldsUnits => Status is PrintJobStatus.Queued or PrintJobStatus.Printing or PrintJobStatus.Done;

    public bool IsOpen => Status is PrintJobStatus.Queued or PrintJobStatus.Printing;
}
