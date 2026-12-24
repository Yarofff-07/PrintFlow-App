using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Pricing;

/// <summary>Calculates the price of an order item from its slicer data and the current rates.</summary>
public static class PriceCalculator
{
    /// <remarks>
    /// Each part is rounded to kopecks, so the parts shown on the page add up exactly to the price.
    /// Failure risk is a share of all direct costs; markup is a share of the cost including the risk.
    /// </remarks>
    public static ItemCost Calculate(OrderItem item, Material material, Printer printer, PricingSettings settings, DateTime nowUtc)
    {
        var printHours = item.PrintMinutesPerUnit * item.Quantity / 60m;
        var laborHours = item.LaborMinutesPerUnit * item.Quantity / 60m;

        var cost = new ItemCost
        {
            MaterialPricePerKg = material.PricePerKg,
            WastePercent = settings.WastePercent,
            PrinterPowerWatts = printer.PowerWatts,
            ElectricityPricePerKwh = settings.ElectricityPricePerKwh,
            PrinterHourlyRate = printer.HourlyRate,
            LaborRatePerHour = settings.LaborRatePerHour,
            FailureRiskPercent = settings.FailureRiskPercent,
            MarkupPercent = settings.MarkupPercent,
            CalculatedAtUtc = nowUtc,

            Material = Money(item.WeightGramsPerUnit * item.Quantity / 1000m * material.PricePerKg * (1 + settings.WastePercent / 100m)),
            Electricity = Money(printHours * printer.PowerWatts / 1000m * settings.ElectricityPricePerKwh),
            PrinterTime = Money(printHours * printer.HourlyRate),
            Labor = Money(laborHours * settings.LaborRatePerHour),
            Extra = Money(item.ExtraCostPerUnit * item.Quantity),
        };

        cost.FailureRisk = Money(cost.Cost * settings.FailureRiskPercent / 100m);
        cost.Markup = Money(cost.Cost * settings.MarkupPercent / 100m);
        return cost;
    }

    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
