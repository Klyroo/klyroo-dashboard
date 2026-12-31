using System.Globalization;
using Bunit;
using Klyroo.Charts;
using Klyroo.UI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// MaxPoints draws a long chart from the points LTTB keeps; the table view, the CSV and the totals keep every point.
public sealed class ChartSamplingTests : BunitContext
{
    private const int Count = 1000;
    private const int Spike = 734;

    private static readonly IReadOnlyList<string> Days = Enumerable.Range(0, Count).Select(i => $"d{i}").ToList();

    // A slow wave with one spike: the spike is the point a naive "every nth point" sampling loses.
    private static readonly DashboardChartSeries Wave = new("visits", "Visits",
        Enumerable.Range(0, Count).Select(i => i == Spike ? 500.0 : 100 + 20 * Math.Sin(i / 50.0)).ToList(), DashboardChartSeriesType.Line);

    public ChartSamplingTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    // --- DashboardSampling ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Lttb_keeps_every_point_of_a_short_series()
    {
        Assert.Equal([0, 1, 2, 3, 4], DashboardSampling.LargestTriangleThreeBuckets([1, 5, 2, 8, 3], 5));
        Assert.Equal([0, 1, 2], DashboardSampling.LargestTriangleThreeBuckets([1, 2, 3], 10));
    }

    [Fact]
    public void Lttb_keeps_the_first_the_last_and_the_spike_and_exactly_max_points()
    {
        var kept = DashboardSampling.LargestTriangleThreeBuckets(Wave.Values, 200);

        Assert.Equal(200, kept.Count);
        Assert.Equal(0, kept[0]);
        Assert.Equal(Count - 1, kept[^1]);
        Assert.Contains(Spike, kept);
        Assert.Equal(kept.Order(), kept);
        Assert.Equal(kept.Count, kept.Distinct().Count());
    }

    [Fact]
    public void Lttb_keeps_a_gap_as_a_gap()
    {
        var values = Enumerable.Range(0, 1000).Select(i => i is >= 400 and < 450 ? double.NaN : i % 7).ToList();

        var kept = DashboardSampling.LargestTriangleThreeBuckets(values, 50);

        Assert.Contains(400, kept);
        Assert.DoesNotContain(kept, i => i is > 400 and < 450);
        Assert.Equal(51, kept.Count);
    }

    [Fact]
    public void Lttb_keeps_every_finite_point_of_a_sparse_series_and_the_start_of_each_gap()
    {
        var values = Enumerable.Range(0, 100).Select(i => i % 10 == 0 ? i : double.NaN).ToList();

        var kept = DashboardSampling.LargestTriangleThreeBuckets(values, 20);

        Assert.Equal([0, 1, 10, 11, 20, 21, 30, 31, 40, 41, 50, 51, 60, 61, 70, 71, 80, 81, 90, 91], kept);
    }

