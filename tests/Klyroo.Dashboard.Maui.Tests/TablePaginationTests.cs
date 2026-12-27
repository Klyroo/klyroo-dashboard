using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

// PageSize builds one page of the rows of a table, with the page buttons of KlyPagination, as in the Blazor table.
public class TablePaginationTests
{
    public sealed record Row(string Name, double Revenue);

    private static readonly IReadOnlyList<DashboardTableColumn<Row>> Columns =
    [
        DashboardTableColumn.For<Row, string>("name", "Name", r => r.Name),
        DashboardTableColumn.For<Row, double>("revenue", "Revenue", r => r.Revenue, kind: DashboardTableColumnKind.Bar),
    ];

    private static readonly IReadOnlyList<Row> Rows = Enumerable.Range(1, 25).Select(i => new Row($"R{i}", i)).ToList();

    private static KlyDashboardTable<Row> Table(int? pageSize = 10) => new() { Title = "Regions", Columns = Columns, Rows = Rows, PageSize = pageSize };

    private static List<string> Names(KlyDashboardTable<Row> table) =>
        All<Label>(PhaseOf(table)).Where(l => Grid.GetColumn(l) == 0 && Grid.GetRow(l) > 0 && l.Text is { Length: > 1 } t && t[0] == 'R' && char.IsDigit(t[1]))
            .OrderBy(Grid.GetRow).Select(l => l.Text!).ToList();

    [Fact]
    public void Without_a_page_size_every_row_is_built_and_there_are_no_page_buttons()
    {
        var table = Table(null);

        Assert.Equal(25, Names(table).Count);
        Assert.Null(table.Pagination);
        Assert.IsType<ScrollView>(PhaseOf(table));
    }

    [Fact]
    public void A_page_size_builds_one_page_and_the_page_buttons()
    {
        var table = Table();

        Assert.Equal(Enumerable.Range(1, 10).Select(i => $"R{i}"), Names(table));
        var pagination = Assert.IsType<KlyPagination>(table.Pagination);
        Assert.Equal(25, pagination.Total);
        Assert.Equal(10, pagination.PageSize);
        Assert.Equal(1, pagination.Page);
        Assert.Equal("Pages of Regions", pagination.AccessibleName);
        Assert.Contains(pagination, All<KlyPagination>(PhaseOf(table)));
    }

    [Fact]
    public void Picking_a_page_builds_its_rows_and_reports_it()
    {
        var table = Table();
        var reported = new List<int>();
        table.PageChanged += (_, page) => reported.Add(page);

        table.Pagination!.Page = 3;

        Assert.Equal(3, table.Page);
        Assert.Equal(["R21", "R22", "R23", "R24", "R25"], Names(table));
        Assert.Equal([3], reported);
    }

    [Fact]
    public void A_page_past_the_end_shows_the_last_and_one_page_has_no_buttons()
    {
        var table = Table();
        table.Page = 9;
        Assert.Equal("R21", Names(table)[0]);

        table.Rows = Rows.Take(8).ToList();
        Assert.Equal(8, Names(table).Count);
        Assert.Null(table.Pagination);
    }

    [Fact]
    public void A_new_sort_goes_back_to_the_first_page_and_pages_follow_the_limit()
    {
        var table = Table();
        table.Page = 2;
        var reported = new List<int>();
        table.PageChanged += (_, page) => reported.Add(page);

        table.CycleSort(Columns[1]);

        Assert.Equal(1, table.Page);
        Assert.Equal(Enumerable.Range(16, 10).Reverse().Select(i => $"R{i}"), Names(table));
        Assert.Equal([1], reported);

        table.Limit = 12;
        Assert.Equal(12, table.Pagination!.Total);
    }

    [Fact]
    public void The_csv_covers_every_row_not_only_the_page()
    {
        var table = Table();

        Assert.Equal(25, table.Tabulate!().Rows.Count);
    }
}
