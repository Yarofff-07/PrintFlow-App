using PrintFlow.Models.Enums;

namespace PrintFlow.Infrastructure;

/// <summary>Shared ways to show values on the pages.</summary>
public static class Formats
{
    public static string Duration(int minutes) => (minutes / 60, minutes % 60) switch
    {
        (0, var m) => $"{m} хв",
        (var h, 0) => $"{h} год",
        var (h, m) => $"{h} год {m} хв",
    };

    public static string Grams(decimal grams) => $"{grams:#,0.##} г";

    public static string Money(decimal value) => $"{value:#,0.00} грн";

    public static string Percent(decimal value) => $"{value:0.##} %";

    /// <summary>A share from 0 to 1 as a percentage, or a dash when there is nothing to divide.</summary>
    public static string Share(decimal? share) => share is { } value ? $"{value * 100:0.#} %" : "—";

    public static string Hours(decimal hours) => $"{hours:#,0.#} год";

    public static string FileSize(long bytes) => bytes < 1024 * 1024
        ? $"{Math.Max(1, bytes / 1024)} КБ"
        : $"{bytes / (1024m * 1024):0.#} МБ";

    public static string Size(decimal x, decimal y, decimal z) => $"{x:0.##} × {y:0.##} × {z:0.##}";

    /// <summary>The color class (see site.css) for an order status: dots, pills and meters.</summary>
    public static string Tone(this OrderStatus status) => status switch
    {
        OrderStatus.New => "tone-info",
        OrderStatus.Scheduled => "tone-warning",
        OrderStatus.InProgress => "tone-progress",
        OrderStatus.Completed => "tone-success",
        _ => "tone-neutral",
    };

    /// <summary>The color class for a print job status.</summary>
    public static string Tone(this PrintJobStatus status) => status switch
    {
        PrintJobStatus.Queued => "tone-info",
        PrintJobStatus.Printing => "tone-progress",
        PrintJobStatus.Done => "tone-success",
        PrintJobStatus.Failed => "tone-danger",
        _ => "tone-neutral",
    };

    /// <summary>The color class for a printer: inactive printers are neutral whatever their status.</summary>
    public static string Tone(this PrinterStatus status, bool isActive = true) => (isActive, status) switch
    {
        (false, _) => "tone-neutral",
        (_, PrinterStatus.Available) => "tone-success",
        (_, PrinterStatus.Maintenance) => "tone-warning",
        _ => "tone-neutral",
    };

    /// <summary>The label of the button that moves an order to <paramref name="status"/>.</summary>
    public static string ActionName(this OrderStatus status) => status switch
    {
        OrderStatus.New => "Повернути в нові",
        OrderStatus.Scheduled => "Запланувати",
        OrderStatus.InProgress => "Почати виконання",
        OrderStatus.Completed => "Завершити",
        _ => "Скасувати замовлення",
    };
}
