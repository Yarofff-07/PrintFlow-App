using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Inventory;
using PrintFlow.Services.Statistics;

namespace PrintFlow.Pages;

/// <summary>The home panel: what needs attention now, and this month's summary.</summary>
public class IndexModel(StatisticsService statistics, InventoryService inventory) : PageModel
{
    public Dashboard Dashboard { get; private set; } = null!;

    public List<MaterialStock> LowStock { get; private set; } = [];

    public StatisticsReport Month { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        var now = DateTime.UtcNow;
        Dashboard = await statistics.GetDashboardAsync(now);
        LowStock = (await inventory.GetStockAsync()).Where(s => s.IsLow).ToList();
        Month = await statistics.GetReportAsync(StatPeriod.Month(DateOnly.FromDateTime(DateTime.Today)), now);
    }
}
