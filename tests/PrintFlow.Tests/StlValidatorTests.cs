using System.Text;
using PrintFlow.Services.Files;

namespace PrintFlow.Tests;

public class StlValidatorTests
{
    [Fact]
    public void Binary_file_is_recognised() =>
        Assert.Equal(StlCheckResult.Binary, Check(StlSamples.Binary(3)));

    [Fact]
    public void Binary_file_whose_header_starts_with_solid_is_still_binary() =>
        Assert.Equal(StlCheckResult.Binary, Check(StlSamples.Binary(2, header: "solid exported by CAD")));

    [Fact]
    public void Binary_file_without_triangles_is_rejected() =>
        Assert.Equal(StlCheckResult.NoTriangles, Check(StlSamples.Binary(0)));

    [Fact]
    public void Binary_file_with_wrong_length_is_not_stl()
    {
        var bytes = StlSamples.Binary(3);
        Assert.Equal(StlCheckResult.NotStl, Check(bytes[..^10]));
    }

    [Fact]
    public void Ascii_file_is_recognised() =>
        Assert.Equal(StlCheckResult.Ascii, Check(StlSamples.Ascii()));

    [Fact]
    public void Ascii_file_without_facets_is_rejected() =>
        Assert.Equal(StlCheckResult.NoTriangles, Check(StlSamples.Ascii(withFacet: false)));

    [Theory]
    [InlineData("")]
    [InlineData("solid")]
    [InlineData("%PDF-1.7 not a model")]
    public void Other_content_is_not_stl(string content) =>
        Assert.Equal(StlCheckResult.NotStl, Check(Encoding.ASCII.GetBytes(content)));

    [Fact]
    public void Random_bytes_are_not_stl()
    {
        var bytes = new byte[5000];
        new Random(42).NextBytes(bytes);
        Assert.Equal(StlCheckResult.NotStl, Check(bytes));
    }

    private static StlCheckResult Check(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return StlValidator.Check(stream);
    }
}
