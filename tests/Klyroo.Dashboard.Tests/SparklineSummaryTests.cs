using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The sparkline of a Stat is an image with a text alternative: its first, last and highest values, written like the value.
public sealed class SparklineSummaryTests : BunitContext
{
    public SparklineSummaryTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Fact]
    public void The_sparkline_tells_its_first_last_and_highest_values()
    {
        var cut = Render<KlyDashboardStat>(p => p
            .Add(x => x.Label, "Orders")
            .Add(x => x.Value, 14)
            .Add(x => x.Trend, [double.NaN, 10, 16, 12, 14, double.PositiveInfinity]));

        var svg = cut.Find("[data-slot=dashboard-stat-sparkline]");
        Assert.Equal("img", svg.GetAttribute("role"));
        Assert.Equal("Trend from 10 to 14, highest 16", svg.GetAttribute("aria-label"));
        Assert.False(svg.HasAttribute("aria-hidden"));
    }

    [Fact]
    public void The_summary_follows_the_format_and_the_locale()
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p
            .Add(x => x.Value, KlyLocales.Fr)
            .AddChildContent<KlyDashboardStat>(s => s
                .Add(x => x.Label, "Ventes")
                .Add(x => x.Value, 0.5)
                .Add(x => x.Format, DashboardFormatPreset.Ratio)
                .Add(x => x.Trend, [0.25, 0.75, 0.5])));

        Assert.Equal("Tendance de 25\u00A0% à 50\u00A0%, maximum 75\u00A0%", cut.Find("[data-slot=dashboard-stat-sparkline]").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_sparkline_without_a_number_stays_hidden()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Trend, [double.NaN, double.NaN]));

        var svg = cut.Find("[data-slot=dashboard-stat-sparkline]");
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.False(svg.HasAttribute("aria-label"));
    }
}
