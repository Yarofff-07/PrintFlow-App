using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Infrastructure;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Orders;
using PrintFlow.Services.Pricing;
using PrintFlow.Services.Queue;

namespace PrintFlow.Pages.Orders;

public class DetailsModel(OrderService orders, PricingSettingsService pricing) : PageModel
{
    public const int MaxNoteLength = 200;

    public Order Order { get; private set; } = null!;

    public bool CanEdit => OrderStatusRules.CanEdit(Order.Status);

    /// <summary>Status buttons. In Progress is not offered: starting the first print job sets it.</summary>
    public IReadOnlyList<OrderStatus> NextStatuses =>
        OrderStatusRules.AllowedFrom(Order.Status).Where(s => s != OrderStatus.InProgress).ToList();

    public bool AcceptsJobs => PrintJobService.AcceptsJobs(Order.Status);

    /// <summary>Prices can be recalculated only before the order is scheduled.</summary>
    public bool CanRecalculate => Order.Status == OrderStatus.New;

    public bool HasPricingSettings { get; private set; }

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
        HasPricingSettings = await pricing.FindAsync() is not null;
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
            case OrderResult.NoPrinter:
                Error = "Виберіть принтер у кожній позиції: без нього ціну не розрахувати.";
                break;
            case OrderResult.HasJobs:
                Error = "Спочатку скасуйте завдання друку цього замовлення в черзі.";
                break;
            case OrderResult.NotPrinted:
                Error = "Ще не всі штуки надруковано: перевірте чергу друку.";
                break;
            case OrderResult.PrintingNow:
                Error = "Зараз друкується завдання цього замовлення. Спочатку завершіть його або позначте брак.";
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

    public async Task<IActionResult> OnPostRecalculateAsync(int id)
    {
        switch (await orders.RecalculateAsync(id))
        {
            case OrderResult.Done:
                Message = "Ціну перераховано за поточними тарифами.";
                break;
            case OrderResult.NotFound:
                return NotFound();
            case OrderResult.Locked:
                Error = "Ціну зафіксовано під час планування.";
                break;
            case OrderResult.NoPrinter:
                Error = "Виберіть принтер у кожній позиції: без нього ціну не розрахувати.";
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
            case OrderResult.HasJobs:
                Error = "Позиція вже має завдання друку, тому її не можна видалити.";
                break;
            default:
                Error = "Замовлення щойно змінилося. Перевірте його й спробуйте ще раз.";
                break;
        }

        return RedirectToPage(new { id });
    }
}
