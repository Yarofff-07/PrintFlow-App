using PrintFlow.Data;

namespace PrintFlow.Services.Files;

public enum FileResult
{
    Done,
    NotFound,

    /// <summary>The order has started printing or is closed, so its files cannot change.</summary>
    Locked,
    Missing,
    WrongExtension,
    TooLarge,
    NotStl,
    NoTriangles,
}

/// <param name="StoredFileName">Null when the file was rejected.</param>
public record StoredFile(string? StoredFileName, long SizeBytes, FileResult Result);

/// <summary>Keeps model files on disk under generated names.</summary>
public class ModelFileStorage(StorageOptions options, ILogger<ModelFileStorage> logger)
{
    public const long DefaultMaxSizeBytes = 100L * 1024 * 1024;

    /// <summary>The request limit for upload pages: the largest file plus room for the rest of the form.</summary>
    public const long MaxRequestBytes = DefaultMaxSizeBytes + 1024 * 1024;

    public long MaxSizeBytes { get; init; } = DefaultMaxSizeBytes;

    public string Directory => options.GetModelsDirectory();

    /// <summary>Saves the upload if it is a valid STL file no larger than <see cref="MaxSizeBytes"/>.</summary>
    public async Task<StoredFile> SaveAsync(Stream content, string fileName)
    {
        if (!string.Equals(Path.GetExtension(fileName), ".stl", StringComparison.OrdinalIgnoreCase))
        {
            return new StoredFile(null, 0, FileResult.WrongExtension);
        }

        System.IO.Directory.CreateDirectory(Directory);
        var storedName = $"{Guid.NewGuid():N}.stl";
        var tempPath = Path.Combine(Directory, storedName + ".tmp");
        try
        {
            long size;
            await using (var target = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, useAsync: true))
            {
                size = await CopyWithLimitAsync(content, target);
                if (size > MaxSizeBytes)
                {
                    return new StoredFile(null, size, FileResult.TooLarge);
                }

                if (size == 0)
                {
                    return new StoredFile(null, 0, FileResult.Missing);
                }

                var check = StlValidator.Check(target);
                if (check is StlCheckResult.NotStl or StlCheckResult.NoTriangles)
                {
                    return new StoredFile(null, size, check == StlCheckResult.NotStl ? FileResult.NotStl : FileResult.NoTriangles);
                }
            }

            File.Move(tempPath, GetPath(storedName));
            return new StoredFile(storedName, size, FileResult.Done);
        }
        finally
        {
            TryDelete(tempPath);
        }
    }

    public string GetPath(string storedFileName)
    {
        // Stored names are generated here, but check anyway so a bad value can never leave the folder.
        if (Path.GetFileName(storedFileName) != storedFileName)
        {
            throw new ArgumentException("Invalid stored file name.", nameof(storedFileName));
        }

        return Path.Combine(Directory, storedFileName);
    }

    /// <summary>Deletes a stored file. A failure is logged, not thrown: the database is already up to date.</summary>
    public void Delete(string storedFileName) => TryDelete(GetPath(storedFileName));

    private async Task<long> CopyWithLimitAsync(Stream source, Stream target)
    {
        var buffer = new byte[81920];
        long total = 0;
        int read;
        while ((read = await source.ReadAsync(buffer)) > 0)
        {
            total += read;
            if (total > MaxSizeBytes)
            {
                return total;
            }

            await target.WriteAsync(buffer.AsMemory(0, read));
        }

        return total;
    }

    private void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Could not delete model file {Path}", path);
        }
    }
}
