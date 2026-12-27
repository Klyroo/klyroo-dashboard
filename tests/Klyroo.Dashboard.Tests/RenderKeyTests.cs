using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// RenderKey: with a key, a render of the page renders a block again only when its key, its source state or its layout changed.
// Without one, every block renders with its parent, as before. bUnit's RenderCount counts the render batches in which the component
// or one of its descendants rendered: an unchanged count proves that neither the block, nor its card, nor anything inside rendered.
public sealed class RenderKeyTests : BunitContext
{
    private static readonly RegionRow[] Regions = [new("EMEA", 50), new("APAC", 200)];

    public RenderKeyTests()
    {
        Services.AddKlyrooDashboard();
    }

    private IRenderedComponent<RenderKeyHost> Host(IDashboardSource? source = null) => Render<RenderKeyHost>(p => p
        .Add(x => x.Revenue, 1200)
        .Add(x => x.RevenueKey, 1)
        .Add(x => x.Source, source)
        .Add(x => x.Orders, 30)
        .Add(x => x.Rows, Regions)
        .Add(x => x.RowsKey, "v1"));

    private static IRenderedComponent<KlyDashboardStat> Stat(IRenderedComponent<RenderKeyHost> host, string label) =>
        host.FindComponents<KlyDashboardStat>().Single(s => s.Instance.Label == label);

    private static IRenderedComponent<KlyDashboardCard> CardOf(IRenderedComponent<RenderKeyHost> host, string title) =>
        host.FindComponents<KlyDashboardCard>().Single(c => c.Instance.Title == title);

    [Fact]
    public void A_render_of_the_page_skips_the_blocks_whose_key_did_not_change()
    {
        var host = Host();
        var revenue = Stat(host, "Revenue");
        var orders = Stat(host, "Orders");
        var revenueCard = CardOf(host, "Revenue");
        var table = host.FindComponent<KlyDashboardTable<RegionRow>>();
        Assert.Equal(1, revenue.RenderCount);
        Assert.Equal(1, orders.RenderCount);

        for (var i = 0; i < 5; i++) host.Render(p => p.Add(x => x.Note, $"tick {i}"));

        Assert.Equal("tick 4", host.Find("[data-slot=host-note]").TextContent);
        Assert.Equal(1, revenue.RenderCount);
        Assert.Equal(1, revenueCard.RenderCount);
        Assert.Equal(1, table.RenderCount);
        // The block without a key renders with every render of the page.
        Assert.Equal(6, orders.RenderCount);
    }

    [Fact]
    public void A_new_key_renders_the_block_and_its_card_with_the_new_data()
    {
        var host = Host();
        var revenue = Stat(host, "Revenue");

        var card = CardOf(host, "Revenue");

        host.Render(p => p.Add(x => x.Revenue, 1500).Add(x => x.RevenueKey, 2));

        Assert.True(revenue.RenderCount > 1);
        Assert.Equal(2, card.RenderCount);
        Assert.Contains("1,500", revenue.Find("[data-slot=dashboard-stat-value]").TextContent);
    }

    [Fact]
    public void Data_changed_under_the_same_key_is_not_shown_which_is_the_contract()
    {
        var host = Host();

        host.Render(p => p.Add(x => x.Revenue, 9999));

        var revenue = Stat(host, "Revenue");
        Assert.Equal(1, revenue.RenderCount);
        Assert.Contains("1,200", revenue.Find("[data-slot=dashboard-stat-value]").TextContent);
    }

    [Fact]
    public void An_equal_key_of_another_instance_still_skips()
    {
        var host = Render<RenderKeyHost>(p => p.Add(x => x.Revenue, 1).Add(x => x.RevenueKey, new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)));

