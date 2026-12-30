# DashboardCharts

A chart of series by category (KlyDashboardChart: bars, lines, areas or a donut), any chart of Klyroo.Charts (KlyDashboardPlot) and a list of horizontal bars (KlyDashboardBars) with a funnel variant. The charts are drawn as SVG, without a JavaScript charting library.

## Examples

### Chart with a comparison series

A series with IsComparison is drawn muted (dashed as a line) and is left out of the totals and of a donut. Totals Sum or Average adds a totals row. OnSelect receives a DashboardChartSelection (the category, the key of the series and the value) when the user picks a bar or a point: a click, or Enter or Space on the one the arrow keys are on.

```razor demo="DashboardChartExample"
<div class="flex w-full flex-col gap-3">
    <KlyDashboardGrid>
        <KlyDashboardChart Title="Revenue by month" Subtitle="Click a bar" Span="12" Categories="_months" Series="_series"
                           Format="DashboardFormatPreset.Compact" Totals="DashboardChartTotals.Sum" OnSelect="Pick" />
    </KlyDashboardGrid>
    <p class="m-0 text-sm text-(--klyroo-text-muted)">@(_picked ?? "Nothing selected yet.")</p>
</div>

@code {
    private static readonly IReadOnlyList<string> _months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];

    // The comparison series is drawn muted and is left out of the totals.
    private static readonly IReadOnlyList<DashboardChartSeries> _series =
    [
        new("rev26", "2026", [31_200, 34_800, 33_100, 39_400, 42_000, 48_500]),
        new("rev25", "2025", [28_900, 30_100, 31_800, 33_000, 36_200, 40_100], IsComparison: true),
    ];

    private string? _picked;

    private void Pick(DashboardChartSelection point) =>
        _picked = $"{point.Category}, series {point.Series}: {point.Value:N0}";
}
```

### Chart types

Type is Bar (the default), Line, Area or Donut. Stacked stacks the series of a bar or area chart, Horizontal draws the bars of a bar chart along the horizontal axis, and ShowLegend and Height change the legend and the drawing. A donut draws the first series that is not a comparison, one slice per category, with the total in the middle.

```razor demo="DashboardChartTypesExample"
<KlyDashboardGrid>
    <KlyDashboardChart Title="Line" Span="6" Height="180" Type="DashboardChartType.Line" Categories="_months" Series="_traffic"
                       Format="DashboardFormatPreset.Compact" />
    <KlyDashboardChart Title="Stacked area" Span="6" Height="180" Type="DashboardChartType.Area" Stacked="true" Categories="_months" Series="_traffic"
                       Format="DashboardFormatPreset.Compact" />
    <KlyDashboardChart Title="Donut" Subtitle="The first series, one slice per category" Span="6" Height="180" Type="DashboardChartType.Donut"
                       Categories="_channels" Series="_shares" Format="DashboardFormatPreset.Compact" />
    <KlyDashboardChart Title="Horizontal bars" Span="6" Height="180" Horizontal="true" ShowLegend="false"
                       Categories="_channels" Series="_shares" Format="DashboardFormatPreset.Compact" />
</KlyDashboardGrid>

@code {
    private static readonly IReadOnlyList<string> _months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];
    private static readonly IReadOnlyList<string> _channels = ["Search", "Direct", "Social", "Email"];

    private static readonly IReadOnlyList<DashboardChartSeries> _traffic =
    [
        new("web", "Web", [12_000, 13_400, 14_100, 15_800, 16_900, 18_300]),
        new("mobile", "Mobile", [8_100, 9_000, 9_800, 11_200, 12_700, 14_500]),
    ];

    private static readonly IReadOnlyList<DashboardChartSeries> _shares =
    [
        new("visits", "Visits", [21_000, 14_300, 12_900, 6_400]),
    ];
}
```

### Values over time, with a target and a release

