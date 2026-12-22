using System.Globalization;
using PrintFlow.Infrastructure;

namespace PrintFlow.Tests;

public class DecimalModelBinderTests
{
    [Theory]
    [InlineData("12,5", "12.5")]
    [InlineData("12.5", "12.5")]
    [InlineData("1 200,75", "1200.75")]
    [InlineData("1\u00a0200,75", "1200.75")]
    [InlineData("-3", "-3")]
    public void Reads_comma_point_and_spaces(string text, string expected)
    {
        Assert.True(DecimalModelBinder.TryParse(text, out var value));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.2.3")]
    [InlineData("1,200.50")]
    public void Rejects_unclear_values(string text) => Assert.False(DecimalModelBinder.TryParse(text, out _));
}
