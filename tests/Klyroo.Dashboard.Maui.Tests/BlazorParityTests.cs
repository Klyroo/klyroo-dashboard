using System.Globalization;
using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

// The fixes the two audits made to the Blazor blocks, on the native views: non-finite numbers, the feed days, the totals of a series of
// gaps, the formatter and the currency, the text alternative of the sparkline, the culture of the numbers and the refused addresses.
public class BlazorParityTests
{
    // --- NaN and infinite values --------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_sparkline_scales_on_its_finite_points_and_breaks_at_the_others()
    {
        var points = DashboardSparkline.Project([double.NaN, 10, 20, double.PositiveInfinity, 15], 100, 30);

        Assert.Equal(5, points.Length);
        Assert.True(float.IsNaN(points[0].Y));
        Assert.True(float.IsNaN(points[3].Y));
        // 20 is the top of the line (4 of 30 units) and 10 its bottom (28 of 30), as if the gaps were not there.
        Assert.Equal(4, points[2].Y, 3);
        Assert.Equal(28, points[1].Y, 3);

        var lines = DashboardSparkline.Lines([double.NaN, 10, 20, double.PositiveInfinity, 15, 12], 100, 30);
        Assert.Equal([2, 2], lines.Select(l => l.Length));
        Assert.All(lines.SelectMany(l => l), p => Assert.False(float.IsNaN(p.Y)));
    }

    [Fact]
    public void A_sparkline_of_gaps_only_draws_nothing()
    {
        Assert.Empty(DashboardSparkline.Lines([double.NaN, double.NegativeInfinity], 100, 30));
    }

    [Fact]
    public void A_stat_shows_no_pill_for_a_change_that_is_not_a_number()
    {
        Invariant();
        var stat = new KlyDashboardStat { Label = "R", Value = 5, Delta = double.PositiveInfinity };
        Assert.DoesNotContain(Texts(stat), t => t is "↑" or "↓" or "–" || t.Contains("∞") || t.Contains("NaN"));

        stat.Delta = null;
        stat.Value = 5;
        stat.Compare = double.NaN;
        Assert.DoesNotContain(Texts(stat), t => t.Contains("NaN"));
        Assert.DoesNotContain(stat.Tabulate!().Columns, c => c.Key == "change");
    }

    [Theory]
    [InlineData(double.NaN, 100)]
    [InlineData(double.PositiveInfinity, 100)]
    [InlineData(50, double.PositiveInfinity)]
    [InlineData(50, double.NaN)]
    public void A_stat_shows_no_goal_bar_unless_the_value_and_the_goal_are_numbers(double value, double goal)
    {
        Invariant();
        var stat = new KlyDashboardStat { Label = "R", Value = value, Goal = goal };

        Assert.DoesNotContain(Texts(stat), t => t.StartsWith("Goal", StringComparison.Ordinal) || t.Contains("NaN"));
    }

    [Fact]
    public void The_stats_leave_out_a_change_and_a_progress_that_are_not_numbers()
    {
        Invariant();
        var stats = new KlyDashboardStats { Items = [new DashboardStatsItem("revenue", "Revenue", 1200, Delta: double.NaN, Progress: double.NaN)] };

        var texts = Texts(PhaseOf(stats));
        Assert.Equal(["Revenue", "1,200"], texts);
        // No progress bar: its track is the only rounded border of height 6.
        Assert.DoesNotContain(All<Border>(PhaseOf(stats)), b => b.HeightRequest == 6);
    }

    [Fact]
    public void A_list_leaves_out_a_change_that_is_not_a_number()
    {
        Invariant();
        var list = new KlyDashboardList { Items = [new DashboardListItem("Ada", Value: 10, Delta: double.NegativeInfinity)] };

        Assert.Equal(["Ada", "10"], Texts(PhaseOf(list)));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(double.NaN, 10)]
    [InlineData(100, double.PositiveInfinity)]
    [InlineData(100, double.NaN)]
    public void A_funnel_step_after_a_step_that_is_not_a_number_shows_the_placeholder(double previous, double value)
    {
        var bars = new KlyDashboardBars { Variant = DashboardBarsVariant.Funnel };

        Assert.Equal(DashboardFormat.MissingValue, bars.FunnelStep(previous, value));
        Assert.Equal("50% of the previous step", bars.FunnelStep(200, 100));
    }

    // --- Feed days -------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_feed_groups_the_events_by_the_days_of_the_offset_of_now()
    {
        var paris = TimeSpan.FromHours(1);
        var feed = new KlyDashboardFeed { Now = new DateTimeOffset(2026, 3, 10, 0, 30, 0, paris) };
        var texts = DashboardLocales.Tables["en"];

        // 22:30 UTC on March 9 is 23:30 in Paris on March 9: yesterday there, though it is the same UTC day as now.
        Assert.Equal("Yesterday", feed.DayHeading(texts, new DateTimeOffset(2026, 3, 9, 22, 30, 0, TimeSpan.Zero)));
        // 23:10 UTC on March 9 is ten past midnight in Paris: today.
        Assert.Equal("Today", feed.DayHeading(texts, new DateTimeOffset(2026, 3, 9, 23, 10, 0, TimeSpan.Zero)));
        Assert.Equal("2026-03-08", feed.DayHeading(texts, new DateTimeOffset(2026, 3, 8, 12, 0, 0, paris)));
    }

