using System.ComponentModel.DataAnnotations;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Materials;

public class MaterialInput
{
    [Display(Name = "Тип")]
    [Required(ErrorMessage = "Вкажіть тип.")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів.")]
    public string? Type { get; set; }

    [Display(Name = "Колір")]
    [Required(ErrorMessage = "Вкажіть колір.")]
    [StringLength(50, ErrorMessage = "Не більше {1} символів.")]
    public string? Color { get; set; }

    [Display(Name = "Бренд (необов'язково)")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів.")]
    public string? Brand { get; set; }

    [Display(Name = "Ціна за кілограм, грн")]
    [Required(ErrorMessage = "Вкажіть ціну.")]
    [Range(0, 1000000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? PricePerKg { get; set; }

    [Display(Name = "Попереджати, коли залишок менший за, г")]
    [Required(ErrorMessage = "Вкажіть поріг залишку.")]
    [Range(0, 1000000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? LowStockThresholdGrams { get; set; }

    public static MaterialInput From(Material material) => new()
    {
        Type = material.Type,
        Color = material.Color,
        Brand = material.Brand,
        PricePerKg = material.PricePerKg,
        LowStockThresholdGrams = material.LowStockThresholdGrams,
    };

    /// <summary>Copies the values to the entity. Call only after validation.</summary>
    public void ApplyTo(Material material)
    {
        material.Type = Type!.Trim();
        material.Color = Color!.Trim();
        material.Brand = Brand?.Trim() ?? "";
        material.PricePerKg = PricePerKg!.Value;
        material.LowStockThresholdGrams = LowStockThresholdGrams!.Value;
    }
}
