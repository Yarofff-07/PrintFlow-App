using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using PrintFlow.Services.Materials;
using PrintFlow.Services.Orders;

namespace PrintFlow.Pages.Orders;

/// <summary>Adds an item to an order when the route has no item id, otherwise edits the item.</summary>
public class ItemModel(OrderService orders, MaterialService materials) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int OrderId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public OrderItemInput Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public IReadOnlyList<SelectListItem> MaterialOptions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        if (await orders.FindAsync(OrderId) is not { } order)
        {
            return NotFound();
        }

        if (!OrderStatusRules.CanEdit(order.Status))
        {
            Error = "Це замовлення вже не можна змінювати.";
            return RedirectToPage("Details", new { id = OrderId });
        }

        int? currentMaterialId = null;
        if (Id is { } id)
        {
            if (order.Items.FirstOrDefault(i => i.Id == id) is not { } item)
            {
                return NotFound();
            }

            Input = OrderItemInput.From(item);
            currentMaterialId = item.MaterialId;
        }

        await LoadMaterialsAsync(currentMaterialId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            switch (await orders.SaveItemAsync(OrderId, Id, Input))
            {
                case OrderResult.Done:
                    Message = "Позицію збережено.";
                    return RedirectToPage("Details", new { id = OrderId });
                case OrderResult.NotFound:
                    return NotFound();
                case OrderResult.Locked:
                    Error = "Це замовлення вже не можна змінювати.";
                    return RedirectToPage("Details", new { id = OrderId });
                case OrderResult.InvalidMaterial:
                    ModelState.AddModelError("Input.MaterialId", "Виберіть матеріал зі списку.");
                    break;
                default:
                    ModelState.AddModelError("", "Замовлення щойно змінилося. Перевірте його й спробуйте ще раз.");
                    break;
            }
        }

        var current = Id is { } itemId ? (await orders.FindAsync(OrderId))?.Items.FirstOrDefault(i => i.Id == itemId) : null;
        await LoadMaterialsAsync(current?.MaterialId);
        return Page();
    }

    /// <summary>Offers active materials, plus the item's current material even if it was deactivated.</summary>
    private async Task LoadMaterialsAsync(int? currentMaterialId) =>
        MaterialOptions = (await materials.GetAllAsync())
            .Where(m => m.IsActive || m.Id == currentMaterialId)
            .Select(m => new SelectListItem(m.IsActive ? m.FullName : $"{m.FullName} (неактивний)", m.Id.ToString()))
            .ToList();
}