Times gives each category its date, so the line, bars or areas are placed in time with ticks on whole days, weeks or months in the patterns of the culture, and the three missing days leave a gap of their width; TimeGap breaks the line between two days farther apart than it. Categories become optional: each point is then named by its date. References draws lines and bands on the value axis (a target, a normal range) and IndexReferences on the time axis (a release, a sale weekend as a band, with Time and ToTime); the value axis stretches to include them and the chart names them for a screen reader. The table view and Download CSV write the days in ISO 8601.

```razor demo="DashboardChartTimeExample"
@* The response time of a checkout, one value per day at its date (Times): the days without data (March 12 to 14) leave a gap of their width, and TimeGap breaks the
   line there. References draws the target as a dashed line and the normal range as a band; IndexReferences marks the day of a release and a sale weekend as a band.
   The value axis stretches to the target, and the table view and Download CSV write each day in ISO 8601. *@
<div class="w-full" data-testid="dashboard-chart-time">
    <KlyDashboardGrid>
        <KlyDashboardChart Title="Checkout response time" Subtitle="Median per day, in ms" Span="12" Type="DashboardChartType.Line"
                           Times="_days" TimeGap="TimeSpan.FromDays(2)" Series="_series" References="_targets" IndexReferences="_events"
                           YLabel="Milliseconds" Menu="true" />
    </KlyDashboardGrid>
</div>

@code {
    private static readonly DateTime First = new(2026, 3, 1);

    // 21 days of March, without the 12th to the 14th: the collector was down.
    private static readonly int[] Days = [.. Enumerable.Range(0, 21).Where(d => d is < 11 or > 13)];

    private static readonly IReadOnlyList<DateTime> _days = [.. Days.Select(d => First.AddDays(d))];

    private static readonly IReadOnlyList<DashboardChartSeries> _series =
        [new("median", "Median", [.. Days.Select(d => Math.Round(140 + 30 * Math.Sin(d / 3.0) + (d is 6 or 7 ? 120 : 0)))])];

    private static readonly IReadOnlyList<DashboardChartReference> _targets =
    [
        new(300, "Target") { Color = "error" },
        new(100, "Normal") { To = 200, Color = "success" },
    ];

    private static readonly IReadOnlyList<DashboardChartIndexReference> _events =
    [
        new() { Time = First.AddDays(6), Label = "Release" },
        new() { Time = First.AddDays(17), ToTime = First.AddDays(18), Label = "Sale weekend" },
    ];
}
```

### Scatter and bubbles

Type Scatter draws one dot per value: XValues places it across (a number, here the price; Times would place it at a date), the series gives its height, and Sizes on the series turns the dots into bubbles whose area grows with the size. XLabel and YLabel title the axes. The tooltip, the arrow keys and OnSelect work as on the other charts, and the table view and the CSV add an x column and a Size of column. Above MaxPoints a scatter chart draws an even sample plus the extremes of each measure.

```razor demo="DashboardChartScatterExample"
@* One dot per coffee (Type Scatter): its price across (XValues), the bags sold up, and its stock as the size of a bubble (Sizes on the series). The dots are named by
   Categories in the tooltip, the table view and OnSelect; the table view and the CSV add an x column and a Size of column. Above MaxPoints a scatter chart draws an
   even sample plus the extremes of each measure. *@
<div class="w-full" data-testid="dashboard-chart-scatter">
    <KlyDashboardGrid>
        <KlyDashboardChart Title="Price and sales" Subtitle="Bubble size: bags in stock" Span="12" Type="DashboardChartType.Scatter"
                           Categories="_names" XValues="_prices" XLabel="Price per bag" YLabel="Bags sold" Series="_series" MaxPoints="1000" Menu="true" />
    </KlyDashboardGrid>
</div>

@code {
    private sealed record Coffee(string Name, double Price, double Sold, double Stock);

    private static readonly Coffee[] Coffees =
    [
        new("Ethiopia Yirgacheffe", 12.5, 410, 140),
        new("Colombia Huila", 10.9, 520, 86),
        new("Kenya Nyeri", 14.2, 190, 30),
        new("Brazil Cerrado", 8.4, 760, 220),
        new("Guatemala Antigua", 11.8, 330, 12),
        new("Sumatra Mandheling", 11.4, 280, 64),
        new("Costa Rica Tarrazú", 13.1, 240, 48),
    ];

    private static readonly IReadOnlyList<string> _names = [.. Coffees.Select(c => c.Name)];
    private static readonly IReadOnlyList<double> _prices = [.. Coffees.Select(c => c.Price)];
    private static readonly IReadOnlyList<DashboardChartSeries> _series =
        [new("sold", "Bags sold", [.. Coffees.Select(c => c.Sold)]) { Sizes = [.. Coffees.Select(c => c.Stock)] }];
}
```

