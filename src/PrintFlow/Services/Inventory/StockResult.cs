namespace PrintFlow.Services.Inventory;

public enum StockResult
{
    Done,
    NotFound,
    Archived,
    InsufficientStock,
    NoChange,

    /// <summary>Another request changed the spool at the same time. Nothing was saved.</summary>
    Conflict,
}
