using Klyroo.Charts;
using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Klyroo.UI;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// KlyDashboardChart draws with KlyChart of Klyroo.Charts: axes, a zero baseline, negative values, and no minimum length for a bar.
public sealed class ChartTests : BunitContext
{
    private static readonly IReadOnlyList<string> Months = ["Jan", "Feb", "Mar"];
    private static readonly DashboardChartSeries Revenue = new("revenue", "Revenue", [10, 20, 30]);
    private static readonly DashboardChartSeries Target = new("target", "Target", [15, 15, 15], Type: DashboardChartSeriesType.Line);
    private static readonly DashboardChartSeries Previous = new("previous", "Previous", [8, 18, 25], IsComparison: true);

    public ChartTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    private IRenderedComponent<KlyDashboardChart> Chart(DashboardChartType type, IReadOnlyList<DashboardChartSeries> series, Action<ComponentParameterCollectionBuilder<KlyDashboardChart>>? more = null) =>
        Render<KlyDashboardChart>(p =>
        {
            p.Add(x => x.Type, type).Add(x => x.Categories, Months).Add(x => x.Series, series);
            more?.Invoke(p);
        });

    private static ChartDefinition Definition(IRenderedComponent<KlyDashboardChart> chart) =>
        chart.FindComponent<KlyPlot>().Instance.Definition;

    [Fact]
    public void Bars_have_axes_and_a_text_alternative()
    {
        var cut = Chart(DashboardChartType.Bar, [Revenue, Previous]);
        var scene = Definition(cut).Render(640, 320);
        Assert.Equal(3, scene.Groups.Count);
        Assert.All(scene.Groups, g => Assert.Equal(2, g.Points.Count));
        Assert.Contains("Jan", cut.FindAll("kly-plot svg text").Select(t => t.TextContent));
        Assert.Contains("Revenue", cut.Find("kly-plot thead").TextContent);
        Assert.Contains("Revenue", scene.Description);
    }

    [Fact]
    public void Bar_endpoints_fall_on_opposite_sides_of_zero_and_missing_values_are_omitted()
    {
        var cut = Chart(DashboardChartType.Bar, [new DashboardChartSeries("net", "Net", [10, 0, -5])]);
        var points = Definition(cut).Render(640, 320).Points;
        Assert.Equal(3, points.Count);
        Assert.True(points[0].Y < points[1].Y && points[1].Y < points[2].Y);
        var shortSeries = Chart(DashboardChartType.Bar, [new DashboardChartSeries("s", "Short", [4])]);
        Assert.Single(Definition(shortSeries).Render(640, 320).Points);
    }

    [Fact]
    public void Presets_choose_the_expected_mark_and_stack_series()
    {
        var line = Chart(DashboardChartType.Line, [Revenue, Previous]);
        Assert.Equal(6, Definition(line).Render(640, 320).Points.Count);
        Assert.Contains("Line", Definition(line).Marks.Single().GetType().Name);
        var area = Chart(DashboardChartType.Area, [Revenue]);
        Assert.Contains("Area", Definition(area).Marks.Single().GetType().Name);
        var horizontal = Chart(DashboardChartType.Bar, [Revenue], p => p.Add(x => x.Horizontal, true));
        var points = Definition(horizontal).Render(640, 320).Points;
        Assert.True(points[0].X < points[1].X && points[1].X < points[2].X);
        var stacked = Chart(DashboardChartType.Bar, [Revenue, Previous], p => p.Add(x => x.Stacked, true));
        var group = Definition(stacked).Render(640, 320).Groups[0];
        Assert.Equal(group.Points[0].X, group.Points[1].X);
        Assert.True(group.Points[0].Y > group.Points[1].Y);
        Assert.Contains("Line", Definition(Chart(DashboardChartType.Bar, [Target])).Marks.Single().GetType().Name);
    }

    [Fact]
    public void Comparison_series_are_muted()
    {
        var scene = Definition(Chart(DashboardChartType.Bar, [Previous, Revenue])).Render(640, 320);
        Assert.Equal("neutral", scene.Groups[0].Points[0].Color.Value);
        Assert.Equal("chart-2", scene.Groups[0].Points[1].Color.Value);
    }

    [Fact]
    public void A_donut_draws_the_first_series_that_is_not_a_comparison_and_shows_the_total()
    {
        var donut = Chart(DashboardChartType.Donut, [Previous, Revenue]);
        Assert.Equal(3, donut.FindAll("kly-plot svg path[data-point]").Count);
        Assert.Equal("60", donut.Find("[data-slot=dashboard-chart-donut-total]").TextContent);
        Assert.Contains("Mar", Definition(donut).Render(640, 320).Description);
    }

