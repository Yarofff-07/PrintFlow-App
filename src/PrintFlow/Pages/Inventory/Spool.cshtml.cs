using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Inventory;

namespace PrintFlow.Pages.Inventory;

public class SpoolModel(InventoryService inventory) : PageModel
{
    // The two forms are bound through handler parameters, so that sending one does not validate the other.
    public ConsumeInput Consume { get; private set; } = new();
    public AdjustInput Adjust { get; private set; } = new();
    public MaterialSpool Spool { get; private set; } = null!;

    [TempData]
    public string? Message { get; set; }

    public Task<IActionResult> OnGetAsync(int id) => ShowAsync(id);

    public async Task<IActionResult> OnPostConsumeAsync(int id, [Bind(Prefix = nameof(Consume))] ConsumeInput input)
    {
        Consume = input;
        return ModelState.IsValid
            ? await FinishAsync(id, nameof(Consume), await inventory.ConsumeAsync(id, input.Grams!.Value, input.Note), "Витрату записано.")
            : await ShowAsync(id);
    }

    public async Task<IActionResult> OnPostAdjustAsync(int id, [Bind(Prefix = nameof(Adjust))] AdjustInput input)
    {
        Adjust = input;
        return ModelState.IsValid
            ? await FinishAsync(id, nameof(Adjust), await inventory.AdjustAsync(id, input.ActualGrams!.Value, input.Note!), "Залишок виправлено.")
            : await ShowAsync(id);
    }

    public async Task<IActionResult> OnPostSetArchivedAsync(int id, bool isArchived) =>
        await inventory.SetArchivedAsync(id, isArchived) ? RedirectToPage(new { id }) : NotFound();

    private async Task<IActionResult> FinishAsync(int id, string form, StockResult result, string successMessage)
    {
        if (result == StockResult.Done)
        {
            Message = successMessage;
            return RedirectToPage(new { id });
        }

        var field = form == nameof(Consume) ? "Consume.Grams" : "Adjust.ActualGrams";
        ModelState.AddModelError(field, result switch
        {
            StockResult.InsufficientStock => "На котушці немає стільки матеріалу.",
            StockResult.NoChange => "Залишок уже такий самий.",
            StockResult.Archived => "Котушка в архіві.",
            _ => "Залишок щойно змінився. Перевірте його й спробуйте ще раз.",
        });
        return await ShowAsync(id);
    }

    private async Task<IActionResult> ShowAsync(int id)
    {
        if (await inventory.FindSpoolAsync(id) is not { } spool)
        {
            return NotFound();
        }

        Spool = spool;
        return Page();
    }
}