### Any chart of Klyroo.Charts

KlyDashboardPlot takes a ChartDefinition of Klyroo.Charts, here a heatmap, and gives it the frame of a block: the states of its Source, View as table, Download CSV and Expand. The table and the CSV hold the values behind the chart, not the texts of the axes. OnSelect receives a ChartSelection, whose Row&lt;T>() is the row of your own data. Build the definition when the data changes, not in the markup.

```razor demo="DashboardPlotExample"
@* A chart that KlyDashboardChart does not draw: a heatmap of Klyroo.Charts (Mark.Cell) in the frame of a block, with its table view, its CSV and its selection.
   The definition is built once, outside the markup: a render of the page for another reason does not lay the chart out again. *@
<div class="w-full" data-testid="dashboard-plot">
    <KlyDashboardGrid>
        <KlyDashboardPlot Title="Orders by hour" Subtitle="Last week" Span="12" Definition="_heatmap" Menu="true" OnSelect="Pick" />
    </KlyDashboardGrid>
    <p class="mt-3 text-sm text-(--klyroo-text-muted)" data-testid="dashboard-plot-picked">@_picked</p>
</div>

@code {
    private sealed record Slot(string Day, string Hour, int Orders);

    private static readonly string[] Days = ["Mon", "Tue", "Wed", "Thu", "Fri"];
    private static readonly string[] Hours = ["08:00", "10:00", "12:00", "14:00", "16:00", "18:00"];
    private static readonly int[][] Orders =
    [
        [12, 31, 46, 38, 27, 9],
        [15, 34, 52, 41, 30, 14],
        [11, 29, 49, 44, 33, 12],
        [18, 37, 58, 47, 39, 21],
        [21, 42, 63, 51, 28, 7],
    ];

    private static readonly ChartDefinition _heatmap = new()
    {
        Marks = [Mark.Cell(Days.SelectMany((day, d) => Hours.Select((hour, h) => new Slot(day, hour, Orders[d][h]))), s => s.Hour, s => s.Day, s => s.Orders)],
        X = new() { Label = "Hour" },
        Color = new() { Label = "Orders" },
    };

    private string _picked = "Pick a cell.";

    private void Pick(ChartSelection selection)
    {
        if (selection.Row<Slot>() is { } slot) _picked = $"{slot.Day} at {slot.Hour}: {slot.Orders} orders";
    }
}
```

### Bars, top N and funnel

A bar can carry a Tag, a Meta text that replaces its formatted value and Selected. With OnSelect every bar is a button (aria-pressed follows Selected), but the block does not keep the selection: the page rebuilds the items. Limit keeps the first bars, Emphasis First colors only the first, and the scale always includes zero. The funnel variant scales every bar to the first one and shows its share of the previous step.

