using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Materials;

namespace PrintFlow.Pages.Inventory;

public class ReceiveModel(InventoryService inventory, MaterialService materials) : PageModel
{
    [BindProperty]
    public ReceiveSpoolInput Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    public IReadOnlyList<SelectListItem> MaterialOptions { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Input.ReceivedOn = DateOnly.FromDateTime(DateTime.Today);
        await LoadMaterialsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            if (await inventory.ReceiveAsync(Input) is { } spool)
            {
                Message = $"Котушку №{spool.Id} додано.";
                return RedirectToPage("Index");
            }

            ModelState.AddModelError("Input.MaterialId", "Виберіть матеріал зі списку.");
        }

        await LoadMaterialsAsync();
        return Page();
    }

    private async Task LoadMaterialsAsync() =>
        MaterialOptions = (await materials.GetAllAsync())
            .Where(m => m.IsActive)
            .Select(m => new SelectListItem(m.FullName, m.Id.ToString()))
            .ToList();
}
