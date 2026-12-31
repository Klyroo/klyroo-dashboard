using Klyroo.Charts.Maui;
using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

// MaxPoints draws a long chart from the points LTTB keeps, as in the Blazor chart; the totals and the table view keep every point.
public class ChartSamplingTests
{
    private const int Count = 1000;
    private const int Spike = 734;

    private static readonly IReadOnlyList<string> Days = Enumerable.Range(0, Count).Select(i => $"d{i}").ToList();

    private static readonly IReadOnlyList<double> Values = Enumerable.Range(0, Count).Select(i => i == Spike ? 500.0 : 100 + 20 * Math.Sin(i / 50.0)).ToList();

    private static KlyChart<int, string> Native(KlyDashboardChart chart) => All<KlyChart<int, string>>(chart).Single();

    [Fact]
    public void Without_max_points_every_category_is_drawn()
    {
        var chart = new KlyDashboardChart { Type = DashboardChartType.Line, Categories = Days, Series = [new("v", "Visits", Values)] };

        Assert.Equal(Count, Native(chart).Data!.Count);
    }

    [Fact]
    public void Max_points_draws_the_points_lttb_keeps_with_their_own_categories()
    {
        var chart = new KlyDashboardChart { Type = DashboardChartType.Line, Categories = Days, Series = [new("v", "Visits", Values)], MaxPoints = 200 };

        var native = Native(chart);
        Assert.Equal(200, native.Data!.Count);
        var labels = native.Data.Select(native.Index!).ToList();
        Assert.Equal("d0", labels[0]);
        Assert.Equal($"d{Count - 1}", labels[^1]);
        Assert.Contains($"d{Spike}", labels);
    }

    [Fact]
    public void The_labeled_plot_the_totals_and_the_table_view()
    {
        var chart = new KlyDashboardChart
        {
            Type = DashboardChartType.Bar,
            ShowLabels = true,
            Categories = Days,
            Series = [new("v", "Visits", Values)],
            MaxPoints = 100,
            Totals = DashboardChartTotals.Sum,
            Formatter = v => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture),
        };

        Assert.Equal(100, Native(chart).Data.Count);
        Assert.Contains($"d{Spike}", Native(chart).Data.Select(Native(chart).Index));
        Assert.Contains(Values.Sum().ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), Texts(PhaseOf(chart)));
        Assert.Equal(Count, chart.Tabulate!().Rows.Count);
    }

    [Fact]
    public void A_short_chart_and_a_donut_are_drawn_whole()
    {
        var shortChart = new KlyDashboardChart { Type = DashboardChartType.Line, Categories = Days.Take(50).ToList(), Series = [new("v", "Visits", Values.Take(50).ToList())], MaxPoints = 500 };
        Assert.Equal(50, Native(shortChart).Data!.Count);

        var donut = new KlyDashboardChart { Type = DashboardChartType.Donut, Categories = Days.Take(20).ToList(), Series = [new("v", "Visits", Values.Take(20).ToList())], MaxPoints = 5 };
        Assert.Equal(20, Native(donut).Data!.Count);
    }
}
