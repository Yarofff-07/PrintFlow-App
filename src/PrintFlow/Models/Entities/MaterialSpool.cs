namespace PrintFlow.Models.Entities;

public class MaterialSpool
{
    public int Id { get; set; }
    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;
    public decimal InitialGrams { get; set; }

    /// <summary>Always equals the sum of the spool's transactions. Change it only through InventoryService.</summary>
    public decimal RemainingGrams { get; set; }
    public DateOnly ReceivedOn { get; set; }

    /// <summary>Archived spools do not count towards the available stock.</summary>
    public bool IsArchived { get; set; }
    public List<StockTransaction> Transactions { get; set; } = [];
}
