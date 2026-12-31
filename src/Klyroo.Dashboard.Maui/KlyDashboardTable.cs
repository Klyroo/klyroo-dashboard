namespace Klyroo.Dashboard.Maui;

/// <summary>
/// A table over rows of your own type, with typed columns (text, number, delta, percent, bar) and tap-to-sort headers. It scrolls sideways when it is wider than the card.
/// Its columns are the ones of <see cref="DashboardTableColumn.For{TRow, TValue}"/>, the same as the Blazor table.
/// </summary>
/// <typeparam name="TRow">The row type.</typeparam>
public class KlyDashboardTable<TRow> : KlyDashboardCard
{
    /// <summary>Identifies <see cref="Columns"/>.</summary>
    public static readonly BindableProperty ColumnsProperty = Prop<IReadOnlyList<DashboardTableColumn<TRow>>?>(nameof(Columns), null);
    /// <summary>Identifies <see cref="Rows"/>.</summary>
    public static readonly BindableProperty RowsProperty = Prop<IReadOnlyList<TRow>?>(nameof(Rows), null);
    /// <summary>Identifies <see cref="Sort"/>.</summary>
    public static readonly BindableProperty SortProperty = Prop<DashboardTableSort?>(nameof(Sort), null);
    /// <summary>Identifies <see cref="Limit"/>.</summary>
    public static readonly BindableProperty LimitProperty = Prop<int?>(nameof(Limit), null);
    /// <summary>Identifies <see cref="PageSize"/>.</summary>
    public static readonly BindableProperty PageSizeProperty = Prop<int?>(nameof(PageSize), null);
    /// <summary>Identifies <see cref="Page"/>.</summary>
    public static readonly BindableProperty PageProperty = BindableProperty.Create(nameof(Page), typeof(int), typeof(KlyDashboardTable<TRow>), 1, BindingMode.TwoWay, propertyChanged: (b, _, _) => ((KlyDashboardTable<TRow>)b).InvalidateContent());

    private EventHandler<TRow>? _rowClicked;

    /// <summary>Creates the block.</summary>
    public KlyDashboardTable()
    {
        Skeleton = DashboardSkeletonKind.Table;
        ViewAsTable = false;
        Tabulate = BuildDataTable;
    }

    /// <summary>Raised when the sort changes, with <see langword="null"/> when the sort is cleared.</summary>
    public event EventHandler<DashboardTableSort?>? SortChanged;

    /// <summary>Raised with the new page number when the user picks a page or the sort sends the table back to page 1.</summary>
    public event EventHandler<int>? PageChanged;

    /// <summary>
    /// Raised with the row (the item of <see cref="Rows"/>) when the user picks it. The whole row is then a button, so the choice works with a screen reader and a keyboard.
    /// Use it to drill down, for example by setting a filter of the <see cref="DashboardController"/>.
    /// </summary>
    public event EventHandler<TRow>? RowClicked
    {
        add
        {
            _rowClicked += value;
            InvalidateContent();
        }
        remove
        {
            _rowClicked -= value;
            InvalidateContent();
        }
    }

    /// <summary>The column definitions, in display order.</summary>
    public IReadOnlyList<DashboardTableColumn<TRow>>? Columns { get => (IReadOnlyList<DashboardTableColumn<TRow>>?)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }

    /// <summary>The rows. Each column reads its value from the row with its own delegate (<see cref="DashboardTableColumn.For{TRow, TValue}"/>), and a <see langword="null"/> value shows the missing-value placeholder.</summary>
    public IReadOnlyList<TRow>? Rows { get => (IReadOnlyList<TRow>?)GetValue(RowsProperty); set => SetValue(RowsProperty, value); }

    /// <summary>The active sort. The table updates it itself when a header is tapped, and <see cref="SortChanged"/> reports the change. Numeric columns sort descending first, then ascending, then unsorted. Empty cells always come last.</summary>
    public DashboardTableSort? Sort { get => (DashboardTableSort?)GetValue(SortProperty); set => SetValue(SortProperty, value); }

    /// <summary>The maximum number of rows shown, applied after sorting. The CSV export holds the same rows.</summary>
    public int? Limit { get => (int?)GetValue(LimitProperty); set => SetValue(LimitProperty, value); }

    /// <summary>
    /// Opt-in: the number of rows on a page. The rows (sorted, then cut at <see cref="Limit"/>) are split into pages of this size, with the page buttons of
    /// <see cref="KlyPagination"/> under the table once there is more than one page: every cell is a native view, so a table of thousands of rows builds one page of them.
    /// <see langword="null"/> (the default) or 0 shows every row. The bar scale and the CSV export still cover every row.
    /// </summary>
    public int? PageSize { get => (int?)GetValue(PageSizeProperty); set => SetValue(PageSizeProperty, value); }

    /// <summary>The page shown, from 1, when <see cref="PageSize"/> is set; two-way bindable. The table updates it when a page button is tapped and goes back to page 1 when the sort changes; <see cref="PageChanged"/> reports both. A page past the last one shows the last page.</summary>
    public int Page { get => (int)GetValue(PageProperty); set => SetValue(PageProperty, value); }