        host.Render(p => p.Add(x => x.RevenueKey, new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.Zero)));

        Assert.Equal(1, Stat(host, "Revenue").RenderCount);
    }

    [Fact]
    public void A_change_of_state_of_the_source_renders_the_block_under_the_same_key()
    {
        var gate = new TaskCompletionSource<int>();
        var source = new DashboardResource<int>("revenue", _ => gate.Task, DashboardQueryStage.Deferred);
        var host = Host(source);
        var revenue = Stat(host, "Revenue");
        host.WaitForAssertion(() => Assert.Equal(DashboardResourceState.Loading, source.State));
        Assert.NotEmpty(revenue.FindAll("[data-slot=dashboard-skeleton]"));
        var before = revenue.RenderCount;

        gate.SetResult(1);
        host.WaitForAssertion(() => Assert.Equal(DashboardResourceState.Ready, source.State));
        // The page renders again when a source changes (KlyDashboardPage subscribes to the controller): the key is the same, the state is not.
        host.Render(p => p.Add(x => x.Note, "loaded"));

        Assert.True(revenue.RenderCount > before);
        Assert.Empty(revenue.FindAll("[data-slot=dashboard-skeleton]"));
        Assert.Contains("1,200", revenue.Find("[data-slot=dashboard-stat-value]").TextContent);

        var loaded = revenue.RenderCount;
        host.Render(p => p.Add(x => x.Note, "again"));
        Assert.Equal(loaded, revenue.RenderCount);
    }

    [Fact]
    public void A_change_of_the_grid_renders_the_cards_under_the_same_key()
    {
        var host = Host();
        var card = CardOf(host, "Revenue");

        host.Render(p => p.Add(x => x.Columns, 2));

        Assert.Equal(2, card.RenderCount);
        Assert.Contains("span 2 / span 2", card.Find("[data-slot=dashboard-card]").GetAttribute("style"));

        host.Render(p => p.Add(x => x.Menu, true));
        Assert.Equal(3, card.RenderCount);
        Assert.NotEmpty(card.FindAll("[data-slot=dashboard-card-table-toggle]"));
    }

    [Fact]
    public void The_events_of_a_block_render_it_under_the_same_key()
    {
        var host = Host();
        var table = host.FindComponent<KlyDashboardTable<RegionRow>>();
        Assert.Equal("EMEA", FirstRegion(table));

        table.Find("th button").Click();

        Assert.True(table.RenderCount > 1);
        Assert.Equal("APAC", FirstRegion(table));

        // The next render of the page does not undo the sort, nor render the table again.
        var sorted = table.RenderCount;
        host.Render(p => p.Add(x => x.Note, "tick"));
        Assert.Equal(sorted, table.RenderCount);
        Assert.Equal("APAC", FirstRegion(table));
    }

    [Fact]
    public void A_card_event_renders_it_under_the_same_key()
    {
        var host = Host();
        host.Render(p => p.Add(x => x.Menu, true));
        var card = CardOf(host, "Revenue");
        var renders = card.RenderCount;

        card.Find("[data-slot=dashboard-card-table-toggle]").Click();

        Assert.Equal(renders + 1, card.RenderCount);
        Assert.NotNull(card.Find("[data-slot=dashboard-data-table]"));
    }

    [Fact]
    public void Removing_the_key_restores_the_render_on_every_parent_render()
    {
        var host = Host();
        var revenue = Stat(host, "Revenue");

        host.Render(p => p.Add(x => x.RevenueKey, null));
        var unkeyed = revenue.RenderCount;
        host.Render(p => p.Add(x => x.Note, "a"));
        host.Render(p => p.Add(x => x.Note, "b"));

        Assert.Equal(unkeyed + 2, revenue.RenderCount);
        Assert.Null(CardOf(host, "Revenue").Instance.RenderKey);
    }

    [Fact]
    public void A_block_without_a_key_has_no_card_key()
    {
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Value, 3));

        Assert.Null(cut.FindComponent<KlyDashboardCard>().Instance.RenderKey);
    }

    [Fact]
    public void A_disabled_source_is_still_activated_by_a_render_under_the_same_key()
    {
        var enabled = false;
        var source = new DashboardResource<int>("kpis", _ => Task.FromResult(3), enabled: () => enabled);
        var cut = Render<KlyDashboardStat>(p => p.Add(x => x.Label, "Orders").Add(x => x.Value, 3).Add(x => x.Source, source).Add(x => x.RenderKey, 1));
        Assert.Equal(DashboardResourceState.Disabled, source.State);

        enabled = true;
        cut.Render();

        cut.WaitForAssertion(() => Assert.Equal(DashboardResourceState.Ready, source.State));
    }

    private static string FirstRegion(IRenderedComponent<KlyDashboardTable<RegionRow>> table) =>
        table.FindAll("tbody tr").First().QuerySelector("td")!.TextContent.Trim();
}
