# DashboardStats

Blocks for numbers: one metric with a change and a goal (KlyDashboardStat), several metrics in a block (KlyDashboardStats) and a value inside a range (KlyDashboardGauge). Values are formatted with a DashboardFormatPreset.

## Examples

### One metric

Given Compare, the stat computes the delta and the caption: +15.5% for 48,500 against 42,000. With CompareMode Difference a ratio such as 0.032 against 0.030 shows +0.2 pts, and InvertDelta turns a rise green or red the other way round, as for churn. Goal adds a progress bar and a percentage, Trend a sparkline of at least two points, Status a pill (a semantic color name such as success or warning) and TextValue replaces the number for a value that is not one. A Delta you pass takes precedence over Compare.

```razor demo="DashboardStatExample"
<KlyDashboardGrid>
    <KlyDashboardStat Label="Revenue" Span="6" Value="48500" Compare="42000" Format="DashboardFormatPreset.Compact" />
    <KlyDashboardStat Label="Churn" Span="6" Value="0.032" Compare="0.030" Format="DashboardFormatPreset.Ratio"
                      CompareMode="DashboardCompareMode.Difference" InvertDelta="true" Caption="vs 3.0% last month" />
    <KlyDashboardStat Label="Orders" Span="6" Value="870" Goal="1200" Format="DashboardFormatPreset.Integer"
                      Trend="_orders" Status="@(new("On track", "success"))" />
    <KlyDashboardStat Label="API status" Span="6" TextValue="Operational" Caption="Checked a minute ago"
                      Status="@(new("Degraded in APAC", "warning"))" />
</KlyDashboardGrid>

@code {
    private static readonly IReadOnlyList<double> _orders = [610, 640, 590, 700, 760, 820, 870];
}
```

### Several metrics

Each DashboardStatsItem has its own Format, Delta, InvertDelta, Caption, Progress (a bar from 0 to 100) and Status. The metrics sit in a grid of up to four columns, plain by default, or each in a bordered tile with Variant Tiles. A null Value shows a dash.

```razor demo="DashboardStatsExample"
<KlyDashboardGrid>
    <KlyDashboardStats Title="This month" Subtitle="Plain: metrics side by side with no frame" Items="_items" />
    <KlyDashboardStats Title="This month" Subtitle="Tiles: each metric in a bordered tile" Items="_items" Variant="DashboardStatsVariant.Tiles" />
</KlyDashboardGrid>

@code {
    private static readonly IReadOnlyList<DashboardStatsItem> _items =
    [
        new("revenue", "Revenue", 48_500, DashboardFormatPreset.Compact, Delta: 15.5, Caption: "vs last month"),
        new("orders", "Orders", 870, DashboardFormatPreset.Integer, Progress: 72, Caption: "Goal 1,200"),
        new("churn", "Churn", 3.2, DashboardFormatPreset.Percent, Delta: 0.4, InvertDelta: true),
        new("sla", "SLA", 99.2, DashboardFormatPreset.Percent, Status: new DashboardStatus("At risk", "warning")),
    ];
}
```

### Gauge

The ring shows the value in the middle and the target as text under the gauge. The bar variant shows a meter with the value above it, the minimum and the maximum under it and a marker at the target. Min defaults to 0 and Max to 100.

```razor demo="DashboardGaugeExample"
<KlyDashboardGrid>
    <KlyDashboardGauge Title="CPU" Subtitle="Ring, the default" Span="6" Value="72" Target="80"
                       Format="DashboardFormatPreset.Percent" Caption="of capacity" />
    <KlyDashboardGauge Title="Storage" Subtitle="Bar, with a marker at the target" Span="6" Variant="DashboardGaugeVariant.Bar"
                       Value="340" Min="0" Max="500" Target="400" Format="DashboardFormatPreset.Integer" Caption="GB used" />
</KlyDashboardGrid>
```

### RenderKey and compact numbers

Both stats show the same value. Render the page again only re-renders the stat without a key, so its caption counts the renders while the stat with a key keeps the caption of its last render. New data changes the value and the key, and both render. Compact follows the culture of the page: 12.5K in English, 12,5 k with a no-break space in French.

```razor demo="DashboardRenderKeyExample"
<div class="flex w-full flex-col gap-3" data-testid="dashboard-render-key">
    <div class="flex flex-wrap gap-2">
        <KlyButton Size="KlySize.Sm" Variant="KlyButtonVariant.Outline" Color="KlyColor.Neutral" OnClick="RenderAgain" data-testid="dashboard-render-key-render">Render the page again</KlyButton>
        <KlyButton Size="KlySize.Sm" OnClick="NewData" data-testid="dashboard-render-key-data">New data</KlyButton>
    </div>
    <KlyDashboardGrid>
        @* Same parameters, one with a key: a render of the page reaches the second card only. *@
        <KlyDashboardStat Label="Orders, with a key" Span="6" Value="_orders" Format="DashboardFormatPreset.Compact" RenderKey="_version" Caption="@Caption" />
        <KlyDashboardStat Label="Orders, without a key" Span="6" Value="_orders" Format="DashboardFormatPreset.Compact" Caption="@Caption" />
    </KlyDashboardGrid>
</div>

@code {
    private double _orders = 12_500;
    private int _version = 1;
    private int _renders = 1;

    private string Caption => $"Page render {_renders}";

    // Nothing in the data changed: the keyed stat is skipped and keeps the caption of its last render.
    private void RenderAgain() => _renders++;

    // The data changed, and so did the key: both stats render.
    private void NewData()
    {
        _orders += 1_000;
        _version++;
        _renders++;
    }
}
```

