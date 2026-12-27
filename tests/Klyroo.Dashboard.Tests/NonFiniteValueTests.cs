using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A NaN or infinite number from a data source never reaches the markup as "NaN" or "Infinity".
public sealed class NonFiniteValueTests : BunitContext
{
    public NonFiniteValueTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Fact]
    public void A_NaN_point_breaks_the_sparkline_instead_of_hiding_it()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Value, 3)
            .Add(x => x.Trend, [1, 2, double.NaN, 4, double.PositiveInfinity, 3]));

        var lines = cut.FindAll("[data-slot=dashboard-stat-sparkline] polyline");
        Assert.Equal(3, lines.Count);
        Assert.All(lines, l => Assert.DoesNotContain("NaN", l.GetAttribute("points"), StringComparison.Ordinal));
        // The scale is 1..4 from the finite points only: 1 is at the bottom (28), 4 at the top (4).
        Assert.Equal("0,28 20,20", lines[0].GetAttribute("points"));
        Assert.Equal("60,4", lines[1].GetAttribute("points"));
        Assert.Equal("100,12", lines[2].GetAttribute("points"));
    }

    [Fact]
    public void A_sparkline_of_finite_points_is_one_line()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Trend, [1, 2, 3]));
        Assert.Single(cut.FindAll("[data-slot=dashboard-stat-sparkline] polyline"));
    }

    [Fact]
    public void A_goal_with_a_NaN_value_draws_no_progress_bar()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Value, double.NaN).Add(x => x.Goal, 100));

        Assert.Empty(cut.FindAll("[data-slot=dashboard-stat-goal]"));
        Assert.DoesNotContain("NaN", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void An_infinite_delta_is_not_shown_as_an_arrow_with_a_dash()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Value, 3).Add(x => x.Delta, double.PositiveInfinity));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-stat-delta]"));
    }

    [Fact]
    public void Stats_leave_out_a_NaN_delta_and_a_NaN_progress()
    {
        var cut = Render<KlyDashboardStats>(p => p.Add(x => x.Items,
            [new DashboardStatsItem("a", "A", 1, Delta: double.NaN, Progress: double.NaN)]));

        Assert.Empty(cut.FindAll("[data-slot=dashboard-stats-delta]"));
        Assert.Empty(cut.FindAll("[role=progressbar]"));
        Assert.DoesNotContain("NaN", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void A_list_leaves_out_a_NaN_delta()
    {
        var cut = Render<KlyDashboardList>(p => p.Add(x => x.Items, [new DashboardListItem("A", Value: 1, Delta: double.NaN)]));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-list-delta]"));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void A_funnel_step_that_is_not_a_number_shows_the_placeholder(double value)
    {
        var cut = Render<KlyDashboardBars>(p => p.Add(x => x.Variant, DashboardBarsVariant.Funnel)
            .Add(x => x.Items, [new DashboardBarItem("Visits", 100), new DashboardBarItem("Signups", value)]));

        var notes = cut.FindAll("[data-slot=dashboard-funnel-note]");
        Assert.Equal(DashboardFormat.MissingValue, notes[1].TextContent.Trim());
    }
}
