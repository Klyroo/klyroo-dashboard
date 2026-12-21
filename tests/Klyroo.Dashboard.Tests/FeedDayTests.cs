using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

public sealed class FeedDayTests : BunitContext
{
    public FeedDayTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Fact]
    public void The_days_follow_the_offset_of_now()
    {
        var paris = TimeSpan.FromHours(1);
        // 00:30 on December 22 in Paris is still December 21 in UTC.
        var now = new DateTimeOffset(2026, 12, 22, 0, 30, 0, paris);
        var cut = Render<KlyDashboardFeed>(p => p.Add(x => x.Now, now).Add(x => x.Items,
        [
            new DashboardFeedItem("After midnight", new DateTimeOffset(2026, 12, 22, 0, 10, 0, paris)),
            new DashboardFeedItem("Late evening", new DateTimeOffset(2026, 12, 21, 23, 30, 0, paris)),
            new DashboardFeedItem("Two days ago", new DateTimeOffset(2026, 12, 20, 12, 0, 0, paris)),
        ]));

        var days = cut.FindAll("[data-slot=dashboard-feed-day]").Select(d => d.TextContent.Trim()).ToList();
        Assert.Equal(["Today", "Yesterday", "2026-12-20"], days);
    }

    [Fact]
    public void Without_now_the_days_are_utc_days()
    {
        var cut = Render<KlyDashboardFeed>(p => p.Add(x => x.Items,
            [new DashboardFeedItem("Old", new DateTimeOffset(2020, 1, 1, 23, 30, 0, TimeSpan.FromHours(-5)))]));
        Assert.Equal("2020-01-02", cut.Find("[data-slot=dashboard-feed-day]").TextContent.Trim());
    }
}
