using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services;
using PrintFlow.Services.Materials;

namespace PrintFlow.Pages.Materials;

/// <summary>Adds a new record when the route has no id, otherwise edits the existing one.</summary>
public class EditModel(MaterialService service) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public MaterialInput Input { get; set; } = new();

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

            Input = MaterialInput.From(item);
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
                ModelState.AddModelError("", "Матеріал із таким типом, кольором і брендом уже є.");
                return Page();
            default:
                Message = "Матеріал збережено.";
                return RedirectToPage("Index");
        }
    }
}
