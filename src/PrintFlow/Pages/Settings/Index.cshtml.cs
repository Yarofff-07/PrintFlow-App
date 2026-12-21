using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Pricing;

namespace PrintFlow.Pages.Settings;

public class IndexModel(PricingSettingsService service) : PageModel
{
    [BindProperty]
    public PricingSettingsInput Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    public bool IsConfigured { get; private set; }

    public async Task OnGetAsync()
    {
        if (await service.FindAsync() is { } settings)
        {
            IsConfigured = true;
            Input = PricingSettingsInput.From(settings);
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            IsConfigured = await service.FindAsync() is not null;
            return Page();
        }

        await service.SaveAsync(Input);
        Message = "Налаштування збережено.";
        return RedirectToPage();
    }
}
