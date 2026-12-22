using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Materials;

namespace PrintFlow.Pages.Materials;

public class IndexModel(MaterialService service, InventoryService inventory) : PageModel
{
    public IReadOnlyList<MaterialStock> Items { get; private set; } = [];

    public async Task OnGetAsync() => Items = await inventory.GetStockAsync();

    public async Task<IActionResult> OnPostSetActiveAsync(int id, bool isActive) =>
        await service.SetActiveAsync(id, isActive) ? RedirectToPage() : NotFound();
}
