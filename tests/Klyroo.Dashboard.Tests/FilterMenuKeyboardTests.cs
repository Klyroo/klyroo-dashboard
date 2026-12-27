using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The option menu of a filter is a Klyroo.UI popover: the browser closes it on Escape and a click outside, moves focus into it and
// back to the pill, and links the pill to it (aria-haspopup, aria-controls). The arrow keys move between the options.
public sealed class FilterMenuKeyboardTests : BunitContext
{
    private readonly DashboardController _controller = new("sales");
    private readonly DashboardFilterControl _region;
    private readonly DashboardFilterControl _plan;

    public FilterMenuKeyboardTests()
    {
        Services.AddKlyrooDashboard();
        _region = _controller.AddFilter(new DashboardFilterControl("region", "Region", searchable: true)
        {
            Items =
            [
                new DashboardOption("emea", "EMEA"),
                new DashboardOption("apac", "APAC", Disabled: true),
                new DashboardOption("amer", "AMER"),
            ],
        });
        _plan = _controller.AddFilter(new DashboardFilterControl("plan", "Plan") { Items = [new DashboardOption("pro", "Pro")] });
    }

    [Fact]
    public void The_menu_is_a_popover_labelled_by_the_filter_and_announced_by_the_pill()
    {
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));

        var popover = Popover(cut, "region");
        Assert.Equal("kly-popover", popover.LocalName);
        var content = popover.QuerySelector("[data-slot=content]")!;
        Assert.Equal("dialog", content.GetAttribute("role"));
        Assert.Equal("Region", content.GetAttribute("aria-label"));
        Assert.NotNull(content.QuerySelector("[data-slot=dashboard-filter-menu] [role=listbox]"));

        var pill = popover.QuerySelector("[data-slot=dashboard-filter-pill]")!;
        Assert.Equal("dialog", pill.GetAttribute("aria-haspopup"));
        Assert.Equal("false", pill.GetAttribute("aria-expanded"));
    }

    [Fact]
    public void The_browser_opens_and_closes_the_menu_and_opening_one_closes_the_others()
    {
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));

        Popover(cut, "region").TriggerEvent("onklytoggle", new KlyToggleEventArgs { Open = true, Sequence = 1 });
        Assert.True(_region.Open);
        Assert.Equal("true", Popover(cut, "region").QuerySelector("[data-slot=dashboard-filter-pill]")!.GetAttribute("aria-expanded"));

        Popover(cut, "plan").TriggerEvent("onklytoggle", new KlyToggleEventArgs { Open = true, Sequence = 1 });
        Assert.True(_plan.Open);
        Assert.False(_region.Open);

        // Escape or a click outside: the browser closes the popover and reports it.
        Popover(cut, "plan").TriggerEvent("onklytoggle", new KlyToggleEventArgs { Open = false, Sequence = 2 });
        Assert.False(_plan.Open);
    }

    [Fact]
    public void The_arrow_keys_move_between_the_enabled_options()
    {
        var cut = RenderPage();
        var listbox = Popover(cut, "region").QuerySelector("[role=listbox]")!;

        listbox.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        AssertFocused(cut, "emea");

        // APAC is disabled: Down skips it.
        Popover(cut, "region").QuerySelector("[role=listbox]")!.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        AssertFocused(cut, "amer");

        // Down on the last option wraps to the first; Up on the first wraps to the last.
        Popover(cut, "region").QuerySelector("[role=listbox]")!.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        AssertFocused(cut, "emea");
        Popover(cut, "region").QuerySelector("[role=listbox]")!.KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });
        AssertFocused(cut, "amer");

        Popover(cut, "region").QuerySelector("[role=listbox]")!.KeyDown(new KeyboardEventArgs { Key = "Home" });
        AssertFocused(cut, "emea");
        Popover(cut, "region").QuerySelector("[role=listbox]")!.KeyDown(new KeyboardEventArgs { Key = "End" });
        AssertFocused(cut, "amer");
    }

    [Fact]
    public void Down_in_the_search_box_goes_to_the_first_option_shown()
    {
        var cut = RenderPage();

        Popover(cut, "region").QuerySelector("[data-slot=dashboard-filter-search]")!.Input("am");
        Popover(cut, "region").QuerySelector("[data-slot=dashboard-filter-search]")!.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        AssertFocused(cut, "amer");
    }

    [Fact]
    public void Focus_follows_the_option_the_user_moved_to_with_the_mouse_or_Tab()
    {
        var cut = RenderPage();

        Option(cut, "amer").Focus();
        Popover(cut, "region").QuerySelector("[role=listbox]")!.KeyDown(new KeyboardEventArgs { Key = "ArrowUp" });

        AssertFocused(cut, "emea");
    }

    private List<string> _references = [];

    // The markup shows the id of an element reference only in the render that created the element, so the ids of the option
    // buttons are read right after the first render, before any event renders the page again. Blazor keeps the buttons when
    // the list changes and updates their content, so a button is known by its position.
    private IRenderedComponent<KlyDashboardPage> RenderPage()
    {
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));
        _references = cut.FindAll("[data-key=region] [data-slot=dashboard-filter-option]")
            .Select(o => o.GetAttribute("blazor:elementReference")!)
            .ToList();
        Assert.Equal(3, _references.Count);
        Assert.All(_references, id => Assert.False(string.IsNullOrEmpty(id)));
        return cut;
    }

    private void AssertFocused(IRenderedComponent<KlyDashboardPage> cut, string value)
    {
        var last = JSInterop.Invocations.Last(i => i.Identifier == "Blazor._internal.domWrapper.focus");
        var reference = Assert.IsType<ElementReference>(last.Arguments[0]);
        var position = _references.IndexOf(reference.Id);
        var options = cut.FindAll("[data-key=region] [data-slot=dashboard-filter-option]");
        Assert.InRange(position, 0, options.Count - 1);
        Assert.Equal(value, options[position].GetAttribute("data-value"));
    }

    private static AngleSharp.Dom.IElement Popover(IRenderedComponent<KlyDashboardPage> cut, string key) =>
        cut.Find($"[data-slot=dashboard-filter][data-key={key}] [data-slot=dashboard-filter-popover]");

    private static AngleSharp.Dom.IElement Option(IRenderedComponent<KlyDashboardPage> cut, string value) =>
        cut.Find($"[data-key=region] [data-slot=dashboard-filter-option][data-value={value}]");
}