    // --- Totals ------------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_sum_of_a_series_without_a_number_is_the_placeholder_as_its_average_is()
    {
        Invariant();
        var chart = new KlyDashboardChart
        {
            Categories = ["a", "b"],
            Series = [new DashboardChartSeries("x", "X", [double.NaN, double.NaN]), new DashboardChartSeries("y", "Y", [1, 2])],
            Totals = DashboardChartTotals.Sum,
        };

        var texts = Texts(PhaseOf(chart));
        Assert.Contains(DashboardFormat.MissingValue, texts);
        Assert.Contains("3", texts);
        Assert.DoesNotContain(texts, t => t == "0");
    }

    // --- Formatter and currency ------------------------------------------------------------------------------------------------------------

    [Fact]
    public void A_formatter_writes_the_values_of_every_block_and_is_never_given_a_missing_one()
    {
        Invariant();
        var calls = new List<double>();
        string Kilos(double v)
        {
            calls.Add(v);
            return v.ToString("0.0", CultureInfo.InvariantCulture) + " kg";
        }

        var stat = new KlyDashboardStat { Label = "Weight", Value = 12, Goal = 20, Compare = 10, Trend = [10, 12], Formatter = Kilos };
        Assert.Contains("12.0 kg", Texts(stat));
        Assert.Contains("Goal 20.0 kg", Texts(stat));
        Assert.Contains("vs 10.0 kg previous period", Texts(stat));

        Assert.Contains("3.0 kg", Texts(PhaseOf(new KlyDashboardList { Items = [new DashboardListItem("A", Value: 3)], Formatter = Kilos })));
        Assert.Contains("4.0 kg", Texts(PhaseOf(new KlyDashboardBars { Items = [new DashboardBarItem("A", 4)], Formatter = Kilos })));
        var gauge = new KlyDashboardGauge { Value = 5, Target = 8, Formatter = Kilos };
        Assert.Equal("5.0 kg", gauge.FormattedValue);
        Assert.Contains("Target: 8.0 kg", Texts(PhaseOf(gauge)));
        var chart = new KlyDashboardChart { Categories = ["a"], Series = [new DashboardChartSeries("x", "X", [6])], Totals = DashboardChartTotals.Sum, Formatter = Kilos };
        Assert.Contains("6.0 kg", Texts(PhaseOf(chart)));
        var stats = new KlyDashboardStats { Items = [new DashboardStatsItem("a", "A", 7) { Formatter = Kilos }] };
        Assert.Contains("7.0 kg", Texts(PhaseOf(stats)));

        calls.Clear();
        stat.Value = double.NaN;
        Assert.Contains(DashboardFormat.MissingValue, Texts(stat));
        Assert.DoesNotContain(calls, double.IsNaN);
    }

    [Fact]
    public void The_currency_preset_writes_the_symbol_and_the_decimals_of_the_currency()
    {
        Invariant();
        var stat = new KlyDashboardStat { Label = "Revenue", Value = 1234.5, Format = DashboardFormatPreset.Currency, Currency = "USD" };
        Assert.Contains("$1,234.50", Texts(stat));

        stat.Currency = "JPY";
        stat.Value = 1234.6;
        Assert.Contains("¥1,235", Texts(stat));

        var table = new KlyDashboardTable<double>
        {
            Columns = [DashboardTableColumn.For<double, double>("v", "V", v => v, format: DashboardFormatPreset.Currency).WithCurrency("EUR")],
            Rows = [2.5],
        };
        Assert.Contains("€2.50", Texts(PhaseOf(table)));
    }

    [Fact]
    public void A_table_column_formatter_writes_its_number_cells()
    {
        Invariant();
        var table = new KlyDashboardTable<double>
        {
            Columns = [DashboardTableColumn.For<double, double>("v", "V", v => v, kind: DashboardTableColumnKind.Bar).WithFormatter(v => $"{v:0} pcs")],
            Rows = [3, 9],
        };

        Assert.Contains("3 pcs", Texts(PhaseOf(table)));
        Assert.Contains("9 pcs", Texts(PhaseOf(table)));
    }

    // --- Rounding and culture ----------------------------------------------------------------------------------------------------------------

    [Fact]
    public void A_change_that_rounds_to_zero_has_no_sign_and_a_trillion_is_compact()
    {
        Invariant();
        var stat = new KlyDashboardStat { Label = "R", Value = 1.2e12, Format = DashboardFormatPreset.Compact, Delta = -0.04 };

        var texts = Texts(stat);
        Assert.Contains("1.2T", texts);
        Assert.Contains("0%", texts);
        Assert.DoesNotContain("-0%", texts);
    }

