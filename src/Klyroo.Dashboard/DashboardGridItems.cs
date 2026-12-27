using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace Klyroo.Dashboard;

/// <summary>
/// Renders the blocks of a <see cref="KlyDashboardGrid"/> with a layout. It comes after the items in the render tree of the grid, so it renders once every item has
/// its parameters, in a static render too.
/// </summary>
internal sealed class DashboardGridItems : ComponentBase
{
    /// <summary>The blocks.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Renders the blocks again, when an item changed without the grid rendering.</summary>
    internal void Refresh() => StateHasChanged();

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder) => builder.AddContent(0, ChildContent);
}
