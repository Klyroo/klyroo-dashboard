# DashboardTable

A sortable table of rows of your own type (KlyDashboardTable&lt;TRow>) and a ranked list (KlyDashboardList) with a value, a percentage and a change per row.

## Examples

### Sortable table

Each column reads its value from the row with a delegate (DashboardTableColumn.For), so a wrong type does not compile. The kind of a column is Text, Number, Delta, Percent or Bar, and defaults to Number for a number type and Text otherwise. A header click cycles the sort, a numeric column going descending first, and Sort is bound with @bind-Sort. Sorting runs in the component on the rows you pass, so sort and page large results on the server. Limit is applied after sorting, and OnRowClick makes the first cell of each row a button as well as the row clickable. Statically rendered the headers do not sort.

```razor demo="DashboardTableExample"
<div class="flex w-full flex-col gap-3">
    <KlyDashboardGrid>
        <KlyDashboardTable TRow="Customer" Title="Top customers" Subtitle="Click a header to sort, a row to pick it" Rows="_rows" Columns="_columns"
                           @bind-Sort="_sort" Limit="6" OnRowClick="Pick" />
    </KlyDashboardGrid>
    <p class="m-0 text-sm text-(--klyroo-text-muted)">
        Sort: @(_sort is null ? "none" : $"{_sort.Key}{(_sort.Descending ? " descending" : " ascending")}") · Picked: @(_picked ?? "nobody")
    </p>
</div>

@code {
    private sealed record Customer(string Name, string Region, double Revenue, int Orders, double Growth);

    private DashboardTableSort? _sort = new("revenue", true);
    private string? _picked;

    private static readonly IReadOnlyList<DashboardTableColumn<Customer>> _columns =
    [
        DashboardTableColumn.For<Customer, string>("name", "Customer", r => r.Name),
        DashboardTableColumn.For<Customer, string>("region", "Region", r => r.Region),
        DashboardTableColumn.For<Customer, double>("revenue", "Revenue", r => r.Revenue, DashboardFormatPreset.Compact, kind: DashboardTableColumnKind.Bar),
        DashboardTableColumn.For<Customer, int>("orders", "Orders", r => r.Orders, DashboardFormatPreset.Integer),
        DashboardTableColumn.For<Customer, double>("growth", "Growth", r => r.Growth, kind: DashboardTableColumnKind.Delta),
    ];

    private static readonly IReadOnlyList<Customer> _rows =
    [
        new("Northwind", "EMEA", 42_300, 310, 12.5), new("Contoso", "Americas", 36_400, 268, -4.0), new("Lumeco", "EMEA", 28_900, 201, 8.3),
        new("Globex", "Americas", 24_100, 190, 1.2), new("Umbrella", "APAC", 19_600, 143, 21.7), new("Hooli", "APAC", 15_200, 120, -9.8),
        new("Initech", "Americas", 11_400, 88, 3.4), new("Fabrikam", "EMEA", 8_700, 61, 0.0),
    ];

    private void Pick(Customer row) => _picked = row.Name;
}
```

### Ranked list

Each DashboardListItem has a label, a description, a value formatted with Format, a Percent, a Delta (green at zero or above, red below) and LeadingText in a circle. With OnRowClick the label of every row without an Href is a button, and Selected marks a row, which the page keeps.

```razor demo="DashboardListExample"
<div class="flex w-full flex-col gap-3">
    <KlyDashboardGrid>
        <KlyDashboardList Title="Top products" Subtitle="Pick a row" Span="12" Items="Items()" Format="DashboardFormatPreset.Compact" OnRowClick="Pick" />
    </KlyDashboardGrid>
    <p class="m-0 text-sm text-(--klyroo-text-muted)">Picked: @(_picked ?? "nothing")</p>
</div>

@code {
    private static readonly IReadOnlyList<DashboardListItem> _items =
    [
        new("Desk lamp", "Lighting", Value: 18_400, Percent: 34, Delta: 12.5, LeadingText: "1"),
        new("Standing desk", "Furniture", Value: 15_900, Percent: 29, Delta: -3.2, LeadingText: "2"),
        new("Monitor arm", "Accessories", Value: 9_300, Percent: 17, Delta: 0, LeadingText: "3"),
        new("Cable tray", "Accessories", Value: 4_100, Percent: 8, LeadingText: "4"),
    ];

    private string? _picked;

    private IReadOnlyList<DashboardListItem> Items() => [.. _items.Select(i => i with { Selected = i.Label == _picked })];

    private void Pick(DashboardListItem item) => _picked = item.Label;
}
```

### Pages of rows

PageSize draws 25 of the 60 rows, with the page buttons of KlyPagination under the table, named Pages of Stores. The pages split the rows after the sort, and a new sort goes back to page 1; Page and Sort are bound, so the line under the table follows them.