## API

### `KlyDashboardStat`

A single metric with an optional delta, sparkline, goal bar and status pill.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Caption` | `string` |  | A line of text under the value. Replaces the default vs ... previous period caption. |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Compare` | `Double?` |  | The previous value. When Delta is not set, the delta is computed from it, and the default caption names it. |
| `CompareMode` | `DashboardCompareMode` | `DashboardCompareMode.Change` | Change (the default) computes the percent change from Compare and shows nothing when Compare is zero. Difference uses the raw difference, multiplied by 100 for the Ratio format. Values: `Change`, `Difference`. |
| `Currency` | `string` |  | The ISO 4217 code of the currency ( EUR , USD ) when Format is Currency . The currency of the page culture when null . |
| `Delta` | `Double?` |  | The change to display, in percent. It takes precedence over Compare . |
| `DeltaFormat` | `DashboardFormatPreset?` |  | How the delta is formatted. Defaults to Delta , or to Points or Signed when CompareMode is Difference . Values: `Number`, `Integer`, `Decimal`, `Compact`, `Percent`, `Ratio`, `Delta`, `Points`, `Signed`, `Currency`. |
| `Format` | `DashboardFormatPreset` | `DashboardFormatPreset.Number` | How Value , Compare and Goal are formatted. Values: `Number`, `Integer`, `Decimal`, `Compact`, `Percent`, `Ratio`, `Delta`, `Points`, `Signed`, `Currency`. |
| `Formatter` | `Func<Double, string>` |  | Writes the values instead of Format , as a chart's valueFormatter does, v => v.ToString("0.00 kg") . It is not called for a missing, NaN or infinite value, which shows the placeholder. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Goal` | `Double?` |  | A target that adds a progress bar and a percentage. It must be greater than 0, and the bar is shown only while Value is a finite number. |
| `InvertDelta` | `bool` | `false` | When set, a negative delta is shown as good news (for churn, cost or latency). |
| `Label` | `string` |  | The name of the metric, shown as the card title. Required. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `4` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 4. |
| `Status` | `DashboardStatus` |  | A status pill in the header. |
| `TextValue` | `string` |  | Text shown instead of the formatted Value , for values that are not numbers. |
| `Trend` | `IReadOnlyList<Double>` |  | Points of a sparkline. It needs at least two values. A NaN or infinite value is a gap in the line. Screen readers read its first, last and highest values ( Trend ), written like Value . |
| `Value` | `Double?` |  | The value, formatted with Format . |

### `KlyDashboardStats`

Several metrics side by side, each with an optional delta, progress bar and status pill.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Items` | `IReadOnlyList<DashboardStatsItem>` |  | The metrics, laid out in a grid of up to four columns. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `12` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 12. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `Title` | `string` |  | The heading of the block. |
| `Variant` | `DashboardStatsVariant` | `DashboardStatsVariant.Plain` | Plain (the default) or Tiles , which puts each metric in a bordered tile. Values: `Plain`, `Tiles`. |

### `KlyDashboardGauge`

A gauge that shows a value between a minimum and a maximum, as a ring or a horizontal bar.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Caption` | `string` |  | A line of text under the value inside the ring, or next to the value in the bar variant. |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Currency` | `string` |  | The ISO 4217 code of the currency ( EUR , USD ) when Format is Currency . The currency of the page culture when null . |
| `Format` | `DashboardFormatPreset` | `DashboardFormatPreset.Number` | How the value and the target are formatted. Values: `Number`, `Integer`, `Decimal`, `Compact`, `Percent`, `Ratio`, `Delta`, `Points`, `Signed`, `Currency`. |
| `Formatter` | `Func<Double, string>` |  | Writes the values instead of Format , as a chart's valueFormatter does, v => v.ToString("0.00 kg") . It is not called for a missing, NaN or infinite value, which shows the placeholder. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Max` | `Double` | `100` | The value at which the gauge is full. Defaults to 100. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `Min` | `Double` | `0` | The value at which the gauge is empty. Defaults to 0. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `4` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 4. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `Target` | `Double?` |  | A target shown as text under the gauge, and as a notch across the ring or a marker on the bar, at its place between Min and Max . A target outside that range is marked at the nearest end. |
| `Title` | `string` |  | The heading of the block. |
| `Value` | `Double?` |  | The current value. |
| `Variant` | `DashboardGaugeVariant` | `DashboardGaugeVariant.Ring` | Ring (the default) draws a circular gauge with the value in the middle and a notch at Target . Bar draws a horizontal meter with the value above it, the minimum and maximum under it and a marker at Target . The variant drawn is exposed as data-variant . Values: `Ring`, `Bar`. |
