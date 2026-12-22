using System.Globalization;
using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The suffixes of the compact numbers (K, M, B, T in English) come from the texts of the locale.
public sealed class CompactSuffixTests : BunitContext
{
    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    private IRenderedComponent<CascadingValue<KlyLocale>> StatIn(KlyLocale locale, double value, DashboardFormatPreset format = DashboardFormatPreset.Compact) =>
        Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, locale).AddChildContent<KlyDashboardStat>(s => s
            .Add(x => x.Label, "Revenue").Add(x => x.Value, value).Add(x => x.Format, format)));

    [Fact]
    public void The_english_suffixes_are_unchanged()
    {
        Assert.Equal("12.5K", DashboardFormat.FormatCompact(12_500));
        Assert.Equal("1.2T", DashboardFormat.FormatCompact(1.2e12));
        Assert.Equal("12.5K", DashboardFormat.Format(12_500, DashboardFormatPreset.Compact, null, null, DashboardLocales.En.CompactSuffixes));
        Assert.Equal(["K", "M", "B", "T"], DashboardLocales.En.CompactSuffixes);
    }

    [Theory]
    [InlineData(12_500, "12,5\u00a0k")]
    [InlineData(3_400_000, "3,4\u00a0M")]
    [InlineData(3_400_000_000, "3,4\u00a0Md")]
    [InlineData(1_200_000_000_000, "1,2\u00a0Bn")]
    [InlineData(999_999, "1\u00a0M")]
    [InlineData(950, "950")]
    [InlineData(-12_500, "-12,5\u00a0k")]
    public void French_writes_its_own_suffixes_after_a_no_break_space(double value, string expected)
    {
        Assert.Equal(expected, DashboardFormat.FormatCompact(value, French, DashboardLocales.Fr.CompactSuffixes));
    }

    [Fact]
    public void The_number_preset_uses_the_suffixes_for_large_values()
    {
        Assert.Equal("25\u00a0Tsd.", DashboardFormat.Format(25_000, DashboardFormatPreset.Number, CultureInfo.GetCultureInfo("de-DE"), null, DashboardLocales.De.CompactSuffixes));
        Assert.Equal("9.999", DashboardFormat.Format(9_999, DashboardFormatPreset.Number, CultureInfo.GetCultureInfo("de-DE"), null, DashboardLocales.De.CompactSuffixes));
    }

    [Fact]
    public void Four_suffixes_are_required()
    {
        Assert.Throws<ArgumentException>(() => DashboardFormat.FormatCompact(1_000, null, ["k", "M"]));
        Assert.Throws<ArgumentException>(() => DashboardFormat.Format(1_000, DashboardFormatPreset.Compact, null, null, ["k"]));
        Assert.Throws<ArgumentNullException>(() => DashboardFormat.FormatCompact(1_000, null, null!));
    }

    [Fact]
    public void A_block_writes_the_suffixes_of_its_locale()
    {
        Services.AddKlyrooDashboard();

        Assert.Equal("12,5\u00a0k", StatIn(KlyLocales.Fr, 12_500).Find("[data-slot=dashboard-stat-value]").TextContent.Trim());
        Assert.Equal("12.5K", StatIn(KlyLocales.En, 12_500).Find("[data-slot=dashboard-stat-value]").TextContent.Trim());
        Assert.Equal("4,2\u00a0млн", StatIn(KlyLocales.All.Single(l => l.Code == "ru"), 4_200_000, DashboardFormatPreset.Number).Find("[data-slot=dashboard-stat-value]").TextContent.Trim());
    }

    [Fact]
    public void The_suffixes_can_be_changed_like_any_text()
    {
        Services.AddKlyrooDashboard(o => o.Texts("en", t => t with { CompactSuffixes = ["k", "M", "G", "T"] }));

        Assert.Equal("3.4G", StatIn(KlyLocales.En, 3.4e9).Find("[data-slot=dashboard-stat-value]").TextContent.Trim());
    }

    [Fact]
    public void Every_locale_has_four_suffixes()
    {
        foreach (var (code, texts) in DashboardLocales.Tables)
        {
            Assert.True(texts.CompactSuffixes.Count == 4, code);
            Assert.All(texts.CompactSuffixes, s => Assert.False(string.IsNullOrWhiteSpace(s), code));
        }
    }
}
