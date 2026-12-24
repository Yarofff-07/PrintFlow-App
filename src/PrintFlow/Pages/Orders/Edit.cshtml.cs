using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using PrintFlow.Services.Customers;
using PrintFlow.Services.Orders;

namespace PrintFlow.Pages.Orders;

/// <summary>Creates an order when the route has no id, otherwise edits the existing one.</summary>
public class EditModel(OrderService orders, CustomerService customers) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    [BindProperty]
    public OrderInput Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public IReadOnlyList<SelectListItem> CustomerOptions { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? customerId)
    {
        if (Id is { } id)
        {
            if (await orders.FindAsync(id) is not { } order)
            {
                return NotFound();
            }

            if (!OrderStatusRules.CanEdit(order.Status))
            {
                Error = "Це замовлення вже не можна змінювати.";
                return RedirectToPage("Details", new { id });
            }

            Input = OrderInput.From(order);
        }
        else
        {
            Input.CustomerId = customerId;
        }

        await LoadCustomersAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (ModelState.IsValid)
        {
            if (Id is null)
            {
                if (await orders.CreateAsync(Input) is { } created)
                {
                    Message = $"Замовлення №{created.Id} створено. Додайте позиції.";
                    return RedirectToPage("Details", new { id = created.Id });
                }

                ModelState.AddModelError("Input.CustomerId", "Виберіть клієнта зі списку.");
            }
            else
            {
                switch (await orders.UpdateAsync(Id.Value, Input))
                {
                    case OrderResult.Done:
                        Message = "Замовлення збережено.";
                        return RedirectToPage("Details", new { id = Id });
                    case OrderResult.NotFound:
                        return NotFound();
                    case OrderResult.InvalidCustomer:
                        ModelState.AddModelError("Input.CustomerId", "Виберіть клієнта зі списку.");
                        break;
                    case OrderResult.Locked:
                        Error = "Це замовлення вже не можна змінювати.";
                        return RedirectToPage("Details", new { id = Id });
                    default:
                        ModelState.AddModelError("", "Замовлення щойно змінилося. Перевірте його й спробуйте ще раз.");
                        break;
                }
            }
        }

        await LoadCustomersAsync();
        return Page();
    }

    private async Task LoadCustomersAsync() =>
        CustomerOptions = (await customers.GetAllAsync())
            .Select(c => new SelectListItem(c.Customer.FullName, c.Customer.Id.ToString()))
            .ToList();
}