```razor demo="DashboardBarsExample"
<div class="flex w-full flex-col gap-3">
    <KlyDashboardGrid>
        <KlyDashboardBars Title="Revenue by region" Subtitle="Pick a bar" Span="6" Items="Regions()" Format="DashboardFormatPreset.Compact" OnSelect="Pick" />
        <KlyDashboardBars Title="Top 3" Subtitle="Emphasis on the first bar, Limit 3" Span="6" Items="_regions" Limit="3"
                          Emphasis="DashboardBarsEmphasis.First" Format="DashboardFormatPreset.Compact" />
        <KlyDashboardBars Title="Signup funnel" Span="12" Items="_funnel" Variant="DashboardBarsVariant.Funnel" Format="DashboardFormatPreset.Integer" />
    </KlyDashboardGrid>
    <p class="m-0 text-sm text-(--klyroo-text-muted)">Selected region: @(_selected ?? "none")</p>
</div>

@code {
    private static readonly IReadOnlyList<DashboardBarItem> _regions =
    [
        new("EMEA", 42_300, Tag: "eu"), new("Americas", 36_400, Tag: "us"), new("APAC", 19_600, Meta: "19.6K, growing"), new("LATAM", 7_800),
    ];

    private static readonly IReadOnlyList<DashboardBarItem> _funnel =
    [
        new("Visitors", 10_000), new("Signups", 2_400), new("Trials", 900), new("Paid", 310),
    ];

    private string? _selected;

    // Selected only marks the row: the page owns the selection and rebuilds the items.
    private IReadOnlyList<DashboardBarItem> Regions() => [.. _regions.Select(r => r with { Selected = r.Label == _selected })];

    private void Pick(DashboardBarItem bar) => _selected = bar.Label;
}
```

## API

### `KlyDashboardChart`

