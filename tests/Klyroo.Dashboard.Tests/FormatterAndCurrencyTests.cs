using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A block, a table column or a stats item can take a formatter of its own, like the valueFormatter of a chart library, and the
// Currency preset writes an amount in the currency of an ISO 4217 code, with the symbol where the culture puts it.
public sealed class FormatterAndCurrencyTests : BunitContext
{
    private static readonly Func<double, string> Kilos = v => v.ToString("0.0", CultureInfo.InvariantCulture) + " kg";

    public FormatterAndCurrencyTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    [Theory]
    [InlineData(1234.5, "USD", "$1,234.50")]
    [InlineData(1234.5, "eur", "€1,234.50")]
    [InlineData(-1234.5, "EUR", "-€1,234.50")]
    [InlineData(1234.4, "JPY", "¥1,234")]
    [InlineData(1.5, "KWD", "KWD 1.500")]
    [InlineData(1234.5, "SEK", "SEK 1,234.50")]
    [InlineData(-12, "CHF", "-CHF 12.00")]
    [InlineData(-0.004, "EUR", "€0.00")]
    public void The_currency_preset_writes_the_symbol_and_the_decimals_of_the_code(double value, string currency, string expected)
    {
        Assert.Equal(expected, DashboardFormat.Format(value, DashboardFormatPreset.Currency, CultureInfo.InvariantCulture, currency));
    }

    [Fact]
    public void The_culture_places_the_symbol_and_its_own_currency_keeps_its_own_symbol()
    {
        var fr = CultureInfo.GetCultureInfo("fr-FR");
        Assert.Equal(1234.5.ToString("C2", fr), DashboardFormat.Format(1234.5, DashboardFormatPreset.Currency, fr, "EUR"));
        Assert.Equal(1234.5.ToString("C2", fr).Replace("€", "$", StringComparison.Ordinal), DashboardFormat.Format(1234.5, DashboardFormatPreset.Currency, fr, "USD"));
        // Without a code, the currency of the culture.
        Assert.Equal(1234.5.ToString("C2", fr), DashboardFormat.Format(1234.5, DashboardFormatPreset.Currency, fr, null));
        Assert.Equal(DashboardFormat.MissingValue, DashboardFormat.Format(double.NaN, DashboardFormatPreset.Currency, fr, "EUR"));
    }

    [Fact]
    public void A_stat_uses_its_formatter_and_its_currency()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Weight").Add(x => x.Value, 12).Add(x => x.Formatter, Kilos).Add(x => x.Format, DashboardFormatPreset.Percent));
        Assert.Equal("12.0 kg", cut.Find("[data-slot=dashboard-stat-value]").TextContent.Trim());

        var money = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Revenue").Add(x => x.Value, 1234.5).Add(x => x.Format, DashboardFormatPreset.Currency).Add(x => x.Currency, "USD"));
        Assert.Equal("$1,234.50", money.Find("[data-slot=dashboard-stat-value]").TextContent.Trim());
    }

    [Fact]
    public void A_missing_value_shows_the_placeholder_without_calling_the_formatter()
    {
        var calls = 0;
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Weight").Add(x => x.Value, double.NaN).Add(x => x.Formatter, v => { calls++; return "x"; }));
        Assert.Equal(DashboardFormat.MissingValue, cut.Find("[data-slot=dashboard-stat-value]").TextContent.Trim());
        Assert.Equal(0, calls);
    }

    [Fact]
    public void A_list_bars_and_a_gauge_use_their_formatter()
    {
        var list = Render<KlyDashboardList>(p => p.Add(x => x.Items, [new DashboardListItem("Apples", Value: 3)]).Add(x => x.Formatter, Kilos));
        Assert.Equal("3.0 kg", list.Find("[data-slot=dashboard-list-value]").TextContent.Trim());

        var bars = Render<KlyDashboardBars>(p => p.Add(x => x.Items, [new DashboardBarItem("Apples", 4)]).Add(x => x.Formatter, Kilos));
        Assert.Contains("4.0 kg", bars.Markup, StringComparison.Ordinal);

        var gauge = Render<KlyDashboardGauge>(p => p.Add(x => x.Value, 5).Add(x => x.Max, 10).Add(x => x.Target, 8).Add(x => x.Formatter, Kilos));
        Assert.Equal("5.0 kg", gauge.Find("[data-slot=gauge-value]").TextContent.Trim());
        Assert.Equal("5.0 kg", gauge.Find("[data-slot=dashboard-gauge]").GetAttribute("aria-valuetext"));
        Assert.Contains("8.0 kg", gauge.Find("[data-slot=gauge-target]").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public void A_chart_writes_its_values_with_its_formatter()
    {
        var cut = Render<KlyDashboardChart>(p => p
            .Add(x => x.Type, DashboardChartType.Bar)
            .Add(x => x.Categories, ["Jan", "Feb"])
            .Add(x => x.Series, [new DashboardChartSeries("w", "Weight", [1, 2])])
            .Add(x => x.ShowLabels, true)
            .Add(x => x.Formatter, Kilos));
        Assert.Contains("2.0 kg", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void The_totals_of_a_chart_use_its_formatter_and_its_currency()
    {
        var kilos = Render<KlyDashboardChart>(p => p
            .Add(x => x.Categories, ["Jan", "Feb"])
            .Add(x => x.Series, [new DashboardChartSeries("w", "Weight", [1, 2])])
            .Add(x => x.Totals, DashboardChartTotals.Sum)
            .Add(x => x.Formatter, Kilos));
        Assert.Equal("3.0 kg", kilos.Find("[data-slot=dashboard-chart-total] span:last-child").TextContent.Trim());

        var dollars = Render<KlyDashboardChart>(p => p
            .Add(x => x.Categories, ["Jan", "Feb"])
            .Add(x => x.Series, [new DashboardChartSeries("r", "Revenue", [1, 2])])
            .Add(x => x.Totals, DashboardChartTotals.Sum)
            .Add(x => x.Format, DashboardFormatPreset.Currency)
            .Add(x => x.Currency, "USD"));
        Assert.Equal("$3.00", dollars.Find("[data-slot=dashboard-chart-total] span:last-child").TextContent.Trim());
    }

    [Fact]
    public void A_stats_item_and_a_table_column_take_a_formatter_and_a_currency()
    {
        var stats = Render<KlyDashboardStats>(p => p.Add(x => x.Items, [
            new DashboardStatsItem("w", "Weight", 7) { Formatter = Kilos },
            new DashboardStatsItem("r", "Revenue", 10, DashboardFormatPreset.Currency) { Currency = "GBP" },
        ]));
        var values = stats.FindAll("[data-slot=dashboard-stats-value]").Select(e => e.TextContent.Trim()).ToList();
        Assert.Equal(["7.0 kg", "£10.00"], values);

        var plain = DashboardTableColumn.For<RegionRow, double>("revenue", "Revenue", r => r.Revenue, DashboardFormatPreset.Currency);
        var kilos = plain.WithFormatter(Kilos);
        var dollars = plain.WithCurrency("USD");
        Assert.Null(plain.Formatter);
        Assert.Null(plain.Currency);
        var table = Render<KlyDashboardTable<RegionRow>>(p => p.Add(x => x.Columns, [kilos, dollars]).Add(x => x.Rows, [new RegionRow("A", 2)]));
        var cells = table.FindAll("[data-slot=dashboard-table-cell]").Select(e => e.TextContent.Trim()).ToList();
        Assert.Contains("2.0 kg", cells);
        Assert.Contains("$2.00", cells);
    }
}
