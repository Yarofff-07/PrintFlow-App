using System.ComponentModel.DataAnnotations;

namespace PrintFlow.Models.Enums;

public enum PrinterStatus
{
    [Display(Name = "Доступний")]
    Available,

    [Display(Name = "Обслуговування")]
    Maintenance,

    [Display(Name = "Вимкнений")]
    Offline,
}
