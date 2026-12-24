using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Queue;

namespace PrintFlow.Pages.Queue;

/// <summary>Ends a printing job as printed or failed, with the material actually used.</summary>
public class FinishModel(PrintJobService jobs) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Failed { get; set; }

    [BindProperty]
    public FinishJobInput Input { get; set; } = new();

    public PrintJob Job { get; private set; } = null!;

    public decimal EstimatedGrams { get; private set; }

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

        Input.UsedGrams = EstimatedGrams;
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

        var result = await jobs.FinishAsync(Id, !Failed, Input);
        switch (result)
        {
            case QueueResult.Done:
                Message = Failed
                    ? Input.Requeue ? "Брак записано, повторний друк поставлено першим у черзі." : "Брак записано."
                    : "Друк завершено, матеріал списано.";
                return RedirectToPage("Index");
            case QueueResult.NotFound:
                return NotFound();
            case QueueResult.InsufficientStock:
                ModelState.AddModelError("Input.UsedGrams", QueueMessages.Describe(result));
                return Page();
            default:
                Error = QueueMessages.Describe(result);
                return RedirectToPage("Index");
        }
    }

    private async Task<IActionResult?> LoadAsync()
    {
        if (await jobs.FindAsync(Id) is not { } job)
        {
            return NotFound();
        }

        if (job.Status != PrintJobStatus.Printing)
        {
            Error = "Завершити можна лише завдання, яке друкується.";
            return RedirectToPage("Index");
        }

        Job = job;
        EstimatedGrams = QueuePlanner.EstimatedGrams(job.OrderItem, job.Quantity);
        return null;
    }
}
