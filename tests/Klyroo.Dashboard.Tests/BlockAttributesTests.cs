using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A guide, a test or a script finds a block by an attribute of its own: the block gives it to its card.
public sealed class BlockAttributesTests : BunitContext
{
    public BlockAttributesTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
    }

    public static TheoryData<Type> Blocks =>
    [
        typeof(KlyDashboardAlerts), typeof(KlyDashboardBars), typeof(KlyDashboardChart), typeof(KlyDashboardDetails), typeof(KlyDashboardFeed), typeof(KlyDashboardGauge),
        typeof(KlyDashboardList), typeof(KlyDashboardPlot), typeof(KlyDashboardStat), typeof(KlyDashboardStats), typeof(KlyDashboardTable<string>),
    ];

    [Theory]
    [MemberData(nameof(Blocks))]
    public void A_block_gives_the_attributes_it_does_not_know_to_its_card(Type block)
    {
        var parameters = new Dictionary<string, object> { ["data-guide"] = "revenue", ["id"] = "block" };
        parameters[block == typeof(KlyDashboardStat) ? "Label" : "Title"] = "Revenue";

        var card = Render<DynamicComponent>(p => p.Add(x => x.Type, block).Add(x => x.Parameters, parameters)).Find("[data-slot=dashboard-card]");

        Assert.Equal("revenue", card.GetAttribute("data-guide"));
        Assert.Equal("block", card.Id);
        Assert.Contains("Revenue", card.TextContent);
    }
}
