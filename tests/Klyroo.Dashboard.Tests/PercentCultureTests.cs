using System.Globalization;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The percent sign goes where the culture puts it: after a no-break space in French and German, as the French texts of the blocks
// already write it ("60 % de l’étape précédente"), right after the number in English and in the invariant culture.
public sealed class PercentCultureTests
{
    [Theory]
    [InlineData("fr-FR", 12.5, DashboardFormatPreset.Percent, "12,5\u00A0%")]
    [InlineData("fr-FR", 0.57, DashboardFormatPreset.Ratio, "57\u00A0%")]
    [InlineData("fr-FR", 12.5, DashboardFormatPreset.Delta, "+12,5\u00A0%")]
    [InlineData("fr-FR", -4.5, DashboardFormatPreset.Delta, "-4,5\u00A0%")]
    [InlineData("fr-FR", -0.04, DashboardFormatPreset.Delta, "0\u00A0%")]
    [InlineData("de-DE", 12.5, DashboardFormatPreset.Percent, "12,5\u00A0%")]
    [InlineData("en-US", 12.5, DashboardFormatPreset.Percent, "12.5%")]
    [InlineData("en-US", -4.5, DashboardFormatPreset.Delta, "-4.5%")]
    [InlineData("", 12.5, DashboardFormatPreset.Delta, "+12.5%")]
    [InlineData("", -4.5, DashboardFormatPreset.Delta, "-4.5%")]
    [InlineData("", 0.84, DashboardFormatPreset.Ratio, "84%")]
    public void The_percent_sign_follows_the_culture(string culture, double value, DashboardFormatPreset preset, string expected)
    {
        Assert.Equal(expected, DashboardFormat.Format(value, preset, CultureInfo.GetCultureInfo(culture)));
    }

    [Fact]
    public void The_percent_symbol_and_pattern_come_from_the_culture()
    {
        var custom = (CultureInfo)CultureInfo.GetCultureInfo("en-US").Clone();
        custom.NumberFormat.PercentSymbol = "pct";
        custom.NumberFormat.PercentPositivePattern = 3;
        custom.NumberFormat.PercentNegativePattern = 7;
        Assert.Equal("pct\u00A012.5", DashboardFormat.Format(12.5, DashboardFormatPreset.Percent, custom));
        Assert.Equal("-pct\u00A04.5", DashboardFormat.Format(-4.5, DashboardFormatPreset.Delta, custom));
    }
}
