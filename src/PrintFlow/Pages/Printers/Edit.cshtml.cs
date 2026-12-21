using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services;
using PrintFlow.Services.Printers;

namespace PrintFlow.Pages.Printers;

/// <summary>Adds a new record when the route has no id, otherwise edits the existing one.</summary>
public class EditModel(PrinterService service) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public PrinterInput Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id is { } id)
        {
            var item = await service.FindAsync(id);
            if (item is null)
            {
                return NotFound();
            }

            Input = PrinterInput.From(item);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        switch (await service.SaveAsync(Id, Input))
        {
            case SaveResult.NotFound:
                return NotFound();
            case SaveResult.Duplicate:
                ModelState.AddModelError("", "Принтер із такою назвою вже є.");
                return Page();
            default:
                Message = "Принтер збережено.";
                return RedirectToPage("Index");
        }
    }
}
