namespace PrintFlow.Services.Orders;

public enum OrderResult
{
    Done,
    NotFound,

    /// <summary>The order has started printing or is closed, so it cannot be edited.</summary>
    Locked,
    InvalidCustomer,
    InvalidMaterial,
    InvalidPrinter,

    /// <summary>An item has no printer, so its price cannot be calculated.</summary>
    NoPrinter,
    TransitionNotAllowed,

    /// <summary>An order without items cannot be scheduled.</summary>
    NoItems,

    /// <summary>The item is in the print queue or printed, so it cannot change. Cancel its jobs first.</summary>
    HasJobs,

    /// <summary>Not every unit is printed yet, or a job is still queued or printing.</summary>
    NotPrinted,

    /// <summary>A job of the order is printing right now.</summary>
    PrintingNow,

    /// <summary>Another request changed the order at the same time. Nothing was saved.</summary>
    Conflict,
}
