using System.Globalization;
using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The words the library itself writes in a value or an option: the points of a difference, Yes and No, the comparison periods.
public sealed class BuiltInWordsTests : BunitContext
{
    public BuiltInWordsTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new RendererInfo("Server", true));
    }

    private IRenderedComponent<CascadingValue<KlyLocale>> InLocale<TComponent>(KlyLocale locale, Action<ComponentParameterCollectionBuilder<TComponent>> parameters)
        where TComponent : IComponent =>
        Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, locale).AddChildContent(parameters));

    [Theory]
    [InlineData("en", 1.0, "+1 pt")]
    [InlineData("en", 2.1, "+2.1 pts")]
    [InlineData("fr", 1.5, "+1.5\u00a0pt")]
    [InlineData("fr", -2.0, "-2\u00a0pts")]
    [InlineData("de", 2.1, "+2.1\u00a0PP")]
    [InlineData("ar", 4.0, "+4\u00a0نقاط مئوية")]
    [InlineData("ar", 2.5, "+2.5\u00a0نقطة مئوية")]
    [InlineData("ru", 0.04, "0\u00a0п.\u00a0п.")]
    public void A_difference_in_points_uses_the_words_of_the_texts_it_is_given(string code, double value, string text) =>
        Assert.Equal(text, DashboardFormat.Format(DashboardLocales.Tables[code], value, DashboardFormatPreset.Points));

    [Fact]
    public void The_overload_with_texts_uses_their_suffixes_and_keeps_the_invariant_culture_unless_given_one()
    {
        Assert.Equal("12.5\u00a0k", DashboardFormat.Format(DashboardLocales.Fr, 12_500));
        Assert.Equal("12,5\u00a0k", DashboardFormat.Format(DashboardLocales.Fr, 12_500, culture: CultureInfo.GetCultureInfo("fr-FR")));
        Assert.Equal(DashboardFormat.MissingValue, DashboardFormat.Format(DashboardLocales.Fr, double.NaN));
        Assert.Throws<ArgumentNullException>(() => DashboardFormat.Format((DashboardTexts)null!, 1));
        Assert.Throws<ArgumentException>(() => DashboardFormat.Format(new DashboardTexts { CompactSuffixes = ["K"] }, 1));
    }

    [Fact]
    public void The_blocks_write_points_in_the_locale()
    {
        var stat = InLocale<KlyDashboardStat>(KlyLocales.Fr, p => p.Add(x => x.Label, "Marge").Add(x => x.Value, 3.0).Add(x => x.Format, DashboardFormatPreset.Points));
        Assert.Contains("+3\u00a0pts", stat.Markup);
        var list = InLocale<KlyDashboardList>(KlyLocales.De, p => p.Add(x => x.Format, DashboardFormatPreset.Points).Add(x => x.Items, [new DashboardListItem("A", Value: 3)]));
        Assert.Contains("+3\u00a0PP", list.Markup);
    }

    [Fact]
    public void The_filter_bar_and_the_chips_of_a_card_write_the_built_in_options_in_the_locale()
    {
        var dashboard = new DashboardController();
        var compare = dashboard.AddFilter(new DashboardFilterControl("compare", "Comparer", DashboardFilterKind.Comparison, searchable: true));
        var active = dashboard.AddFilter(new DashboardFilterControl("active", "Actif", DashboardFilterKind.Boolean));
        compare.Value = "year";
        active.Value = "true";
        compare.Open = true;

        var page = InLocale<KlyDashboardPage>(KlyLocales.Fr, p => p.Add(x => x.Dashboard, dashboard));
        Assert.Equal(["Année précédente", "Oui"], page.FindAll("[data-slot=dashboard-filter-display]").Select(e => e.TextContent));
        Assert.Equal(["Aucune comparaison", "Période précédente", "Année précédente"],
            Options().Select(o => o.QuerySelector(".truncate")!.TextContent));

        // The search looks in the words the user reads.
        page.Find("[data-slot=dashboard-filter-search]").Input("aucune");
        Assert.Equal(["none"], Options().Select(o => o.GetAttribute("data-value")));
        page.Find("[data-slot=dashboard-filter-search]").Input("previous");
        Assert.Empty(Options());

        // The menu of the first filter: the closed one keeps its options in the page.
        List<AngleSharp.Dom.IElement> Options() => page.FindAll("[data-slot=dashboard-filter-menu]")[0].QuerySelectorAll("[data-slot=dashboard-filter-option]").ToList();

        var card = InLocale<KlyDashboardCard>(KlyLocales.Fr, p => p.Add(x => x.Filters, [compare, active]));
        Assert.Contains("Comparer: Année précédente", card.Markup);
        Assert.Contains("Actif: Oui", card.Markup);
    }

    [Fact]
    public void The_options_of_the_app_keep_their_label_and_the_properties_stay_in_english()
    {
        var mine = new DashboardFilterControl("active", "Active", DashboardFilterKind.Boolean, items: [new("true", "Yes"), new("false", "Never")]);
        mine.Value = "true";
        Assert.Equal("Yes", mine.DisplayIn(DashboardLocales.Fr));
        Assert.Same(mine.Items, mine.FilteredItemsIn(DashboardLocales.Fr));

        var builtIn = new DashboardFilterControl("active", "Active", DashboardFilterKind.Boolean);
        Assert.Equal("All", builtIn.DisplayIn(DashboardLocales.Fr));
        builtIn.Value = "false";
        Assert.Equal("Non", builtIn.DisplayIn(DashboardLocales.Fr));
        Assert.Equal("No", builtIn.Display);
        Assert.Equal(["Oui", "Non"], builtIn.FilteredItemsIn(DashboardLocales.Fr).Select(o => o.Label));
        Assert.Equal(["Yes", "No"], builtIn.FilteredItems.Select(o => o.Label));

        // An option of the library next to one of the app is still written in the locale.
        var mixed = new DashboardFilterControl("compare", "Compare", DashboardFilterKind.Comparison, items: [.. DashboardFilterControl.ComparisonOptions, new("budget", "Budget")]);
        Assert.Equal(["Kein Vergleich", "Vorheriger Zeitraum", "Vorjahr", "Budget"], mixed.FilteredItemsIn(DashboardLocales.De).Select(o => o.Label));
    }
}
