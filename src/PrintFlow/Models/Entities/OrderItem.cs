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
    public string? Notes { get; set; }

    /// <summary>The STL model, if one is attached. An item has at most one file.</summary>
    public ModelFile? ModelFile { get; set; }

    public int TotalPrintMinutes => PrintMinutesPerUnit * Quantity;

    public decimal TotalWeightGrams => WeightGramsPerUnit * Quantity;
}
