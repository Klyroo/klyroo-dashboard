using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A grid with a layout: the blocks sit where the layout says, and with Editable the user moves and resizes them with a pointer, the keyboard or single taps.
public sealed class GridLayoutTests : BunitContext
{
    private const string ModulePath = "./_content/Klyroo.Dashboard/klyroo-dashboard.js";

    public GridLayoutTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        // A keyboard step puts the focus back on the button pressed.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<GridHost> Host(Action<ComponentParameterCollectionBuilder<GridHost>>? parameters = null) =>
        Render<GridHost>(p => parameters?.Invoke(p));

    private static string? Style(IRenderedComponent<GridHost> cut, string id) => cut.Find($"[data-grid-item={id}]").GetAttribute("style");

    private static (int X, int Y, int W, int H) Cell(IRenderedComponent<GridHost> cut, string id)
    {
        var item = cut.Find($"[data-grid-item={id}]");
        return (int.Parse(item.GetAttribute("data-x")!), int.Parse(item.GetAttribute("data-y")!), int.Parse(item.GetAttribute("data-w")!), int.Parse(item.GetAttribute("data-h")!));
    }

    private static string Live(IRenderedComponent<GridHost> cut) => cut.Find("[data-slot=dashboard-grid-live]").TextContent;

    private static void Key(IRenderedComponent<GridHost> cut, string id, string key, bool shift = false) =>
        cut.Find($"[data-grid-item={id}] [data-slot=dashboard-grid-handle]").KeyDown(new KeyboardEventArgs { Key = key, ShiftKey = shift });

    // The blocks in the order of the page, which is the reading and Tab order.
    private static string[] Order(IRenderedComponent<GridHost> cut) =>
        cut.FindAll("[data-slot=dashboard-grid-item]").Select(i => i.GetAttribute("data-grid-item")!).ToArray();

    // The element the last focus call of the grid went to, by its Blazor reference.
    private string Focused() =>
        Assert.IsType<ElementReference>(JSInterop.Invocations.Last(i => i.Identifier == "Blazor._internal.domWrapper.focus").Arguments[0]).Id;

    private static void AssertLayoutOrder(IRenderedComponent<GridHost> cut)
    {
        var order = Order(cut);
        Assert.Equal(order.OrderBy(id => Cell(cut, id).Y).ThenBy(id => Cell(cut, id).X).ToArray(), order);
    }

    private static string Reference(IRenderedComponent<GridHost> cut, string selector) => cut.Find(selector).GetAttribute("blazor:elementReference")!;

    private static void Handle(IRenderedComponent<GridHost> cut, string id) => cut.Find($"[data-grid-item={id}] [data-slot=dashboard-grid-handle]").Click();

