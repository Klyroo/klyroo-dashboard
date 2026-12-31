using System.Globalization;
using System.Reflection;
using Klyroo.Charts;
using Klyroo.Charts.Maui;
using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

public class DashboardPlotTests
{
    private sealed record Sale(string Month, string Region, double Amount);

    private static readonly Sale[] Sales = [new("Jan", "EMEA", 1234.5678), new("Jan", "US", 10), new("Feb", "EMEA", -4.25)];

    private static readonly ChartDefinition Bars = new()
    {
        Marks = [Mark.BarY(Sales, s => s.Month, s => s.Amount) with { ColorBy = s => s.Region }],
        Y = new() { Label = "Revenue", Format = "N0" },
    };

    private static KlyPlot Native(KlyDashboardPlot plot) => Assert.IsType<KlyPlot>(PhaseOf(plot));

    [Fact]
    public void A_plot_has_the_defaults_of_the_blazor_block_and_draws_with_KlyPlot()
    {
        Invariant();
        var plot = new KlyDashboardPlot { Title = "Revenue", Definition = Bars };

        Assert.Equal(8, plot.Span);
        Assert.Equal(DashboardSkeletonKind.Bars, plot.Skeleton);
        var native = Native(plot);
        Assert.Same(Bars, native.Definition);
        Assert.Equal(220, native.PlotHeight);
        Assert.True(native.LegendToggle);
        Assert.Equal("Revenue", native.AccessibleName);

        plot.PlotHeight = 300;
        plot.LegendToggle = false;
        Assert.Equal(300, Native(plot).PlotHeight);
        Assert.False(Native(plot).LegendToggle);
    }

    [Fact]
    public void No_chart_or_a_chart_without_data_is_the_empty_state_of_the_block()
    {
        var plot = new KlyDashboardPlot();
        Assert.Equal(DashboardBlockPhase.Empty, plot.Phase);

        plot.Definition = Bars;
        Assert.Equal(DashboardBlockPhase.Content, plot.Phase);

        plot.Definition = new() { Marks = [Mark.BarY(Array.Empty<Sale>(), s => s.Month, s => s.Amount)] };
        Assert.Equal(DashboardBlockPhase.Empty, plot.Phase);
        Assert.Contains("No data for this period", Texts(plot));
    }

    [Fact]
    public void A_chart_is_not_laid_out_before_its_source_is_ready()
    {
        var read = 0;
        var source = new DashboardResource<int>("sales");
        var plot = new KlyDashboardPlot { Source = source };
        plot.Definition = new() { Marks = [Mark.BarY(Sales, s => s.Month, s => { read++; return s.Amount; })] };
        Assert.Equal(DashboardBlockPhase.Idle, plot.Phase);
        Assert.Equal(0, read);

        source.SetData(1);
        plot.Refresh();
        Assert.Equal(DashboardBlockPhase.Content, plot.Phase);
        Assert.True(read > 0);
    }

    [Fact]
    public void A_refresh_keeps_the_chart_on_screen()
    {
        var plot = new KlyDashboardPlot { Definition = Bars };
        var native = Native(plot);
        plot.Refresh();
        Assert.Same(native, Native(plot));
    }

    [Fact]
    public void The_table_holds_every_value_with_full_precision()
    {
        Invariant();
        var table = new KlyDashboardPlot { Definition = Bars }.Tabulate!();

        Assert.Equal([("Category", false), ("EMEA", true), ("US", true)], table.Columns.Select(c => (c.Label, c.Numeric)));
        Assert.Equal(["Jan", "1234.5678", "10"], table.Columns.Select(c => table.Rows[0][c.Key]));
        Assert.Equal(["Feb", "-4.25", null], table.Columns.Select(c => table.Rows[1][c.Key]));
    }

    [Fact]
    public void The_table_view_shows_the_texts_of_the_chart()
    {
        Invariant();
        var plot = new KlyDashboardPlot { Definition = Bars, Menu = true };
        ((IButtonController)plot.MenuButtons.Table).SendClicked();

        Assert.True(plot.ShowingTable);
        Assert.Contains("1,235", Texts(PhaseOf(plot)));
        Assert.DoesNotContain("1234.5678", Texts(PhaseOf(plot)));
        Assert.Contains("1234.5678", DashboardFormat.ExportCsv(plot.Tabulate!()));

        plot.Definition = new() { Marks = [Mark.BarY(Array.Empty<Sale>(), s => s.Month, s => s.Amount)] };
        Assert.Equal(DashboardBlockPhase.Empty, plot.Phase);
        plot.Definition = Bars;
        Assert.Equal(DashboardBlockPhase.Content, plot.Phase);
    }