    [Fact]
    public void A_donut_does_not_draw_a_slice_for_a_zero_or_a_negative_value()
    {
        var donut = Chart(DashboardChartType.Donut, [new DashboardChartSeries("n", "Net", [10, 0, -5])]);
        Assert.Single(donut.FindAll("kly-plot svg path[data-point]"));
        Assert.Equal("10", donut.Find("[data-slot=dashboard-chart-donut-total]").TextContent);

        var empty = Chart(DashboardChartType.Donut, [new DashboardChartSeries("n", "Net", [0, 0, 0])]);
        Assert.Empty(empty.FindAll("kly-plot svg path[data-point]"));
        Assert.Equal("0", empty.Find("[data-slot=dashboard-chart-donut-total]").TextContent);
    }

    [Fact]
    public void Mixed_charts_share_one_plot_with_bars_lines_and_labels()
    {
        var cut = Chart(DashboardChartType.Bar, [Revenue, Target], p => p.Add(x => x.ShowLabels, true));
        Assert.Single(cut.FindComponents<KlyPlot>());
        var definition = Definition(cut);
        Assert.Equal(3, definition.Marks.Count);
        Assert.Contains("Bar", definition.Marks[0].GetType().Name);
        Assert.Contains("Line", definition.Marks[1].GetType().Name);
        Assert.Contains("Text", definition.Marks[2].GetType().Name);
        Assert.Contains("15", cut.FindAll("svg text").Select(t => t.TextContent));
    }

    private static Task Pick(IRenderedComponent<KlyDashboardChart> cut, int row, int series) =>
        cut.Find("kly-plot").TriggerEventAsync("onklypick", new KlyPickEventArgs { Row = row, Series = series });

    [Fact]
    public async Task OnSelect_makes_the_bars_selectable_and_reports_category_series_and_value_with_no_buttons()
    {
        var picked = new List<DashboardChartSelection>();
        var cut = Chart(DashboardChartType.Bar, [Revenue, Previous], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));

        // The drawing is the choice: no group of buttons under it, and KlyChart reports the picks.
        Assert.Empty(cut.FindAll("[data-slot=dashboard-chart-select]"));
        Assert.True(cut.Find("kly-plot").HasAttribute("data-selectable"));
        Assert.NotEmpty(cut.FindAll("kly-plot [data-point]"));

        await Pick(cut, 1, 0);

