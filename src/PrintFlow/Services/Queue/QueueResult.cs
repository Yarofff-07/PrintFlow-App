namespace PrintFlow.Services.Queue;

public enum QueueResult
{
    Done,
    NotFound,

    /// <summary>Jobs can be added only to scheduled orders or orders in progress.</summary>
    OrderNotActive,

    /// <summary>The quantity is more than the item units not yet planned.</summary>
    TooMany,
    InvalidPrinter,

    /// <summary>The model is larger than the printer's build volume.</summary>
    DoesNotFit,

    /// <summary>The spool is archived or holds another material.</summary>
    InvalidSpool,

    /// <summary>The job is not in a state that allows the action.</summary>
    WrongState,

    /// <summary>The printer is already printing another job.</summary>
    PrinterBusy,

    /// <summary>The printer is in maintenance, offline or inactive.</summary>
    PrinterUnavailable,
    NoSpool,
    InsufficientStock,

    /// <summary>Another request changed the job at the same time. Nothing was saved.</summary>
    Conflict,
}
