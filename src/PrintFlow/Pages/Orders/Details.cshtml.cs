using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Infrastructure;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Orders;

namespace PrintFlow.Pages.Orders;

public class DetailsModel(OrderService orders) : PageModel
{
    public const int MaxNoteLength = 200;

    public Order Order { get; private set; } = null!;

    public bool CanEdit => OrderStatusRules.CanEdit(Order.Status);

    public IReadOnlyList<OrderStatus> NextStatuses => OrderStatusRules.AllowedFrom(Order.Status);

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (await orders.FindAsync(id) is not { } order)
        {
            return NotFound();
        }

        Order = order;
        return Page();
    }

    public async Task<IActionResult> OnPostStatusAsync(int id, OrderStatus? to, string? note)
    {
        // An unknown value must not fall back to the default status, which is "New".
        if (!ModelState.IsValid || to is not { } status || !Enum.IsDefined(status))
        {
            Error = "Невідомий статус.";
            return RedirectToPage(new { id });
        }

        if (note?.Length > MaxNoteLength)
        {
            Error = $"Коментар має бути не довшим за {MaxNoteLength} символів.";
            return RedirectToPage(new { id });
        }

        switch (await orders.ChangeStatusAsync(id, status, note))
        {
            case OrderResult.Done:
                Message = $"Статус змінено: «{status.GetDisplayName()}».";
                break;
            case OrderResult.NotFound:
                return NotFound();
            case OrderResult.NoItems:
                Error = "Додайте хоча б одну позицію, щоб запланувати замовлення.";
                break;
            case OrderResult.TransitionNotAllowed:
                Error = "Такий перехід статусу неможливий.";
                break;
            default:
                Error = "Замовлення щойно змінилося. Перевірте його й спробуйте ще раз.";
                break;
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDeleteItemAsync(int id, int itemId)
    {
        switch (await orders.DeleteItemAsync(id, itemId))
        {
            case OrderResult.Done:
                Message = "Позицію видалено.";
                break;
            case OrderResult.NotFound:
                return NotFound();
            case OrderResult.Locked:
                Error = "Це замовлення вже не можна змінювати.";
                break;
            default:
                Error = "Замовлення щойно змінилося. Перевірте його й спробуйте ще раз.";
                break;
        }

        return RedirectToPage(new { id });
    }
}
