using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Materials;

namespace PrintFlow.Pages.Materials;

public class IndexModel(MaterialService service) : PageModel
{
    public IReadOnlyList<Material> Items { get; private set; } = [];

    public async Task OnGetAsync() => Items = await service.GetAllAsync();

    public async Task<IActionResult> OnPostSetActiveAsync(int id, bool isActive) =>
        await service.SetActiveAsync(id, isActive) ? RedirectToPage() : NotFound();
}
