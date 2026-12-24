using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Services.Statistics;

namespace PrintFlow.Pages.Statistics;

public class IndexModel(StatisticsService statistics) : PageModel
{
    private const int MaxDays = 366 * 5;

    [BindProperty(SupportsGet = true)]
    public DateOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? To { get; set; }

    public StatisticsReport Report { get; private set; } = null!;

    public DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.Today);

    public async Task OnGetAsync()
    {
        var month = StatPeriod.Month(Today);
        var period = new StatPeriod(From ?? month.From, To ?? month.To);
        if (!ModelState.IsValid || period.From > period.To || period.To.DayNumber - period.From.DayNumber > MaxDays)
        {
            ModelState.AddModelError("", $"Вкажіть період, де початок не пізніше кінця, до {MaxDays / 366} років. Показано поточний місяць.");
            period = month;
        }

        (From, To) = (period.From, period.To);
        Report = await statistics.GetReportAsync(period, DateTime.UtcNow);
    }
}
