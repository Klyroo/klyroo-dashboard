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

    [Fact]
    public void The_relative_times_agree_with_the_day_headings()
    {
        // Ten past eleven in the evening: an order of today that only has a date is 23 hours old.
        var now = new DateTimeOffset(2026, 12, 31, 23, 10, 0, TimeSpan.Zero);
        var cut = Render<KlyDashboardFeed>(p => p.Add(x => x.Now, now).Add(x => x.Items,
        [
            new DashboardFeedItem("Today at midnight", new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero)),
            new DashboardFeedItem("Yesterday at midnight", new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero)),
            new DashboardFeedItem("Two days ago", new DateTimeOffset(2026, 12, 29, 23, 0, 0, TimeSpan.Zero)),
        ]));

        Assert.Equal(["Today", "Yesterday", "2026-12-29"], cut.FindAll("[data-slot=dashboard-feed-day]").Select(d => d.TextContent.Trim()));
        Assert.Equal(["23 hr ago", "yesterday", "2 days ago"], cut.FindAll("[data-slot=dashboard-feed-time]").Select(d => d.TextContent.Trim()));
    }

    [Theory]
    [InlineData("2026-12-31T10:00:00Z", "2026-12-30T20:00:00Z", "14 hr ago")]  // yesterday, but recent enough to count the hours
    [InlineData("2026-12-31T10:00:00Z", "2026-12-29T23:00:00Z", "2 days ago")] // 35 hours
    [InlineData("2026-12-31T23:00:00Z", "2026-12-30T01:00:00Z", "yesterday")]  // 46 hours
    [InlineData("2026-12-31T23:00:00Z", "2026-12-25T00:00:00Z", "6 days ago")]
    [InlineData("2026-12-31T01:00:00Z", "2026-12-24T23:00:00Z", "2026-12-24")] // 6 days and 2 hours, seven dates back
    [InlineData("2026-12-31T00:30:00+01:00", "2026-12-29T22:30:00Z", "2 days ago")] // the days of Paris: 25 hours, December 29 at 23:30
    [InlineData("2026-12-31T00:30:00+01:00", "2026-12-20T23:30:00Z", "2026-12-21")]
    public void A_relative_time_counts_the_days_of_the_offset_of_now(string now, string value, string expected)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        Assert.Equal(expected, DashboardFormat.FormatRelativeTime(DateTimeOffset.Parse(value, culture), DateTimeOffset.Parse(now, culture)));
    }
}