    [Fact]
    public void The_block_does_not_lay_out_a_chart_that_KlyPlot_lays_out()
    {
        var read = 0;
        ChartDefinition Chart() => new() { Marks = [Mark.BarY(Sales, s => s.Month, s => { read++; return s.Amount; })] };
        _ = new KlyPlot { Definition = Chart() };
        var alone = read;

        read = 0;
        var plot = new KlyDashboardPlot { Definition = Chart() };
        Assert.Equal(alone, read);
        plot.Refresh();
        Assert.Equal(alone, read);
    }

    [Fact]
    public void A_tap_raises_Selected_with_the_row_of_the_app()
    {
        var plot = new KlyDashboardPlot { Definition = Bars };
        ChartSelection? picked = null;
        plot.Selected += (_, selection) => picked = selection;

        // The pick of KlyPlot comes from its canvas: this raises its event the way a tap does.
        var native = Native(plot);
        var group = Bars.Render(400, 220).Groups[0];
        var field = typeof(KlyPlot).GetField("Selected", BindingFlags.Instance | BindingFlags.NonPublic)!;
        ((EventHandler<KlyPlotSelectedEventArgs>?)field.GetValue(native))?.Invoke(native, new(new ChartSelection(group, group.Points[1])));
        Assert.Same(Sales[1], picked!.Row<Sale>());
    }

    [Fact]
    public void The_zoom_and_the_selection_go_both_ways_without_building_the_chart_again()
    {
        var plot = new KlyDashboardPlot { Definition = Bars with { Zoom = ChartAxes.X, Brush = ChartAxes.X } };
        var native = Native(plot);
        var (views, brushes) = (new List<ChartViewport?>(), new List<ChartBrush?>());
        plot.ViewportChanged += (_, view) => views.Add(view);
        plot.BrushChanged += (_, brush) => brushes.Add(brush);

        // From the user.
        var january = new ChartRange("Jan", "Jan");
        native.Viewport = new() { X = january };
        native.Brush = new() { X = january };
        Assert.Same(native.Viewport, plot.Viewport);
        Assert.Same(native.Brush, plot.Brush);

        // From the app.
        plot.Viewport = null;
        plot.Brush = null;
        Assert.Null(native.Viewport);
        Assert.Null(native.Brush);
        Assert.Equal([january, null], views.Select(v => v?.X));
        Assert.Equal([january, null], brushes.Select(b => b?.X));
        Assert.Same(native, Native(plot));
    }

    [Fact]
    public void A_chart_that_is_built_again_keeps_the_part_that_shows()
    {
        var view = new ChartViewport { X = new("Jan", "Jan") };
        var plot = new KlyDashboardPlot { Viewport = view, Definition = Bars with { Zoom = ChartAxes.X } };
        var native = Native(plot);
        Assert.Same(view, native.Viewport);
        Assert.Equal(2, plot.Tabulate!().Rows.Count);

        plot.PlotHeight = 300;
        Assert.NotSame(native, Native(plot));
        Assert.Same(view, Native(plot).Viewport);
    }

    [Fact]
    public void The_words_of_the_chart_are_in_the_ui_culture_unless_the_app_gives_its_own()
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
            var texts = Native(new KlyDashboardPlot { Definition = Bars }).Texts!;
            Assert.Equal("Graphique à barres", texts.Bar);
            Assert.Equal("Catégorie", texts.Category);
            Assert.Equal(DashboardLocales.Fr.NoData, texts.NoData);
            Assert.Equal(DashboardLocales.Fr.MoveLeft, texts.MoveLeft);
            Assert.Contains("Séries", SemanticProperties.GetDescription(All<View>(Native(new KlyDashboardPlot { Definition = Bars })).First(v => SemanticProperties.GetDescription(v) is { Length: > 0 })));

            var mine = KlyDashboardTexts.ResolveChart() with { ZoomIn = "Zoomer" };
            Assert.Same(mine, Native(new KlyDashboardPlot { Definition = Bars, ChartTexts = mine }).Texts);
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
        Assert.Equal(new ChartTexts() with { NoData = DashboardLocales.En.NoData }, KlyDashboardTexts.ResolveChart(CultureInfo.GetCultureInfo("en-US")));
    }

    [Fact]
    public void The_package_tells_the_trimmer_it_can_be_trimmed() =>
        Assert.Contains(typeof(KlyDashboardPlot).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>(), a => a is { Key: "IsTrimmable", Value: "True" or "true" });
}
