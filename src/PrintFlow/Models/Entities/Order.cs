using PrintFlow.Models.Enums;

namespace PrintFlow.Models.Entities;

public class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    /// <summary>Change it only through OrderService, which checks the transition and records it in the history.</summary>
    public OrderStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateOnly? DueDate { get; set; }
    public string? Notes { get; set; }
    public List<OrderItem> Items { get; set; } = [];
    public List<OrderStatusChange> StatusHistory { get; set; } = [];

    /// <summary>The minimum order price from the settings when the prices were last calculated.</summary>
    public decimal MinimumPrice { get; set; }

    public bool IsClosed => Status is OrderStatus.Completed or OrderStatus.Cancelled;

    public bool IsOverdue(DateOnly today) => !IsClosed && DueDate < today;

    public int TotalPrintMinutes => Items.Sum(i => i.TotalPrintMinutes);

    public decimal TotalWeightGrams => Items.Sum(i => i.TotalWeightGrams);

    /// <summary>The sum of the item prices, or null while any item has no price.</summary>
    public decimal? ItemsPrice => Items.Count > 0 && Items.All(i => i.Cost is not null) ? Items.Sum(i => i.Cost!.Price) : null;

    /// <summary>The price to charge: the item prices, but not less than the minimum order price.</summary>
    public decimal? TotalPrice => ItemsPrice is { } price ? Math.Max(price, MinimumPrice) : null;
}
