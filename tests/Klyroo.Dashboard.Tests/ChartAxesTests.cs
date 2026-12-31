using Klyroo.Charts;
using System.Globalization;
using Bunit;
using Klyroo.UI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A chart placed by time or by number, a scatter chart with bubbles, and reference lines and bands: all opt-in, drawn by KlyChart.
public sealed class ChartAxesTests : BunitContext
{
    private static readonly IReadOnlyList<DateTime> Days = [new(2026, 3, 1), new(2026, 3, 2), new(2026, 3, 10)];

    private static readonly DashboardChartSeries Visits = new("visits", "Visits", [10, 20, 30], DashboardChartSeriesType.Line);

    public ChartAxesTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    private IRenderedComponent<KlyDashboardChart> Chart(Action<ComponentParameterCollectionBuilder<KlyDashboardChart>> parameters) =>
        Render<KlyDashboardChart>(parameters);

    [Fact]
    public void Times_place_the_rows_on_a_time_axis_without_categories()
    {
        var cut = Chart(p => p.Add(x => x.Type, DashboardChartType.Line).Add(x => x.Times, Days).Add(x => x.Series, [Visits]).Add(x => x.TimeGap, TimeSpan.FromDays(3)));

        var chart = cut.FindComponent<KlyChart<int, DateTime>>().Instance;
        Assert.Equal(KlyChartIndexScale.Time, chart.IndexScale);
        Assert.Equal(TimeSpan.FromDays(3), chart.TimeGap);
        Assert.Equal(Days, chart.Data!.Select(chart.Index!));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-empty]"));
        Assert.Empty(cut.FindComponents<KlyChart<int, string>>());
    }

    [Fact]
    public void The_table_of_a_time_chart_writes_the_times_in_iso_and_keeps_the_categories_that_name_them()
    {
        var cut = Chart(p => p.Add(x => x.Times, Days).Add(x => x.Series, [Visits]));
        var table = cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!();
        Assert.Equal(["time", "visits"], table.Columns.Select(c => c.Key));
        Assert.Equal("Time", table.Columns[0].Label);
        Assert.Equal(["2026-03-01", "2026-03-02", "2026-03-10"], table.Rows.Select(r => r["time"]));

        var named = Chart(p => p.Add(x => x.Times, [new DateTime(2026, 3, 1, 9, 30, 0), new DateTime(2026, 3, 1, 10, 0, 0)])
            .Add(x => x.Categories, ["open", "close"]).Add(x => x.XLabel, "When").Add(x => x.Series, [Visits]));
        var withNames = named.FindComponent<KlyDashboardCard>().Instance.Tabulate!();
        Assert.Equal(["category", "time", "visits"], withNames.Columns.Select(c => c.Key));
        Assert.Equal("When", withNames.Columns[1].Label);
        Assert.Equal(["2026-03-01T09:30:00", "2026-03-01T10:00:00"], withNames.Rows.Select(r => r["time"]));
    }

    [Fact]
    public void A_pick_on_a_time_chart_names_the_row_by_its_category_else_by_its_time()
    {
        DashboardChartSelection? picked = null;
        var cut = Chart(p => p.Add(x => x.Times, Days).Add(x => x.Series, [Visits]).Add(x => x.OnSelect, (DashboardChartSelection s) => picked = s));
        var chart = cut.FindComponent<KlyChart<int, DateTime>>();

        cut.InvokeAsync(() => chart.Instance.OnSelect.InvokeAsync(new KlyChartSelectEventArgs<int, DateTime>(1, Days[1], "visits", 0, 20, 1)));

        Assert.Equal(new DashboardChartSelection(Days[1].ToString("d", chart.Instance.Culture), "visits", 20), picked);
    }

    [Fact]
    public void A_donut_keeps_the_slices_of_its_categories_even_with_times()
    {
        var cut = Chart(p => p.Add(x => x.Type, DashboardChartType.Donut).Add(x => x.Times, Days).Add(x => x.Categories, ["a", "b", "c"]).Add(x => x.Series, [Visits]));

        var chart = cut.FindComponent<KlyChart<int, string>>().Instance;
        Assert.Null(chart.IndexScale);
        Assert.Equal(["a", "b", "c"], chart.Data!.Select(chart.Index!));
    }

    [Fact]
    public void XValues_place_a_scatter_chart_by_number_and_sizes_make_bubbles()
    {
        var weight = Visits with { Type = DashboardChartSeriesType.Bar, Sizes = [1, 4, double.NaN] };
        var cut = Chart(p => p.Add(x => x.Type, DashboardChartType.Scatter).Add(x => x.XValues, [3, double.NaN, 1])
            .Add(x => x.Categories, ["A", "B", "C"]).Add(x => x.XLabel, "Price").Add(x => x.YLabel, "Sales").Add(x => x.Series, [weight]));

        var chart = cut.FindComponent<KlyChart<int, double?>>().Instance;
        Assert.Equal(KlyChartType.Scatter, chart.Type);
        Assert.Equal(KlyChartIndexScale.Linear, chart.IndexScale);
        Assert.Equal("Price", chart.XLabel);
        Assert.Equal("Sales", chart.YLabel);
        Assert.Equal([3d, null, 1d], chart.Data!.Select(chart.Index!));
        var size = chart.Categories!.Single().Size!;
        Assert.Equal([1d, 4d, null], chart.Data!.Select(size));
        Assert.Equal("scatter", cut.Find("[data-slot=dashboard-chart]").GetAttribute("data-type"));

        var table = cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!();
        Assert.Equal(["category", "x", "visits", "visits.size"], table.Columns.Select(c => c.Key));
        Assert.Equal(["Category", "Price", "Visits", "Size of Visits"], table.Columns.Select(c => c.Label));
        Assert.Equal(["3", null, "1"], table.Rows.Select(r => r["x"]));
        Assert.Equal(["1", "4", null], table.Rows.Select(r => r["visits.size"]));
    }

    [Fact]
    public void Sizes_only_count_in_a_scatter_chart()
    {
        var cut = Chart(p => p.Add(x => x.Type, DashboardChartType.Line).Add(x => x.Categories, ["a", "b", "c"]).Add(x => x.Series, [Visits with { Sizes = [1, 2, 3] }]));

        Assert.Null(cut.FindComponent<KlyChart<int, string>>().Instance.Categories!.Single().Size);
        Assert.DoesNotContain(cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!().Columns, c => c.Key == "visits.size");
    }

    [Fact]
    public void A_scatter_chart_over_max_points_draws_an_even_sample_with_the_extremes()
    {
        var count = 1000;
        var xs = Enumerable.Range(0, count).Select(i => (double)i).ToList();
        var ys = Enumerable.Range(0, count).Select(i => i == 503 ? 9999.0 : i % 17).ToList();
        var cut = Chart(p => p.Add(x => x.Type, DashboardChartType.Scatter).Add(x => x.XValues, xs).Add(x => x.MaxPoints, 100)
            .Add(x => x.Series, [new DashboardChartSeries("y", "Y", ys)]));

        var chart = cut.FindComponent<KlyChart<int, double?>>().Instance;
        var drawn = chart.Data!.Select(chart.Index!).ToList();
        Assert.InRange(drawn.Count, 100, 104);
        Assert.Contains(503d, drawn);
        Assert.Contains(0d, drawn);
        Assert.Contains(999d, drawn);
        Assert.Equal(count, cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!().Rows.Count);
    }

    [Fact]
    public void Spread_keeps_every_point_that_fits_and_otherwise_a_stride_and_the_extremes_of_each_measure()
    {
        Assert.Equal([0, 1, 2], DashboardSampling.Spread(null, [[1, 2, 3]], 3, 5));

        var xs = Enumerable.Range(0, 100).Select(i => i == 41 ? -5.0 : i).ToList();
        IReadOnlyList<double> ys = Enumerable.Range(0, 100).Select(i => i == 77 ? 500.0 : i == 13 ? double.NaN : 1).ToList();
        var kept = DashboardSampling.Spread(xs, [ys], 100, 10);

        Assert.Equal(kept.Order(), kept);
        Assert.Contains(41, kept);
        Assert.Contains(77, kept);
        Assert.Contains(99, kept);
        Assert.Contains(0, kept);
        Assert.InRange(kept.Count, 10, 14);
        Assert.Throws<ArgumentOutOfRangeException>(() => DashboardSampling.Spread(null, [], 10, 2));
    }

    [Fact]
    public void References_reach_the_chart_with_their_label_band_and_color()
    {
        var cut = Chart(p => p.Add(x => x.Type, DashboardChartType.Line).Add(x => x.Times, Days).Add(x => x.Series, [Visits])
            .Add(x => x.References, [new DashboardChartReference(25, "Target") { Color = "success" }, new DashboardChartReference(5, "Normal") { To = 15 }, new DashboardChartReference(double.NaN)])
            .Add(x => x.IndexReferences, [
                new DashboardChartIndexReference { Time = Days[1], Label = "Release", Color = "warning" },
                new DashboardChartIndexReference { Time = Days[0], ToTime = Days[1], Label = "Campaign" },
                new DashboardChartIndexReference { Category = "a", Label = "Not on this axis" },
            ]));

        var chart = cut.FindComponent<KlyChart<int, DateTime>>().Instance;
        Assert.Collection(chart.References!,
            r => Assert.Equal((25d, 25d, false, "Target", (KlyColor?)new KlyColor("success")), (r.From, r.To, r.IsBand, r.Label, r.Color)),
            r => Assert.Equal((5d, 15d, true, "Normal", (KlyColor?)null), (r.From, r.To, r.IsBand, r.Label, r.Color)));
        Assert.Collection(chart.IndexReferences!,
            r => Assert.Equal((Days[1], false, "Release"), (r.From, r.IsBand, r.Label)),
            r => Assert.Equal((Days[0], Days[1], true), (r.From, r.To, r.IsBand)));
        Assert.Contains("Release", cut.Markup);
        Assert.Contains("Target", cut.Markup);
    }

    [Fact]
    public void Index_references_of_a_category_chart_use_the_categories()
    {
        var cut = Chart(p => p.Add(x => x.Categories, ["Jan", "Feb", "Mar"]).Add(x => x.Series, [Visits with { Type = DashboardChartSeriesType.Bar }])
            .Add(x => x.IndexReferences, [new DashboardChartIndexReference { Category = "Feb", ToCategory = "Mar", Label = "Promo" }, new DashboardChartIndexReference { Time = Days[0] }]));

        var reference = Assert.Single(cut.FindComponent<KlyChart<int, string>>().Instance.IndexReferences!);
        Assert.Equal(("Feb", "Mar", true, "Promo"), (reference.From, reference.To, reference.IsBand, reference.Label));
    }

    [Fact]
    public void Labeled_bars_keep_references_and_a_donut_omits_them()
    {
        var compact = Chart(p => p.Add(x => x.Categories, ["a", "b", "c"]).Add(x => x.ShowLabels, true)
            .Add(x => x.Series, [Visits with { Type = DashboardChartSeriesType.Bar }]).Add(x => x.References, [new DashboardChartReference(50, "Target")]));
        Assert.Single(compact.FindComponents<KlyChart<int, string>>());
        Assert.Contains("Target", compact.Markup);

        var donut = Chart(p => p.Add(x => x.Type, DashboardChartType.Donut).Add(x => x.Categories, ["a", "b", "c"]).Add(x => x.Series, [Visits])
            .Add(x => x.References, [new DashboardChartReference(50, "Target")]));
        Assert.Null(donut.FindComponent<KlyChart<int, string>>().Instance.References);
    }

    [Fact]
    public void A_chart_without_times_numbers_or_categories_is_empty()
    {
        var cut = Chart(p => p.Add(x => x.Times, []).Add(x => x.Series, [Visits]));

        Assert.NotEmpty(cut.FindAll("[data-slot=dashboard-empty]"));
    }

    [Fact]
    public void Every_locale_names_the_size_column()
    {
        Assert.Equal("Taille de Visites", DashboardLocales.Fr.ColumnSizeOf("Visites"));
        Assert.All(DashboardLocales.Tables.Values, t => Assert.Contains("Region", t.ColumnSizeOf("Region")));
    }
}
