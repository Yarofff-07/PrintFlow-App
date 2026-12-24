using PrintFlow.Models.Enums;

namespace PrintFlow.Services.Orders;

/// <summary>Which status changes are allowed, and when an order can still be edited.</summary>
public static class OrderStatusRules
{
    private static readonly Dictionary<OrderStatus, OrderStatus[]> Transitions = new()
    {
        [OrderStatus.New] = [OrderStatus.Scheduled, OrderStatus.Cancelled],
        [OrderStatus.Scheduled] = [OrderStatus.InProgress, OrderStatus.New, OrderStatus.Cancelled],
        [OrderStatus.InProgress] = [OrderStatus.Completed, OrderStatus.Cancelled],
        [OrderStatus.Completed] = [],
        [OrderStatus.Cancelled] = [],
    };

    public static IReadOnlyList<OrderStatus> AllowedFrom(OrderStatus status) => Transitions[status];

    public static bool CanChange(OrderStatus from, OrderStatus to) => Transitions[from].Contains(to);

    /// <summary>Details and items can change until printing starts.</summary>
    public static bool CanEdit(OrderStatus status) => status is OrderStatus.New or OrderStatus.Scheduled;
}
