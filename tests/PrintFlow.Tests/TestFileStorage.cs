using Microsoft.Extensions.Logging.Abstractions;
using PrintFlow.Data;
using PrintFlow.Services.Files;

namespace PrintFlow.Tests;

/// <summary>Model file storage in a temporary folder that is removed after the test.</summary>
public sealed class TestFileStorage : IDisposable
{
    private readonly StorageOptions _options = new()
    {
        DataDirectory = Path.Combine(Path.GetTempPath(), "PrintFlow.Tests", Guid.NewGuid().ToString("N")),
    };

    public TestFileStorage(long maxSizeBytes = ModelFileStorage.DefaultMaxSizeBytes) =>
        Storage = new ModelFileStorage(_options, NullLogger<ModelFileStorage>.Instance) { MaxSizeBytes = maxSizeBytes };

    public ModelFileStorage Storage { get; }

    /// <summary>Files left in the models folder, temporary ones included.</summary>
    public string[] StoredFiles() =>
        Directory.Exists(Storage.Directory) ? Directory.GetFiles(Storage.Directory).Select(f => Path.GetFileName(f)).ToArray() : [];

    public void Dispose()
    {
        if (Directory.Exists(_options.DataDirectory))
        {
            Directory.Delete(_options.DataDirectory, recursive: true);
        }
    }
}

/// <summary>Builds small STL files for tests.</summary>
public static class StlSamples
{
    public static byte[] Binary(uint triangles, string header = "")
    {
        var bytes = new byte[84 + 50 * triangles];
        System.Text.Encoding.ASCII.GetBytes(header).CopyTo(bytes, 0);
        BitConverter.GetBytes(triangles).CopyTo(bytes, 80);
        return bytes;
    }

    public static byte[] Ascii(bool withFacet = true) => System.Text.Encoding.ASCII.GetBytes(
        "solid part\n" +
        (withFacet
            ? "  facet normal 0 0 1\n    outer loop\n      vertex 0 0 0\n      vertex 1 0 0\n      vertex 0 1 0\n    endloop\n  endfacet\n"
            : "") +
        "endsolid part\n");
}
