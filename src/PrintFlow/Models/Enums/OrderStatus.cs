using System.ComponentModel.DataAnnotations;

namespace PrintFlow.Models.Enums;

/// <summary>The order statuses required by the specification, section 1.3.</summary>
public enum OrderStatus
{
    [Display(Name = "Нове")]
    New,

    [Display(Name = "Заплановане")]
    Scheduled,

    [Display(Name = "Виконується")]
    InProgress,

    [Display(Name = "Завершене")]
    Completed,

    [Display(Name = "Скасоване")]
    Cancelled,
}
