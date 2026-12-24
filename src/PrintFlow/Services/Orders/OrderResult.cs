namespace PrintFlow.Services.Orders;

public enum OrderResult
{
    Done,
    NotFound,

    /// <summary>The order has started printing or is closed, so it cannot be edited.</summary>
    Locked,
    InvalidCustomer,
    InvalidMaterial,
    TransitionNotAllowed,

    /// <summary>An order without items cannot be scheduled.</summary>
    NoItems,

    /// <summary>Another request changed the order at the same time. Nothing was saved.</summary>
    Conflict,
}
