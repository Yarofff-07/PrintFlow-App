namespace PrintFlow.Models.Entities;

/// <summary>
/// The saved price of an order item: the rates used and each part of the cost, for the whole
/// quantity. It is a copy, so later changes to tariffs, materials or printers do not change it.
/// </summary>
public class ItemCost
{
    public decimal MaterialPricePerKg { get; set; }
    public decimal WastePercent { get; set; }
    public int PrinterPowerWatts { get; set; }
    public decimal ElectricityPricePerKwh { get; set; }
    public decimal PrinterHourlyRate { get; set; }
    public decimal LaborRatePerHour { get; set; }
    public decimal FailureRiskPercent { get; set; }
    public decimal MarkupPercent { get; set; }

    public decimal Material { get; set; }
    public decimal Electricity { get; set; }
    public decimal PrinterTime { get; set; }
    public decimal Labor { get; set; }
    public decimal Extra { get; set; }
    public decimal FailureRisk { get; set; }
    public decimal Markup { get; set; }

    public DateTime CalculatedAtUtc { get; set; }

    /// <summary>The cost before markup.</summary>
    public decimal Cost => Material + Electricity + PrinterTime + Labor + Extra + FailureRisk;

    public decimal Price => Cost + Markup;
}