```razor demo="DashboardTablePagedExample"
<div class="flex w-full flex-col gap-3" data-testid="dashboard-table-paged">
    <KlyDashboardGrid>
        <KlyDashboardTable TRow="Store" Title="Stores" Subtitle="60 stores, 25 per page" Rows="_rows" Columns="_columns"
                           PageSize="25" @bind-Page="_page" @bind-Sort="_sort" />
    </KlyDashboardGrid>
    <p class="m-0 text-sm text-(--klyroo-text-muted)" data-testid="dashboard-table-paged-state">
        Page @_page · Sort: @(_sort is null ? "none" : $"{_sort.Key}{(_sort.Descending ? " descending" : " ascending")}")
    </p>
</div>

@code {
    private sealed record Store(string Name, int Number, double Revenue);

    private int _page = 1;
    private DashboardTableSort? _sort;

    private static readonly IReadOnlyList<DashboardTableColumn<Store>> _columns =
    [
        DashboardTableColumn.For<Store, string>("name", "Store", r => r.Name),
        DashboardTableColumn.For<Store, int>("number", "Number", r => r.Number, DashboardFormatPreset.Integer),
        DashboardTableColumn.For<Store, double>("revenue", "Revenue", r => r.Revenue, DashboardFormatPreset.Compact),
    ];

    // Revenue goes down with the number, so a sort by revenue reverses the order of the stores.
    private static readonly IReadOnlyList<Store> _rows = [.. Enumerable.Range(1, 60).Select(i => new Store($"Store {i:00}", i, 100_000 - i * 1_000))];
}
```

## API

### `KlyDashboardTable<TRow>`

A table over rows of your own type, with typed columns (text, number, delta, percent, bar) and click-to-sort headers.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Columns` | `IReadOnlyList<DashboardTableColumn<TRow>>` |  | The column definitions, in display order. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Limit` | `int?` |  | The maximum number of rows shown, applied after sorting. The CSV export holds the same rows. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `Page` (`@bind-Page`) | `int` | `1` | The page shown, from 1, when PageSize is set. The table updates it itself when a page button is clicked, and goes back to page 1 when the sort changes; PageChanged reports both. A page past the last one shows the last page. |
| `PageSize` | `int?` |  | Opt-in: the number of rows on a page. The rows (sorted, then cut at Limit ) are split into pages of this size, with the page buttons of KlyPagination under the table once there is more than one page, so a table of thousands of rows draws one page of them. null (the default) or 0 shows every row. The bar scale and the CSV export still cover every row, not only the page. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Rows` | `IReadOnlyList<TRow>` |  | The rows. Each column reads its value from the row with its own delegate ( Boolean) ), and a null value shows the missing-value placeholder. Blazor infers TRow from this list or from Columns . |
| `Sort` (`@bind-Sort`) | `DashboardTableSort` |  | The active sort. The table updates it itself when a header is clicked, and SortChanged reports the change. Numeric columns sort descending first, then ascending, then unsorted. Empty cells always come last. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `12` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 12. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `Title` | `string` |  | The heading of the block. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnRowClick` | `EventCallback<TRow>` | Called with the row (the item of Rows ) when the user picks it. The first cell of each row is then a button, so the choice works with the keyboard and with a screen reader, and a click anywhere on the row does the same for the pointer. Use it to drill down, for example by setting a filter of the DashboardController . |

### `KlyDashboardList`

A ranked list of rows with an optional value, percentage and delta.

#### Parameters

| Name | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `Card` | `bool` | `true` | Whether the block draws its own surface (border, background and shadow; only the background in a panels grid). Defaults to true . |
| `Class` | `string` |  | Classes added to the root element, merged last so they win over the theme. |
| `Currency` | `string` |  | The ISO 4217 code of the currency ( EUR , USD ) when Format is Currency . The currency of the page culture when null . |
| `Format` | `DashboardFormatPreset` | `DashboardFormatPreset.Number` | How the row values are formatted. Values: `Number`, `Integer`, `Decimal`, `Compact`, `Percent`, `Ratio`, `Delta`, `Points`, `Signed`, `Currency`. |
| `Formatter` | `Func<Double, string>` |  | Writes the values instead of Format , as a chart's valueFormatter does, v => v.ToString("0.00 kg") . It is not called for a missing, NaN or infinite value, which shows the placeholder. |
| `Freshness` | `bool?` |  | Shows an Updated footer built from Source.UpdatedAt . When null , the value of the enclosing KlyDashboardGrid.Freshness applies, or false outside a grid. |
| `Items` | `IReadOnlyList<DashboardListItem>` |  | The rows, in display order. |
| `Limit` | `int?` |  | The maximum number of rows shown. The table view and the CSV export hold the same rows. |
| `Menu` | `bool?` |  | Shows the View as table, Download CSV and Expand buttons in the header once the content is displayed. Download CSV saves the block's table as a CSV file named after the title. When null , the value of the enclosing KlyDashboardGrid.Menu applies, or false outside a grid. |
| `RenderKey` | `object` |  | Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the UpdatedAt of the source the data comes from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field) renders the block again only when the key is not equal to the one of the last render ( Object) ), or when its Source changed state, its locale, its culture or its Class changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog. , the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a version, a date or a record, not the list you change in place. The Updated footer of a card is written when the card renders, so with a key it is refreshed when the source loads again, not by the other renders of the page. |
| `Source` | `IDashboardSource` |  | The resource whose state drives the block: a skeleton while it loads, an error message with a retry button, then the content. The block does not read Data from it, so pass the data through the other parameters. Without a source the content renders immediately. |
| `Span` | `int` | `6` | Width of the block in columns of the grid, clamped between 1 and the Columns of the enclosing KlyDashboardGrid (12 outside a grid). Defaults to 6. |
| `Subtitle` | `string` |  | A secondary line under the title. |
| `Title` | `string` |  | The heading of the block. |

#### Events

| Name | Type | Description |
| :--- | :--- | :--- |
| `OnRowClick` | `EventCallback<DashboardListItem>` | Called with the row when the user picks it. The label of each row without an Href is then a button, so the choice works with the keyboard and with a screen reader, aria-pressed follows Selected , and a click anywhere on the row does the same for the pointer. A row with an Href keeps its link and does not raise this event. Use it to drill down, for example by setting a filter of the DashboardController . |
