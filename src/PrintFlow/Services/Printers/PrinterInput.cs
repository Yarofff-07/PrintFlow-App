using System.ComponentModel.DataAnnotations;
using PrintFlow.Models.Entities;
using PrintFlow.Models.Enums;

namespace PrintFlow.Services.Printers;

public class PrinterInput
{
    [Display(Name = "Назва")]
    [Required(ErrorMessage = "Вкажіть назву.")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів.")]
    public string? Name { get; set; }

    [Display(Name = "Модель")]
    [Required(ErrorMessage = "Вкажіть модель.")]
    [StringLength(100, ErrorMessage = "Не більше {1} символів.")]
    public string? Model { get; set; }

    [Display(Name = "Споживана потужність, Вт")]
    [Required(ErrorMessage = "Вкажіть потужність.")]
    [Range(1, 10000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? PowerWatts { get; set; }

    [Display(Name = "Вартість години роботи, грн")]
    [Required(ErrorMessage = "Вкажіть вартість години.")]
    [Range(0, 100000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    [DisplayFormat(DataFormatString = "{0:0.####}", ApplyFormatInEditMode = true)]
    public decimal? HourlyRate { get; set; }

    [Display(Name = "Ширина, мм")]
    [Required(ErrorMessage = "Вкажіть ширину.")]
    [Range(1, 5000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? BuildWidthMm { get; set; }

    [Display(Name = "Глибина, мм")]
    [Required(ErrorMessage = "Вкажіть глибину.")]
    [Range(1, 5000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? BuildDepthMm { get; set; }

    [Display(Name = "Висота, мм")]
    [Required(ErrorMessage = "Вкажіть висоту.")]
    [Range(1, 5000, ErrorMessage = "Значення має бути від {1} до {2}.")]
    public int? BuildHeightMm { get; set; }

    [Display(Name = "Стан")]
    [Required(ErrorMessage = "Виберіть стан.")]
    [EnumDataType(typeof(PrinterStatus), ErrorMessage = "Виберіть стан зі списку.")]
    public PrinterStatus? Status { get; set; } = PrinterStatus.Available;

    public static PrinterInput From(Printer printer) => new()
    {
        Name = printer.Name,
        Model = printer.Model,
        PowerWatts = printer.PowerWatts,
        HourlyRate = printer.HourlyRate,
        BuildWidthMm = printer.BuildWidthMm,
        BuildDepthMm = printer.BuildDepthMm,
        BuildHeightMm = printer.BuildHeightMm,
        Status = printer.Status,
    };

    /// <summary>Copies the values to the entity. Call only after validation.</summary>
    public void ApplyTo(Printer printer)
    {
        printer.Name = Name!.Trim();
        printer.Model = Model!.Trim();
        printer.PowerWatts = PowerWatts!.Value;
        printer.HourlyRate = HourlyRate!.Value;
        printer.BuildWidthMm = BuildWidthMm!.Value;
        printer.BuildDepthMm = BuildDepthMm!.Value;
        printer.BuildHeightMm = BuildHeightMm!.Value;
        printer.Status = Status!.Value;
    }
}
