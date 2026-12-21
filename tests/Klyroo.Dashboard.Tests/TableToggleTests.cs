using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The table toggle is a toggle button: aria-pressed tells whether the table is shown, and its name stays the same, as a screen
// reader would otherwise announce "Hide table, pressed", a name and a state that contradict each other.
public sealed class TableToggleTests : BunitContext
{
    public TableToggleTests()
    {
        Services.AddKlyrooDashboard();
    }

    [Fact]
    public void The_toggle_keeps_its_name_and_tells_its_state_with_aria_pressed()
    {
        var cut = Render<KlyDashboardBars>(p => p.Add(x => x.Title, "Regions").Add(x => x.Menu, true).Add(x => x.Items, [new DashboardBarItem("EMEA", 3)]));

        var toggle = cut.Find("[data-slot=dashboard-card-table-toggle]");
        Assert.Equal("View as table", toggle.TextContent.Trim());
        Assert.Equal("false", toggle.GetAttribute("aria-pressed"));

        toggle.Click();

        toggle = cut.Find("[data-slot=dashboard-card-table-toggle]");
        Assert.Equal("View as table", toggle.TextContent.Trim());
        Assert.Equal("true", toggle.GetAttribute("aria-pressed"));
        Assert.NotNull(cut.Find("[data-slot=dashboard-data-table]"));
    }
}