    [Fact]
    public void A_percent_is_written_as_the_culture_writes_it()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            var stat = new KlyDashboardStat { Label = "Taux", Value = 12.5, Format = DashboardFormatPreset.Percent };
            Assert.Contains("12,5\u00A0%", Texts(stat));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // --- Sparkline text alternative --------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_sparkline_tells_its_first_last_and_highest_values_to_a_screen_reader()
    {
        Invariant();
        var stat = new KlyDashboardStat { Label = "Orders", Value = 14, Trend = [double.NaN, 10, 16, 12, 14, double.PositiveInfinity] };

        var line = Assert.Single(All<DashboardSparkline>(stat));
        Assert.True(AutomationProperties.GetIsInAccessibleTree(line));
        Assert.Equal("Trend from 10 to 14, highest 16", SemanticProperties.GetDescription(line));
    }

    [Fact]
    public void The_summary_of_the_sparkline_is_written_like_the_value()
    {
        Invariant();
        var stat = new KlyDashboardStat { Label = "Rate", Value = 0.5, Format = DashboardFormatPreset.Ratio, Trend = [0.25, 0.75, 0.5] };

        Assert.Equal("Trend from 25% to 50%, highest 75%", SemanticProperties.GetDescription(Assert.Single(All<DashboardSparkline>(stat))));
    }

    [Fact]
    public void A_sparkline_without_a_number_stays_out_of_the_accessible_tree()
    {
        var stat = new KlyDashboardStat { Label = "Orders", Trend = [double.NaN, double.NaN] };

        var line = Assert.Single(All<DashboardSparkline>(stat));
        Assert.False(AutomationProperties.GetIsInAccessibleTree(line));
        Assert.Null(SemanticProperties.GetDescription(line));
    }

    // --- Refused addresses -------------------------------------------------------------------------------------------------------------------

    public static TheoryData<string> Unsafe => ["javascript:alert(1)", " JavaScript:alert(1)", "java\tscript:alert(1)", "vbscript:msgbox(1)", "data:text/html,<script>alert(1)</script>"];

    [Theory]
    [MemberData(nameof(Unsafe))]
    public void A_list_row_with_a_refused_address_is_no_link_and_takes_the_row_click(string href)
    {
        var list = new KlyDashboardList { Items = [new DashboardListItem("Ada", Href: href)] };
        var picked = new List<string>();
        list.RowClicked += (_, item) => picked.Add(item.Label);

        var label = LabelWith(PhaseOf(list), "Ada");
        Assert.Equal(TextDecorations.None, label.TextDecorations);
        Assert.Empty(label.GestureRecognizers);
        Assert.Null(SemanticProperties.GetHint(label));
        var area = Assert.Single(All<DashboardTapArea>(PhaseOf(list)));
        area.Button.SendClicked();
        Assert.Equal(["Ada"], picked);
    }

    [Theory]
    [MemberData(nameof(Unsafe))]
    public void A_details_value_with_a_refused_address_is_plain_text(string href)
    {
        var details = new KlyDashboardDetails { Items = [new DashboardDetailsItem("id", "Site", "Example", Href: href)] };

        var value = LabelWith(PhaseOf(details), "Example");
        Assert.Equal(TextDecorations.None, value.TextDecorations);
        Assert.Empty(value.GestureRecognizers);
        Assert.Equal(KlyMauiTheme.TextHighlighted.Light, value.TextColor);
    }

    [Theory]
    [MemberData(nameof(Unsafe))]
    public void An_alert_action_with_a_refused_address_is_left_out_or_raises_the_event(string href)
    {
        var alerts = new KlyDashboardAlerts { Items = [new DashboardAlertItem(DashboardAlertSeverity.Error, "Disk full", ActionLabel: "Open", ActionHref: href)] };
        Assert.DoesNotContain(All<Button>(PhaseOf(alerts)), b => b.Text == "Open");

        var invoked = new List<string>();
        alerts.ActionInvoked += (_, item) => invoked.Add(item.Label);
        Assert.Single(All<Button>(PhaseOf(alerts)), b => b.Text == "Open").SendClicked();
        Assert.Equal(["Disk full"], invoked);
    }

    [Theory]
    [MemberData(nameof(Unsafe))]
    public void The_launcher_does_not_open_a_refused_address(string href)
    {
        Assert.False(DashboardLaunch.TryParse(href, out _));
        var opened = new List<Uri>();
        DashboardLaunch.Open(href, uri =>
        {
            opened.Add(uri);
            return Task.CompletedTask;
        });
        Assert.Empty(opened);
    }

    [Theory]
    [InlineData("https://example.com/a")]
    [InlineData("mailto:ada@example.com")]
    [InlineData("tel:+33123456789")]
    [InlineData("myapp://orders/42")]
    public void The_launcher_still_opens_the_other_addresses(string href)
    {
        Assert.True(DashboardLaunch.TryParse(href, out var uri));
        Assert.Equal(href, uri!.OriginalString);
    }
}
