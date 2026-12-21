using PrintFlow.Models.Enums;

namespace PrintFlow.Models.Entities;

public class Printer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Model { get; set; } = "";
    public int PowerWatts { get; set; }
    public decimal HourlyRate { get; set; }
    public int BuildWidthMm { get; set; }
    public int BuildDepthMm { get; set; }
    public int BuildHeightMm { get; set; }
    public PrinterStatus Status { get; set; }

    /// <summary>Inactive printers stay in the database because old orders refer to them.</summary>
    public bool IsActive { get; set; } = true;
}
