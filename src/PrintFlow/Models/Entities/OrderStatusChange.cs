using PrintFlow.Models.Enums;

namespace PrintFlow.Models.Entities;

/// <summary>One entry of an order's status history. Entries are never edited or deleted.</summary>
public class OrderStatusChange
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    /// <summary>Null for the entry made when the order is created.</summary>
    public OrderStatus? FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string? Note { get; set; }
}
