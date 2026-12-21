using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Printers;

namespace PrintFlow.Pages.Printers;

public class IndexModel(PrinterService service) : PageModel
{
    public IReadOnlyList<Printer> Items { get; private set; } = [];

    public async Task OnGetAsync() => Items = await service.GetAllAsync();

    public async Task<IActionResult> OnPostSetActiveAsync(int id, bool isActive) =>
        await service.SetActiveAsync(id, isActive) ? RedirectToPage() : NotFound();
}
