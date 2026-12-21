namespace PrintFlow.Models.Entities;

/// <summary>Workshop-wide pricing values. There is one row, created when the settings are first saved.</summary>
public class PricingSettings
{
    public const int SingleId = 1;

    public int Id { get; set; } = SingleId;
    public decimal ElectricityPricePerKwh { get; set; }
    public decimal LaborRatePerHour { get; set; }
    public decimal WastePercent { get; set; }
    public decimal FailureRiskPercent { get; set; }
    public decimal MarkupPercent { get; set; }
    public decimal MinimumOrderPrice { get; set; }
}
