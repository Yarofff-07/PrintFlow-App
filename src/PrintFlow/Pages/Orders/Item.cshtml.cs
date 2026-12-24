using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Materials;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Printers;

namespace PrintFlow.Pages.Orders;

/// <summary>Adds an item to an order when the route has no item id, otherwise edits the item.</summary>
public class ItemModel(OrderService orders, MaterialService materials, PrinterService printers) : PageModel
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

    public IReadOnlyList<SelectListItem> PrinterOptions { get; private set; } = [];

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

        OrderItem? current = null;
        if (Id is { } id)
        {
            if (order.Items.FirstOrDefault(i => i.Id == id) is not { } item)
            {
                return NotFound();
            }

            Input = OrderItemInput.From(item);
            current = item;
        }

        await LoadOptionsAsync(current);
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
                case OrderResult.HasJobs:
                    Error = "Позиція вже в черзі друку. Щоб її змінити, спершу скасуйте її завдання.";
                    return RedirectToPage("Details", new { id = OrderId });
                case OrderResult.InvalidMaterial:
                    ModelState.AddModelError("Input.MaterialId", "Виберіть матеріал зі списку.");
                    break;
                case OrderResult.InvalidPrinter:
                    ModelState.AddModelError("Input.PrinterId", "Виберіть принтер зі списку.");
                    break;
                default:
                    ModelState.AddModelError("", "Замовлення щойно змінилося. Перевірте його й спробуйте ще раз.");
                    break;
            }
        }

        var current = Id is { } itemId ? (await orders.FindAsync(OrderId))?.Items.FirstOrDefault(i => i.Id == itemId) : null;
        await LoadOptionsAsync(current);
        return Page();
    }

    /// <summary>Offers active materials and printers, plus the ones the item already uses even if they were deactivated.</summary>
    private async Task LoadOptionsAsync(OrderItem? current)
    {
        MaterialOptions = (await materials.GetAllAsync())
            .Where(m => m.IsActive || m.Id == current?.MaterialId)
            .Select(m => new SelectListItem(m.IsActive ? m.FullName : $"{m.FullName} (неактивний)", m.Id.ToString()))
            .ToList();
        PrinterOptions = (await printers.GetAllAsync())
            .Where(p => p.IsActive || p.Id == current?.PrinterId)
            .Select(p => new SelectListItem(
                $"{p.Name}, {p.PowerWatts} Вт, {p.HourlyRate:0.##} грн/год{(p.IsActive ? "" : " (неактивний)")}",
                p.Id.ToString()))
            .ToList();
    }
}
