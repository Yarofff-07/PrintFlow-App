using PrintFlow.Models.Enums;

namespace PrintFlow.Models.Entities;

/// <summary>One change of a spool's stock. Transactions are never edited or deleted.</summary>
public class StockTransaction
{
    public int Id { get; set; }
    public int SpoolId { get; set; }
    public MaterialSpool Spool { get; set; } = null!;
    public StockTransactionType Type { get; set; }

    /// <summary>Positive when stock is added, negative when it is used.</summary>
    public decimal QuantityGrams { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? Note { get; set; }
}
