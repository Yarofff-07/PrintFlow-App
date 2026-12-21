using System.ComponentModel.DataAnnotations;
using PrintFlow.Models.Entities;

namespace PrintFlow.Services.Pricing;

public class PricingSettingsInput
{
    [Display(Name = "Електроенергія, грн за кВт·год")]
    [Required(ErrorMessage = "Вкажіть тариф.")]
    [Range(0, 1000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? ElectricityPricePerKwh { get; set; }

    [Display(Name = "Праця, грн за годину")]
    [Required(ErrorMessage = "Вкажіть вартість години праці.")]
    [Range(0, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? LaborRatePerHour { get; set; }

    [Display(Name = "Відходи матеріалу, %")]
    [Required(ErrorMessage = "Вкажіть відсоток відходів.")]
    [Range(0, 100, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? WastePercent { get; set; }

    [Display(Name = "Ризик браку, %")]
    [Required(ErrorMessage = "Вкажіть ризик браку.")]
    [Range(0, 100, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? FailureRiskPercent { get; set; }

    [Display(Name = "Націнка, %")]
    [Required(ErrorMessage = "Вкажіть націнку.")]
    [Range(0, 1000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? MarkupPercent { get; set; }

    [Display(Name = "Мінімальна ціна замовлення, грн")]
    [Required(ErrorMessage = "Вкажіть мінімальну ціну.")]
    [Range(0, 1000000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? MinimumOrderPrice { get; set; }

    public static PricingSettingsInput From(PricingSettings settings) => new()
    {
        ElectricityPricePerKwh = settings.ElectricityPricePerKwh,
        LaborRatePerHour = settings.LaborRatePerHour,
        WastePercent = settings.WastePercent,
        FailureRiskPercent = settings.FailureRiskPercent,
        MarkupPercent = settings.MarkupPercent,
        MinimumOrderPrice = settings.MinimumOrderPrice,
    };

    /// <summary>Copies the values to the entity. Call only after validation.</summary>
    public void ApplyTo(PricingSettings settings)
    {
        settings.ElectricityPricePerKwh = ElectricityPricePerKwh!.Value;
        settings.LaborRatePerHour = LaborRatePerHour!.Value;
        settings.WastePercent = WastePercent!.Value;
        settings.FailureRiskPercent = FailureRiskPercent!.Value;
        settings.MarkupPercent = MarkupPercent!.Value;
        settings.MinimumOrderPrice = MinimumOrderPrice!.Value;
    }
}
