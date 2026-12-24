using System.ComponentModel.DataAnnotations;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Queue;

public class PrintJobInput
{
    [Display(Name = "Принтер")]
    [Required(ErrorMessage = "Виберіть принтер.")]
    public int? PrinterId { get; set; }

    [Display(Name = "Кількість, шт")]
    [Required(ErrorMessage = "Вкажіть кількість.")]
    [Range(1, 10000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? Quantity { get; set; }

    [Display(Name = "Котушка (можна вибрати пізніше)")]
    public int? SpoolId { get; set; }

    [Display(Name = "Примітка (необов'язково)")]
    [StringLength(200, ErrorMessage = "Не більше {1} символів.")]
    public string? Note { get; set; }

    public static PrintJobInput From(PrintJob job) => new()
    {
        PrinterId = job.PrinterId,
        Quantity = job.Quantity,
        SpoolId = job.SpoolId,
        Note = job.Note,
    };
}

public class FinishJobInput
{
    [Display(Name = "Фактично витрачено, г")]
    [Required(ErrorMessage = "Вкажіть вагу, можна 0.")]
    [Range(0, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? UsedGrams { get; set; }

    [Display(Name = "Примітка (необов'язково)")]
    [StringLength(200, ErrorMessage = "Не більше {1} символів.")]
    public string? Note { get; set; }

    [Display(Name = "Одразу поставити повторний друк першим у чергу цього принтера")]
    public bool Requeue { get; set; } = true;
}
