namespace PrintFlow.Models.Entities;

/// <summary>One model in an order. The estimates are for one unit and come from the slicer.</summary>
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public string Name { get; set; } = "";
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public int Quantity { get; set; }
    public int PrintMinutesPerUnit { get; set; }
    public decimal WeightGramsPerUnit { get; set; }
    public decimal SizeXMm { get; set; }
    public decimal SizeYMm { get; set; }
    public decimal SizeZMm { get; set; }

    /// <summary>The printer whose power and rate are used for the price. Null for items made before pricing existed.</summary>
    public int? PrinterId { get; set; }
    public Printer? Printer { get; set; }

    /// <summary>Operator time for one unit: preparation, removing supports, finishing.</summary>
    public int LaborMinutesPerUnit { get; set; }

    /// <summary>Other costs for one unit, such as inserts or packaging.</summary>
    public decimal ExtraCostPerUnit { get; set; }

    /// <summary>Null until the price is calculated.</summary>
    public ItemCost? Cost { get; set; }
    public string? Notes { get; set; }

    /// <summary>The STL model, if one is attached. An item has at most one file.</summary>
    public ModelFile? ModelFile { get; set; }

    public int TotalPrintMinutes => PrintMinutesPerUnit * Quantity;

    public decimal TotalWeightGrams => WeightGramsPerUnit * Quantity;
}
