using System.ComponentModel.DataAnnotations;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Orders;

public class OrderInput
{
    [Display(Name = "Клієнт")]
    [Required(ErrorMessage = "Виберіть клієнта.")]
    public int? CustomerId { get; set; }

    [Display(Name = "Термін виконання (необов'язково)")]
    public DateOnly? DueDate { get; set; }

    [Display(Name = "Примітки (необов'язково)")]
    [StringLength(500, ErrorMessage = "Не більше {1} символів.")]
    public string? Notes { get; set; }

    public static OrderInput From(Order order) => new()
    {
        CustomerId = order.CustomerId,
        DueDate = order.DueDate,
        Notes = order.Notes,
    };

    /// <summary>Copies the values to the entity. Call only after validation.</summary>
    public void ApplyTo(Order order)
    {
        order.CustomerId = CustomerId!.Value;
        order.DueDate = DueDate;
        order.Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
    }
}

public class OrderItemInput : IValidatableObject
{
    [Display(Name = "Назва виробу")]
    [Required(ErrorMessage = "Вкажіть назву.")]
    [StringLength(200, ErrorMessage = "Не більше {1} символів.")]
    public string? Name { get; set; }

    [Display(Name = "Матеріал")]
    [Required(ErrorMessage = "Виберіть матеріал.")]
    public int? MaterialId { get; set; }

    [Display(Name = "Принтер для розрахунку")]
    [Required(ErrorMessage = "Виберіть принтер.")]
    public int? PrinterId { get; set; }

    [Display(Name = "Кількість, шт")]
    [Required(ErrorMessage = "Вкажіть кількість.")]
    [Range(1, 10000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? Quantity { get; set; } = 1;

    [Display(Name = "Години")]
    [Range(0, 1000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? PrintHours { get; set; }

    [Display(Name = "Хвилини")]
    [Range(0, 59, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? PrintMinutes { get; set; }

    [Display(Name = "Вага однієї штуки, г")]
    [Required(ErrorMessage = "Вкажіть вагу.")]
    [Range(0.01, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? WeightGrams { get; set; }

    [Display(Name = "Робота оператора на 1 шт, хв")]
    [Required(ErrorMessage = "Вкажіть час роботи, можна 0.")]
    [Range(0, 10000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? LaborMinutes { get; set; } = 0;

    [Display(Name = "Додаткові витрати на 1 шт, грн")]
    [Required(ErrorMessage = "Вкажіть витрати, можна 0.")]
    [Range(0, 1000000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? ExtraCost { get; set; } = 0;

    [Display(Name = "Ширина (X), мм")]
    [Required(ErrorMessage = "Вкажіть ширину.")]
    [Range(0.1, 5000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? SizeXMm { get; set; }

    [Display(Name = "Глибина (Y), мм")]
    [Required(ErrorMessage = "Вкажіть глибину.")]
    [Range(0.1, 5000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? SizeYMm { get; set; }

    [Display(Name = "Висота (Z), мм")]
    [Required(ErrorMessage = "Вкажіть висоту.")]
    [Range(0.1, 5000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.##}", ApplyFormatInEditMode = true)]
    public decimal? SizeZMm { get; set; }

    [Display(Name = "Примітки (необов'язково)")]
    [StringLength(500, ErrorMessage = "Не більше {1} символів.")]
    public string? Notes { get; set; }

    public int TotalMinutes => (PrintHours ?? 0) * 60 + (PrintMinutes ?? 0);

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (TotalMinutes == 0)
        {
            yield return new ValidationResult("Вкажіть час друку однієї штуки.", [nameof(PrintHours)]);
        }
    }

    public static OrderItemInput From(OrderItem item) => new()
    {
        Name = item.Name,
        MaterialId = item.MaterialId,
        PrinterId = item.PrinterId,
        LaborMinutes = item.LaborMinutesPerUnit,
        ExtraCost = item.ExtraCostPerUnit,
        Quantity = item.Quantity,
        PrintHours = item.PrintMinutesPerUnit / 60,
        PrintMinutes = item.PrintMinutesPerUnit % 60,
        WeightGrams = item.WeightGramsPerUnit,
        SizeXMm = item.SizeXMm,
        SizeYMm = item.SizeYMm,
        SizeZMm = item.SizeZMm,
        Notes = item.Notes,
    };

    /// <summary>Copies the values to the entity. Call only after validation.</summary>
    public void ApplyTo(OrderItem item)
    {
        item.Name = Name!.Trim();
        item.MaterialId = MaterialId!.Value;
        item.PrinterId = PrinterId!.Value;
        item.LaborMinutesPerUnit = LaborMinutes!.Value;
        item.ExtraCostPerUnit = ExtraCost!.Value;
        item.Quantity = Quantity!.Value;
        item.PrintMinutesPerUnit = TotalMinutes;
        item.WeightGramsPerUnit = WeightGrams!.Value;
        item.SizeXMm = SizeXMm!.Value;
        item.SizeYMm = SizeYMm!.Value;
        item.SizeZMm = SizeZMm!.Value;
        item.Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();
    }
}
