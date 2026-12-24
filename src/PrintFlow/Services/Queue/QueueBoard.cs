using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Queue;

/// <param name="Warning">Why the printer cannot start jobs now, or null.</param>
public record PrinterQueue(Printer Printer, string? Warning, List<PlannedJob> Jobs, IReadOnlyDictionary<int, List<string>> JobWarnings);

public record MaterialShortage(Material Material, decimal NeededGrams, decimal AvailableGrams);

/// <param name="Unplanned">Items of scheduled and running orders with units not yet in the queue.</param>
public record QueueBoard(List<PrinterQueue> Printers, List<MaterialShortage> Shortages, List<OrderItem> Unplanned);
