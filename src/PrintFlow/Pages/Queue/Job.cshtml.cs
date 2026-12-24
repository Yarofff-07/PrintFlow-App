using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using PrintFlow.Infrastructure;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Printers;
using PrintFlow.Services.Queue;

namespace PrintFlow.Pages.Queue;

/// <summary>Puts units of an order item into a printer's queue, or changes a queued job.</summary>
public class JobModel(PrintJobService jobs, PrinterService printers) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? ItemId { get; set; }

    [BindProperty]
    public PrintJobInput Input { get; set; } = new();

    public OrderItem Item { get; private set; } = null!;

    /// <summary>Units the job may take: those not yet planned, plus the job's own when editing.</summary>
    public int AvailableQuantity { get; private set; }

    public IReadOnlyList<SelectListItem> PrinterOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> SpoolOptions { get; private set; } = [];

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (await LoadAsync() is { } result)
        {
            return result;
        }

        if (Id is null)
        {
            Input.Quantity = AvailableQuantity;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (await LoadAsync() is { } early)
        {
            return early;
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = Id is { } id ? await jobs.UpdateAsync(id, Input) : await jobs.CreateAsync(Item.Id, Input);
        switch (result)
        {
            case QueueResult.Done:
                Message = Id is null ? "Завдання додано в чергу." : "Завдання збережено.";
                return RedirectToPage("Index");
            case QueueResult.NotFound:
                return NotFound();
            case QueueResult.OrderNotActive or QueueResult.WrongState:
                Error = QueueMessages.Describe(result);
                return RedirectToPage("Index");
        }

        var field = result switch
        {
            QueueResult.TooMany => "Input.Quantity",
            QueueResult.InvalidPrinter or QueueResult.DoesNotFit => "Input.PrinterId",
            QueueResult.InvalidSpool => "Input.SpoolId",
            _ => "",
        };
        ModelState.AddModelError(field, QueueMessages.Describe(result));
        return Page();
    }

    /// <summary>Loads the item and the lists. Returns a result when the page cannot be shown.</summary>
    private async Task<IActionResult?> LoadAsync()
    {
        PrintJob? job = null;
        if (Id is { } id)
        {
            job = await jobs.FindAsync(id);
            if (job is null)
            {
                return NotFound();
            }

            if (job.Status != PrintJobStatus.Queued)
            {
                Error = "Змінювати можна лише завдання, що чекає в черзі.";
                return RedirectToPage("Index");
            }

            Item = job.OrderItem;
            if (HttpMethods.IsGet(Request.Method))
            {
                Input = PrintJobInput.From(job);
            }
        }
        else if (ItemId is { } itemId && await jobs.FindItemAsync(itemId) is { } item)
        {
            Item = item;
        }
        else
        {
            return NotFound();
        }

        if (!PrintJobService.AcceptsJobs(Item.Order.Status))
        {
            Error = QueueMessages.Describe(QueueResult.OrderNotActive);
            return RedirectToPage("/Orders/Details", new { id = Item.OrderId });
        }

        AvailableQuantity = Item.UnplannedQuantity + (job?.Quantity ?? 0);
        if (job is null && AvailableQuantity == 0)
        {
            Error = "Усі штуки цієї позиції вже в черзі.";
            return RedirectToPage("Index");
        }

        PrinterOptions = (await printers.GetAllAsync())
            .Where(p => p.IsActive)
            .Select(p => new SelectListItem(
                $"{p.Name} ({p.BuildWidthMm}×{p.BuildDepthMm}×{p.BuildHeightMm} мм, {p.Status.GetDisplayName().ToLowerInvariant()}){(Item.FitsIn(p) ? "" : " — модель не вміщується")}",
                p.Id.ToString(),
                false,
                !Item.FitsIn(p)))
            .ToList();
        var grams = QueuePlanner.EstimatedGrams(Item, Input.Quantity ?? AvailableQuantity);
        SpoolOptions = (await jobs.GetSpoolsAsync(Item.MaterialId, job?.SpoolId))
            .Select(s => new SelectListItem(
                $"№{s.Id}: {Formats.Grams(s.RemainingGrams)}, отримано {s.ReceivedOn:d}{(s.RemainingGrams < grams ? " — може не вистачити" : "")}",
                s.Id.ToString()))
            .ToList();
        return null;
    }
}