A chart over categories, times or numbers without a charting dependency: grouped bars, lines, areas, bars with line series over them, a donut of the first series, or a scatter of dots and bubbles, with reference lines and bands, a legend and optional totals.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Categories` | `IReadOnlyList<string>` |  | The labels of the horizontal axis, one per category, or the slices of a donut. With Times or XValues they are optional: they then name the rows in the table view and in the pick of OnSelect , and a row without a label is named by its time or number. |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Currency` | `string` |  | The ISO 4217 code of the currency ( EUR , USD ) when Format is Currency . The currency of the page culture when null . |
| `Format` | `DashboardFormatPreset` | `DashboardFormatPreset.Number` | How the values of labels, tooltips, totals and the table view are formatted. Values: `Number`, `Integer`, `Decimal`, `Compact`, `Percent`, `Ratio`, `Delta`, `Points`, `Signed`, `Currency`. |
| `Formatter` | `Func<Double, string>` |  | Writes the values instead of Format , as a chart's valueFormatter does, v => v.ToString("0.00 kg") . It is not called for a missing, NaN or infinite value, which shows the placeholder. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Height` | `int` | `220` | The height of the drawing in pixels at its natural width of 640. The drawing keeps its proportions and shrinks with the card, so it is shorter in a narrow one. Defaults to 220. |
| `Horizontal` | `bool` | `false` | Draws the bars of a bar chart along the horizontal axis, with the categories on the vertical one. |
| `IndexReferences` | `IReadOnlyList<DashboardChartIndexReference>` |  | Opt-in: lines and bands across the categories (a release date, a weekend), at a Time with Times , an X with XValues , a Category otherwise. The chart names them for a screen reader. The compact drawing and a donut leave them out. |
| `MaxPoints` | `int?` |  | Opt-in: the number of categories drawn at most, about (at least 3; 500 suits most charts). Above it, the bars, lines and areas are drawn for the categories the Largest-Triangle-Three-Buckets algorithm keeps in each series ( Int32) ): the first and the last, the peaks and the troughs, and a gap where a series has one. A series of 10,000 points then draws about 500 instead of 10,000 elements, tooltips and points to pick. View as table, Download CSV and Totals still use every category, and a donut is never sampled. null (the default) draws every category; a chart with fewer categories than the limit is drawn exactly as without it. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `References` | `IReadOnlyList<DashboardChartReference>` |  | Opt-in: lines at a value (a target, a limit) and bands between two values (a normal range) on the value axis, which stretches to include them. The chart names them for a screen reader. The compact drawing and a donut leave them out. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Series` | `IReadOnlyList<DashboardChartSeries>` |  | The data series, all drawn (a donut draws the first one that is not a comparison) and all in the table view. Each series takes the next chart color of Klyroo.UI ( --klyroo-chart-1 to --klyroo-chart-6 , then neutral); comparison series are muted. |
| `ShowLabels` | `bool` | `false` | Shows the formatted value above each bar (below a negative one). Lines, areas and donuts show their values in tooltips. It switches the chart to the compact drawing described at Type . |
| `ShowLegend` | `bool` | `true` | Shows the legend: the series, or the slices with their value for a donut. Defaults to true . |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `8` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 8. |
| `Stacked` | `bool` | `false` | Stacks the series of a bar or area chart instead of drawing them side by side or over one another. Comparison series are stacked too, so leave them out of a stacked chart. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `TimeGap` | `TimeSpan?` |  | With Times , the longest time between two neighboring categories that a line or an area still joins: farther apart, it breaks. null (the default) joins every neighbor. |
| `Times` | `IReadOnlyList<DateTime>` |  | Opt-in: the time of each category, which places the bars, lines, areas or scatter marks at their date and time instead of in even slots, so a missing day leaves a wider gap. The axis gets ticks on whole minutes, hours, days, weeks, months or years labeled in the patterns of the culture ( Mar 2 , Oct 2025 ), and the rows are joined in the order of their times. There is one category per time; Categories may name them, else they are named by their time. The table view and the CSV export write the time in ISO 8601 ( 2026-03-02 , with T09:30:00 when a time has a time of day). The compact drawing described at Type and a donut keep even slots. Takes precedence over XValues . null (the default) keeps the even slots of the categories. |
| `Title` | `string` |  | The heading of the block. |
| `Totals` | `DashboardChartTotals` | `DashboardChartTotals.None` | The totals row: Average shows the average of each series, Sum the sum. Comparison series are left out. None , the default, shows nothing. Values: `None`, `Sum`, `Average`. |
| `Type` | `DashboardChartType` | `DashboardChartType.Bar` | The chart type: Bar (the default) draws one bar per series in each category, side by side; Line draws every series as a line; Area draws every series as a line with the area under it filled; Donut draws the first series that is not a comparison as a ring of slices, one per category, with the total in the middle; Scatter draws one mark per value, placed by the XValues or Times of its category across and its value up (bubbles for a series with Sizes ). The drawing is KlyChart of Klyroo.UI: value and category axes, gridlines, a tooltip that follows the pointer and the arrow keys, a bar or a line that starts at zero (a zero value has no bar, a negative value goes below the axis), and a data table for screen readers. In a bar chart, a series whose Type is Line is drawn as a line over the bars, but KlyChart cannot mix the two, so such a chart (and a chart with ShowLabels ) uses a compact drawing of its own: bars and lines from a zero baseline, without axes or gridlines, and Stacked and Horizontal do not apply. The type also picks the loading skeleton. Values: `Bar`, `Line`, `Area`, `Donut`, `Scatter`. |
| `XLabel` | `string` |  | The title of the horizontal axis, and the header of the time or x column of the table view. The tooltip of a scatter mark names its number with it. |
| `XValues` | `IReadOnlyList<Double>` |  | Opt-in: the number of each category, which places it along the horizontal axis by value on nice ticks: the x of a Scatter chart, or a numeric axis for a line, area or bar chart. A NaN or infinite number leaves its category out of the drawing. The table view and the CSV export get an x column. null (the default) keeps the even slots of the categories. |
| `YLabel` | `string` |  | The title of the value axis. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnSelect` | `EventCallback<DashboardChartSelection>` | Called with the category, the series key and the value when the user picks a data point. In the drawing of KlyChart (every chart except the compact one described at Type ) the bars, points and slices themselves are the choice: a click on one, or Enter or Space on the one the arrow keys are on, with a pointer cursor and the same keyboard hint as KlyChart.OnSelect . A pick is reported for the series it landed on, a comparison series included (its own key and value); from the keyboard, or for a series with no value in that category, it is the first series that is not a comparison and has a value, and a category with nothing to pick is ignored. The compact drawing, which KlyChart cannot draw (a bar chart with a line series, or with ShowLabels ), has no selectable marks, so it shows a group of buttons under the drawing instead, one per category and series (one per slice for a donut, comparison series left out), which works with the keyboard and with a screen reader too. Use it to drill down, for example by setting a filter of the DashboardController . |