        Assert.Equal(new DashboardChartSelection("Feb", "revenue", 20), Assert.Single(picked));
    }

    [Fact]
    public async Task A_pick_is_reported_for_the_series_it_landed_on_comparison_series_included()
    {
        var picked = new List<DashboardChartSelection>();
        var two = Chart(DashboardChartType.Bar, [Revenue, new DashboardChartSeries("cost", "Cost", [1, 2, 3])], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));
        await Pick(two, 0, 1);
        Assert.Equal(new DashboardChartSelection("Jan", "cost", 1), picked[^1]);

        var compared = Chart(DashboardChartType.Bar, [Revenue, Previous], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));
        await Pick(compared, 2, 1);
        Assert.Equal(new DashboardChartSelection("Mar", "previous", 25), picked[^1]);

        // A comparison series with no value in the category is not picked: the first other series with a value stands for it.
        var gappy = Chart(DashboardChartType.Bar, [Revenue, new DashboardChartSeries("previous", "Previous", [8, double.NaN, 25], IsComparison: true)], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));
        await Pick(gappy, 1, 1);
        Assert.Equal(new DashboardChartSelection("Feb", "revenue", 20), picked[^1]);

        // The keyboard does not tell the series: the first one with a value.
        await Pick(compared, 0, -1);
        Assert.Equal(new DashboardChartSelection("Jan", "revenue", 10), picked[^1]);
    }

    [Fact]
    public async Task A_keyboard_pick_names_no_series_so_the_first_non_comparison_series_with_a_value_stands_for_the_category()
    {
        var picked = new List<DashboardChartSelection>();
        var cut = Chart(DashboardChartType.Bar, [Previous, Revenue], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));

        await Pick(cut, 1, -1);

        Assert.Equal(new DashboardChartSelection("Feb", "revenue", 20), Assert.Single(picked));
    }

    [Fact]
    public async Task A_donut_slice_is_picked_by_its_category_and_a_gap_or_a_stray_row_is_ignored()
    {
        var picked = new List<DashboardChartSelection>();
        var donut = Chart(DashboardChartType.Donut, [Revenue], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));

        await Pick(donut, 2, 0);
        Assert.Equal(new DashboardChartSelection("Mar", "revenue", 30), Assert.Single(picked));

        await Pick(donut, 9, 0);
        Assert.Single(picked);

        var gap = new DashboardChartSeries("n", "Net", [5, double.NaN, 7]);
        var line = Chart(DashboardChartType.Line, [gap], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));
        // The plot only creates focus groups for non-missing values.
        Assert.Equal(2, Definition(line).Render(640, 320).Groups.Count);
        await Pick(line, 2, 0);
        Assert.Single(picked);
        await Pick(line, 1, 0);
        Assert.Equal(new DashboardChartSelection("Mar", "n", 7), picked[^1]);
    }

    [Fact]
    public async Task Mixed_charts_route_selection_through_the_plot()
    {
        var picked = new List<DashboardChartSelection>();
        var cut = Chart(DashboardChartType.Bar, [Revenue, Target], p => p.Add(x => x.OnSelect, (DashboardChartSelection s) => picked.Add(s)));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-chart-select-point]"));
        await Pick(cut, 1, 1);
        Assert.Equal(new DashboardChartSelection("Feb", "target", 15), Assert.Single(picked));
    }

    [Fact]
    public void Without_OnSelect_the_chart_has_no_selection_buttons()
    {
        var cut = Chart(DashboardChartType.Bar, [Revenue]);

        Assert.Empty(cut.FindAll("[data-slot=dashboard-chart-select]"));
        Assert.False(cut.Find("kly-plot").HasAttribute("data-selectable"));
    }

    [Fact]
    public void A_NaN_or_infinite_value_is_a_gap_in_the_totals_the_description_and_the_table()
    {
        var series = new DashboardChartSeries("n", "Net", [10, double.NaN, double.PositiveInfinity, 20]);
        IReadOnlyList<string> cats = ["a", "b", "c", "d"];
        foreach (var compact in new[] { false, true })
        {
            var sum = Render<KlyDashboardChart>(p => p.Add(x => x.Categories, cats).Add(x => x.Series, [series]).Add(x => x.Totals, DashboardChartTotals.Sum).Add(x => x.ShowLabels, compact));
            Assert.Equal("30", sum.Find("[data-slot=dashboard-chart-total] span:last-child").TextContent.Trim());
            var average = Render<KlyDashboardChart>(p => p.Add(x => x.Categories, cats).Add(x => x.Series, [series]).Add(x => x.Totals, DashboardChartTotals.Average).Add(x => x.ShowLabels, compact));
            Assert.Equal("15", average.Find("[data-slot=dashboard-chart-total] span:last-child").TextContent.Trim());
            var description = Definition(sum).Render(640, 320).Description;
            Assert.DoesNotContain("NaN", description);
            Assert.DoesNotContain("Infinity", description);
            Assert.Contains("Net", description);
        }

        var onlyGaps = Render<KlyDashboardChart>(p => p.Add(x => x.Categories, ["a"]).Add(x => x.Series, [new DashboardChartSeries("n", "Net", [double.NaN])]).Add(x => x.Totals, DashboardChartTotals.Average));
        Assert.Equal("—", onlyGaps.Find("[data-slot=dashboard-chart-total] span:last-child").TextContent.Trim());

        var table = Render<KlyDashboardChart>(p => p.Add(x => x.Categories, cats).Add(x => x.Series, [series]).Add(x => x.Menu, true));
        table.Find("[data-slot=dashboard-card-table-toggle]").Click();
        Assert.Equal(["10", "", "", "20"], table.FindAll("[data-slot=dashboard-data-table] tbody tr").Select(r => r.QuerySelectorAll("td")[1].TextContent.Replace("—", "").Trim()));
    }

    [Fact]
    public void Totals_keep_negative_values_and_leave_out_comparison_series()
    {
        var cut = Chart(DashboardChartType.Bar, [new DashboardChartSeries("net", "Net", [10, 0, -15]), Previous], p => p.Add(x => x.Totals, DashboardChartTotals.Sum));
        Assert.Equal(["Net:"], cut.FindAll("[data-slot=dashboard-chart-total] span:first-child").Select(s => s.TextContent.Trim()));
        Assert.Equal("-5", cut.Find("[data-slot=dashboard-chart-total] span:last-child").TextContent.Trim());
    }
}
