using System.Globalization;
using Bunit;
using Klyroo.Charts;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// KlyDashboardPlot puts any chart of Klyroo.Charts in the frame of a block.
public sealed class PlotTests : BunitContext
{
    private sealed record Sale(DateTime Day, string Region, double Amount);

    private static readonly Sale[] Sales =
    [
        new(new(2026, 3, 2), "EMEA", 1234.5678),
        new(new(2026, 3, 2), "US", 10),
        new(new(2026, 3, 3), "EMEA", -4.25),
    ];

    private static readonly ChartDefinition Lines = new()
    {
        Marks = [Mark.LineY(Sales, s => s.Day, s => s.Amount) with { ColorBy = s => s.Region }],
        X = new() { Label = "Day" },
        Y = new() { Label = "Revenue", Format = "N0" },
    };

    public PlotTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    private IRenderedComponent<KlyDashboardPlot> Plot(ChartDefinition? definition, Action<ComponentParameterCollectionBuilder<KlyDashboardPlot>>? more = null) =>
        Render<KlyDashboardPlot>(p =>
        {
            p.Add(x => x.Title, "Revenue").Add(x => x.Definition, definition);
            more?.Invoke(p);
        });

    private static DashboardDataTable TableOf(IRenderedComponent<KlyDashboardPlot> cut) => cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!();

