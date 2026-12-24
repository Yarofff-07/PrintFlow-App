using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Customers;

namespace PrintFlow.Pages.Customers;

/// <summary>Adds a new customer when the route has no id, otherwise edits the existing one.</summary>
public class EditModel(CustomerService customers) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Id { get; set; }

    /// <summary>True when the customer is added while creating an order, so the order form opens next.</summary>
    [BindProperty(SupportsGet = true)]
    public bool ForOrder { get; set; }

    [BindProperty]
    public CustomerInput Input { get; set; } = new();

    [TempData]
    public string? Message { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (Id is { } id)
        {
            if (await customers.FindAsync(id) is not { } customer)
            {
                return NotFound();
            }

            Input = CustomerInput.From(customer);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (await customers.SaveAsync(Id, Input) is not { } customer)
        {
            return NotFound();
        }

        Message = "Клієнта збережено.";
        return ForOrder && Id is null
            ? RedirectToPage("/Orders/Edit", new { customerId = customer.Id })
            : RedirectToPage("Details", new { id = customer.Id });
    }
}
