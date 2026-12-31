using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A series that has no number at all has no total: the sum shows the placeholder, like the average, not a zero.
public sealed class TotalsGapTests : BunitContext
{
    public TotalsGapTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    [Theory]
    [InlineData(DashboardChartTotals.Sum)]
    [InlineData(DashboardChartTotals.Average)]
    public void A_series_of_gaps_has_no_total(DashboardChartTotals totals)
    {
        var cut = Render<KlyDashboardChart>(p => p
            .Add(x => x.Categories, ["a", "b"])
            .Add(x => x.Series, [new DashboardChartSeries("n", "Net", [double.NaN, double.PositiveInfinity]), new DashboardChartSeries("z", "Zero", [0, 0])])
            .Add(x => x.Totals, totals));

        var values = cut.FindAll("[data-slot=dashboard-chart-total] span:last-child").Select(e => e.TextContent.Trim()).ToList();
        Assert.Equal([DashboardFormat.MissingValue, "0"], values);
    }
}
