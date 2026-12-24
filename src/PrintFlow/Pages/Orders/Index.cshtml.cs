using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;
using PrintFlow.Services.Orders;

namespace PrintFlow.Pages.Orders;

public class IndexModel(OrderService orders) : PageModel
{
    /// <summary>Shows only orders with this status; all orders when empty.</summary>
    [BindProperty(SupportsGet = true)]
    public OrderStatus? Status { get; set; }

    public IReadOnlyList<Order> Items { get; private set; } = [];

    public async Task OnGetAsync() => Items = await orders.GetListAsync(Status);
}
