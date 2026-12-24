using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintFlow.Data;
using PrintFlow.Services.Backup;

namespace PrintFlow.Pages.Settings;

public class BackupsModel(BackupService backups, StorageOptions storage, ILogger<BackupsModel> logger) : PageModel
{
    public List<BackupFile> Backups { get; private set; } = [];

    public string BackupsDirectory => backups.Directory;

    public string DataDirectory => storage.GetDataDirectory();

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public string? Error { get; set; }

    public void OnGet() => Backups = backups.List();

    public async Task<IActionResult> OnPostCreateAsync()
    {
        try
        {
            var backup = await backups.CreateAsync(automatic: false);
            Message = $"Копію {backup.Name} створено.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or Microsoft.Data.Sqlite.SqliteException)
        {
            logger.LogError(exception, "Manual backup failed");
            Error = "Не вдалося створити копію. Подробиці записано в журнал помилок.";
        }

        return RedirectToPage();
    }

    public IActionResult OnGetDownload(string name) =>
        backups.FindPath(name) is { } path ? PhysicalFile(path, "application/zip", name) : NotFound();
}
