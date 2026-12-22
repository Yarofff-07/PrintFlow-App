using System.ComponentModel.DataAnnotations;

namespace PrintFlow.Services.Inventory;

public class ReceiveSpoolInput
{
    [Display(Name = "Матеріал")]
    [Required(ErrorMessage = "Виберіть матеріал.")]
    public int? MaterialId { get; set; }

    [Display(Name = "Вага матеріалу, г")]
    [Required(ErrorMessage = "Вкажіть вагу.")]
    [Range(1, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? Grams { get; set; }

    [Display(Name = "Дата надходження")]
    [Required(ErrorMessage = "Вкажіть дату.")]
    public DateOnly? ReceivedOn { get; set; }

    [Display(Name = "Примітка (необов'язково)")]
    [StringLength(200, ErrorMessage = "Не більше {1} символів.")]
    public string? Note { get; set; }
}

public class ConsumeInput
{
    [Display(Name = "Витрачено, г")]
    [Required(ErrorMessage = "Вкажіть вагу.")]
    [Range(0.01, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? Grams { get; set; }

    [Display(Name = "Примітка (необов'язково)")]
    [StringLength(200, ErrorMessage = "Не більше {1} символів.")]
    public string? Note { get; set; }
}

public class AdjustInput
{
    [Display(Name = "Фактичний залишок, г")]
    [Required(ErrorMessage = "Вкажіть фактичний залишок.")]
    [Range(0, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? ActualGrams { get; set; }

    [Display(Name = "Причина")]
    [Required(ErrorMessage = "Вкажіть причину коригування.")]
    [StringLength(200, ErrorMessage = "Не більше {1} символів.")]
    public string? Note { get; set; }
}