    [Fact]
    public void Lttb_refuses_fewer_than_three_points()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DashboardSampling.LargestTriangleThreeBuckets([1, 2, 3, 4], 2));
        Assert.Throws<ArgumentNullException>(() => DashboardSampling.LargestTriangleThreeBuckets(null!, 3));
    }

    [Fact]
    public void Categories_share_the_budget_between_the_series()
    {
        var other = Enumerable.Range(0, Count).Select(i => (double)(i % 13)).ToList();

        var kept = DashboardSampling.Categories([Wave.Values, other], Count, 300);

        Assert.InRange(kept.Count, 150, 302);
        Assert.Contains(Spike, kept);
        Assert.Equal(Enumerable.Range(0, 10), DashboardSampling.Categories([Wave.Values], 10, 300));
    }

    // --- KlyDashboardChart -------------------------------------------------------------------------------------------------------------------

    private IRenderedComponent<KlyDashboardChart> Chart(int? maxPoints, DashboardChartType type = DashboardChartType.Line, IReadOnlyList<DashboardChartSeries>? series = null, IReadOnlyList<string>? categories = null, Action<ComponentParameterCollectionBuilder<KlyDashboardChart>>? more = null) =>
        Render<KlyDashboardChart>(p =>
        {
            p.Add(x => x.Title, "Visits").Add(x => x.Type, type).Add(x => x.Categories, categories ?? Days).Add(x => x.Series, series ?? [Wave]).Add(x => x.MaxPoints, maxPoints);
            more?.Invoke(p);
        });

    private static List<int> Plotted(IRenderedComponent<KlyDashboardChart> cut) =>
        cut.FindComponent<KlyChart<int, string>>().Instance.Data.ToList();

    [Fact]
    public void Without_max_points_every_category_is_drawn()
    {
        Assert.Equal(Count, Plotted(Chart(null)).Count);
    }

    [Fact]
    public void Max_points_draws_the_points_lttb_keeps_with_their_own_categories_and_values()
    {
        var cut = Chart(250);

        var chart = cut.FindComponent<KlyChart<int, string>>().Instance;
        var rows = chart.Data.ToList();
        Assert.Equal(250, rows.Count);
        var labels = rows.Select(chart.Index).ToList();
        Assert.Equal("d0", labels[0]);
        Assert.Equal($"d{Count - 1}", labels[^1]);
        Assert.Contains($"d{Spike}", labels);
        var spikeRow = rows[labels.IndexOf($"d{Spike}")];
        Assert.Equal(500, chart.Categories[0].Value(spikeRow));
    }

    [Fact]
    public void A_chart_under_the_limit_is_drawn_exactly_as_without_it()
    {
        var categories = Days.Take(120).ToList();
        var series = new DashboardChartSeries("visits", "Visits", Wave.Values.Take(120).ToList(), DashboardChartSeriesType.Line);

        var plain = Chart(null, series: [series], categories: categories);
        var limited = Chart(500, series: [series], categories: categories);

        // The handler ids and the generated element ids differ from one render to the next; everything else is the same.
        static string Stable(string markup) => System.Text.RegularExpressions.Regex.Replace(
            System.Text.RegularExpressions.Regex.Replace(markup, @"blazor:on[\w:]+=""\d+""", ""), @"kly-[a-z-]+-[0-9a-f]{8,}", "id");
        Assert.Equal(Stable(plain.Markup), Stable(limited.Markup));
    }

    [Fact]
    public void The_table_view_the_csv_and_the_totals_keep_every_category()
    {
        var cut = Chart(100, more: p => p.Add(x => x.Totals, DashboardChartTotals.Sum).Add(x => x.Formatter, v => v.ToString("0.###", CultureInfo.InvariantCulture)));

        var table = cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!();
        Assert.Equal(Count, table.Rows.Count);
        Assert.Equal(Wave.Values.Sum().ToString("0.###", CultureInfo.InvariantCulture), cut.Find("[data-slot=dashboard-chart-total] span.font-bold").TextContent.Trim());
    }

    [Fact]
    public async Task The_labeled_plot_draws_a_column_per_kept_category_and_reports_the_right_pick()
    {
        var bars = new DashboardChartSeries("orders", "Orders", Wave.Values, DashboardChartSeriesType.Bar);
        var picks = new List<DashboardChartSelection>();
        var cut = Chart(100, DashboardChartType.Bar, [bars], more: p => p.Add(x => x.ShowLabels, true).Add(x => x.OnSelect, (DashboardChartSelection s) => picks.Add(s)));

        var groups = cut.FindComponent<KlyPlot>().Instance.Definition.Render(640, 320).Groups;
        Assert.Equal(100, groups.Count);
        var index = groups.ToList().FindIndex(g => g.Title == $"d{Spike}");
        Assert.True(index >= 0);
        await cut.Find("kly-plot").TriggerEventAsync("onklypick", new KlyPickEventArgs { Row = index, Series = 0 });
        Assert.Equal(new DashboardChartSelection($"d{Spike}", "orders", 500), Assert.Single(picks));
    }

    [Fact]
    public void A_donut_is_never_sampled()
    {
        var slices = Enumerable.Range(0, 20).Select(i => $"s{i}").ToList();
        var share = new DashboardChartSeries("share", "Share", Enumerable.Range(1, 20).Select(i => (double)i).ToList());

        var cut = Chart(5, DashboardChartType.Donut, [share], slices);

        Assert.Equal(20, Plotted(cut).Count);
    }
}
