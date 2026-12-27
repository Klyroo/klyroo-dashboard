using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// Items often come from data: an address that runs script when clicked is never drawn as a link.
public sealed class UnsafeLinkTests : BunitContext
{
    public UnsafeLinkTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("  JavaScript:alert(1)")]
    [InlineData("java\tscript:alert(1)")]
    [InlineData("java\nscript:alert(1)")]
    [InlineData("vbscript:msgbox(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    public void A_script_address_is_not_a_link(string href)
    {
        var list = Render<KlyDashboardList>(p => p.Add(x => x.Items, [new DashboardListItem("Acme", Href: href)]));
        var details = Render<KlyDashboardDetails>(p => p.Add(x => x.Items, [new DashboardDetailsItem("site", "Site", "acme", Href: href)]));
        var alerts = Render<KlyDashboardAlerts>(p => p.Add(x => x.Items, [new DashboardAlertItem(DashboardAlertSeverity.Warning, "Late", ActionLabel: "Open", ActionHref: href)]));

        Assert.Empty(list.FindAll("a"));
        Assert.Empty(details.FindAll("a"));
        Assert.Empty(alerts.FindAll("a"));
        Assert.Contains("Acme", list.Markup, StringComparison.Ordinal);
        Assert.Contains("acme", details.Markup, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/customers/42")]
    [InlineData("customers/42?tab=orders")]
    [InlineData("https://example.com/a:b")]
    [InlineData("mailto:sales@example.com")]
    [InlineData("tel:+33123456789")]
    [InlineData("#orders")]
    public void Other_addresses_stay_links(string href)
    {
        var list = Render<KlyDashboardList>(p => p.Add(x => x.Items, [new DashboardListItem("Acme", Href: href)]));
        Assert.Equal(href, list.Find("a").GetAttribute("href"));
    }

    [Fact]
    public void A_refused_address_with_a_row_handler_makes_the_row_a_button()
    {
        DashboardListItem? picked = null;
        var cut = Render<KlyDashboardList>(p => p
            .Add(x => x.Items, [new DashboardListItem("Acme", Href: "javascript:alert(1)")])
            .Add(x => x.OnRowClick, item => picked = item));

        cut.Find("[data-slot=dashboard-list-row-button]").Click();
        Assert.NotNull(picked);
    }
}
