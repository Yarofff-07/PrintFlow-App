using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Customers;

namespace PrintFlow.Pages.Customers;

public class DetailsModel(CustomerService customers) : PageModel
{
    public Customer Customer { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (await customers.FindAsync(id) is not { } customer)
        {
            return NotFound();
        }

        Customer = customer;
        return Page();
    }
}
