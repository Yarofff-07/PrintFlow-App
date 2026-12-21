using Microsoft.EntityFrameworkCore;
using PrintFlow.Data;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Pricing;

public class PricingSettingsService(AppDbContext db)
{
    /// <summary>Returns null until the settings are saved for the first time.</summary>
    public Task<PricingSettings?> FindAsync() =>
        db.PricingSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == PricingSettings.SingleId);

    public async Task SaveAsync(PricingSettingsInput input)
    {
        var settings = await db.PricingSettings.FindAsync(PricingSettings.SingleId);
        if (settings is null)
        {
            settings = new PricingSettings();
            db.PricingSettings.Add(settings);
        }

        input.ApplyTo(settings);
        await db.SaveChangesAsync();
    }
}
