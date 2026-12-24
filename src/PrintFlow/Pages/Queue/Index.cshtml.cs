using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Queue;

namespace PrintFlow.Pages.Queue;

public class IndexModel(PrintJobService jobs) : PageModel
{
    public QueueBoard Board { get; private set; } = null!;

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public async Task OnGetAsync() => Board = await jobs.GetBoardAsync(DateTime.UtcNow);

    public async Task<IActionResult> OnPostMoveAsync(int id, bool up) => Finish(await jobs.MoveAsync(id, up), null);

    public async Task<IActionResult> OnPostStartAsync(int id) => Finish(await jobs.StartAsync(id), "Друк почато.");

    public async Task<IActionResult> OnPostCancelAsync(int id) => Finish(await jobs.CancelAsync(id), "Завдання скасовано.");

    private IActionResult Finish(QueueResult result, string? success)
    {
        if (result == QueueResult.NotFound)
        {
            return NotFound();
        }

        if (result == QueueResult.Done)
        {
            Message = success;
        }
        else
        {
            Error = QueueMessages.Describe(result);
        }

        return RedirectToPage();
    }
}