    [Fact]
    public void Without_a_layout_the_items_leave_the_blocks_to_their_spans()
    {
        var cut = Host();

        Assert.Empty(cut.FindAll("[data-slot=dashboard-grid-item]"));
        Assert.Null(cut.Find("[data-slot=dashboard-grid]").GetAttribute("data-layout"));
        Assert.Contains("span 3 / span 3", cut.FindAll("[data-slot=dashboard-card]")[0].GetAttribute("style"));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-grid-live]"));
    }

    [Fact]
    public void A_layout_places_each_block_and_adds_the_ones_it_does_not_name_where_they_fit()
    {
        var cut = Host(p => p.Add(x => x.Layout, new DashboardLayout([new("revenue", 6, 0, 6, 2), new("orders", 0, 0, 6, 2), new("ghost", 0, 5, 3, 3)])));

        Assert.Equal("grid-column: 7 / span 6; grid-row: 1 / span 2; --kly-grid-h: 2", Style(cut, "revenue"));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "orders"));
        Assert.Equal((0, 2, 12, 1), Cell(cut, "notes"));
        Assert.Empty(cut.FindAll("[data-grid-item=ghost]"));
        Assert.Contains("grid-auto-rows: 80px", cut.Find("[data-slot=dashboard-grid]").GetAttribute("style"));
        Assert.NotNull(cut.Find("[data-slot=dashboard-grid]").GetAttribute("data-layout"));
        // The card fills its item: the span of the block no longer places it.
        Assert.Null(cut.Find("[data-grid-item=revenue] [data-slot=dashboard-card]").GetAttribute("style"));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-grid-handle]"));
    }

    [Fact]
    public void An_editable_grid_without_a_layout_places_the_blocks_in_reading_order()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));

        Assert.Equal((0, 0, 6, 2), Cell(cut, "revenue"));
        Assert.Equal((6, 0, 6, 2), Cell(cut, "orders"));
        Assert.Equal((0, 2, 12, 1), Cell(cut, "notes"));
    }

    [Fact]
    public void Each_movable_block_gets_a_named_handle_described_by_the_instructions()
    {
        var cut = Host(p => p.Add(x => x.Editable, true).Add(x => x.NotesStatic, true));

        var handles = cut.FindAll("[data-slot=dashboard-grid-handle]");
        Assert.Equal(2, handles.Count);
        Assert.Equal("Move Revenue", handles[0].GetAttribute("aria-label"));
        Assert.Equal("false", handles[0].GetAttribute("aria-pressed"));
        var help = cut.Find($"#{handles[0].GetAttribute("aria-describedby")}");
        Assert.StartsWith("Press Enter to pick up the block.", help.TextContent);
        Assert.Equal("status", cut.Find("[data-slot=dashboard-grid-live]").GetAttribute("role"));
        Assert.All(cut.FindAll("[data-slot=dashboard-grid-resize]"), r => Assert.Equal("true", r.GetAttribute("aria-hidden")));
        Assert.Empty(cut.FindAll("[data-grid-item=notes] [data-slot=dashboard-grid-handle]"));
    }

    [Fact]
    public void The_keyboard_picks_up_moves_resizes_and_drops_a_block_and_every_step_is_announced()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));

        Handle(cut, "revenue");
        Assert.Equal("true", cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").GetAttribute("aria-pressed"));
        Assert.Equal("Revenue picked up.", Live(cut));
        Assert.Equal(8, cut.FindAll("[data-grid-item=revenue] [data-slot=dashboard-grid-tool]").Count);

        Key(cut, "revenue", "ArrowRight");
        Assert.Equal((1, 0, 6, 2), Cell(cut, "revenue"));
        Assert.Equal((6, 2, 6, 2), Cell(cut, "orders"));
        Assert.Equal("Revenue moved to column 2, row 1.", Live(cut));

        Key(cut, "revenue", "ArrowDown", shift: true);
        Assert.Equal((1, 0, 6, 3), Cell(cut, "revenue"));
        Assert.Equal("Revenue resized to 6 columns by 3 rows.", Live(cut));
        Assert.Empty(cut.Instance.Changes);

        Handle(cut, "revenue");
        Assert.Equal("Revenue dropped at column 2, row 1.", Live(cut));
        Assert.Equal("false", cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").GetAttribute("aria-pressed"));
        var change = Assert.Single(cut.Instance.Changes);
        Assert.Equal(new DashboardLayoutItem("revenue", 1, 0, 6, 3), change.Find("revenue"));
        Assert.Equal(12, change.Columns);
        // The bound layout comes back: the grid keeps showing it.
        Assert.Same(change, cut.Instance.Layout);
        cut.Render();
        Assert.Equal((1, 0, 6, 3), Cell(cut, "revenue"));
    }

    [Fact]
    public void Escape_puts_the_block_back_and_raises_nothing()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));

        Handle(cut, "orders");
        Key(cut, "orders", "ArrowLeft");
        Assert.Equal((5, 0, 6, 2), Cell(cut, "orders"));
        Key(cut, "orders", "Escape");

        Assert.Equal((6, 0, 6, 2), Cell(cut, "orders"));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "revenue"));
        Assert.Equal("Move of Orders canceled.", Live(cut));
        Assert.Empty(cut.Instance.Changes);
        Assert.Empty(cut.FindAll("[data-slot=dashboard-grid-tool]"));
    }

    [Fact]
    public void The_buttons_move_and_resize_with_single_taps_and_done_drops()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));

        Handle(cut, "notes");
        cut.Find("[data-grid-item=notes] [data-tool=move-up]").Click();
        Assert.Equal((0, 0, 12, 1), Cell(cut, "notes"));
        Assert.Equal((0, 1, 6, 2), Cell(cut, "revenue"));
        Assert.Equal("notes moved to column 1, row 1.", Live(cut));
        cut.Find("[data-grid-item=notes] [data-tool=taller]").Click();
        cut.Find("[data-grid-item=notes] [data-tool=narrower]").Click();
        Assert.Equal((0, 0, 11, 2), Cell(cut, "notes"));

        cut.Find("[data-grid-item=notes] [data-slot=dashboard-grid-done]").Click();
        Assert.Equal((0, 0, 11, 2), Single(cut.Instance.Changes, "notes"));
    }

    private static (int X, int Y, int W, int H) Single(List<DashboardLayout> changes, string id) =>
        Assert.Single(changes).Find(id) is { } i ? (i.X, i.Y, i.W, i.H) : default;

    [Fact]
    public void Picking_up_another_block_drops_the_first()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));

        Handle(cut, "revenue");
        Key(cut, "revenue", "ArrowRight");
        Handle(cut, "orders");

        Assert.Single(cut.Instance.Changes);
        Assert.Equal("true", cut.Find("[data-grid-item=orders] [data-slot=dashboard-grid-handle]").GetAttribute("aria-pressed"));
        Assert.Equal("false", cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void In_a_right_to_left_page_the_left_arrow_moves_toward_the_end_of_the_line()
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, KlyLocales.Ar).AddChildContent<GridHost>(h => h.Add(x => x.Editable, true)));

        cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").Click();
        cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft" });

        Assert.Equal("1", cut.Find("[data-grid-item=revenue]").GetAttribute("data-x"));
        Assert.Equal("تم نقل Revenue إلى العمود 2، الصف 1.", cut.Find("[data-slot=dashboard-grid-live]").TextContent);
        cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").KeyDown(new KeyboardEventArgs { Key = "ArrowLeft", ShiftKey = true });
        Assert.Equal("7", cut.Find("[data-grid-item=revenue]").GetAttribute("data-w"));
    }

    [Fact]
    public void The_texts_follow_the_locale()
    {
        var cut = Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, KlyLocales.Fr).AddChildContent<GridHost>(h => h.Add(x => x.Editable, true)));

        Assert.Equal("Déplacer Revenue", cut.Find("[data-slot=dashboard-grid-handle]").GetAttribute("aria-label"));
        cut.Find("[data-slot=dashboard-grid-handle]").Click();
        Assert.Equal("Revenue saisi.", cut.Find("[data-slot=dashboard-grid-live]").TextContent);
        Assert.Equal("Vers la droite", cut.Find("[data-tool=move-right]").GetAttribute("aria-label"));
    }

    [Fact]
    public void The_measured_width_picks_the_breakpoint_and_a_narrow_grid_shows_the_reflowed_layout_without_handles()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));
        var grid = cut.FindComponent<KlyDashboardGrid>();
        Assert.Contains("max-sm:col-span-full!", cut.Find("[data-grid-item=revenue]").GetAttribute("class"));

        cut.InvokeAsync(() => grid.Instance.SetWidth(500));
        Assert.Equal("1", cut.Find("[data-slot=dashboard-grid]").GetAttribute("data-columns"));
        Assert.Equal((0, 0, 1, 2), Cell(cut, "revenue"));
        Assert.Equal((0, 2, 1, 2), Cell(cut, "orders"));
        Assert.Equal((0, 4, 1, 1), Cell(cut, "notes"));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-grid-handle]"));
        Assert.DoesNotContain("max-sm:col-span-full!", cut.Find("[data-grid-item=revenue]").GetAttribute("class"));

        cut.InvokeAsync(() => grid.Instance.SetWidth(1000));
        Assert.Equal("12", cut.Find("[data-slot=dashboard-grid]").GetAttribute("data-columns"));
        Assert.Equal(3, cut.FindAll("[data-slot=dashboard-grid-handle]").Count);
        Assert.Empty(cut.Instance.Changes);
    }

    [Fact]
    public void Breakpoints_of_your_own_set_the_columns_of_each_width()
    {
        var cut = Host(p => p.Add(x => x.Breakpoints, [new DashboardGridBreakpoint(0, 2), new DashboardGridBreakpoint(800, 12)]).Add(x => x.Layout, new DashboardLayout([])));
        var grid = cut.FindComponent<KlyDashboardGrid>();

        cut.InvokeAsync(() => grid.Instance.SetWidth(500));

        Assert.Equal("2", cut.Find("[data-slot=dashboard-grid]").GetAttribute("data-columns"));
        Assert.Equal((0, 0, 1, 2), Cell(cut, "revenue"));
        Assert.Equal((1, 0, 1, 2), Cell(cut, "orders"));
    }

    [Fact]
    public void The_pointer_drags_and_resizes_through_the_grid_and_reports_once_on_release()
    {
        var cut = Host(p => p.Add(x => x.Editable, true).Add(x => x.OrdersMinW, 3));
        var grid = cut.FindComponent<KlyDashboardGrid>().Instance;

        cut.InvokeAsync(() => grid.DragTo("revenue", 6, 0));
        Assert.Equal((6, 0, 6, 2), Cell(cut, "revenue"));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "orders"));
        // A drag shows no step buttons.
        Assert.Empty(cut.FindAll("[data-slot=dashboard-grid-tool]"));
        cut.InvokeAsync(() => grid.EndDrag("revenue"));
        Assert.Single(cut.Instance.Changes);
        Assert.Equal("Revenue dropped at column 7, row 1.", Live(cut));

        cut.InvokeAsync(() => grid.ResizeTo("orders", 1, 3));
        Assert.Equal((0, 0, 3, 3), Cell(cut, "orders"));
        cut.InvokeAsync(() => grid.CancelDrag("orders"));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "orders"));
        Assert.Single(cut.Instance.Changes);
    }

    [Fact]
    public void A_drag_depends_on_where_the_block_is_and_not_on_the_cells_it_crossed()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));
        var grid = cut.FindComponent<KlyDashboardGrid>().Instance;

        // Halfway the block covers its neighbor, which makes room below.
        cut.InvokeAsync(() => grid.DragTo("revenue", 3, 0));
        Assert.NotEqual(0, Cell(cut, "orders").Item2);
        cut.InvokeAsync(() => grid.DragTo("revenue", 6, 0));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "orders"));

        // Back where it was, everything is as before, and nothing is reported.
        cut.InvokeAsync(() => grid.DragTo("revenue", 0, 0));
        Assert.Equal((6, 0, 6, 2), Cell(cut, "orders"));
        cut.InvokeAsync(() => grid.ResizeTo("revenue", 12, 4));
        cut.InvokeAsync(() => grid.ResizeTo("revenue", 6, 2));
        Assert.Equal((6, 0, 6, 2), Cell(cut, "orders"));
        Assert.Equal((0, 2, 12, 1), Cell(cut, "notes"));
        cut.InvokeAsync(() => grid.EndDrag("revenue"));
        Assert.Empty(cut.Instance.Changes);
    }

    [Fact]
    public void A_drag_over_a_static_block_stays_at_the_last_place_it_could_take()
    {
        var cut = Host(p => p.Add(x => x.Editable, true).Add(x => x.NotesStatic, true));
        var grid = cut.FindComponent<KlyDashboardGrid>().Instance;

        cut.InvokeAsync(() => grid.DragTo("revenue", 6, 0));
        cut.InvokeAsync(() => grid.DragTo("revenue", 6, 1));

        Assert.Equal((6, 0, 6, 2), Cell(cut, "revenue"));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "orders"));
    }

    [Fact]
    public void A_static_block_is_neither_dragged_nor_pushed()
    {
        var cut = Host(p => p.Add(x => x.Editable, true).Add(x => x.NotesStatic, true));
        var grid = cut.FindComponent<KlyDashboardGrid>().Instance;

        cut.InvokeAsync(() => grid.DragTo("notes", 0, 0));
        Assert.Equal((0, 2, 12, 1), Cell(cut, "notes"));
        cut.InvokeAsync(() => grid.DragTo("revenue", 0, 2));
        Assert.Equal((0, 0, 6, 2), Cell(cut, "revenue"));
    }

    [Fact]
    public void A_new_layout_from_the_page_replaces_the_one_the_user_made()
    {
        var cut = Host(p => p.Add(x => x.Editable, true).Add(x => x.Bind, false));
        var grid = cut.FindComponent<KlyDashboardGrid>().Instance;
        cut.InvokeAsync(() => grid.DragTo("revenue", 6, 0));
        cut.InvokeAsync(() => grid.EndDrag("revenue"));
        Assert.Equal((6, 0, 6, 2), Cell(cut, "revenue"));

        cut.Render(p => p.Add(x => x.Layout, new DashboardLayout([new("revenue", 0, 0, 12, 2)])));

        Assert.Equal((0, 0, 12, 2), Cell(cut, "revenue"));
        Assert.Equal((0, 2, 6, 2), Cell(cut, "orders"));
    }

    [Fact]
    public void A_block_that_leaves_the_page_leaves_the_layout()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));

        cut.Render(p => p.Add(x => x.ShowNotes, false));
        Handle(cut, "revenue");
        Key(cut, "revenue", "ArrowDown", shift: true);
        Handle(cut, "revenue");

        Assert.Null(Assert.Single(cut.Instance.Changes).Find("notes"));
    }

    [Fact]
    public void Without_a_layout_the_blocks_keep_the_order_of_the_markup()
    {
        var cut = Host();

        Assert.Equal(["Revenue", "Orders", "Notes"], cut.FindAll("[data-slot=dashboard-card-title]").Select(l => l.TextContent.Trim()).ToArray());
    }

    [Fact]
    public void With_a_layout_the_blocks_come_in_the_order_of_the_layout()
    {
        var cut = Host(p => p.Add(x => x.Layout, new DashboardLayout([new("revenue", 6, 0, 6, 2), new("orders", 0, 0, 6, 2), new("notes", 0, 2, 12, 1)])));

        Assert.Equal(["orders", "revenue", "notes"], Order(cut));
        // The content of each block goes with it.
        Assert.Equal(["Orders", "Revenue", "Notes"], cut.FindAll("[data-slot=dashboard-card-title]").Select(l => l.TextContent.Trim()).ToArray());
    }

    [Fact]
    public void A_drag_moves_the_block_in_the_order_of_the_page_and_keeps_its_elements()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));
        var grid = cut.FindComponent<KlyDashboardGrid>().Instance;
        Assert.Equal(["revenue", "orders", "notes"], Order(cut));

        cut.InvokeAsync(() => grid.DragTo("revenue", 6, 0));

        Assert.Equal(["orders", "revenue", "notes"], Order(cut));
        // Keyed by its id, the block is moved, not built again: bUnit prints the reference of an element only when it is created.
        Assert.Empty(cut.Find("[data-grid-item=revenue] [data-slot=dashboard-grid-handle]").GetAttribute("blazor:elementReference") ?? "");

        cut.InvokeAsync(() => grid.DragTo("revenue", 0, 3));
        Assert.Equal(["orders", "notes", "revenue"], Order(cut));
        AssertLayoutOrder(cut);
    }

    [Fact]
    public void A_resize_that_pushes_a_block_down_moves_it_in_the_order_of_the_page()
    {
        var cut = Host(p => p.Add(x => x.Editable, true)
            .Add(x => x.Layout, new DashboardLayout([new("revenue", 0, 0, 4, 1), new("orders", 4, 0, 4, 3), new("notes", 8, 0, 4, 1)])));
        Assert.Equal(["revenue", "orders", "notes"], Order(cut));

        Handle(cut, "revenue");
        Key(cut, "revenue", "ArrowRight", shift: true);

        Assert.Equal((0, 0, 5, 1), Cell(cut, "revenue"));
        Assert.Equal(1, Cell(cut, "orders").Y);
        Assert.Equal(["revenue", "notes", "orders"], Order(cut));
    }

    [Fact]
    public void A_reflowed_layout_comes_in_its_own_order()
    {
        var cut = Host(p => p.Add(x => x.Editable, true)
            .Add(x => x.Layout, new DashboardLayout([new("notes", 0, 0, 12, 1), new("orders", 6, 1, 6, 2), new("revenue", 0, 1, 6, 2)])));
        var grid = cut.FindComponent<KlyDashboardGrid>();
        Assert.Equal(["notes", "revenue", "orders"], Order(cut));

        cut.InvokeAsync(() => grid.Instance.SetWidth(500));

        var order = Order(cut);
        Assert.Equal(order.OrderBy(id => Cell(cut, id).Y).ToArray(), order);
        Assert.Equal(["notes", "revenue", "orders"], order);
    }

    [Fact]
    public void In_a_right_to_left_page_the_order_still_follows_the_columns_from_the_start_of_the_line()
    {
        var layout = new DashboardLayout([new("revenue", 6, 0, 6, 2), new("orders", 0, 0, 6, 2), new("notes", 0, 2, 12, 1)]);
        var cut = Render<CascadingValue<KlyLocale>>(p => p.Add(x => x.Value, KlyLocales.Ar).AddChildContent<GridHost>(h => h.Add(x => x.Layout, layout)));

        // Column 1 is on the right in a right-to-left grid, so the block there is read first.
        Assert.Equal(["orders", "revenue", "notes"], cut.FindAll("[data-slot=dashboard-grid-item]").Select(i => i.GetAttribute("data-grid-item")!).ToArray());
    }

    [Fact]
    public void A_keyboard_move_keeps_the_focus_on_the_moved_block()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));
        // Blazor names an element when it creates it: the same name later is the same element.
        var handle = Reference(cut, "[data-grid-item=revenue] [data-slot=dashboard-grid-handle]");
        Handle(cut, "revenue");

        // One step down passes the block below: a single row would float back up.
        Key(cut, "revenue", "ArrowDown");

        Assert.Equal((0, 3, 6, 2), Cell(cut, "revenue"));
        Assert.Equal((0, 2, 12, 1), Cell(cut, "notes"));
        Assert.Equal("Revenue moved to column 1, row 4.", Live(cut));
        Assert.Equal(["orders", "notes", "revenue"], Order(cut));
        AssertLayoutOrder(cut);
        Assert.Equal(handle, Focused());

        // The user keeps moving it from there.
        Key(cut, "revenue", "ArrowUp");
        Assert.Equal((0, 0, 6, 2), Cell(cut, "revenue"));
        Assert.Equal(["revenue", "orders", "notes"], Order(cut));
        Assert.Equal(handle, Focused());
    }

    [Fact]
    public void A_step_button_keeps_the_focus_and_escape_goes_back_to_the_handle()
    {
        var cut = Host(p => p.Add(x => x.Editable, true));
        var handle = Reference(cut, "[data-grid-item=revenue] [data-slot=dashboard-grid-handle]");
        Handle(cut, "revenue");
        var down = Reference(cut, "[data-grid-item=revenue] [data-tool=move-down]");

        cut.Find("[data-grid-item=revenue] [data-tool=move-down]").Click();

        Assert.Equal(["orders", "notes", "revenue"], Order(cut));
        Assert.Equal(down, Focused());

        cut.Find("[data-grid-item=revenue] [data-tool=move-down]").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        Assert.Equal(["revenue", "orders", "notes"], Order(cut));
        Assert.Empty(cut.FindAll("[data-grid-item=revenue] [data-tool]"));
        Assert.Equal(handle, Focused());
    }

    [Fact]
    public void A_block_that_renders_on_its_own_shows_its_new_content()
    {
        var cut = Render<GridSelfRendering>();
        Assert.Equal("1", cut.Find("[data-grid-item=count] [data-slot=dashboard-stat-value]").TextContent.Trim());

        cut.InvokeAsync(() => cut.FindComponent<GridCounterItem>().Instance.Increment());

        Assert.Equal("2", cut.Find("[data-grid-item=count] [data-slot=dashboard-stat-value]").TextContent.Trim());
    }

    [Fact]
    public void An_item_needs_an_id()
    {
        Assert.Throws<InvalidOperationException>(() => Render<KlyDashboardGrid>(p => p.Add(x => x.Editable, true)
            .AddChildContent<KlyDashboardGridItem>(i => i.Add(x => x.Id, " "))));
    }

    [Fact]
    public async Task The_module_is_attached_to_an_interactive_grid_with_a_layout_and_detached_on_dispose()
    {
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var module = JSInterop.SetupModule(ModulePath);
        module.SetupVoid("attachGrid", _ => true);
        module.SetupVoid("detachGrid", _ => true);

        Render<KlyDashboardGrid>(p => p.AddChildContent("<p>plain</p>"));
        Assert.Empty(module.Invocations);

        Host(p => p.Add(x => x.Editable, true));
        module.VerifyInvoke("attachGrid");

        await DisposeComponentsAsync();
        module.VerifyInvoke("detachGrid");
    }
}
