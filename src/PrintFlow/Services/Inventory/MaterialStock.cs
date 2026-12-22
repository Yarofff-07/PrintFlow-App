using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Inventory;

public record MaterialStock(Material Material, decimal AvailableGrams)
{
    public bool IsLow => Material.IsActive && AvailableGrams < Material.LowStockThresholdGrams;
}
