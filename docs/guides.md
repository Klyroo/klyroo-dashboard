# Guides

Task-oriented recipes. They assume the setup from [Getting started](getting-started.md). `SalesService`, `Summary` and `RegionSales` stand for your own data access and records.

- [Load data in two stages](#load-data-in-two-stages)
- [Reload when a filter changes](#reload-when-a-filter-changes)
- [Filter by text, number or date](#filter-by-text-number-or-date)
- [Search a long list of options](#search-a-long-list-of-options)
- [Load a block only when its tab opens](#load-a-block-only-when-its-tab-opens)
- [Handle failures and skip queries that cannot run](#handle-failures-and-skip-queries-that-cannot-run)
- [Compare with the previous period](#compare-with-the-previous-period)
- [Show a sortable table](#show-a-sortable-table)
- [Draw a chart of thousands of points](#draw-a-chart-of-thousands-of-points)
- [Plot values over time](#plot-values-over-time)
- [Show the relation between two measures](#show-the-relation-between-two-measures)
- [Mark a target, a range or a date on a chart](#mark-a-target-a-range-or-a-date-on-a-chart)
- [Show a value against its target](#show-a-value-against-its-target)
- [Show any chart of Klyroo.Charts](#show-any-chart-of-klyroocharts)
- [Zoom in a chart and filter by a selection](#zoom-in-a-chart-and-filter-by-a-selection)
- [Let users arrange the blocks](#let-users-arrange-the-blocks)
- [Export a block to CSV](#export-a-block-to-csv)
- [Refresh on a timer](#refresh-on-a-timer)
- [Show data that changes on its own](#show-data-that-changes-on-its-own)
- [Render only the blocks whose data changed](#render-only-the-blocks-whose-data-changed)
- [Hand the prerendered data to the interactive render](#hand-the-prerendered-data-to-the-interactive-render)
- [Keep the filters in the URL](#keep-the-filters-in-the-url)
- [Drill down from a block](#drill-down-from-a-block)
- [Translate or change the built-in texts](#translate-or-change-the-built-in-texts)
- [Test a dashboard](#test-a-dashboard)

## Load data in two stages

Goal: show the headline numbers as soon as they are ready and load the heavier queries afterwards.

```csharp
using Klyroo.Dashboard;

var controller = new DashboardController("sales");

var kpis = controller.RegisterResource(new DashboardResource<Summary>(
    "kpis", ct => sales.GetSummaryAsync(null, ct), DashboardQueryStage.Essential));

var regions = controller.RegisterResource(new DashboardResource<IReadOnlyList<RegionSales>>(
    "regions", ct => sales.GetRegionsAsync(null, ct), DashboardQueryStage.Background));

await controller.RefreshAsync();

Console.WriteLine(controller.State);            // Ready
Console.WriteLine(kpis.Data?.Revenue);
Console.WriteLine(regions.Data?.Count);
```

`RefreshAsync` runs every Essential resource in parallel and waits for all of them. Only then does it start the Background resources, together with the Deferred resources that are already active. Essential is the default stage.

`controller.State` only looks at the Essential resources, so a failing background query does not turn the dashboard state to `Error`. A loader that throws never makes `RefreshAsync` throw: the exception message is stored in the resource and the block shows it.

## Reload when a filter changes

Goal: change the data when the user picks another region.

```razor
@inject SalesService Sales

<KlyDashboardPage Dashboard="_dashboard" Title="Sales by region">
    <KlyDashboardGrid>
        <KlyDashboardStat Source="_summary" Label="Revenue" Value="_summary.Data?.Revenue"
                          Format="DashboardFormatPreset.Compact" />
    </KlyDashboardGrid>
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("sales");
    private DashboardResource<Summary> _summary = default!;

    protected override async Task OnInitializedAsync()
    {
        var region = _dashboard.AddFilter(new DashboardFilterControl(
            "region", "Region",
            items: [new("emea", "EMEA"), new("amer", "Americas"), new("apac", "Asia-Pacific")],
            multiple: false,
            placeholder: "All regions"));

        _summary = _dashboard.RegisterResource(new DashboardResource<Summary>(
            "summary", ct => Sales.GetSummaryAsync(region.Value, ct)));

        region.ChangedEvent += () => _ = _dashboard.RefreshAsync();

        await _dashboard.RefreshAsync();
    }
}
```

The page draws a pill for every filter that is enabled and not headless. Selecting an option updates the filter and raises `ChangedEvent`, but nothing reloads on its own, so the handler calls `RefreshAsync`. The loader reads `region.Value` when it runs, which is why it needs no other wiring. With no default values, `Value` is `null` while nothing is selected and the pill shows the placeholder.

A refresh cancels the load still running for the same resource: the token the earlier loader received is cancelled and its result is ignored, so when the user changes the filter twice quickly the data of the latest selection wins. Pass the token on to your data access, as `GetSummaryAsync(region.Value, ct)` does here, so the superseded query stops too. `ResetFilters()` raises `ChangedEvent` once for every enabled, non-headless filter, so it can start several refreshes at once, and each one cancels the one before.

## Filter by text, number or date

Goal: let the user type a customer name, set a minimum amount or pick a period.

```razor
<KlyDashboardPage Dashboard="_dashboard" Title="Orders">
    <CustomFilter Context="filter">
        <button type="button" @onclick="@(() => filter.Value = "me")">Only mine</button>
    </CustomFilter>
    <ChildContent>
        @* blocks *@
    </ChildContent>
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("orders");

    protected override void OnInitialized()
    {
        var customer = _dashboard.AddFilter(new DashboardFilterControl("customer", "Customer", DashboardFilterKind.String));
        var minimum = _dashboard.AddFilter(new DashboardFilterControl("min", "Min amount", DashboardFilterKind.Number));
        var period = _dashboard.AddFilter(new DashboardFilterControl(
            "period", "Period", DashboardFilterKind.DateRange,
            presets: [new("Q1", ["2026-01-01", "2026-03-31"], Icon: "calendar")]));
        var compare = _dashboard.AddFilter(new DashboardFilterControl(
            "compare", "Compare", DashboardFilterKind.Comparison, defaultValues: ["previous"]));
        _dashboard.AddFilter(new DashboardFilterControl("owner", "Owner", DashboardFilterKind.Custom));
    }
}
```

The choices of a filter are `DashboardOption` values: `items: [new("EMEA", "Europe", Description: "24 countries", Icon: "globe")]`, with `Disabled: true` for one that cannot be chosen. A preset is a `DashboardFilterPreset`: a label and the values it selects.

The toolbar picks the control from `Kind`: a text box for `String`, a number box for `Number`, a date picker for `Date`, two date pickers for `DateRange`, your `CustomFilter` template for `Custom`, and the option pill for `Options`, `Enum`, `Remote`, `Boolean` and `Comparison`. A `Boolean` or `Comparison` filter created without items gets built-in options (`true` and `false`, or `none`, `previous` and `year`). Presets show next to the inputs, or in the option menu for the option kinds, with their icon when they have one.

Every kind keeps its selection as strings, so loaders read it the same way: `customer.Value` is the text, `minimum.Value` an invariant-culture number such as `1234.5`, `period.Values` the start and end as `yyyy-MM-dd` (an open bound is an empty string), and `compare.Value` a name that `Enum.TryParse<DashboardComparisonMode>(compare.Value, ignoreCase: true, out var mode)` reads back. Text and number boxes apply their value when they lose focus or the user presses Enter, and clearing a box restores the default values. Change a selection from code with `Value`, `SetValues` or `Reset`; `SetValues` keeps one value for a single-select filter, two for a date range, and at most `Max` in multiple mode. A `Custom` filter is left out of the toolbar when the page has no `CustomFilter` template.

## Search a long list of options

Goal: a filter over thousands of customers, whose options come from your service while the user types.

Give the filter a `LoadItems`. It receives the text of the search box and returns the options to show:

```razor
@implements IDisposable
@inject CustomerDirectory Customers

<KlyDashboardPage Dashboard="_dashboard" Title="Orders" SyncUrl="true" />

@code {
    private readonly DashboardController _dashboard = new("orders");

    protected override void OnInitialized() =>
        _dashboard.AddFilter(new DashboardFilterControl("customer", "Customer", DashboardFilterKind.Remote, searchable: true)
        {
            LoadItems = async (text, ct) => Options(await Customers.SearchAsync(text, ct)),
            LoadSelectedItems = async (ids, ct) => Options(await Customers.FindAsync(ids, ct)),
        });

    private static List<DashboardOption> Options(IEnumerable<Customer> customers) =>
        customers.Select(c => new DashboardOption(c.Id, c.Name, Description: c.City)).ToList();

    public void Dispose() => _dashboard.Dispose();
}
```

`LoadItems` runs with an empty text when the menu opens for the first time, then each time the user stops typing for `SearchDebounce` (300 milliseconds). The latest search wins: the token of the one it replaces is cancelled, and its result is ignored even when your code does not observe the token. The options it returns are shown as they are, in your order. The menu says that it is loading or that nothing matches, and shows a failure with a Retry button. In your own code, the same state is in `Loading` and `LoadError`.

A value can be selected before its option is loaded: it comes from the URL, from a default or from your code. The pill shows the value until its label is known. `LoadSelectedItems` looks for the options of such values, once each. Without it, the page loads the first options of `LoadItems` instead, which is enough for a short list. A prerender waits for the label. A value that was picked keeps its label when a later search does not return it.

The options are kept while the page lives. When they depend on something else, such as another filter, call `ReloadItemsAsync` after it changes. Disposing the controller cancels the search in progress.

In .NET MAUI, `KlyDashboardPage` of Klyroo.Dashboard.Maui shows the same filter with the same menu.

## Load a block only when its tab opens

Goal: run an expensive query only if the user opens the tab that needs it.

```razor
@inject SalesService Sales

<KlyDashboardPage Dashboard="_dashboard" Title="Operations">
    @if (_dashboard.CurrentView == "overview")
    {
        <KlyDashboardGrid>
            <KlyDashboardStat Source="_summary" Label="Orders" Value="_summary.Data?.Orders" />
        </KlyDashboardGrid>
    }
    else if (_dashboard.CurrentView == "audit")
    {
        <KlyDashboardGrid>
            <KlyDashboardFeed Source="_audit" Title="Audit log" Span="12" Items="_audit.Data" />
        </KlyDashboardGrid>
    }
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("operations");
    private DashboardResource<Summary> _summary = default!;
    private DashboardResource<IReadOnlyList<DashboardFeedItem>> _audit = default!;

    protected override async Task OnInitializedAsync()
    {
        _dashboard.AddView("overview", "Overview");
        _dashboard.AddView("audit", "Audit");

        _summary = _dashboard.RegisterResource(
            new DashboardResource<Summary>("summary", ct => Sales.GetSummaryAsync(null, ct)));
        _audit = _dashboard.RegisterResource(
            new DashboardResource<IReadOnlyList<DashboardFeedItem>>(
                "audit", ct => Sales.GetAuditAsync(ct), DashboardQueryStage.Deferred));

        await _dashboard.RefreshAsync();
    }
}
```

The page draws the tabs (when at least two views are enabled) and sets `CurrentView` on click, but it does not decide what each view contains: you branch on `CurrentView` yourself. The Deferred resource is skipped by `RefreshAsync` until it is active. A card bound to a Deferred source activates it the first time the card is initialized, which here happens when the audit tab is first rendered. From then on the controller refreshes it with the Background stage. `DashboardViewMeta.Opened` tells you whether a view has been shown at least once.

## Handle failures and skip queries that cannot run

Goal: keep the dashboard usable when a query fails, and avoid queries whose inputs are missing.

An exception in a loader puts the resource in the `Error` state. Its card replaces the content with the message and a Retry button that calls `RefreshAsync` on that resource, while the rest of the dashboard keeps working. The card prints `Error`, which is the exception message, so throw a message that is safe to show:

```csharp
var controller = new DashboardController("sales");
controller.RegisterResource(new DashboardResource<Summary>("summary", async ct =>
{
    try
    {
        return await sales.GetSummaryAsync(null, ct);
    }
    catch (HttpRequestException)
    {
        throw new InvalidOperationException("The sales service is not reachable.");
    }
}));
```

`KlyDashboardCard.Phase` tells what a card shows. It is a `DashboardBlockPhase`: `Idle` and `Loading` show the skeleton, `Error` the message, `Empty` the empty text and `Content` your content. The same value is on the element as `data-phase`, which a style or a browser test can select.

A `requires` predicate skips the loader while a precondition is missing and puts the default value in `Data`:

```csharp
var controller = new DashboardController("customers");

var customer = controller.AddFilter(new DashboardFilterControl(
    "customer", "Customer",
    items: [new("c1", "Acme"), new("c2", "Globex")]));

var orders = controller.RegisterResource(new DashboardResource<IReadOnlyList<RegionSales>>(
    "orders",
    _ => sales.GetOrdersAsync(customer.Value!),
    defaultValue: [],
    requires: () => customer.Value is not null));
```

Without a `defaultValue` (and for a reference type), a resource whose `requires` returns `false` stays `Idle`, so its card keeps showing the skeleton. Give it a default value to make it `Ready` with that value.

An `enabled` predicate removes the block entirely:

```csharp
var controller = new DashboardController("sales");

controller.RegisterResource(new DashboardResource<Summary>(
    "margin",
    ct => sales.GetSummaryAsync(null, ct),
    enabled: () => isAdmin));
```

A `Disabled` resource does not load, and a card bound to it renders nothing. The predicate is evaluated when the resource is created and on each activation and refresh. Once it returns `true`, the next `RefreshAsync` or `ActivateAsync` loads the resource, and a card bound to it calls `ActivateAsync` on every render, so the block appears as soon as the page renders again.

## Compare with the previous period

Goal: show a metric next to the value of the previous period.

For the dates, `ResolveComparisonRange` returns the range to query:

```csharp
using Klyroo.Dashboard;

var march = (
    Start: new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero),
    End: new DateTimeOffset(2026, 3, 31, 0, 0, 0, TimeSpan.Zero));

var previous = DashboardFormat.ResolveComparisonRange(march, DashboardComparisonMode.Previous);
// Jan 29 to Feb 28: the same 31 days, ending the day before March 1

var lastYear = DashboardFormat.ResolveComparisonRange(march, DashboardComparisonMode.Year);
// Mar 1 to Mar 31, 2025
```

`Previous` returns the same number of days ending the day before the range starts. `Year` shifts both bounds back one year and moves February 29 to February 28. The result is `null` for `DashboardComparisonMode.None` or a `null` range. Both bounds are inclusive days.

For the display, give the stat the previous value and it computes the delta and the caption:

```razor
<KlyDashboardStat Label="Revenue" Value="_summary.Data?.Revenue"
                  Compare="_summary.Data?.PreviousRevenue"
                  Format="DashboardFormatPreset.Compact" />
```

By default the delta is the percent change, `+15.5%` for 48,500 against 42,000. For a metric that is already a ratio, set `CompareMode="DashboardCompareMode.Difference"` and the delta becomes a difference in points: 0.032 against 0.030 with `Format="DashboardFormatPreset.Ratio"` shows `+0.2 pts`. Set `InvertDelta` when a decrease is good news, as for churn, so the badge turns green when the value falls. A `Delta` you pass explicitly takes precedence over `Compare`.

## Show a sortable table

Goal: a table whose columns the user can sort, with typed cells.

A row is an object of your own type, and each column reads its value from it with a delegate:

```razor
<KlyDashboardTable Title="Regions" Columns="_columns" Rows="_rows" @bind-Sort="_sort" />

@code {
    private sealed record RegionRow(string Region, double Revenue, int Orders, double Growth);

    private DashboardTableSort? _sort = new("revenue", Descending: true);

    private readonly IReadOnlyList<DashboardTableColumn<RegionRow>> _columns =
    [
        DashboardTableColumn.For<RegionRow, string>("region", "Region", r => r.Region),
        DashboardTableColumn.For<RegionRow, double>("revenue", "Revenue", r => r.Revenue, DashboardFormatPreset.Compact, kind: DashboardTableColumnKind.Bar),
        DashboardTableColumn.For<RegionRow, int>("orders", "Orders", r => r.Orders, DashboardFormatPreset.Integer),
        DashboardTableColumn.For<RegionRow, double>("growth", "Growth", r => r.Growth, kind: DashboardTableColumnKind.Delta),
    ];

    private readonly IReadOnlyList<RegionRow> _rows =
    [
        new("EMEA", 21_300.0, 140, 12.5),
        new("AMER", 18_900.0, 120, -4.0),
    ];
}
```

The kind of a column is a `DashboardTableColumnKind`: `Text`, `Number`, `Delta`, `Percent` and `Bar`. When you do not give it, a number type (`double`, `decimal`, `int`, `long`, their nullable forms and the other built-in numbers) is a `Number` column and any other type is `Text`; a number kind on a text type throws when the column is created. A `Delta` cell is colored green when positive and red when negative (reversed by `invertDelta`), and a `Bar` cell adds a bar scaled to the largest value of the column. The table formats the values, and a `null` shows the missing-value placeholder.

Clicking a header cycles the sort, by the type of the value: numbers by value, strings ignoring case, dates and other comparable values by value, and the values of a column typed `object` that hold different types by their text. A `Text` column that shows a date or a number formats it with the culture of the page, and its table view and CSV export hold the invariant form (`2026-03-04`, `1234.5`), like the numbers. A text column goes ascending, descending, then unsorted. A numeric column goes descending first. Rows with a `null` value always come last. Sorting happens in the component on the rows you pass, so for a large result set sort and page on the server and leave the table to display one page.

### Show the rows a page at a time

A few hundred rows draw a few thousand cells. Set `PageSize` to draw one page of them, with the page buttons of `KlyPagination` under the table:

```razor
<KlyDashboardTable Title="Orders" Columns="_columns" Rows="_orders" PageSize="25" @bind-Page="_page" @bind-Sort="_sort" />

@code {
    private int _page = 1;
}
```

The pages split the rows after the sort and `Limit`, and a new sort goes back to page 1 (`PageChanged` reports it). A `Page` past the last page shows the last one, and the buttons appear only once there is more than one page. Their accessible name is `DashboardTexts.TablePages` with the title of the table (`Pages of Orders`), so two paged tables on one page are two distinct landmarks. The bar scale of a `Bar` column and the CSV export still cover every row, not only the page. `PageSize` is opt-in: without it (or with 0) every row is drawn, as before. In the native views, `KlyDashboardTable<TRow>.PageSize`, `Page` (two-way bindable) and the `PageChanged` event do the same.

The rows are still all in memory. For tens of thousands of rows, page on the server: load one page, show it without `PageSize`, and draw your own `KlyPagination` from the total the server returns.

## Draw a chart of thousands of points

Goal: a year of hourly measures in one chart without drawing 8,760 points.

Every category of `KlyDashboardChart` is an element of the drawing, a tooltip, a row of the screen reader table and a point to pick. Set `MaxPoints` to draw at most about that many categories:

```razor
<KlyDashboardChart Title="Load" Type="DashboardChartType.Line" Categories="_hours" Series="_series" MaxPoints="500" />
```

Above the limit, the chart keeps the categories the Largest-Triangle-Three-Buckets algorithm picks in each series: the first and the last, then in each bucket of points the one that keeps the shape of the line, so peaks and troughs stay where an "every nth point" sampling would drop them. A run of `NaN` keeps its first point, so a gap stays a gap. With several series, each gets an equal share of the limit and the chart draws the union of their points. `DashboardSampling.LargestTriangleThreeBuckets` and `DashboardSampling.Categories` give you the same indexes for your own drawings.

What is not sampled: the View as table and Download CSV buttons and `Totals` use every category, and a donut draws all its slices. A chart with fewer categories than `MaxPoints` is drawn exactly as without it, so 500 is a safe value for every chart of a page. Without `MaxPoints` (the default) every category is drawn, as before. The native `KlyDashboardChart` of Klyroo.Dashboard.Maui has the same `MaxPoints`.

## Plot values over time

Goal: daily sign-ups where a missing day leaves a gap of its own width, not an even slot.

Give `KlyDashboardChart` the time of each category with `Times`. The bars, lines or areas are then placed at their date and time, with ticks on whole hours, days, weeks, months or years written in the patterns of the culture (`Mar 2`, `Oct 2025`):

```razor
<KlyDashboardChart Title="Sign-ups" Type="DashboardChartType.Line"
                   Times="_days" Series="_series" TimeGap="TimeSpan.FromDays(2)" />

@code {
    private IReadOnlyList<DateTime> _days = [];
    private IReadOnlyList<DashboardChartSeries> _series = [];

    protected override async Task OnInitializedAsync()
    {
        var rows = await Signups.DailyAsync();
        _days = rows.Select(r => r.Day.ToDateTime(TimeOnly.MinValue)).ToList();
        _series = [new("signups", "Sign-ups", rows.Select(r => (double)r.Count).ToList())];
    }
}
```

`Categories` become optional: give them to name the rows (in the table view and in `OnSelect`), or leave them out and each row is named by its time. `TimeGap` breaks a line or an area between two days farther apart than it, so a week without data shows as a hole rather than a straight line. The table view and Download CSV write each time in ISO 8601 (`2026-03-02`, or `2026-03-02T09:30:00` when a time has a time of day). `MaxPoints` samples a time chart as it does any other. A donut keeps its even slots.

`XValues` does the same with a number per category, on nice ticks: a line of a measure against a temperature or a distance, for instance.

## Show the relation between two measures

Goal: one dot per product, its price across and its sales up, sized by its stock.

Set `Type="DashboardChartType.Scatter"` and give the x of each point with `XValues` (or `Times`); each series gives the y. `Sizes` on a series turns its dots into bubbles whose area grows with the size:

```razor
<KlyDashboardChart Title="Price and sales" Type="DashboardChartType.Scatter"
                   Categories="_names" XValues="_prices" XLabel="Price" YLabel="Units sold"
                   Series="_series" MaxPoints="1000" />

@code {
    private IReadOnlyList<string> _names = [];
    private IReadOnlyList<double> _prices = [];
    private IReadOnlyList<DashboardChartSeries> _series = [];

    protected override async Task OnInitializedAsync()
    {
        var products = await Catalog.ProductsAsync();
        _names = products.Select(p => p.Name).ToList();
        _prices = products.Select(p => (double)p.Price).ToList();
        _series = [new("sold", "Units sold", products.Select(p => (double)p.Sold).ToList()) { Sizes = products.Select(p => (double)p.Stock).ToList() }];
    }
}
```

The tooltip, the arrow keys, `OnSelect` (the dot nearest the pointer) and the screen reader table work as on the other charts; the table view and the CSV add an `x` column and a `Size of` column (`DashboardTexts.ColumnSizeOf`). A dot whose x or y is not a number is left out. Several series share the x of each category: give a series `NaN` where it has no point.

Every dot is an element of the page. The Largest-Triangle-Three-Buckets sampling of a line does not fit a cloud, so above `MaxPoints` a scatter chart draws an even sample (every k-th point) plus the smallest and the largest point of each measure, so the extent of the cloud stays (`DashboardSampling.Spread`). Keep it near a thousand points; past that, aggregate the data (bins, a heat map) before you chart it.

## Mark a target, a range or a date on a chart

Goal: a target line, the normal range as a band, and the day of a release.

`References` draws lines and bands on the value axis, `IndexReferences` across the categories. A band lies behind the series and a dashed line over them, with its label at the end. The value axis stretches to include every reference, so a target above the data is still shown, and the chart names them with their values after its description for a screen reader:

```razor
<KlyDashboardChart Title="Response time" Type="DashboardChartType.Line" Times="_days" Series="_series"
                   References="_targets" IndexReferences="_events" />

@code {
    private readonly IReadOnlyList<DashboardChartReference> _targets =
    [
        new(300, "Target") { Color = "error" },
        new(80, "Normal") { To = 200, Color = "success" },
    ];

    private readonly IReadOnlyList<DashboardChartIndexReference> _events =
    [
        new() { Time = new DateTime(2026, 3, 2), Label = "Release" },
        new() { Time = new DateTime(2026, 3, 7), ToTime = new DateTime(2026, 3, 8), Label = "Weekend" },
    ];
}
```

Give an index reference the position the axis uses: `Time` on a chart with `Times`, `X` with `XValues`, `Category` otherwise (it sits in the middle of that category). One whose position is not on the axis is left out. `Color` takes a Klyroo color name (`success`, `warning`, `chart-3`); neutral by default. A donut has no value axis and draws no references.

The native `KlyDashboardChart` of Klyroo.Dashboard.Maui has the same `Times`, `XValues`, `TimeGap`, `Sizes`, `References` and `IndexReferences`.

## Show a value against its target

Goal: show how far a number is from the one you aim for.

```razor
<KlyDashboardGrid>
    <KlyDashboardGauge Title="Quota" Value="72" Target="90"
                       Format="DashboardFormatPreset.Percent" Caption="of quota" Span="4" />
    <KlyDashboardGauge Title="Orders shipped" Variant="DashboardGaugeVariant.Bar"
                       Value="1_840" Max="2_500" Target="2_000" Span="4" />
</KlyDashboardGrid>
```

`Target` is written under the gauge and marked on it: a notch across the ring, a line across the bar. The mark is at the place of the target between `Min` and `Max`; a target outside that range is marked at the nearest end, and its text still tells the real number. The native `KlyDashboardGauge` draws the same.

## Show any chart of Klyroo.Charts

Goal: a chart that `KlyDashboardChart` does not draw (a heatmap, a histogram, a box plot, a radar, two kinds of marks in one plot) as a block like the others.

`KlyDashboardPlot` takes a `ChartDefinition` of [Klyroo.Charts](https://github.com/klyroo/klyroo-charts), a chart composed of marks, scales and transforms, and puts it in the frame of a block: the skeleton, the error and the empty state of its `Source`, View as table, Download CSV and Expand. Klyroo.Charts comes with Klyroo.Dashboard, `AddKlyrooDashboard()` registers it and `klyroo-dashboard.css` holds its classes, so there is nothing else to set up. Build the definition when the data changes, not in the markup, so that a render of the page for another reason does not lay the chart out again:

```razor
@using Klyroo.Charts

<KlyDashboardPlot Title="Orders by hour" Menu="true" Source="_orders" Definition="_heatmap" Skeleton="DashboardSkeletonKind.Table" OnSelect="PickHour" />

@code {
    private ChartDefinition? _heatmap;

    // Called once the resource has loaded.
    private void Draw() => _heatmap = new()
    {
        Marks = [Mark.Cell(_orders.Data ?? [], o => o.Hour, o => o.Day, o => o.Count)],
        X = new() { Label = "Hour" },
        Color = new() { Label = "Orders" },
    };

    private void PickHour(ChartSelection picked) => _dashboard.Controls.First(c => c.Key == "day").Value = picked.Row<OrdersByHour>()?.Day;
}
```

`OnSelect` receives a `ChartSelection`: `Row<T>()` is the row of your own data under the pointer, or the first one of the column when Enter picks it from the keyboard. The table view writes the values as the axes do (their `Format`, in the culture of the page), and the CSV holds every value with full precision, with dates in ISO 8601. The reader can hide a series from the legend, and the table and the CSV keep it. A chart whose marks have no row shows the empty state of the block.

The marks, the scales and the transforms are described in the [guides of Klyroo.Charts](https://charts.klyroo.xyz/). For bars, lines, areas or a donut of series by category, `KlyDashboardChart` takes less code and has totals, comparison series and the number presets of the other blocks.

In .NET MAUI, `KlyDashboardPlot` of Klyroo.Dashboard.Maui takes the same definition. Its height is `PlotHeight` and it raises `Selected`. The words the chart writes by itself (its description for a screen reader, the headers of its table) follow the UI culture. Those of the zoom, the selection, the panels and the second axis are still in English there: change them with `ChartTexts`, starting from the others.

```csharp
plot.ChartTexts = KlyDashboardTexts.ResolveChart() with { ZoomIn = "Zoomer", ZoomOut = "Dézoomer" };
```

## Zoom in a chart and filter by a selection

Goal: let the reader look closer at a part of a chart, and load the rest of the page for the days they select on it.

`Zoom` and `Brush` of a `ChartDefinition` say on which axes the reader zooms and selects. `KlyDashboardPlot` passes on what they do: `Viewport` is the part that shows, `Brush` what is selected, both `null` when there is none.

```razor
@using System.Globalization
@using Klyroo.Charts

<KlyDashboardPlot Title="Orders per day" Definition="_chart" @bind-Viewport="_shown"
                  Brush="_picked" BrushChanged="PickDays" />

@code {
    private ChartDefinition? _chart;
    private ChartViewport? _shown;
    private ChartBrush? _picked;

    // Called once the resource has loaded.
    private void Draw() => _chart = new()
    {
        Marks = [Mark.LineY(_orders.Data ?? [], o => o.Day, o => o.Count)],
        Zoom = ChartAxes.X,
        Brush = ChartAxes.X,
    };

    private void PickDays(ChartBrush? brush)
    {
        _picked = brush;
        var period = _dashboard.Controls.First(c => c.Key == "period");
        if (brush?.X is { } days) period.SetValues([Day(days.From), Day(days.To)]);
        else period.Reset();
    }

    private static string Day(ChartValue value) => value.Time.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
```

`period` is a filter of kind `DashboardFilterKind.DateRange`, so the pill of the filter bar shows the selected days and every query that reads it loads again. Leave the parameters out when the page has no use for them: the block keeps the zoom by itself, also when the reader opens the block with Expand or looks at its table. Give two plots the same `@bind-Viewport` to move them together. View as table and Download CSV always hold every value.

In .NET MAUI, `Viewport` and `Brush` are bindable both ways, and the block raises `ViewportChanged` and `BrushChanged`.

## Let users arrange the blocks

Goal: each user drags and resizes the blocks of their dashboard, and finds them where they left them.

Wrap each block in a `KlyDashboardGridItem` with an `Id`, and give the grid a `Layout` and `Editable`. Bind the layout to keep what the user does, and save it as JSON:

```razor
<KlyDashboardGrid @bind-Layout="_layout" @bind-Layout:after="SaveAsync" Editable="_editing">
    <KlyDashboardGridItem Id="revenue" Label="Revenue" W="4" H="2" MinW="3">
        <KlyDashboardStat Label="Revenue" Source="_summary" Value="_summary.Data?.Revenue" />
    </KlyDashboardGridItem>
    <KlyDashboardGridItem Id="trend" Label="Monthly revenue" W="8" H="4">
        <KlyDashboardChart Title="Monthly revenue" Source="_monthly" Categories="_months" Series="_series" />
    </KlyDashboardGridItem>
    <KlyDashboardGridItem Id="regions" Label="Regions" W="12" H="4" Static="true">
        <KlyDashboardTable TRow="RegionSales" Title="Regions" Columns="_columns" Rows="_regions.Data" />
    </KlyDashboardGridItem>
</KlyDashboardGrid>

@code {
    private DashboardLayout? _layout;
    private bool _editing;

    protected override async Task OnInitializedAsync() =>
        _layout = await Preferences.GetAsync("layout") is { } json ? DashboardLayout.FromJson(json) : null;

    private Task SaveAsync() => Preferences.SetAsync("layout", _layout!.ToJson());
}
```

The layout counts in cells: `X` and `Y` from 0, `W` columns of the grid's `Columns` (12) and `H` rows of `RowHeight` pixels (80). A block the layout does not name yet takes the first place where the `W` and `H` of its item fit, so a new block appears without a migration of the saved layouts; a saved block that is no longer on the page is dropped. `MinW`, `MinH`, `MaxW` and `MaxH` bound the resize, and a `Static` block holds its place while the others flow around it.

To start from an arrangement of your own, or to change one from code, build the layout yourself. A `DashboardLayoutItem` is the place of one block:

```csharp
public static class Layouts
{
    public static readonly DashboardLayout Default = new(
    [
        new DashboardLayoutItem("revenue", X: 0, Y: 0, W: 4, H: 2) { MinW = 3 },
        new DashboardLayoutItem("trend", X: 4, Y: 0, W: 8, H: 4),
        new DashboardLayoutItem("regions", X: 0, Y: 4, W: 12, H: 4),
    ]);

    /// <summary>The trend across the page, under the revenue.</summary>
    public static readonly DashboardLayout Wide = Default.Move("trend", x: 0, y: 2).Resize("trend", w: 12, h: 4);
}
```

A layout never changes: `Move` and `Resize` return a new one, with the other blocks moved out of the way, and return the same one when a `Static` block is in the way. `Resize` keeps the first column, so a block in the middle of the grid widens up to the last column.

How the user moves a block:

- **Pointer**: drag the handle at the top of the block to move it, drag its bottom corner to resize it. The other blocks move out of the way while you drag, and every block moves up as far as it can.
- **Keyboard**: Tab to the handle (named Move Revenue, with the instructions as its description), press Enter or Space to pick the block up, then the arrow keys move it and Shift with the arrow keys resizes it. Enter or Space drops it; Escape puts it back. Each step is announced (`Revenue moved to column 3, row 1.`).
- **Single taps**: picking a block up shows buttons to move it a cell left, right, up or down (a step down onto the block below goes past it, since a single row would float back up), to make it wider, narrower, taller or shorter, and Done. No drag is ever needed, as WCAG 2.5.7 asks.

`LayoutChanged` is raised once, when the block is dropped, with the whole layout. In a right-to-left page the columns count from the right and the arrows follow what they show. The `Breakpoints` reflow the layout for a narrow grid (one column below 640 pixels by default, measured on the grid, not the window); a reflowed layout is shown without handles, since the user arranges the full one. The JavaScript is the `attachGrid` of `klyroo-dashboard.js`: it turns the pointer into cells and measures the grid, and the grid removes it when it is disposed. Without an interactive render mode the layout is shown and nothing moves.

With a layout, the blocks come in the page in the order of the layout, by row and then by column from the start of the line, so a screen reader reads them and Tab reaches them in the order the screen shows (WCAG 1.3.2 and 2.4.3). When a block moves, the page moves its elements rather than building them again, and after an arrow key or a step button the focus stays on the button pressed, so the user can keep moving the block. A grid without `Layout` or `Editable` keeps the order of the markup. The native grid of Klyroo.Dashboard.Maui has the same layout, with a drag and step buttons: see [its README](https://github.com/klyroo/klyroo-dashboard/blob/main/src/Klyroo.Dashboard.Maui/README.md#let-users-arrange-the-blocks).

## Export a block to CSV

Goal: let the user download the content of a block.

Every block with `Menu="true"` has a Download CSV button that saves its table as a file named after the title, for example `orders-by-region.csv`. The ready-made blocks build the table themselves, with the rows they show (after `Limit`) and raw numbers rather than the formatted text: `12600` and not `12.6K`, `14.2` for a delta of `+14.2%`. A custom block built on `KlyDashboardCard` gives the table through `Tabulate`:

```razor
@using System.Globalization

<KlyDashboardCard Title="Orders by region" Menu="true" Source="_orders"
                  IsEmpty="@(_orders.Data is not { Count: > 0 })"
                  Tabulate="BuildTable">
    <ul>
        @foreach (var r in _orders.Data ?? [])
        {
            <li>@r.Region: @r.Orders</li>
        }
    </ul>
</KlyDashboardCard>

@code {
    private readonly DashboardResource<IReadOnlyList<RegionSales>> _orders = new(
        "orders",
        _ => Task.FromResult<IReadOnlyList<RegionSales>>([new("EMEA", 21_300, 140), new("AMER", 18_900, 120)]));

    protected override Task OnInitializedAsync() => _orders.RefreshAsync();

    private DashboardDataTable BuildTable() => new(
        [new("region", "Region"), new("orders", "Orders", Numeric: true)],
        (_orders.Data ?? []).Select(r => (IReadOnlyDictionary<string, string?>)new Dictionary<string, string?>
        {
            ["region"] = r.Region,
            ["orders"] = r.Orders.ToString(CultureInfo.InvariantCulture),
        }).ToList());
}
```

Each `DashboardDataColumn` has the key of its cells, a header and whether its cells are numbers.

To save the file another way, for example in a .NET MAUI app whose web view cannot download, handle `OnCsvExported` on the card: it receives the CSV text and the card then starts no download.

`DashboardFormat.FormatInvariant` writes a number the way the ready-made blocks do, which is the safest choice for a numeric column.

View as table shows the same rows as the file. To show the reader something else, give the table rows for the screen in `Display`, with the same keys and in the same order. The file keeps `Raw`, which is `Rows` unless you set it, as `KlyDashboardPlot` does with the formats of its axes:

```csharp
private DashboardDataTable BuildReadableTable()
{
    var rows = _orders.Data ?? [];
    return new([new("region", "Region"), new("orders", "Orders", Numeric: true)], Rows(o => DashboardFormat.FormatInvariant(o)))
    {
        Display = Rows(o => DashboardFormat.Format(o, DashboardFormatPreset.Compact)),
    };

    List<IReadOnlyDictionary<string, string?>> Rows(Func<double, string?> write) => rows
        .Select(r => (IReadOnlyDictionary<string, string?>)new Dictionary<string, string?> { ["region"] = r.Region, ["orders"] = write(r.Orders) })
        .ToList();
}
```

Four details of the CSV matter. The text starts with a UTF-8 byte order mark so spreadsheets read accents correctly, and every line, the header included, ends with `\r\n`. Headers and text cells are quoted, and cells of a `Numeric` column that read as a number are written bare so spreadsheets read them as numbers, unless they contain the delimiter, as a formatted `1,234.5` does in a comma-delimited file, in which case they are quoted. Any other cell that starts with `=`, `+`, `-`, `@`, a tab or a carriage return gets a leading apostrophe, so a spreadsheet shows it as text instead of running it as a formula. And the delimiter is `;` when the culture uses a decimal comma, with numbers written with that comma (`4,25`), and `,` with a decimal point otherwise. The card uses the Klyroo.UI format culture for that choice. If you need to control it, skip the menu button and call `DashboardFormat.ExportCsv(table, culture)` yourself.

## Refresh on a timer

Goal: keep a wall display up to date.

```razor
@implements IDisposable
@inject SalesService Sales

<KlyDashboardPage Dashboard="_dashboard" Title="Live sales">
    <KlyDashboardGrid Freshness="true">
        <KlyDashboardStat Source="_summary" Label="Orders" Value="_summary.Data?.Orders" />
    </KlyDashboardGrid>
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("live");
    private DashboardResource<Summary> _summary = default!;

    protected override async Task OnInitializedAsync()
    {
        _summary = _dashboard.RegisterResource(
            new DashboardResource<Summary>("summary", ct => Sales.GetSummaryAsync(null, ct)));

        await _dashboard.RefreshAsync();
        _dashboard.AutoRefresh = 30;
    }

    public void Dispose() => _dashboard.Dispose();
}
```

`AutoRefresh` is a number of seconds: a positive value starts a timer that calls `RefreshAsync`, and `0` stops it. A tick waits for its refresh to finish, so the timer never stacks refreshes, and it resumes on the synchronization context that set the value, so in Blazor the refresh runs on the renderer like a click would. Disposing the controller stops the timer and cancels the loads in progress, which is why the page implements `IDisposable`: without it the timer keeps the controller alive after the user leaves, and a prerendered page would leave one timer behind on the server.

A refresh of data that is already loaded keeps the old data on screen, shows a thin progress bar on the card while it runs, and `Freshness="true"` adds an `Updated ... ago` footer. A resource that failed on the previous tick goes through `Loading` again. In tests, pass a fake `TimeProvider` to the `DashboardController` constructor to drive the timer.

## Show data that changes on its own

Goal: a block that follows a live query, a price feed or a hub connection, with nothing to load and no timer.

`DashboardLiveSource.Create` makes a source from two things: how to read the current value, and how to know that it changed. Register it like a resource, and each change renders the page. A live query of [Klyroo.DB](https://db.klyroo.xyz/) has both, `Rows` and `Changed`, so one extension method serves every query of the app:

```csharp
using System.Collections.ObjectModel;
using Klyroo.Dashboard;
using Klyroo.DB;

public static class LiveViewExtensions
{
    public static DashboardLiveSource<ReadOnlyCollection<T>> ToDashboardSource<T>(this LiveView<T> view, string key) =>
        DashboardLiveSource.Create(
            key,
            value: () => view.Rows,
            subscribe: changed =>
            {
                void OnChanged(object? sender, LiveViewChangedEventArgs<T> e) => changed();
                view.Changed += OnChanged;
                return () => view.Changed -= OnChanged;
            },
            state: () => view.Status switch
            {
                LiveStatus.Loading => DashboardResourceState.Loading,
                LiveStatus.Error => DashboardResourceState.Error,
                _ => DashboardResourceState.Ready,
            },
            error: () => view.Error?.Message);
}
```

The page observes the query, and the blocks read `Data`:

```razor
@using System.Collections.ObjectModel
@using Klyroo.DB
@implements IDisposable
@inject ShopDb Db

<KlyDashboardPage Dashboard="_dashboard" Title="Orders" ShowRefresh="false">
    <KlyDashboardGrid>
        <KlyDashboardStat Source="_regions" Label="Open orders" Value="_regions.Data.Sum(r => r.Orders)" />
        <KlyDashboardBars Source="_regions" Title="Open orders by region" Span="8"
                          Items="_regions.Data.Select(r => new DashboardBarItem(r.Region, r.Orders)).ToList()" />
    </KlyDashboardGrid>
</KlyDashboardPage>

@code {
    private sealed record RegionOrders(string Region, int Orders);

    private readonly DashboardController _dashboard = new("orders");
    private LiveView<RegionOrders> _view = default!;
    private DashboardLiveSource<ReadOnlyCollection<RegionOrders>> _regions = default!;

    protected override void OnInitialized()
    {
        _view = (from o in Db.Orders
                 where !o.Shipped
                 group o by o.Region into g
                 select new RegionOrders(g.Key, g.Count())).Observe();
        _regions = _dashboard.RegisterResource(_view.ToDashboardSource("regions"));
    }

    public void Dispose()
    {
        _dashboard.Dispose();
        _view.Dispose();
    }
}
```

An order that is inserted, here or on another device, updates both blocks. While the query loads they show their skeleton, and its failure is their error.

- `changed` can be called on any thread. The page goes back to its own to render, so on Blazor Server the change of one user reaches the circuits of the others. The value is read during that render: give a list that no longer changes, as `Rows` is, and not one that another thread may be filling.
- Disposing the controller ends the subscription. What it listens to is yours: the page disposes its own view, and a feed that the whole app shares goes on.
- The source has nothing to load, so the refresh button does nothing. Give `refresh: ct => ...` to fetch again from it and from the Retry button of a block.
- Each change renders the page. For a feed that changes many times a second, raise `changed` less often, and [render only the blocks whose data changed](#render-only-the-blocks-whose-data-changed).
- `subscribe` returns what stops listening. For an API that returns an `IDisposable`, that is its `Dispose`: `changed => monitor.OnChange(_ => changed())!.Dispose` for an `IOptionsMonitor<T>`.

To push values from your own code, a `DashboardResource<T>` without a loader is enough: call `SetData`. And when a state of your own does not fit in a value and an event, implement `IDashboardSource`, raise its `Changed`, and register it in the same way: `RegisterResource` takes any source, refreshes it with the others and disposes it with the controller.

## Render only the blocks whose data changed

Goal: a large page where one source refreshing does not draw every block again.

`KlyDashboardPage` renders again whenever its controller raises `Changed`, which happens on every state change of every source (a load starts, a load ends, a filter moves). By default every block renders with it, as Blazor does for any child whose parameters are not all primitive. On a page of twenty blocks, a background source that refreshes every 30 seconds draws the twenty blocks, their charts and their tables each time.

Give a block a `RenderKey` that changes whenever its data changes. A render of the page then skips the block while its key is equal to the one of its last render:

```razor
<KlyDashboardGrid>
    <KlyDashboardStat Source="_summary" RenderKey="_summary.UpdatedAt"
                      Label="Revenue" Value="_summary.Data?.Revenue" Format="DashboardFormatPreset.Currency" />
    <KlyDashboardChart Source="_trend" RenderKey="_trend.UpdatedAt"
                       Title="Trend" Categories="_trend.Data?.Months" Series="_trend.Data?.Series" />
    <KlyDashboardTable TRow="RegionSales" RenderKey="_regionsVersion"
                       Title="Regions" Columns="_columns" Rows="_regions" />
</KlyDashboardGrid>

@code {
    private int _regionsVersion;

    private void ReplaceRegions(IReadOnlyList<RegionSales> rows)
    {
        _regions = rows;
        _regionsVersion++;
    }
}
```

- The key is compared with `Equals`: a number, a date, a string or a record of the values shown. A list you change in place compares by reference and never changes; use a version.
- The block still renders when its `Source` changes state (loading, error, refreshing, loaded), when the locale, the culture or its `Class` changes, and for its own events: a sort, the table view, the expand dialog. Its card follows the layout of the grid (`Columns`, `Variant`, `Menu`, `Freshness`).
- The other parameters are not compared. Change the key whenever the values, the items, the formatter or the title change, or the block keeps showing the previous ones. `UpdatedAt` of the source the data comes from is the usual key: it changes with every successful load.
- The `Updated ... ago` footer of `Freshness` is written when the card renders; with a key it moves on with each load of the source, not with the other renders of the page.
- Without `RenderKey` (the default) nothing changes. `RenderKey` comes from `KlyDashboardBlockBase`, the base of every block, so `KlyDashboardCard` takes one too, for a card with your own content.

The native views of Klyroo.Dashboard.Maui do not need it: a block rebuilds its content only when one of its own properties changes.

## Hand the prerendered data to the interactive render

Goal: a prerendered interactive page that loads its data once, not once for the prerender and again when it becomes interactive.

Give each resource to hand over a `JsonTypeInfo` from a source-generated `JsonSerializerContext`, attach the controller to `DashboardPersistence` after registering the resources and setting the filters, then load with `LoadAsync` instead of `RefreshAsync`:

```csharp
using System.Text.Json.Serialization;

[JsonSerializable(typeof(Summary))]
public sealed partial class SalesJson : JsonSerializerContext;
```

```razor
@page "/orders"
@rendermode InteractiveServer
@implements IDisposable
@inject SalesService Sales
@inject DashboardPersistence Persistence

<KlyDashboardPage Dashboard="_dashboard" Title="Orders">
    <KlyDashboardGrid>
        <KlyDashboardStat Source="_summary" Label="Orders" Span="4" Value="_summary.Data?.Orders" />
    </KlyDashboardGrid>
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("orders");
    private DashboardResource<Summary> _summary = default!;
    private IDisposable? _persistence;

    protected override async Task OnInitializedAsync()
    {
        _summary = _dashboard.RegisterResource(new DashboardResource<Summary>(
            "summary", ct => Sales.GetSummaryAsync(null, ct), json: SalesJson.Default.Summary));
        _persistence = Persistence.Attach(_dashboard, AssignedRenderMode);
        await _dashboard.LoadAsync();
    }

    public void Dispose()
    {
        _persistence?.Dispose();
        _dashboard.Dispose();
    }
}
```

In the prerender, `LoadAsync` loads the summary and `DashboardPersistence` writes it into the persistent component state of the page when the prerender ends. In the interactive render, `Attach` gives it back to the resource, which is ready at once with the time it was loaded (`Restored` is true), and `LoadAsync` keeps it instead of loading again. `RefreshAsync`, the refresh button, a filter change and `AutoRefresh` always load.

A few rules:

- Register the resources and set the filters before `Attach`. A resource registered later is handed over but not restored, and the data is refused when the filter values differ from those of the prerender (a filter read from browser storage only in the interactive render, say): that resource loads again.
- Pass the render mode the page runs in next. `AssignedRenderMode` is it when the page declares `@rendermode`; when the whole app is interactive (`<Routes @rendermode="InteractiveServer" />`) the page has none of its own, so pass the app's, for example `RenderMode.InteractiveServer`. With `null` nothing is handed over.
- Only a resource that is ready when the prerender ends is handed over. A background resource still loading then, or one in error, loads again in the interactive render, and so does a resource whose `requires` gate is closed there.
- The data is small on purpose, counted as sent: 8 KB per resource (`AddKlyrooDashboard(o => o.PersistMaxBytes = ...)`), within a budget of 28 KB per page that every Klyroo library of the page shares, Klyroo.Table lists included (`AddKlyrooUi(o => o.PersistedStateMaxBytes = ...)`). An Interactive Server circuit receives everything persisted in one SignalR message, refused past 32 KB by default, which fails the circuit, and Blazor escapes the text and base64-encodes it twice on the way, so the JSON of the data itself is about a third of these sizes. A resource over its limit, or one that no longer fits in the shared budget, loads again once, and a warning in the log names it.
- Data older than `PersistMaxAge` (5 minutes by default, from when it was loaded) is not restored. A prerender hands its data over within seconds, but .NET can also save the state of an Interactive Server circuit when it pauses and give it back when it resumes, possibly much later.
- A resource whose custom JSON converter throws is simply not handed over: the error is logged and the other resources, and the other libraries of the page, keep their state.
- Each dashboard of a page needs its own controller key. Two controllers with one key attached at once throw.
- A .NET MAUI Blazor Hybrid app has no prerender: `Attach` does nothing there, and `LoadAsync` is `RefreshAsync`.
- Filters that come from the URL are applied before `Attach`: see [Keep the filters in the URL](#keep-the-filters-in-the-url).

`IDashboardPersistentSource` (`ExportJson`, `RestoreJson`) is the contract behind it, in `Klyroo.Dashboard.Core`, so any other host can hand data between two runs the same way.

## Keep the filters in the URL

Goal: a dashboard whose filters can be bookmarked, shared and survive a reload, including in a prerendered or static page.

`DashboardController.ToQuery()` writes the filters that differ from their defaults as a query string (`region=EMEA&region=APAC&period=2026-01-01&period=2026-01-31`) and `ApplyQuery(query)` reads one back. Both are pure and deterministic: a filter is written as one `key=value` pair per value, in the order of the filters and of their values, percent-encoded, and the controller touches nothing else. Filters at their default values, disabled filters and headless filters are left out of the query and cannot be set from it. `ApplyQuery` is strict: a value that does not fit its filter (a number that is not a number, a date that is not `yyyy-MM-dd`, a boolean that is not `true` or `false`, an option that is not among the loaded options, a text over 512 characters) is ignored, and a filter that is not in the URL returns to its default, so the URL always gives the same state. A filter is only touched when its selection changes, so applying the query of the current state raises nothing.

Add `SyncUrl` to `KlyDashboardPage` to do both for you: the page applies the query of the current URL to the filters (also in static SSR and in a prerender, from `NavigationManager`), writes every change back with a replacing navigation, so the history does not fill with one entry per filter, keeps the other parameters of the URL (`MergeQuery`), and applies the query again when a link navigates to the same page with another one. Nothing is written in a static render, which cannot navigate.

```razor
@page "/sales"
@rendermode InteractiveServer
@implements IDisposable
@inject NavigationManager Nav
@inject DashboardPersistence Persistence

<KlyDashboardPage Dashboard="_dashboard" Title="Sales" SyncUrl="true">
    ...
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("sales");
    private IDisposable? _persistence;

    protected override async Task OnInitializedAsync()
    {
        var region = _dashboard.AddFilter(new DashboardFilterControl("region", "Region", items: [new("EMEA", "EMEA"), new("APAC", "APAC")]));
        _dashboard.RegisterResource(new DashboardResource<Summary>(
            "summary", ct => Sales.GetSummaryAsync(region.Value, ct), json: SalesJson.Default.Summary));

        _dashboard.ApplyQuery(new Uri(Nav.Uri).Query);                       // 1. the URL sets the filters
        _persistence = Persistence.Attach(_dashboard, AssignedRenderMode);   // 2. the fingerprint is read now
        await _dashboard.LoadAsync();                                        // 3. the first load uses them
        region.ChangedEvent += () => _ = _dashboard.RefreshAsync();          // 4. only then, reload on a change
    }

    public void Dispose()
    {
        _persistence?.Dispose();
        _dashboard.Dispose();
    }
}
```

**The order matters.** A parent initializes before its children, so `KlyDashboardPage` applies the URL after your `OnInitializedAsync` has already loaded the data. Apply the query yourself, as in step 1, and `SyncUrl` then finds nothing to change (applying is idempotent). Do it before:

- `DashboardPersistence.Attach`, which stores `FilterFingerprint()` with the handed-over data. If the prerender loaded with the filters of the URL and the interactive render started from the defaults, the fingerprints differ, the data is refused and every resource loads again. Both renders read the same URL, so applying it first makes them match.
- `LoadAsync`, so the first load uses the filters of the URL and not the defaults.
- Your `ChangedEvent` subscriptions, otherwise applying the URL starts a refresh of its own.

A filter that is disabled keeps its pair in the URL: `MergeQuery` leaves it alone, `ApplyQuery` remembers the value the URL gave it, and the filter takes that value when it is enabled, as long as the URL still has it. `QueryMatches` tells whether a query already says what `ToQuery` would write, ignoring order and encoding, which is how `SyncUrl` avoids rewriting a URL that only spells the same state differently. `SyncUrl` also keeps working when a route such as `/dash/{id}` gives the same component another address: the new URL is applied as the starting state.

Two dashboards on one page share one query string: give each page a `UrlPrefix` (`SyncUrl="true" UrlPrefix="sales."`) and pass the same prefix to `ToQuery`, `ApplyQuery` and `MergeQuery`.

## Drill down from a block

Goal: let the user pick a bar, a row or a chart point and filter the rest of the page by it.

`KlyDashboardBars.OnSelect`, `KlyDashboardTable.OnRowClick`, `KlyDashboardList.OnRowClick`, `KlyDashboardChart.OnSelect` and `KlyDashboardPlot.OnSelect` hand the picked item to your code. The blocks do not change a filter themselves: you decide what a pick means, usually by setting a filter of the controller.

```razor
<KlyDashboardBars Title="Revenue by region" Items="_regions" OnSelect="PickRegion" />
<KlyDashboardChart Title="Revenue" Categories="_months" Series="_series" OnSelect="PickPoint" />
<KlyDashboardTable Columns="_columns" Rows="_rows" OnRowClick="PickRow" />

@code {
    private void PickRegion(DashboardBarItem bar) => _dashboard.Controls.First(c => c.Key == "region").Value = bar.Label;

    private void PickPoint(DashboardChartSelection point) => _dashboard.Controls.First(c => c.Key == "month").Value = point.Category;

    private void PickRow(RegionRow row) => Nav.NavigateTo($"/regions/{row.Region}");
}
```

Every pick control takes the focus, works with Enter and Space, and has an accessible name:

- A bar of `KlyDashboardBars` becomes a button as a whole, with `aria-pressed` following `DashboardBarItem.Selected`.
- In `KlyDashboardTable`, the first cell of each row holds a button, and a click anywhere on the row does the same for the pointer. The row passed to `OnRowClick` is the item of `Rows`, whatever the sort.
- In `KlyDashboardList`, the label of a row becomes a button, and a click on the row does the same. A row with an `Href` keeps its link and raises nothing.
- In `KlyDashboardChart` the bars, points and slices are the choice: a click on one, or Enter or Space on the one the arrow keys are on, raises `OnSelect` (it uses `KlyChart.OnSelect` of Klyroo.Charts), the pointer turns into a hand over them and the keyboard hint says Enter selects. A pick is reported for the series it landed on, a comparison series included (its own key and value); from the keyboard (which names no series), or for a series with no value in that category, it is the first series that is not a comparison and has a value, and a category with nothing to pick is ignored. In .NET MAUI, a bar chart with a line series or with `ShowLabels` also has a button under the drawing for each category and series, comparison series left out.

## Translate or change the built-in texts

Goal: show the buttons, accessible names, empty and error states, column headers and relative times in the language of the user.

Every text of the blocks (Refresh, View as table, Download CSV, Expand, Retry, `No data for this period`, the alert badges, the `Category` column of a chart table, `Updated 5 min ago` and so on) comes from a `DashboardTexts` set chosen by the locale of Klyroo.UI: the one of an enclosing `KlyApp` or `KlyLocale` cascading value, then `KlyrooOptions.Locale`, then the current UI culture. There is one set per locale of `KlyLocales.All` in `DashboardLocales.Tables`. English, French and German are reviewed (`DashboardLocales.ReviewedCodes`); the other nine are drafts that wait for a native speaker.

Change a set in `AddKlyrooDashboard`, in code shared by the server and the WebAssembly client. The options live in the Klyroo.UI options: do not register a `KlyrooDashboardOptions` yourself, `AddKlyrooDashboard` throws if you did. `Texts` receives the set the locale resolves to, so `fr-CA` starts from `fr`:

```csharp
builder.Services.AddKlyrooDashboard(o => o
    .Texts("fr", t => t with
    {
        Refresh = "Rafraîchir",
        RelativeMinutes = n => $"il y a {n} minutes",
    })
    .Texts("en", t => t with { NoData = "Nothing to show" }));
```

A text that holds a number or a name is a function (`RelativeMinutes`, `ClearFilter`, `Updated`), so a language chooses its own plural forms and word order. The sets become read-only the first time a component renders, and `Texts` then throws `InvalidOperationException`.

The suffixes of the compact numbers are texts too: `CompactSuffixes` holds the ones of thousands, millions, billions and trillions, written right after the number (`12.5K` in English, `12,5 k` and `3,4 Md` in French, `12,5 Tsd.` in German, `4,2 млн` in Russian). Give a suffix its leading no-break space (`"\u00a0k"`) where the language sets one. Japanese and Chinese keep `K`, `M`, `B` and `T`: they group digits by ten thousand (万, 億), which a step of 1,000 cannot write. Outside a block, `DashboardFormat.FormatCompact(value, culture, DashboardLocales.Fr.CompactSuffixes)` writes the same text. `Points` is the text of a difference in percentage points (`+2.1 pts`, `+2,1 PP` in German), given the number and its written form.

```csharp
builder.Services.AddKlyrooDashboard(o => o.Texts("en", t => t with { CompactSuffixes = ["k", "M", "G", "T"] }));
```

Text you pass to the blocks (titles, labels, filter options, the placeholder of a filter) is never translated. The placeholder is `All` unless you give one, so pass `placeholder: "Toutes"` for a filter shown in French.

The options `DashboardFilterControl` creates for a `Boolean` or `Comparison` filter are texts of the set: `Yes`, `No`, `NoComparison`, `PreviousPeriod` and `PreviousYear`. The filter bar and the chips of a card write them in the locale; the values stay `true`, `false`, `none`, `previous` and `year`.

`Klyroo.Dashboard.Core` has no locale, so outside a block you say which words to use. Without them these methods write English:

```csharp
using System.Globalization;

var fr = DashboardLocales.Fr;
var french = CultureInfo.GetCultureInfo("fr-FR");

DashboardFormat.Format(2.1, DashboardFormatPreset.Points);                   // +2.1 pts
DashboardFormat.Format(fr, 2.1, DashboardFormatPreset.Points, french);       // +2,1 pts
DashboardFormat.Format(fr, 12_500, DashboardFormatPreset.Compact, french);   // 12,5 k
DashboardFormat.FormatRelativeTime(at, now, fr.RelativeTime);                // il y a 5 min

var compare = new DashboardFilterControl("compare", "Comparer", DashboardFilterKind.Comparison,
    defaultValues: ["previous"]);
var english = compare.Display;              // Previous period
var shown = compare.DisplayIn(fr);          // Période précédente
var options = compare.FilteredItemsIn(fr);  // Aucune comparaison, Période précédente, Année précédente
```

`RelativeTime` is a `DashboardRelativeTimeTexts`: `JustNow`, `Yesterday`, and a function for the minutes, the hours and the days. Change one with `fr.RelativeTime with { JustNow = "à l'instant" }`, or start from the English words with `new DashboardRelativeTimeTexts()`.

The words do not choose the separators: `Format(fr, 2.1, ...)` without a culture is `+2.1 pts`. See [Formatting and culture](concepts.md#formatting-and-culture) for what follows the culture and what does not.

## Test a dashboard

Goal: test the state logic without a renderer, and the blocks with bUnit.

The test project mirrors the repository's own: the Razor SDK, an executable output for xUnit v3, and the `xunit.v3` and `bunit` packages, plus a reference to `Klyroo.Dashboard`.

```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="xunit.v3" Version="4.0.4" />
    <PackageReference Include="bunit" Version="2.16.3" />
    <PackageReference Include="Klyroo.Dashboard" Version="0.2.0-preview.2" />
  </ItemGroup>
</Project>
```

The controller and the resources need no host, so a plain xUnit test covers the stages and the failure path:

```csharp
using Bunit;
using Klyroo.Dashboard;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public sealed class SalesDashboardTests
{
    [Fact]
    public async Task Failed_query_surfaces_the_message_and_recovers_on_retry()
    {
        var fail = true;
        var controller = new DashboardController("sales");
        var revenue = controller.RegisterResource(new DashboardResource<double>(
            "revenue",
            _ => fail ? throw new InvalidOperationException("Upstream timeout") : Task.FromResult(48_500.0)));

        await controller.RefreshAsync();
        Assert.Equal(DashboardResourceState.Error, controller.State);
        Assert.Equal("Upstream timeout", revenue.Error);

        fail = false;
        await revenue.RefreshAsync();
        Assert.Equal(DashboardResourceState.Ready, revenue.State);
        Assert.Equal(48_500.0, revenue.Data);
    }

    [Fact]
    public async Task Background_resources_wait_for_essential_ones()
    {
        var order = new List<string>();
        var controller = new DashboardController("sales");
        controller.RegisterResource(new DashboardResource<int>(
            "late", _ => { order.Add("background"); return Task.FromResult(0); }, DashboardQueryStage.Background));
        controller.RegisterResource(new DashboardResource<int>(
            "first", async _ => { await Task.Delay(20); order.Add("essential"); return 0; }));

        await controller.RefreshAsync();

        Assert.Equal(["essential", "background"], order);
    }
}
```

For components, register the services on the bUnit context first, then render. The components mark their parts with `data-slot` attributes, which the library's own tests select on:

```csharp
using Klyroo.Dashboard;

public sealed class SalesDashboardComponentTests : BunitContext
{
    public SalesDashboardComponentTests() => Services.AddKlyrooDashboard();

    [Fact]
    public void Stat_shows_the_change_against_the_previous_period()
    {
        var cut = Render<KlyDashboardStat>(p => p
            .Add(x => x.Label, "Revenue")
            .Add(x => x.Value, 120.0)
            .Add(x => x.Compare, 100.0));

        Assert.Contains("+20%", cut.Find("[data-slot=dashboard-stat-delta]").TextContent);
    }

    [Fact]
    public async Task Page_renders_loaded_blocks()
    {
        var controller = new DashboardController("sales");
        var summary = controller.RegisterResource(new DashboardResource<double>(
            "revenue", _ => Task.FromResult(48_500.0)));
        await controller.RefreshAsync();

        var cut = Render<KlyDashboardPage>(p => p
            .Add(x => x.Dashboard, controller)
            .Add(x => x.Title, "Sales")
            .AddChildContent<KlyDashboardStat>(s => s
                .Add(x => x.Source, summary)
                .Add(x => x.Label, "Revenue")
                .Add(x => x.Value, summary.Data)));

        Assert.Equal("Sales", cut.Find("[data-slot=dashboard-title]").TextContent);
        Assert.Contains("48.5K", cut.Find("[data-slot=dashboard-stat-value]").TextContent);
    }
}
```

Pass `Now` to `KlyDashboardFeed` in tests, since its day headings and relative times otherwise depend on the clock.
