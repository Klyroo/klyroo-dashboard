# DashboardLayout

A layout the user arranges: KlyDashboardGrid with a Layout, LayoutChanged and Editable places each block, wrapped in a KlyDashboardGridItem, on cells of the grid, and lets the user move and resize it with a pointer, the keyboard or step buttons.

## Examples

### Move and resize the blocks

Each KlyDashboardGridItem has an Id, a Label for its handle and the announcements, and the W and H it takes when the layout does not name it yet; MinW, MinH, MaxW and MaxH bound the resize and Static holds a block in place. With Editable, a block moves by dragging its handle and resizes by its corner, and the blocks in the way move aside while every block floats up. From the keyboard, Tab to the handle (Move Revenue, described by the instructions), Enter or Space picks the block up, the arrow keys move it a cell, Shift and the arrow keys resize it, Enter drops it and Escape puts it back; the step buttons do the same with single taps. Every step is said in a live region. LayoutChanged, bound here with @bind-Layout, is raised once per drop with the whole layout, which ToJson writes and FromJson reads back. The blocks come in the page in the order of the layout, by row then column, so the reading and Tab order follow the screen. Below 640 pixels of grid the layout shows one column, without handles. A static render shows the layout and nothing moves.

```razor demo="DashboardLayoutExample"
@* Each block sits in a KlyDashboardGridItem with an Id, and the grid binds a DashboardLayout. Turn on Arrange the blocks: drag a handle to move a block and its corner to
   resize it, or Tab to a handle, press Enter, then the arrow keys move the block, Shift and the arrow keys resize it, Enter drops it and Escape puts it back. Picking a block
   up also shows a button per step. Every step is announced, and LayoutChanged is raised once per drop with the layout to save (its JSON is under the grid). The blocks come
   in the page in the order of the layout, so Tab follows the screen. The shop status is Static: it stays at the top and the others flow under it. *@
<div class="flex w-full flex-col gap-3" data-testid="dashboard-layout">
    <div class="flex flex-wrap items-center gap-4">
        <KlySwitch @bind-Value="_editing" Label="Arrange the blocks" data-testid="dashboard-layout-edit" />
        <KlyButton Size="KlySize.Sm" Variant="KlyButtonVariant.Outline" Color="KlyColor.Neutral" OnClick="Reset" data-testid="dashboard-layout-reset">Reset the layout</KlyButton>
    </div>
    <KlyDashboardGrid @bind-Layout="_layout" @bind-Layout:after="Saved" Editable="_editing">
        <KlyDashboardGridItem Id="status" Label="Shop status" W="12" H="2" Static="true">
            <KlyDashboardDetails Title="Shop status" Items="_status" />
        </KlyDashboardGridItem>
        <KlyDashboardGridItem Id="revenue" Label="Revenue" W="4" H="2" MinW="3">
            <KlyDashboardStat Label="Revenue" Value="48500" Compare="42000" Format="DashboardFormatPreset.Compact" />
        </KlyDashboardGridItem>
        <KlyDashboardGridItem Id="orders" Label="Orders" W="4" H="2" MinW="3">
            <KlyDashboardStat Label="Orders" Value="1284" Compare="1190" Format="DashboardFormatPreset.Integer" />
        </KlyDashboardGridItem>
        <KlyDashboardGridItem Id="churn" Label="Churn" W="4" H="2" MinW="3">
            <KlyDashboardStat Label="Churn" Value="0.032" Compare="0.030" Format="DashboardFormatPreset.Ratio" CompareMode="DashboardCompareMode.Difference" InvertDelta="true" />
        </KlyDashboardGridItem>
        <KlyDashboardGridItem Id="trend" Label="Monthly revenue" W="8" H="4" MinW="4" MinH="3">
            <KlyDashboardChart Title="Monthly revenue" Categories="_months" Series="_series" Format="DashboardFormatPreset.Compact" Height="180" />
        </KlyDashboardGridItem>
        <KlyDashboardGridItem Id="products" Label="Top products" W="4" H="4" MinH="3">
            <KlyDashboardList Title="Top products" Items="_products" Format="DashboardFormatPreset.Compact" />
        </KlyDashboardGridItem>
    </KlyDashboardGrid>
    <p class="m-0 text-sm text-(--klyroo-text-muted)" data-testid="dashboard-layout-saves">Layouts saved: @_saves</p>
    <pre class="m-0 overflow-x-auto rounded-md bg-(--klyroo-bg-muted) p-3 text-xs" data-testid="dashboard-layout-json"><code>@(_layout.Items.Count > 0 ? _layout.ToJson() : "Not arranged yet: each block takes its W and H at the first place where it fits.")</code></pre>
</div>

@code {
    // An empty layout places every block at the first place where its W and H fit, in the order of the page; a saved one would come from DashboardLayout.FromJson.
    private DashboardLayout _layout = new([]);
    private bool _editing;
    private int _saves;

    // Save the layout of the user here, with _layout.ToJson(), and read it back with DashboardLayout.FromJson.
    private void Saved() => _saves++;

    private void Reset() => _layout = new([]);

    private static readonly IReadOnlyList<string> _months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];

    private static readonly IReadOnlyList<DashboardChartSeries> _series = [new("revenue", "Revenue", [31_200, 34_800, 33_100, 39_400, 42_000, 48_500])];

    private static readonly IReadOnlyList<DashboardListItem> _products =
    [
        new("Ethiopia Yirgacheffe", Value: 18_400, Percent: 34, LeadingText: "1"),
        new("Colombia Huila", Value: 15_900, Percent: 29, LeadingText: "2"),
        new("Brazil Cerrado", Value: 9_300, Percent: 17, LeadingText: "3"),
    ];

    private static readonly IReadOnlyList<DashboardDetailsItem> _status =
    [
        new("orders", "Open orders", "37"),
        new("shipping", "Next pickup", "Today, 4 pm"),
    ];
}
```

## API

### `KlyDashboardGridItem`

A block of a KlyDashboardGrid with a Layout : it takes the cells the layout gives its Id , comes in the page in the order of the layout, and, in an editable grid, carries the handle that moves and resizes it. In a grid without a layout it renders its block as it is.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `H` | `int` | `3` | The height in rows of a block the layout does not name yet. Defaults to 3. |
| `Id` (required) | `string` | `""` | The identifier of the block in the Layout of the enclosing KlyDashboardGrid . Required, and unique in the grid. |
| `Label` | `string` |  | The name of the block in the accessible name of its handle and in the announcements ( Move Revenue ). Defaults to Id ; give the title of the block. |
| `MaxH` | `int?` |  | The highest the user can make the block, in rows. null (the default) has no limit. |
| `MaxW` | `int?` |  | The widest the user can make the block, in columns. null (the default) is the whole grid. |
| `MinH` | `int` | `1` | The lowest the user can make the block, in rows. Defaults to 1. |
| `MinW` | `int` | `1` | The narrowest the user can make the block, in columns. Defaults to 1. |
| `Static` | `bool` | `false` | A block the user cannot move or resize, and that the others flow around. Defaults to false . |
| `W` | `int` | `4` | The width in columns of a block the layout does not name yet. Defaults to 4. |

#### Slots

| Name | Type | Description |
| :--- | :--- | :--- |
| `ChildContent` | `RenderFragment` | The block, usually one of the Klyroo.Dashboard blocks; it fills the cells of the item (its Span is ignored). |
