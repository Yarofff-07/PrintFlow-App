using System.ComponentModel.DataAnnotations;

namespace PrintFlow.Models.Enums;

public enum PrintJobStatus
{
    [Display(Name = "У черзі")]
    Queued,

    [Display(Name = "Друкується")]
    Printing,

    [Display(Name = "Надруковано")]
    Done,

    [Display(Name = "Брак")]
    Failed,

    [Display(Name = "Скасовано")]
    Cancelled,
}
