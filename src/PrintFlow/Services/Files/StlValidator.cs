using System.Buffers.Binary;
using System.Text;

namespace PrintFlow.Services.Files;

public enum StlCheckResult
{
    Binary,
    Ascii,
    NotStl,
    NoTriangles,
}

/// <summary>
/// Checks that a file really is STL. It does not parse every triangle: it checks the
/// structure, which is enough to reject other files renamed to .stl.
/// </summary>
public static class StlValidator
{
    private const int BinaryHeaderLength = 80;
    private const int BinaryTriangleLength = 50;
    private const int TextProbeLength = 1024;

    public static StlCheckResult Check(Stream stream)
    {
        var length = stream.Length;

        // Binary: an 80-byte header, a triangle count, then exactly 50 bytes per triangle.
        // This test comes first because many binary files also start their header with "solid".
        if (length >= BinaryHeaderLength + 4)
        {
            Span<byte> start = stackalloc byte[BinaryHeaderLength + 4];
            stream.Position = 0;
            stream.ReadExactly(start);
            var count = BinaryPrimitives.ReadUInt32LittleEndian(start[BinaryHeaderLength..]);
            if (BinaryHeaderLength + 4 + (long)count * BinaryTriangleLength == length)
            {
                return count == 0 ? StlCheckResult.NoTriangles : StlCheckResult.Binary;
            }
        }

        // ASCII: starts with "solid" and ends with "endsolid".
        var head = ReadText(stream, 0);
        var tail = ReadText(stream, Math.Max(0, length - TextProbeLength));
        if (!head.TrimStart().StartsWith("solid", StringComparison.OrdinalIgnoreCase)
            || !tail.Contains("endsolid", StringComparison.OrdinalIgnoreCase))
        {
            return StlCheckResult.NotStl;
        }

        return head.Contains("facet", StringComparison.OrdinalIgnoreCase)
            || tail.Contains("endfacet", StringComparison.OrdinalIgnoreCase)
            ? StlCheckResult.Ascii
            : StlCheckResult.NoTriangles;
    }

    private static string ReadText(Stream stream, long position)
    {
        var buffer = new byte[(int)Math.Min(TextProbeLength, stream.Length - position)];
        stream.Position = position;
        stream.ReadExactly(buffer);
        return Encoding.Latin1.GetString(buffer);
    }
}
