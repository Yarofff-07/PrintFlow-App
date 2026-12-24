using System.IO.Compression;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PrintFlow.Data;
using PrintFlow.Models.Entities;
using PrintFlow.Services.Backup;

namespace PrintFlow.Tests;

public sealed class BackupServiceTests : IDisposable
{
    private readonly StorageOptions _storage = new()
    {
        DataDirectory = Path.Combine(Path.GetTempPath(), "PrintFlow.Tests", Guid.NewGuid().ToString("N")),
    };

    private readonly BackupService _backups;

    public BackupServiceTests()
    {
        Directory.CreateDirectory(_storage.GetDataDirectory());
        using var db = CreateContext(_storage.GetDatabasePath());
        db.Database.Migrate();
        db.Printers.Add(new Printer { Name = "Prusa", Model = "MK4" });
        db.SaveChanges();
        Directory.CreateDirectory(_storage.GetModelsDirectory());
        File.WriteAllBytes(Path.Combine(_storage.GetModelsDirectory(), "abc.stl"), [1, 2, 3]);
        _backups = new BackupService(_storage, NullLogger<BackupService>.Instance);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        Directory.Delete(_storage.GetDataDirectory(), recursive: true);
    }

    [Fact]
    public async Task Backup_holds_the_database_and_models_and_can_be_restored()
    {
        var backup = await _backups.CreateAsync(automatic: false);

        // Restore into a fresh folder, as the deployment guide describes.
        var restored = Path.Combine(_storage.GetDataDirectory(), "restored");
        ZipFile.ExtractToDirectory(Path.Combine(_backups.Directory, backup.Name), restored);
        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(Path.Combine(restored, "models", "abc.stl")));
        await using var db = CreateContext(Path.Combine(restored, BackupService.DatabaseEntry));
        Assert.Equal("Prusa", (await db.Printers.SingleAsync()).Name);
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Only_the_newest_automatic_backups_are_kept()
    {
        Directory.CreateDirectory(_backups.Directory);
        for (var day = 1; day <= BackupService.KeepAutomatic + 3; day++)
        {
            await File.WriteAllTextAsync(Path.Combine(_backups.Directory, $"printflow-202601{day:00}-120000-auto.zip"), "");
        }

        await File.WriteAllTextAsync(Path.Combine(_backups.Directory, "printflow-20250101-120000.zip"), "");

        await _backups.CreateAsync(automatic: true);

        var list = _backups.List();
        Assert.Equal(BackupService.KeepAutomatic, list.Count(b => b.IsAutomatic));
        Assert.Contains(list, b => b.Name == "printflow-20250101-120000.zip");
        Assert.DoesNotContain(list, b => b.Name == "printflow-20260101-120000-auto.zip");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("../printflow.db")]
    [InlineData("printflow.db")]
    [InlineData("printflow-20260101-120000.zip")]
    public void Unknown_or_unsafe_names_are_not_served(string? name) => Assert.Null(_backups.FindPath(name));

    private static AppDbContext CreateContext(string path) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options);
}
