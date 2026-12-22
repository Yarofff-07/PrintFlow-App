using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Inventory;

namespace PrintFlow.Pages.Inventory;

public class IndexModel(InventoryService inventory) : PageModel
{
    public IReadOnlyList<MaterialSpool> Spools { get; private set; } = [];
    public IReadOnlyList<MaterialStock> LowStock { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Spools = await inventory.GetSpoolsAsync();
        LowStock = (await inventory.GetStockAsync()).Where(s => s.IsLow).ToList();
    }
}