    [Fact]
    public void The_chart_is_drawn_in_a_card_and_named_by_its_title()
    {
        var cut = Plot(Lines);

        Assert.Equal("content", cut.Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));
        Assert.Equal("Revenue", cut.Find("[data-slot=dashboard-card-title]").TextContent);
        Assert.NotEmpty(cut.FindAll("kly-plot[data-slot=dashboard-plot] svg path"));
        Assert.Equal("Revenue", cut.Find("[data-slot=plot]").GetAttribute("aria-label"));
        Assert.Equal("220", cut.Find("[data-slot=plot] svg").GetAttribute("height"));
        Assert.Contains("span 8", cut.Find("[data-slot=dashboard-card]").GetAttribute("style"));
    }

    [Fact]
    public void No_chart_or_a_chart_without_data_is_the_empty_state_of_the_block()
    {
        Assert.Equal("empty", Plot(null).Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));

        var cut = Plot(new() { Marks = [Mark.LineY(Array.Empty<Sale>(), s => s.Day, s => s.Amount)] });
        Assert.Equal("empty", cut.Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));
        Assert.Empty(cut.FindAll("kly-plot"));

        cut.Render(p => p.Add(x => x.Definition, Lines));
        Assert.Single(cut.FindAll("kly-plot"));
    }

    [Fact]
    public async Task A_chart_is_not_laid_out_before_its_source_is_ready()
    {
        var gate = new TaskCompletionSource<int>();
        var source = new DashboardResource<int>("sales", _ => gate.Task);
        var load = source.RefreshAsync();
        var read = 0;
        var chart = new ChartDefinition { Marks = [Mark.LineY(Sales, s => s.Day, s => { read++; return s.Amount; })] };

        var cut = Plot(chart, p => p.Add(x => x.Source, source).Add(x => x.Skeleton, DashboardSkeletonKind.Lines));
        Assert.Equal("loading", cut.Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));
        Assert.Equal(0, read);

        gate.SetResult(1);
        await load;
        cut.Render();
        Assert.Single(cut.FindAll("kly-plot"));
        Assert.True(read > 0);
    }

    [Fact]
    public void The_table_holds_every_value_with_full_precision()
    {
        var table = TableOf(Plot(Lines));

        Assert.Equal([("Day", false), ("EMEA", true), ("US", true)], table.Columns.Select(c => (c.Label, c.Numeric)));
        Assert.Equal(["2026-03-02", "1234.5678", "10"], table.Columns.Select(c => table.Rows[0][c.Key]));
        // The US has no sale that day: the cell is empty, not a zero.
        Assert.Equal(["2026-03-03", "-4.25", null], table.Columns.Select(c => table.Rows[1][c.Key]));
        Assert.Contains("\"2026-03-02\";1234,5678;10\r\n", DashboardFormat.ExportCsv(table, CultureInfo.GetCultureInfo("fr-FR")));
    }

    [Fact]
    public void The_table_view_has_the_texts_of_the_chart_and_the_csv_the_raw_values()
    {
        var table = TableOf(Plot(Lines));
        var drawn = Lines.Render(640, 320, new() { Culture = CultureInfo.GetCultureInfo("en-US") }).Table;

        Assert.Equal([drawn.Rows[0][0], "1,235", "10"], table.Columns.Select(c => table.Display[0][c.Key]));
        Assert.NotEqual("2026-03-02", drawn.Rows[0][0]);
        Assert.Null(table.Display[1][table.Columns[2].Key]);
        Assert.Equal("1234.5678", table.Raw[0][table.Columns[1].Key]);
        Assert.Contains("\"2026-03-02\",1234.5678,10\r\n", DashboardFormat.ExportCsv(table));
    }

    [Fact]
    public void A_table_shows_and_exports_its_rows_unless_it_has_others()
    {
        static IReadOnlyList<IReadOnlyDictionary<string, string?>> Row(string text) => [new Dictionary<string, string?> { ["a"] = text }];
        var table = new DashboardDataTable([new("a", "A", true)], Row("1"));
        Assert.Same(table.Rows, table.Display);
        Assert.Same(table.Rows, table.Raw);

        // An app whose rows are already texts for a reader gives the CSV its own.
        Assert.EndsWith("12600\r\n", DashboardFormat.ExportCsv(new(table.Columns, Row("12.6K")) { Raw = Row("12600") }));

        var cut = Render<KlyDashboardCard>(p => p.Add(x => x.Menu, true).Add(x => x.Tabulate, () => new(table.Columns, Row("12600")) { Display = Row("12.6K") }));
        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();
        Assert.Equal("12.6K", cut.Find("td").TextContent);
    }

    [Fact]
    public void The_block_does_not_lay_out_a_chart_that_KlyPlot_lays_out()
    {
        var read = 0;
        ChartDefinition Chart() => new() { Marks = [Mark.LineY(Sales, s => s.Day, s => { read++; return s.Amount; })] };
        Render<KlyPlot>(p => p.Add(x => x.Definition, Chart()));
        var alone = read;

        read = 0;
        var cut = Plot(Chart(), p => p.Add(x => x.Menu, true));
        Assert.Equal(alone, read);

        // The table needs the data once, however many times it renders.
        read = 0;
        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();
        var table = read;
        Assert.InRange(table, 1, alone);
        cut.FindComponent<KlyDashboardCard>().Render();
        Assert.Equal(table, read);
    }

    [Fact]
    public void A_chart_that_loses_its_data_under_the_table_view_is_empty()
    {
        var cut = Plot(Lines, p => p.Add(x => x.Menu, true));
        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();

        cut.Render(p => p.Add(x => x.Definition, new() { Marks = [Mark.LineY(Array.Empty<Sale>(), s => s.Day, s => s.Amount)] }));
        Assert.Equal("empty", cut.Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));

        cut.Render(p => p.Add(x => x.Definition, Lines));
        Assert.Equal("content", cut.Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));
    }

    [Fact]
    public void A_time_of_day_and_a_range_keep_their_meaning_in_the_table()
    {
        var hours = TableOf(Plot(new() { Marks = [Mark.Dot(new[] { (new DateTime(2026, 3, 2, 9, 30, 0), 1.0), (new DateTime(2026, 3, 3), 2.0) }, r => r.Item1, r => r.Item2)] }));
        Assert.Equal(["2026-03-02T09:30:00", "2026-03-03T00:00:00"], hours.Rows.Select(r => r[hours.Columns[0].Key]));

        var ranges = TableOf(Plot(new() { Marks = [Mark.BarY(new[] { ("a", 1.0, 4.0) }, r => r.Item1, r => r.Item3) with { From = r => r.Item2 }] }));
        Assert.False(ranges.Columns[1].Numeric);
        Assert.Equal("1 – 4", ranges.Rows[0][ranges.Columns[1].Key]);
    }

    [Fact]
    public void The_menu_shows_the_table_and_opens_the_chart_in_the_dialog()
    {
        var cut = Plot(Lines, p => p.Add(x => x.Menu, true));

        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();
        Assert.Empty(cut.FindAll("kly-plot"));
        // The table is for a reader: the formats of the axes, in the culture of the page. The CSV keeps every digit.
        var table = cut.Find("[data-slot=dashboard-card] table").TextContent;
        Assert.Contains("1,235", table);
        Assert.DoesNotContain("1234.5678", table);
        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();

        cut.Find("[data-slot=dashboard-card-expand]").Click();
        Assert.Single(cut.FindAll("kly-plot"));
        Assert.Single(cut.FindAll("dialog kly-plot"));
    }

    [Fact]
    public async Task A_pick_gives_the_row_of_the_page()
    {
        ChartSelection? picked = null;
        var cut = Plot(Lines, p => p.Add(x => x.OnSelect, (ChartSelection s) => picked = s));

        await cut.Find("kly-plot").TriggerEventAsync("onklypick", new KlyPickEventArgs { Row = 0, Series = 1 });
        Assert.Same(Sales[1], picked!.Row<Sale>());

        // Without a handler the chart does not present itself as something to pick.
        Assert.False(Plot(Lines).Find("kly-plot").HasAttribute("data-selectable"));
    }

    private static readonly ChartDefinition Zoomed = Lines with { Zoom = ChartAxes.X, Brush = ChartAxes.X };

    [Fact]
    public async Task What_the_reader_zooms_to_and_selects_reaches_the_page_without_a_render_of_the_block()
    {
        ChartViewport? view = null;
        ChartBrush? brush = null;
        var cut = Plot(Zoomed, p => p.Add(x => x.ViewportChanged, (ChartViewport? v) => view = v).Add(x => x.BrushChanged, (ChartBrush? b) => brush = b));
        // Each render of the block gives its card a new delegate.
        var rendered = cut.FindComponent<KlyDashboardCard>().Instance.Tabulate;

        await cut.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = 0.2, Right = 0.6, Request = 1, Done = true });
        Assert.NotNull(view?.X);
        Assert.True(cut.Find("kly-plot").HasAttribute("data-zoomed"));

        await cut.Find("kly-plot").TriggerEventAsync("onklybrush", new KlyBrushEventArgs { X1 = 100, X2 = 400, Y1 = 20, Y2 = 60, Request = 2 });
        Assert.NotNull(brush?.X);
        await cut.Find("kly-plot").TriggerEventAsync("onklybrush", new KlyBrushEventArgs { Clear = true, Request = 3 });
        Assert.Null(brush);
        Assert.Same(rendered, cut.FindComponent<KlyDashboardCard>().Instance.Tabulate);
    }

    [Fact]
    public async Task The_zoom_stays_in_the_dialog_after_the_table_and_when_the_page_renders()
    {
        var cut = Plot(Zoomed, p => p.Add(x => x.Menu, true));
        await cut.Find("kly-plot").TriggerEventAsync("onklyview", new KlyViewEventArgs { Left = 0.2, Right = 0.6, Request = 1, Done = true });

        cut.Find("[data-slot=dashboard-card-expand]").Click();
        Assert.True(cut.Find("dialog kly-plot").HasAttribute("data-zoomed"));
        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();
        Assert.Empty(cut.FindAll("kly-plot"));
        cut.Find("[data-slot=dashboard-card-table-toggle]").Click();
        Assert.True(cut.Find("kly-plot").HasAttribute("data-zoomed"));

        cut.Render(p => p.Add(x => x.Title, "Sales"));
        Assert.True(cut.Find("kly-plot").HasAttribute("data-zoomed"));
    }

    [Fact]
    public void The_page_chooses_the_part_that_shows_and_the_table_keeps_every_value()
    {
        var march2 = new ChartViewport { X = new(new DateTime(2026, 3, 2), new DateTime(2026, 3, 2, 12, 0, 0)) };
        var cut = Plot(Zoomed, p => p.Add(x => x.Viewport, march2).Add(x => x.Brush, new ChartBrush { X = march2.X }));
        Assert.Same(march2, cut.FindComponent<KlyPlot>().Instance.Viewport);
        Assert.Same(march2.X, cut.FindComponent<KlyPlot>().Instance.Brush!.X);
        Assert.True(cut.Find("kly-plot").HasAttribute("data-zoomed"));
        Assert.Equal(2, TableOf(cut).Rows.Count);

        cut.Render(p => p.Add(x => x.Viewport, null));
        Assert.False(cut.Find("kly-plot").HasAttribute("data-zoomed"));
    }

    [Fact]
    public void The_words_of_the_table_follow_the_locale()
    {
        var cut = Render<KlyApp>(p => p
            .Add(x => x.Locale, KlyLocales.Fr)
            .AddChildContent<KlyDashboardPlot>(c => c.Add(x => x.Definition, new() { Marks = [Mark.BarY(new[] { ("a", 1.0) }, r => r.Item1, r => r.Item2)] })));
        var table = cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!();

        Assert.Equal([DashboardLocales.Tables["fr"].ColumnCategory, DashboardLocales.Tables["fr"].ColumnValue], table.Columns.Select(c => c.Label));
    }

    [Fact]
    public void One_registration_is_enough_and_keeps_the_options_of_the_charts()
    {
        var services = new ServiceCollection();
        services.AddKlyrooCharts(o => o.Plot.Slot("legend", "mt-6"));
        services.AddKlyrooDashboard();
        using var provider = services.BuildServiceProvider();

        Assert.Same(provider.GetRequiredService<KlyrooOptions>().Extension<KlyrooChartsOptions>(), provider.GetRequiredService<KlyrooChartsOptions>());
    }
}