    /// <summary>The number of pages of <paramref name="rows"/> rows: 1 without <see cref="PageSize"/>.</summary>
    internal int PageCount(int rows) => PageSize is > 0 && rows > 0 ? (rows + PageSize.Value - 1) / PageSize.Value : 1;

    /// <summary>The rows of the page shown, out of the sorted and limited <paramref name="rows"/>.</summary>
    internal IReadOnlyList<TRow> PageRows(IReadOnlyList<TRow> rows)
    {
        var pages = PageCount(rows.Count);
        if (PageSize is not > 0 || pages <= 1) return rows;
        var size = PageSize.Value;
        var start = (Math.Clamp(Page, 1, pages) - 1) * size;
        return rows.Skip(start).Take(size).ToList();
    }

    /// <summary>The page buttons of the last build, or <see langword="null"/> when the rows fit on one page.</summary>
    internal KlyPagination? Pagination { get; private set; }

    /// <summary>The rows in the order of <see cref="Sort"/>. Rows without a value come last, whatever the direction, and the sort is stable.</summary>
    internal IReadOnlyList<TRow> SortedRows
    {
        get
        {
            if (Rows is not { Count: > 0 } rows) return [];
            if (Sort is not { } sort || Columns is null) return rows;
            var column = Columns.FirstOrDefault(c => c.Key == sort.Key);
            if (column is null) return rows;

            var comparer = Comparer<TRow>.Create((a, b) => sort.Descending ? -column.Compare(a, b) : column.Compare(a, b));
            var sorted = rows.Where(r => !column.IsMissing(r)).Order(comparer).ToList();
            sorted.AddRange(rows.Where(column.IsMissing));
            return sorted;
        }
    }

    /// <summary>The rows shown: the sorted rows, cut at <see cref="Limit"/>.</summary>
    internal IReadOnlyList<TRow> SortedAndLimitedRows => Limit is > 0 ? SortedRows.Take(Limit.Value).ToList() : SortedRows;

    /// <summary>Moves the sort on from a header: a new column sorts in its natural order (descending for numbers), the same column again reverses it, and once more clears it.</summary>
    internal void CycleSort(DashboardTableColumn<TRow> column)
    {
        var naturalDescending = column.IsNumeric;
        if (Sort?.Key != column.Key) Sort = new DashboardTableSort(column.Key, naturalDescending);
        else if (Sort.Descending == naturalDescending) Sort = new DashboardTableSort(column.Key, !naturalDescending);
        else Sort = null;
        SortChanged?.Invoke(this, Sort);
        // The first rows of the new order are on the first page.
        if (PageSize is > 0 && Page != 1)
        {
            Page = 1;
            PageChanged?.Invoke(this, 1);
        }
    }

    /// <inheritdoc />
    protected override void OnRefreshing()
    {
        var empty = Rows is not { Count: > 0 };
        if (IsEmpty != empty) IsEmpty = empty;
    }

    /// <inheritdoc />
    protected override View? BuildBody()
    {
        var grid = new Grid { ColumnSpacing = 0, RowSpacing = 0 };
        var columns = Columns ?? [];
        DashboardTableView.AddColumns(grid, columns.Count);

        var headerRow = DashboardTableView.NextRow(grid);
        for (var c = 0; c < columns.Count; c++) grid.Add(BuildHeader(columns[c]), c, headerRow);
        DashboardTableView.AddDivider(grid, columns.Count);

        var all = SortedAndLimitedRows;
        var rows = PageRows(all);
        for (var r = 0; r < rows.Count; r++)
        {
            var rowIndex = DashboardTableView.NextRow(grid);
            var row = rows[r];
            for (var c = 0; c < columns.Count; c++)
            {
                var cell = BuildCell(columns[c], row);
                cell.InputTransparent = _rowClicked is not null;
                grid.Add(cell, c, rowIndex);
            }
            if (_rowClicked is not null && columns.Count > 0)
            {
                // The whole row is one native button laid over its cells; it is named by the first cell.
                var button = new KlyButton { Block = true, Variant = KlyButtonVariant.Ghost, Color = KlyColor.Neutral, Padding = new Thickness(0), MinimumHeightRequest = 40, Text = string.Empty };
                SemanticProperties.SetDescription(button, columns[0].IsMissing(row) ? DashboardFormat.MissingValue : columns[0].Display(row, FormatCulture) ?? string.Empty);
                var current = row;
                button.Clicked += (_, _) => _rowClicked?.Invoke(this, current);
                grid.Add(button, 0, rowIndex);
                grid.SetColumnSpan(button, columns.Count);
            }
            if (r < rows.Count - 1) DashboardTableView.AddDivider(grid, columns.Count);
        }
        var scroll = new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = grid };
        var pages = PageCount(all.Count);
        if (pages <= 1)
        {
            Pagination = null;
            return scroll;
        }

