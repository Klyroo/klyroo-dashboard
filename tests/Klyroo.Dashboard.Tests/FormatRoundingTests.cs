using System.Globalization;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A value that rounds to zero at the precision shown is written as a plain zero, and very large values keep a suffix.
public sealed class FormatRoundingTests
{
    [Theory]
    [InlineData(-0.04, DashboardFormatPreset.Delta, "0%")]
    [InlineData(0.04, DashboardFormatPreset.Delta, "0%")]
    [InlineData(-0.04, DashboardFormatPreset.Percent, "0%")]
    [InlineData(-0.0004, DashboardFormatPreset.Ratio, "0%")]
    [InlineData(-0.04, DashboardFormatPreset.Points, "0 pts")]
    [InlineData(0.04, DashboardFormatPreset.Signed, "0")]
    [InlineData(-0.04, DashboardFormatPreset.Number, "0")]
    [InlineData(-0.04, DashboardFormatPreset.Decimal, "0")]
    [InlineData(-0.4, DashboardFormatPreset.Integer, "0")]
    [InlineData(-0.04, DashboardFormatPreset.Compact, "0")]
    [InlineData(-0.06, DashboardFormatPreset.Delta, "-0.1%")]
    [InlineData(0.06, DashboardFormatPreset.Delta, "+0.1%")]
    [InlineData(-0.6, DashboardFormatPreset.Integer, "-1")]
    public void A_value_that_rounds_to_zero_has_no_sign(double value, DashboardFormatPreset preset, string expected)
    {
        Assert.Equal(expected, DashboardFormat.Format(value, preset, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void A_currency_amount_that_rounds_to_zero_has_no_sign()
    {
        Assert.Equal("€0", DashboardFormat.FormatCurrency(-0.004));
        Assert.Equal("€-0.01", DashboardFormat.FormatCurrency(-0.01));
    }

    [Theory]
    [InlineData(1_500_000_000_000, "1.5T")]
    [InlineData(999_960_000_000, "1T")]
    [InlineData(-2_000_000_000_000, "-2T")]
    public void Trillions_have_their_own_suffix(double value, string expected)
    {
        Assert.Equal(expected, DashboardFormat.FormatCompact(value, CultureInfo.InvariantCulture));
    }
}
