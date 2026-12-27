using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The compact drawing lays its bars and labels out with flex items and places the line and its points from the left.
// In a right-to-left page the flex items would be mirrored and the line would no longer meet the bars of its category.
public sealed class CompactChartDirectionTests : BunitContext
{
    public CompactChartDirectionTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Fact]
    public void The_compact_drawing_keeps_a_left_to_right_order_in_a_right_to_left_page()
    {
        var cut = Render<KlyDashboardChart>(p => p
            .Add(x => x.Type, DashboardChartType.Bar)
            .Add(x => x.Categories, ["Jan", "Feb", "Mar"])
            .Add(x => x.Series, [
                new DashboardChartSeries("revenue", "Revenue", [10, 20, 30]),
                new DashboardChartSeries("target", "Target", [15, 15, 15], Type: DashboardChartSeriesType.Line),
            ]));

        Assert.NotEmpty(cut.FindAll("[data-slot=dashboard-chart-point]"));
        Assert.Equal("ltr", cut.Find("[data-slot=dashboard-chart-canvas]").GetAttribute("dir"));
    }
}
