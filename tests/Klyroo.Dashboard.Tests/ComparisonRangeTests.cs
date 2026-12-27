using Xunit;

namespace Klyroo.Dashboard.Tests;

public sealed class ComparisonRangeTests
{
    [Fact]
    public void The_year_comparison_keeps_the_end_of_the_day_to_the_tick()
    {
        var start = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.FromHours(1));
        var end = new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.FromHours(1)).AddDays(1).AddTicks(-1);

        var year = DashboardFormat.ResolveComparisonRange((start, end), DashboardComparisonMode.Year)!.Value;

        Assert.Equal(new DateTimeOffset(2025, 3, 1, 0, 0, 0, TimeSpan.FromHours(1)), year.Start);
        // 2025-03-31T23:59:59.9999999+01:00: an event at 23:59:59.5 on the last day stays inside the range.
        Assert.Equal(new DateTimeOffset(2025, 4, 1, 0, 0, 0, TimeSpan.FromHours(1)).AddTicks(-1), year.End);
    }

    [Fact]
    public void The_year_comparison_of_february_29_is_february_28()
    {
        var day = new DateTimeOffset(2028, 2, 29, 12, 30, 0, TimeSpan.Zero);
        var year = DashboardFormat.ResolveComparisonRange((day, day), DashboardComparisonMode.Year)!.Value;
        Assert.Equal(new DateTimeOffset(2027, 2, 28, 12, 30, 0, TimeSpan.Zero), year.End);
    }
}
