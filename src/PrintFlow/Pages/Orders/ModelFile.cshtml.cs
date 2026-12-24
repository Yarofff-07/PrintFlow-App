using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Files;
using PrintFlow.Services.Orders;
using FileResult = PrintFlow.Services.Files.FileResult;

namespace PrintFlow.Pages.Orders;

/// <summary>Attaches, replaces, downloads and removes the STL file of an order item.</summary>
[RequestSizeLimit(ModelFileStorage.MaxRequestBytes)]
[RequestFormLimits(MultipartBodyLengthLimit = ModelFileStorage.MaxRequestBytes)]
public class ModelFileModel(ModelFileService files) : PageModel
{
    public const long MaxSizeBytes = ModelFileStorage.DefaultMaxSizeBytes;

    [BindProperty(SupportsGet = true)]
    public int OrderId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int ItemId { get; set; }

    public OrderItem Item { get; private set; } = null!;

    public bool CanEdit => OrderStatusRules.CanEdit(Item.Order.Status);

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public Task<IActionResult> OnGetAsync() => ShowAsync();

    public async Task<IActionResult> OnGetDownloadAsync() =>
        await files.FindDownloadAsync(OrderId, ItemId) is { } download
            ? PhysicalFile(download.Path, "model/stl", download.FileName)
            : NotFound();

    public async Task<IActionResult> OnPostUploadAsync(IFormFile? file)
    {
        var result = FileResult.Missing;
        if (file is { Length: > 0 })
        {
            await using var content = file.OpenReadStream();
            result = await files.UploadAsync(OrderId, ItemId, content, file.FileName);
        }

        switch (result)
        {
            case FileResult.Done:
                Message = "Файл моделі збережено.";
                return RedirectToPage("Details", new { id = OrderId });
            case FileResult.NotFound:
                return NotFound();
            case FileResult.Locked:
                Error = "Це замовлення вже не можна змінювати.";
                return RedirectToPage("Details", new { id = OrderId });
        }

        ModelState.AddModelError("file", result switch
        {
            FileResult.Missing => "Виберіть файл.",
            FileResult.WrongExtension => "Потрібен файл із розширенням .stl.",
            FileResult.TooLarge => "Файл більший за 100 МБ.",
            FileResult.NoTriangles => "У файлі немає жодного трикутника моделі.",
            _ => "Це не STL-файл або файл пошкоджено.",
        });
        return await ShowAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        switch (await files.DeleteAsync(OrderId, ItemId))
        {
            case FileResult.Done:
                Message = "Файл моделі видалено.";
                break;
            case FileResult.Locked:
                Error = "Це замовлення вже не можна змінювати.";
                break;
            default:
                return NotFound();
        }

        return RedirectToPage("Details", new { id = OrderId });
    }

    private async Task<IActionResult> ShowAsync()
    {
        if (await files.FindItemAsync(OrderId, ItemId) is not { } item)
        {
            return NotFound();
        }

        Item = item;
        return Page();
    }
}
