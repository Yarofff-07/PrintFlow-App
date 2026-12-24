using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Customers;

namespace PrintFlow.Pages.Customers;

public class IndexModel(CustomerService customers) : PageModel
{
    public IReadOnlyList<CustomerSummary> Items { get; private set; } = [];

    public async Task OnGetAsync() => Items = await customers.GetAllAsync();
}
