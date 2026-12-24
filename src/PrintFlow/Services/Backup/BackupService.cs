using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.Data.Sqlite;
using PrintFlow.Data;

namespace PrintFlow.Services.Backup;

public record BackupFile(string Name, long SizeBytes, DateTime CreatedAtUtc, bool IsAutomatic);

/// <summary>
/// Saves the database and the STL files into one zip archive. The database is copied with
/// SQLite's online backup, so a copy made while the app is in use is still consistent.
/// </summary>
public partial class BackupService(StorageOptions storage, ILogger<BackupService> logger)
{
    /// <summary>How many automatic backups are kept. Manual ones are never removed.</summary>
    public const int KeepAutomatic = 14;

    public const string DatabaseEntry = "printflow.db";
    public const string ModelsFolder = "models/";

    private static readonly SemaphoreSlim Gate = new(1, 1);

    public string Directory => storage.GetBackupsDirectory();

    public async Task<BackupFile> CreateAsync(bool automatic, CancellationToken cancellationToken = default)
    {
        await Gate.WaitAsync(cancellationToken);
        try
        {
            return Create(automatic);
        }
        finally
        {
            Gate.Release();
        }
    }

    public List<BackupFile> List() =>
        System.IO.Directory.Exists(Directory)
            ? new DirectoryInfo(Directory).GetFiles("printflow-*.zip")
                .Where(f => NamePattern().IsMatch(f.Name))
                .Select(f => new BackupFile(f.Name, f.Length, f.CreationTimeUtc, f.Name.EndsWith("-auto.zip")))
                .OrderByDescending(f => f.Name)
                .ToList()
            : [];

    /// <summary>Returns the full path of a backup, or null if the name is not one of ours.</summary>
    public string? FindPath(string? name)
    {
        if (name is null || !NamePattern().IsMatch(name))
        {
            return null;
        }

        var path = Path.Combine(Directory, name);
        return File.Exists(path) ? path : null;
    }

    private BackupFile Create(bool automatic)
    {
        System.IO.Directory.CreateDirectory(Directory);
        var now = DateTime.Now;
        var name = $"printflow-{now:yyyyMMdd-HHmmss}{(automatic ? "-auto" : "")}.zip";
        var target = Path.Combine(Directory, name);
        var temporaryDatabase = Path.Combine(Directory, $"{Guid.NewGuid():N}.db.tmp");
        var temporaryZip = target + ".tmp";

        try
        {
            CopyDatabase(temporaryDatabase);
            using (var zip = ZipFile.Open(temporaryZip, ZipArchiveMode.Create))
            {
                zip.CreateEntryFromFile(temporaryDatabase, DatabaseEntry, CompressionLevel.Optimal);
                var models = storage.GetModelsDirectory();
                if (System.IO.Directory.Exists(models))
                {
                    foreach (var file in System.IO.Directory.GetFiles(models, "*.stl"))
                    {
                        zip.CreateEntryFromFile(file, ModelsFolder + Path.GetFileName(file), CompressionLevel.Optimal);
                    }
                }
            }

            File.Move(temporaryZip, target);
        }
        finally
        {
            File.Delete(temporaryDatabase);
            File.Delete(temporaryZip);
        }

        if (automatic)
        {
            RemoveOldAutomatic();
        }

        logger.LogInformation("Backup {Name} created", name);
        var info = new FileInfo(target);
        return new BackupFile(name, info.Length, info.CreationTimeUtc, automatic);
    }

    private void CopyDatabase(string targetPath)
    {
        var source = new SqliteConnectionStringBuilder { DataSource = storage.GetDatabasePath(), Mode = SqliteOpenMode.ReadOnly }.ToString();
        var target = new SqliteConnectionStringBuilder { DataSource = targetPath, Pooling = false }.ToString();
        using var sourceConnection = new SqliteConnection(source);
        using var targetConnection = new SqliteConnection(target);
        sourceConnection.Open();
        sourceConnection.BackupDatabase(targetConnection);
    }

    private void RemoveOldAutomatic()
    {
        foreach (var old in List().Where(f => f.IsAutomatic).Skip(KeepAutomatic))
        {
            File.Delete(Path.Combine(Directory, old.Name));
        }
    }

    [GeneratedRegex(@"^printflow-\d{8}-\d{6}(-auto)?\.zip$")]
    private static partial Regex NamePattern();
}