### `KlyDashboardPlot`

Any chart of Klyroo.Charts in the frame of a block: a ChartDefinition composed of marks, scales and transforms, with the loading, error and empty states, the table view, the CSV and the dialog of the other blocks. For bars, lines, areas or a donut of series by category, KlyDashboardChart takes less code.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Definition` | `ChartDefinition` |  | The chart: any ChartDefinition of Klyroo.Charts. Keep it in a field and replace it when the data changes: the same instance is not laid out again when the page renders for another reason. The block shows its empty state when it is null , or when its marks have nothing to draw. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Height` | `int` | `220` | The height of the drawing in pixels, without the legend. The drawing takes the width of the card. Defaults to 220, as KlyDashboardChart . |
| `LegendToggle` | `bool` | `true` | Lets the reader hide and show a series from the legend ( true by default). The table view and the CSV keep every series. It needs an interactive render mode. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the data of the chart as a CSV file named after the title, with full precision. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Skeleton` | `DashboardSkeletonKind` | `DashboardSkeletonKind.Bars` | The shape shown while the source loads. Defaults to Bars . Values: `Rows`, `Stat`, `Stats`, `Gauge`, `Details`, `Bars`, `Paired`, `Funnel`, `Stack`, `Table`, `Feed`, `Lines`, `Donut`. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through Definition . Without a source the content renders immediately. |
| `Span` | `int` | `8` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 8. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `Title` | `string` |  | The heading of the block, and the name of the chart for a screen reader. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnSelect` | `EventCallback<ChartSelection>` | Raised by a click, a tap, or Enter or Space on the group the arrow keys are on, with the group and the value under the pointer, whose Datum is your own row. Use it to drill down, for example by setting a filter of the DashboardController . It needs an interactive render mode. |

### `KlyDashboardBars`

Horizontal bars for a ranking, or a funnel with the conversion rate between steps.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Currency` | `string` |  | The ISO 4217 code of the currency ( EUR , USD ) when Format is Currency . The currency of the page culture when null . |
| `Emphasis` | `DashboardBarsEmphasis` | `DashboardBarsEmphasis.All` | All (the default) colors every bar. First colors the first bar and mutes the others. Values: `All`, `First`. |
| `Format` | `DashboardFormatPreset` | `DashboardFormatPreset.Number` | How the values are formatted, unless an item supplies its own Meta text. Values: `Number`, `Integer`, `Decimal`, `Compact`, `Percent`, `Ratio`, `Delta`, `Points`, `Signed`, `Currency`. |
| `Formatter` | `Func<Double, string>` |  | Writes the values instead of Format , as a chart's valueFormatter does, v => v.ToString("0.00 kg") . It is not called for a missing, NaN or infinite value, which shows the placeholder. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Items` | `IReadOnlyList<DashboardBarItem>` |  | The bars, in display order. |
| `Limit` | `int?` |  | The maximum number of bars shown. The table view and the CSV export hold the same bars. |
| `Max` | `Double?` |  | The value that fills a whole bar. Defaults to the largest item. Ignored by the funnel variant. The scale always includes zero: a zero value has no bar and a negative value extends to the left of a zero line. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `6` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 6. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `Title` | `string` |  | The heading of the block. |
| `Variant` | `DashboardBarsVariant` | `DashboardBarsVariant.Bars` | Bars (the default), or Funnel : every bar is scaled to the first one and shows its share of the previous step. Values: `Bars`, `Funnel`. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnSelect` | `EventCallback<DashboardBarItem>` | Called with the bar when the user picks it. Each bar is then a button, so the choice works with the keyboard and with a screen reader, and aria-pressed follows Selected . Use it to drill down, for example by setting a filter of the DashboardController . |