        var pagination = new KlyPagination { Total = all.Count, PageSize = PageSize!.Value, Page = Math.Clamp(Page, 1, pages), Size = KlySize.Sm, HorizontalOptions = LayoutOptions.End };
        if (!string.IsNullOrEmpty(Title)) pagination.AccessibleName = Texts.TablePages(Title);
        pagination.PageChanged += (_, page) =>
        {
            if (page == Page) return;
            Page = page;
            PageChanged?.Invoke(this, page);
        };
        Pagination = pagination;
        return new VerticalStackLayout { Spacing = 8, Children = { scroll, pagination } };
    }

    private View BuildHeader(DashboardTableColumn<TRow> column)
    {
        if (!column.Sortable) return DashboardTableView.Cell(column.Label, column.IsNumeric, KlyMauiTheme.TextMuted, FontAttributes.Bold);
        var arrow = Sort?.Key == column.Key ? (Sort.Descending ? " ↓" : " ↑") : string.Empty;
        var button = new KlyButton
        {
            Text = column.Label + arrow,
            Color = KlyColor.Neutral,
            Variant = KlyButtonVariant.Ghost,
            Size = KlySize.Xs,
            MinimumHeightRequest = 40,
            FontAttributes = FontAttributes.Bold,
            HorizontalOptions = column.IsNumeric ? LayoutOptions.End : LayoutOptions.Start,
        };
        button.Clicked += (_, _) => CycleSort(column);
        return button;
    }

    private View BuildCell(DashboardTableColumn<TRow> column, TRow row)
    {
        var numeric = column.IsNumeric;
        if (column.IsMissing(row)) return DashboardTableView.Cell(DashboardFormat.MissingValue, numeric, KlyMauiTheme.TextDimmed, FontAttributes.None);
        if (column.Number(row) is { } number)
        {
            switch (column.Kind)
            {
                case DashboardTableColumnKind.Delta:
                {
                    var good = column.InvertDelta ? number < 0 : number > 0;
                    return DashboardTableView.Cell(DashboardFormat.Format(number, DashboardFormatPreset.Delta, FormatCulture), numeric, DashboardParts.DeltaText(number, good), FontAttributes.Bold);
                }
                case DashboardTableColumnKind.Percent:
                    return DashboardTableView.Cell(DashboardFormat.Format(number, DashboardFormatPreset.Percent, FormatCulture), numeric, KlyMauiTheme.Text, FontAttributes.None);
                case DashboardTableColumnKind.Bar:
                    return BuildBarCell(column, number);
                case DashboardTableColumnKind.Number:
                    return DashboardTableView.Cell(DashboardFormat.FormatWith(number, column.Formatter, column.Format, FormatCulture, column.Currency, Texts.CompactSuffixes), numeric, KlyMauiTheme.Text, FontAttributes.None);
            }
        }
        return DashboardTableView.Cell(column.Display(row, FormatCulture) ?? DashboardFormat.MissingValue, numeric, KlyMauiTheme.Text, FontAttributes.None);
    }

    // A number with a bar of 64 by 6: the scale includes zero, so a zero has no bar and a negative value extends to the left of a zero line.
    private View BuildBarCell(DashboardTableColumn<TRow> column, double number)
    {
        var (lo, hi) = ColumnScale(column);
        var (left, width) = DashboardBarGeometry.Segment(number, lo, hi);
        var cell = new HorizontalStackLayout { Spacing = 8, Padding = new Thickness(10, 6), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Center };
        var text = DashboardParts.NewLabel(12, KlyMauiTheme.Text, lineBreak: LineBreakMode.NoWrap);
        text.Text = DashboardFormat.FormatWith(number, column.Formatter, column.Format, FormatCulture, column.Currency, Texts.CompactSuffixes);
        text.VerticalOptions = LayoutOptions.Center;
        cell.Add(text);
        cell.Add(new DashboardBarView(6)
        {
            WidthRequest = 64,
            Left = left,
            Length = width,
            ZeroPercent = lo < 0 ? DashboardBarGeometry.Zero(lo, hi) : null,
        });
        return cell;
    }

    private (double Lo, double Hi) ColumnScale(DashboardTableColumn<TRow> column)
    {
        var values = new List<double>();
        foreach (var row in Rows ?? [])
        {
            if (column.Number(row) is { } value) values.Add(value);
        }
        return DashboardBarGeometry.Domain(values);
    }

    private DashboardDataTable BuildDataTable()
    {
        var columns = (Columns ?? []).Select(c => new DashboardDataColumn(c.Key, c.Label, c.IsNumeric)).ToList();
        var rows = SortedAndLimitedRows.Select(r =>
        {
            var cells = new Dictionary<string, string?>();
            foreach (var column in Columns ?? [])
            {
                cells[column.Key] = column.Number(r) is { } d && column.IsNumeric ? DashboardFormat.FormatInvariant(d) : column.DisplayInvariant(r);
            }
            return (IReadOnlyDictionary<string, string?>)cells;
        }).ToList();
        return new DashboardDataTable(columns, rows);
    }

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(KlyDashboardTable<TRow>), defaultValue, propertyChanged: (b, _, _) => ((KlyDashboardTable<TRow>)b).InvalidateContent());
}
