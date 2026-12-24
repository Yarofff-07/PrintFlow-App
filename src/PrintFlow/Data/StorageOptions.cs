namespace PrintFlow.Data;

public class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Folder for the database and uploaded files. When empty, a PrintFlow folder in the
    /// local application data is used. Keep it out of synced folders such as OneDrive:
    /// syncing a live SQLite database can corrupt it.
    /// </summary>
    public string? DataDirectory { get; set; }

    public string GetDataDirectory() =>
        string.IsNullOrWhiteSpace(DataDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PrintFlow")
            : Path.GetFullPath(DataDirectory);

    public string GetDatabasePath() => Path.Combine(GetDataDirectory(), "printflow.db");

    /// <summary>Uploaded STL files. Back it up together with the database.</summary>
    public string GetModelsDirectory() => Path.Combine(GetDataDirectory(), "models");

    public string GetLogsDirectory() => Path.Combine(GetDataDirectory(), "logs");

    /// <summary>Backup archives. Copy them to another disk or computer as well.</summary>
    public string GetBackupsDirectory() => Path.Combine(GetDataDirectory(), "backups");
}
