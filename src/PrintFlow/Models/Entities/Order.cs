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

    public bool IsClosed => Status is OrderStatus.Completed or OrderStatus.Cancelled;

    public bool IsOverdue(DateOnly today) => !IsClosed && DueDate < today;

    public int TotalPrintMinutes => Items.Sum(i => i.TotalPrintMinutes);

    public decimal TotalWeightGrams => Items.Sum(i => i.TotalWeightGrams);
}
