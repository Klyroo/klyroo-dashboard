using Klyroo.Charts.Maui;
using System.Reflection;
using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

// The native chart placed by time or by number, the scatter chart with bubbles, and the reference lines and bands: as in the Blazor block.
public class ChartAxesTests
{
    private static readonly IReadOnlyList<DateTime> Days = [new(2026, 3, 1), new(2026, 3, 2), new(2026, 3, 10)];

    private static readonly DashboardChartSeries Visits = new("visits", "Visits", [10, 20, 30], DashboardChartSeriesType.Line);

    [Fact]
    public void Times_place_the_rows_on_a_time_axis_without_categories()
    {
        Invariant();
        var chart = new KlyDashboardChart { Type = DashboardChartType.Line, Times = Days, Series = [Visits], TimeGap = TimeSpan.FromDays(3) };

        Assert.False(chart.IsEmpty);
        var native = All<KlyChart<int, DateTime>>(chart).Single();
        Assert.Equal(KlyChartIndexScale.Time, native.IndexScale);
        Assert.Equal(TimeSpan.FromDays(3), native.TimeGap);
        Assert.Equal(Days, native.Data!.Select(native.Index!));
        Assert.Empty(All<KlyChart<int, string>>(chart));

        var table = chart.Tabulate!();
        Assert.Equal(["time", "visits"], table.Columns.Select(c => c.Key));
        Assert.Equal(["2026-03-01", "2026-03-02", "2026-03-10"], table.Rows.Select(r => r["time"]));
    }

    [Fact]
    public void A_pick_on_a_time_chart_names_the_row_by_its_time()
    {
        Invariant();
        var chart = new KlyDashboardChart { Times = Days, Series = [Visits] };
        DashboardChartSelection? picked = null;
        chart.Selected += (_, s) => picked = s;
        var native = All<KlyChart<int, DateTime>>(chart).Single();

        var field = typeof(KlyChart<int, DateTime>).GetField("Selected", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((EventHandler<KlyChartSelectEventArgs<int, DateTime>>?)field.GetValue(native))?.Invoke(native, new(2, Days[2], "visits", 0, 30, 2));

        Assert.Equal(new DashboardChartSelection("03/10/2026", "visits", 30), picked);
    }

    [Fact]
    public void XValues_place_a_scatter_chart_by_number_and_sizes_make_bubbles()
    {
        Invariant();
        var chart = new KlyDashboardChart
        {
            Type = DashboardChartType.Scatter,
            XValues = [3, double.NaN, 1],
            Categories = ["A", "B", "C"],
            XLabel = "Price",
            YLabel = "Sales",
            Series = [Visits with { Sizes = [1, 4, double.NaN] }],
        };

        var native = All<KlyChart<int, double?>>(chart).Single();
        Assert.Equal(KlyChartType.Scatter, native.Type);
        Assert.Equal(KlyChartIndexScale.Linear, native.IndexScale);
        Assert.Equal(("Price", "Sales"), (native.XLabel, native.YLabel));
        Assert.Equal([3d, null, 1d], native.Data!.Select(native.Index!));
        Assert.Equal([1d, 4d, null], native.Data!.Select(native.Categories!.Single().Size!));
        Assert.Equal(DashboardSkeletonKind.Lines, chart.SkeletonOf);

        var table = chart.Tabulate!();
        Assert.Equal(["category", "x", "visits", "visits.size"], table.Columns.Select(c => c.Key));
        Assert.Equal("Size of Visits", table.Columns[3].Label);
    }

    [Fact]
    public void A_scatter_chart_over_max_points_draws_an_even_sample_with_the_extremes()
    {
        var xs = Enumerable.Range(0, 1000).Select(i => (double)i).ToList();
        var ys = Enumerable.Range(0, 1000).Select(i => i == 503 ? 9999.0 : i % 17).ToList();
        var chart = new KlyDashboardChart { Type = DashboardChartType.Scatter, XValues = xs, MaxPoints = 100, Series = [new("y", "Y", ys)] };

        var native = All<KlyChart<int, double?>>(chart).Single();
        var drawn = native.Data!.Select(native.Index!).ToList();
        Assert.InRange(drawn.Count, 100, 104);
        Assert.Contains(503d, drawn);
        Assert.Equal(1000, chart.Tabulate!().Rows.Count);
    }

    [Fact]
    public void References_reach_the_native_chart_and_its_description()
    {
        Invariant();
        var chart = new KlyDashboardChart
        {
            Type = DashboardChartType.Line,
            Times = Days,
            Series = [Visits],
            References = [new DashboardChartReference(25, "Target") { Color = "success" }, new DashboardChartReference(5, "Normal") { To = 15 }],
            IndexReferences = [new DashboardChartIndexReference { Time = Days[1], Label = "Release" }, new DashboardChartIndexReference { Category = "x" }],
        };

        var native = All<KlyChart<int, DateTime>>(chart).Single();
        Assert.Equal(2, native.References!.Count);
        Assert.Equal(new KlyColor("success"), native.References[0].Color);
        Assert.True(native.References[1].IsBand);
        var release = Assert.Single(native.IndexReferences!);
        Assert.Equal((Days[1], "Release"), (release.From, release.Label));
        Assert.Contains(All<GraphicsView>(native), v => SemanticProperties.GetDescription(v)?.EndsWith("Reference lines: Target at 25, Normal from 5 to 15, Release at 03/02/2026.", StringComparison.Ordinal) == true);
    }

    [Fact]
    public void A_category_chart_takes_category_references_and_a_donut_none()
    {
        var bars = new KlyDashboardChart
        {
            Categories = ["Jan", "Feb", "Mar"],
            Series = [Visits with { Type = DashboardChartSeriesType.Bar }],
            IndexReferences = [new DashboardChartIndexReference { Category = "Feb", ToCategory = "Mar", Label = "Promo" }],
        };
        var promo = Assert.Single(All<KlyChart<int, string>>(bars).Single().IndexReferences!);
        Assert.Equal(("Feb", "Mar", true), (promo.From, promo.To, promo.IsBand));

        var donut = new KlyDashboardChart { Type = DashboardChartType.Donut, Categories = ["a", "b", "c"], Series = [Visits], References = [new DashboardChartReference(50)] };
        Assert.Null(All<KlyChart<int, string>>(donut).Single().References);
    }
}
