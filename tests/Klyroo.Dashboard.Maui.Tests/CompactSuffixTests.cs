using System.Globalization;
using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

// The native views write the compact suffixes of the texts of the UI culture, as the Blazor blocks do.
public class CompactSuffixTests
{
    private static List<string> InCulture(string name, Func<View> build)
    {
        var (culture, ui) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            return Texts(build());
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (culture, ui);
        }
    }

    [Fact]
    public void A_stat_writes_the_suffixes_of_the_ui_culture()
    {
        Assert.Contains("12,5\u00a0k", InCulture("fr-FR", () => new KlyDashboardStat { Label = "R", Value = 12_500, Format = DashboardFormatPreset.Compact }));
        Assert.Contains("3,4\u00a0Mrd.", InCulture("de-DE", () => new KlyDashboardStat { Label = "R", Value = 3.4e9, Format = DashboardFormatPreset.Number }));
        Assert.Contains("12.5K", InCulture("en-US", () => new KlyDashboardStat { Label = "R", Value = 12_500, Format = DashboardFormatPreset.Compact }));
    }

    [Fact]
    public void Lists_stats_and_tables_use_them_too()
    {
        Assert.Contains("12,5\u00a0k", InCulture("fr-FR", () => new KlyDashboardStats { Items = [new DashboardStatsItem("r", "R", 12_500, Format: DashboardFormatPreset.Compact)] }));
        Assert.Contains("2\u00a0M", InCulture("fr-FR", () => new KlyDashboardList { Format = DashboardFormatPreset.Compact, Items = [new DashboardListItem("A", Value: 2_000_000)] }));
        Assert.Contains("15\u00a0k", InCulture("fr-FR", () => new KlyDashboardTable<double>
        {
            Columns = [DashboardTableColumn.For<double, double>("v", "V", v => v, DashboardFormatPreset.Compact)],
            Rows = [15_000],
        }));
    }

    [Fact]
    public void The_points_and_the_built_in_filter_options_are_in_the_words_of_the_ui_culture()
    {
        Assert.Contains("+2,1\u00a0pts", InCulture("fr-FR", () => new KlyDashboardStat { Label = "R", Value = 2.1, Format = DashboardFormatPreset.Points }));
        Assert.Contains("+2.1 pts", InCulture("en-US", () => new KlyDashboardStat { Label = "R", Value = 2.1, Format = DashboardFormatPreset.Points }));

        var controller = new DashboardController();
        var compare = controller.AddFilter(new DashboardFilterControl("compare", "Comparer", DashboardFilterKind.Comparison));
        compare.Value = "previous";
        compare.Open = true;
        var shown = InCulture("fr-FR", () => new KlyDashboardPage { Dashboard = controller });
        Assert.Equal(2, shown.Count(t => t == "Période précédente"));
        Assert.Contains("Aucune comparaison", shown);

        Assert.Contains("Comparer: Période précédente", InCulture("fr-FR", () => new KlyDashboardCard { Title = "R", Filters = [compare] }));
    }
}
