using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// PageSize splits the rows of a table into pages, so a table of thousands of rows draws one page of them.
public sealed class TablePaginationTests : BunitContext
{
    private static readonly IReadOnlyList<DashboardTableColumn<RegionRow>> Columns =
    [
        DashboardTableColumn.For<RegionRow, string>("name", "Name", r => r.Name),
        DashboardTableColumn.For<RegionRow, double>("revenue", "Revenue", r => r.Revenue, kind: DashboardTableColumnKind.Bar, sortable: true),
    ];

    private static readonly IReadOnlyList<RegionRow> Rows = Enumerable.Range(1, 25).Select(i => new RegionRow($"R{i}", i)).ToList();

    public TablePaginationTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<KlyDashboardTable<RegionRow>> Table(Action<ComponentParameterCollectionBuilder<KlyDashboardTable<RegionRow>>>? more = null) =>
        Render<KlyDashboardTable<RegionRow>>(p =>
        {
            p.Add(x => x.Title, "Regions").Add(x => x.Columns, Columns).Add(x => x.Rows, Rows).Add(x => x.PageSize, 10);
            more?.Invoke(p);
        });

    private static List<string> Names(IRenderedComponent<KlyDashboardTable<RegionRow>> cut) =>
        cut.FindAll("[data-slot=dashboard-table-row]").Select(r => r.QuerySelector("td")!.TextContent.Trim()).ToList();

    [Fact]
    public void Without_a_page_size_every_row_is_drawn_and_there_are_no_page_buttons()
    {
        var cut = Render<KlyDashboardTable<RegionRow>>(p => p.Add(x => x.Columns, Columns).Add(x => x.Rows, Rows));

        Assert.Equal(25, Names(cut).Count);
        Assert.Empty(cut.FindAll("[data-slot=dashboard-table-pagination]"));
    }

    [Fact]
    public void A_page_size_draws_one_page_and_the_page_buttons()
    {
        var cut = Table();

        Assert.Equal(Enumerable.Range(1, 10).Select(i => $"R{i}"), Names(cut));
        var nav = cut.Find("[data-slot=dashboard-table-pagination] nav");
        Assert.Equal("Pages of Regions", nav.GetAttribute("aria-label"));
    }

    [Fact]
    public void Picking_a_page_draws_its_rows_and_reports_it()
    {
        var reported = new List<int>();
        var cut = Table(p => p.Add(x => x.PageChanged, (int page) => reported.Add(page)));

        cut.FindAll("[data-slot=dashboard-table-pagination] button").Single(b => b.TextContent.Trim() == "3").Click();

        Assert.Equal(["R21", "R22", "R23", "R24", "R25"], Names(cut));
        Assert.Equal([3], reported);
    }

    [Fact]
    public void The_page_parameter_selects_the_page_and_a_page_past_the_end_shows_the_last()
    {
        Assert.Equal("R11", Names(Table(p => p.Add(x => x.Page, 2)))[0]);
        Assert.Equal("R21", Names(Table(p => p.Add(x => x.Page, 9)))[0]);
        Assert.Equal("R1", Names(Table(p => p.Add(x => x.Page, 0)))[0]);
    }

    [Fact]
    public void Pages_follow_the_sort_and_a_new_sort_goes_back_to_the_first_page()
    {
        var reported = new List<int>();
        var cut = Table(p => p.Add(x => x.Page, 2).Add(x => x.PageChanged, (int page) => reported.Add(page)));

        cut.FindAll("[data-slot=dashboard-table-sort]").Single(b => b.TextContent.Contains("Revenue")).Click();

        // Revenue sorts descending first: the first page holds the largest values.
        Assert.Equal(Enumerable.Range(16, 10).Reverse().Select(i => $"R{i}"), Names(cut));
        Assert.Equal([1], reported);
    }

    [Fact]
    public void Pages_split_the_rows_kept_by_the_limit()
    {
        var cut = Table(p => p.Add(x => x.Limit, 12));

        Assert.Equal(10, Names(cut).Count);
        Assert.Equal(2, cut.FindAll("[data-slot=dashboard-table-pagination] button").Count(b => b.TextContent.Trim() is "1" or "2"));
        Assert.DoesNotContain(cut.FindAll("[data-slot=dashboard-table-pagination] button"), b => b.TextContent.Trim() == "3");
    }

    [Fact]
    public void One_page_of_rows_has_no_page_buttons()
    {
        var cut = Render<KlyDashboardTable<RegionRow>>(p => p.Add(x => x.Columns, Columns).Add(x => x.Rows, Rows.Take(8).ToList()).Add(x => x.PageSize, 10));

        Assert.Equal(8, Names(cut).Count);
        Assert.Empty(cut.FindAll("[data-slot=dashboard-table-pagination]"));
    }

    [Fact]
    public void The_bar_scale_and_the_csv_cover_every_row_not_only_the_page()
    {
        var cut = Table();

        // R10 is the largest value of the first page, but the scale runs to 25.
        var widths = cut.FindAll("[data-slot=dashboard-table-cell] span.absolute").Select(e => e.GetAttribute("style")).ToList();
        Assert.Equal("left:0%;width:40%", widths[9]);

        var table = cut.FindComponent<KlyDashboardCard>().Instance.Tabulate!();
        Assert.Equal(25, table.Rows.Count);
        Assert.Contains("R25", DashboardFormat.ExportCsv(table, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void The_name_of_the_page_buttons_follows_the_locale()
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, KlyLocales.Fr).AddChildContent<KlyDashboardTable<RegionRow>>(t => t
            .Add(x => x.Title, "Régions").Add(x => x.Columns, Columns).Add(x => x.Rows, Rows).Add(x => x.PageSize, 10)));

        Assert.Equal("Pages de Régions", cut.Find("[data-slot=dashboard-table-pagination] nav").GetAttribute("aria-label"));
    }
}
