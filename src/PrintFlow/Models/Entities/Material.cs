namespace PrintFlow.Models.Entities;

public class Material
{
    public int Id { get; set; }

    /// <summary>Plastic type, such as PLA or PETG.</summary>
    public string Type { get; set; } = "";
    public string Color { get; set; } = "";

    /// <summary>Empty when unknown. Not null, so that the unique index also covers materials without a brand.</summary>
    public string Brand { get; set; } = "";
    public decimal PricePerKg { get; set; }
    public int LowStockThresholdGrams { get; set; }

    public string FullName => Brand == "" ? $"{Type}, {Color}" : $"{Type}, {Color}, {Brand}";

    /// <summary>Inactive materials stay in the database because old orders refer to them.</summary>
    public bool IsActive { get; set; } = true;
}
