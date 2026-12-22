using System.ComponentModel.DataAnnotations;

namespace PrintFlow.Models.Enums;

public enum StockTransactionType
{
    [Display(Name = "Надходження")]
    Receipt,

    [Display(Name = "Витрата")]
    Consumption,

    [Display(Name = "Коригування")]
    Adjustment,
}
