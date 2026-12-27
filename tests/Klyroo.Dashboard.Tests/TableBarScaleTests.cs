using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

public sealed class TableBarScaleTests : BunitContext
{
    public TableBarScaleTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Fact]
    public void A_bar_column_reads_each_row_a_few_times_not_once_per_cell()
    {
        var reads = 0;
        var rows = Enumerable.Range(1, 200).Select(i => new RegionRow($"R{i}", i)).ToList();
        var column = DashboardTableColumn.For<RegionRow, double>("revenue", "Revenue", r => { reads++; return r.Revenue; }, kind: DashboardTableColumnKind.Bar);

        var cut = Render<KlyDashboardTable<RegionRow>>(p => p.Add(x => x.Columns, [column]).Add(x => x.Rows, rows));

        // Reading the scale once per cell read every row for every row: 200 x 200 = 40,000 reads.
        Assert.InRange(reads, rows.Count, rows.Count * 10);
        // The largest value still fills its bar.
        var widths = cut.FindAll("[data-slot=dashboard-table-cell] span.absolute").Select(e => e.GetAttribute("style")).ToList();
        Assert.Contains("left:0%;width:100%", widths);
    }

    [Fact]
    public void New_rows_give_the_bar_column_a_new_scale()
    {
        var column = DashboardTableColumn.For<RegionRow, double>("revenue", "Revenue", r => r.Revenue, kind: DashboardTableColumnKind.Bar);
        var cut = Render<KlyDashboardTable<RegionRow>>(p => p.Add(x => x.Columns, [column]).Add(x => x.Rows, [new RegionRow("A", 50), new RegionRow("B", 100)]));

        cut.Render(p => p.Add(x => x.Rows, [new RegionRow("A", 50), new RegionRow("B", 200)]));

        var widths = cut.FindAll("[data-slot=dashboard-table-cell] span.absolute").Select(e => e.GetAttribute("style")).ToList();
        Assert.Equal("left:0%;width:25%", widths[0]);
        Assert.Equal("left:0%;width:100%", widths[1]);
    }
}
