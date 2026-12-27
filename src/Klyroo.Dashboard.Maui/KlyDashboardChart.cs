namespace Klyroo.Dashboard.Maui;

/// <summary>
/// A chart over categories, times or numbers: grouped bars, lines, areas, a donut of the first series, or a scatter of dots and bubbles, with reference lines and bands, a legend and optional totals. The drawing is <see cref="KlyChart{TItem, TIndex}"/> of Klyroo.UI.Maui
/// (axes, gridlines, a tooltip under the finger, a description for a screen reader). A bar chart with a line series over the bars, or with <see cref="ShowLabels"/>, is a drawing of
/// its own that <see cref="KlyChart{TItem, TIndex}"/> cannot do: bars and lines from a zero baseline, with no axes or gridlines.
/// </summary>
public class KlyDashboardChart : KlyDashboardCard
{
    /// <summary>Identifies <see cref="Type"/>.</summary>
    public static readonly BindableProperty TypeProperty = Prop(nameof(Type), DashboardChartType.Bar);
    /// <summary>Identifies <see cref="Categories"/>.</summary>
    public static readonly BindableProperty CategoriesProperty = Prop<IReadOnlyList<string>?>(nameof(Categories), null);
    /// <summary>Identifies <see cref="Series"/>.</summary>
    public static readonly BindableProperty SeriesProperty = Prop<IReadOnlyList<DashboardChartSeries>?>(nameof(Series), null);
    /// <summary>Identifies <see cref="Format"/>.</summary>
    public static readonly BindableProperty FormatProperty = Prop(nameof(Format), DashboardFormatPreset.Number);
    /// <summary>Identifies <see cref="Formatter"/>.</summary>
    public static readonly BindableProperty FormatterProperty = Prop<Func<double, string>?>(nameof(Formatter), null);
    /// <summary>Identifies <see cref="Currency"/>.</summary>
    public static readonly BindableProperty CurrencyProperty = Prop<string?>(nameof(Currency), null);
    /// <summary>Identifies <see cref="PlotHeight"/>.</summary>
    public static readonly BindableProperty PlotHeightProperty = Prop(nameof(PlotHeight), 220);
    /// <summary>Identifies <see cref="ShowLegend"/>.</summary>
    public static readonly BindableProperty ShowLegendProperty = Prop(nameof(ShowLegend), true);
    /// <summary>Identifies <see cref="ShowLabels"/>.</summary>
    public static readonly BindableProperty ShowLabelsProperty = Prop(nameof(ShowLabels), false);
    /// <summary>Identifies <see cref="Totals"/>.</summary>
    public static readonly BindableProperty TotalsProperty = Prop(nameof(Totals), DashboardChartTotals.None);
    /// <summary>Identifies <see cref="Stacked"/>.</summary>
    public static readonly BindableProperty StackedProperty = Prop(nameof(Stacked), false);
    /// <summary>Identifies <see cref="Horizontal"/>.</summary>
    public static readonly BindableProperty HorizontalProperty = Prop(nameof(Horizontal), false);
    /// <summary>Identifies <see cref="MaxPoints"/>.</summary>
    public static readonly BindableProperty MaxPointsProperty = Prop<int?>(nameof(MaxPoints), null);
    /// <summary>Identifies <see cref="Times"/>.</summary>
    public static readonly BindableProperty TimesProperty = Prop<IReadOnlyList<DateTime>?>(nameof(Times), null);
    /// <summary>Identifies <see cref="XValues"/>.</summary>
    public static readonly BindableProperty XValuesProperty = Prop<IReadOnlyList<double>?>(nameof(XValues), null);
    /// <summary>Identifies <see cref="TimeGap"/>.</summary>
    public static readonly BindableProperty TimeGapProperty = Prop<TimeSpan?>(nameof(TimeGap), null);
    /// <summary>Identifies <see cref="References"/>.</summary>
    public static readonly BindableProperty ReferencesProperty = Prop<IReadOnlyList<DashboardChartReference>?>(nameof(References), null);
    /// <summary>Identifies <see cref="IndexReferences"/>.</summary>
    public static readonly BindableProperty IndexReferencesProperty = Prop<IReadOnlyList<DashboardChartIndexReference>?>(nameof(IndexReferences), null);
    /// <summary>Identifies <see cref="XLabel"/>.</summary>
    public static readonly BindableProperty XLabelProperty = Prop<string?>(nameof(XLabel), null);
    /// <summary>Identifies <see cref="YLabel"/>.</summary>
    public static readonly BindableProperty YLabelProperty = Prop<string?>(nameof(YLabel), null);

    private readonly DashboardCompactChart _compact = new();
    private EventHandler<DashboardChartSelection>? _selected;

    /// <summary>Creates a chart.</summary>
    public KlyDashboardChart()
    {
        Span = 8;
        Tabulate = BuildDataTable;
    }

    /// <summary>
    /// Raised with the category, the series key and the value when the user picks a data point. In the drawing of <see cref="KlyChart{TItem, TIndex}"/> the bars, points and slices themselves
    /// are the choice: a pick is reported for the series it landed on, a comparison series included; when the series cannot be told, or has no value in that category, it is the first series that is not
    /// a comparison and has a value, and a category with nothing to pick is ignored. The compact drawing has no selectable marks: a group of buttons under it offers one per category and series
    /// (one per slice for a donut, comparison series left out). Use it to drill down, for example by setting a filter of the <see cref="DashboardController"/>.
    /// </summary>
    public event EventHandler<DashboardChartSelection>? Selected
    {
        add
        {
            _selected += value;
            InvalidateContent();
        }
        remove
        {
            _selected -= value;
            InvalidateContent();
        }
    }

    /// <summary>
    /// The chart type: <see cref="DashboardChartType.Bar"/> (the default) draws one bar per series in each category, side by side; <see cref="DashboardChartType.Line"/> draws every series as a line;
    /// <see cref="DashboardChartType.Area"/> draws every series as a line with the area under it filled; <see cref="DashboardChartType.Donut"/> draws the first series that is not a comparison as a ring of
    /// slices, one per category, with the total in the middle; <see cref="DashboardChartType.Scatter"/> draws one mark per value, placed by the <see cref="XValues"/> or <see cref="Times"/> of its
    /// category across and its value up (bubbles for a series with <see cref="DashboardChartSeries.Sizes"/>). In a bar chart, a series whose <see cref="DashboardChartSeries.Type"/> is <see cref="DashboardChartSeriesType.Line"/> is drawn as a line over the bars.
    /// The type also picks the loading skeleton.
    /// </summary>
    public DashboardChartType Type { get => (DashboardChartType)GetValue(TypeProperty); set => SetValue(TypeProperty, value); }

    /// <summary>The labels of the horizontal axis, one per category, or the slices of a donut. With <see cref="Times"/> or <see cref="XValues"/> they are optional: they then name the rows in the table view and in <see cref="Selected"/>, and a row without a label is named by its time or number.</summary>
    public IReadOnlyList<string>? Categories { get => (IReadOnlyList<string>?)GetValue(CategoriesProperty); set => SetValue(CategoriesProperty, value); }

    /// <summary>The data series, all drawn (a donut draws the first one that is not a comparison) and all in the table view. Each series takes the next chart color of Klyroo.UI (<c>chart-1</c> to <c>chart-6</c>, then neutral); comparison series are muted.</summary>
    public IReadOnlyList<DashboardChartSeries>? Series { get => (IReadOnlyList<DashboardChartSeries>?)GetValue(SeriesProperty); set => SetValue(SeriesProperty, value); }

    /// <summary>How the values of labels, tooltips, totals and the table view are formatted.</summary>
    public DashboardFormatPreset Format { get => (DashboardFormatPreset)GetValue(FormatProperty); set => SetValue(FormatProperty, value); }

    /// <summary>Writes the values instead of <see cref="Format"/>, as a chart's <c>valueFormatter</c> does, <c>v =&gt; v.ToString("0.00 kg")</c>. It is not called for a missing, <c>NaN</c> or infinite value, which shows the placeholder.</summary>
    public Func<double, string>? Formatter { get => (Func<double, string>?)GetValue(FormatterProperty); set => SetValue(FormatterProperty, value); }

    /// <summary>The ISO 4217 code of the currency (<c>EUR</c>, <c>USD</c>) when <see cref="Format"/> is <see cref="DashboardFormatPreset.Currency"/>. The currency of the culture when <see langword="null"/>.</summary>
    public string? Currency { get => (string?)GetValue(CurrencyProperty); set => SetValue(CurrencyProperty, value); }

    /// <summary>The height of the drawing in device units (<c>Height</c> in the Blazor component, which a native view already has). A donut is as wide as it is high, between 96 and 240. Defaults to 220.</summary>
    public int PlotHeight { get => (int)GetValue(PlotHeightProperty); set => SetValue(PlotHeightProperty, value); }

    /// <summary>Shows the legend: the series, or the slices with their value for a donut. Defaults to <see langword="true"/>.</summary>
    public bool ShowLegend { get => (bool)GetValue(ShowLegendProperty); set => SetValue(ShowLegendProperty, value); }

    /// <summary>Shows the formatted value above each bar (below a negative one). Lines, areas and donuts show their values in the tooltip. It switches the chart to the compact drawing.</summary>
    public bool ShowLabels { get => (bool)GetValue(ShowLabelsProperty); set => SetValue(ShowLabelsProperty, value); }

    /// <summary>The totals row: <see cref="DashboardChartTotals.Average"/> shows the average of each series, <see cref="DashboardChartTotals.Sum"/> the sum. Comparison series are left out, and a series without a finite value shows the missing-value placeholder. <see cref="DashboardChartTotals.None"/>, the default, shows nothing.</summary>
    public DashboardChartTotals Totals { get => (DashboardChartTotals)GetValue(TotalsProperty); set => SetValue(TotalsProperty, value); }

    /// <summary>Stacks the series of a <c>bar</c> or <c>area</c> chart instead of drawing them side by side or over one another. Comparison series are stacked too, so leave them out of a stacked chart.</summary>
    public bool Stacked { get => (bool)GetValue(StackedProperty); set => SetValue(StackedProperty, value); }

    /// <summary>Draws the bars of a <c>bar</c> chart along the horizontal axis, with the categories on the vertical one.</summary>
    public bool Horizontal { get => (bool)GetValue(HorizontalProperty); set => SetValue(HorizontalProperty, value); }

    /// <summary>
    /// Opt-in: the number of categories drawn at most, about (at least 3; 500 suits most charts). Above it, the bars, lines and areas are drawn for the categories the
    /// Largest-Triangle-Three-Buckets algorithm keeps in each series (<see cref="DashboardSampling.Categories"/>): the first and the last, the peaks and the troughs, and a
    /// gap where a series has one. The table view, the CSV export and <see cref="Totals"/> still use every category, and a donut is never sampled. <see langword="null"/>
    /// (the default) draws every category.
    /// </summary>
    public int? MaxPoints { get => (int?)GetValue(MaxPointsProperty); set => SetValue(MaxPointsProperty, value); }

    /// <summary>
    /// Opt-in: the time of each category, which places the bars, lines, areas or scatter marks at their date and time instead of in even slots, so a missing day leaves a wider gap,
    /// with ticks on whole minutes, hours, days, weeks, months or years labeled for the culture. <see cref="Categories"/> may name the rows, else they are named by their time. The table
    /// view writes the time in ISO 8601. The compact drawing and a donut keep even slots. Takes precedence over <see cref="XValues"/>. <see langword="null"/> (the default) keeps the even slots.
    /// </summary>
    public IReadOnlyList<DateTime>? Times { get => (IReadOnlyList<DateTime>?)GetValue(TimesProperty); set => SetValue(TimesProperty, value); }

    /// <summary>
    /// Opt-in: the number of each category, which places it along the horizontal axis by value on nice ticks: the x of a <see cref="DashboardChartType.Scatter"/> chart, or a numeric axis for a
    /// line, area or bar chart. A <c>NaN</c> or infinite number leaves its category out of the drawing. The table view gets an <c>x</c> column. <see langword="null"/> (the default) keeps the even slots.
    /// </summary>
    public IReadOnlyList<double>? XValues { get => (IReadOnlyList<double>?)GetValue(XValuesProperty); set => SetValue(XValuesProperty, value); }

    /// <summary>With <see cref="Times"/>, the longest time between two neighboring categories that a line or an area still joins: farther apart, it breaks. <see langword="null"/> (the default) joins every neighbor.</summary>
    public TimeSpan? TimeGap { get => (TimeSpan?)GetValue(TimeGapProperty); set => SetValue(TimeGapProperty, value); }

    /// <summary>Opt-in: lines at a value and bands between two values on the value axis, which stretches to include them. The description of the chart names them. The compact drawing and a donut leave them out.</summary>
    public IReadOnlyList<DashboardChartReference>? References { get => (IReadOnlyList<DashboardChartReference>?)GetValue(ReferencesProperty); set => SetValue(ReferencesProperty, value); }

    /// <summary>Opt-in: lines and bands across the categories, at a <c>Time</c> with <see cref="Times"/>, an <c>X</c> with <see cref="XValues"/>, a <c>Category</c> otherwise. The compact drawing and a donut leave them out.</summary>
    public IReadOnlyList<DashboardChartIndexReference>? IndexReferences { get => (IReadOnlyList<DashboardChartIndexReference>?)GetValue(IndexReferencesProperty); set => SetValue(IndexReferencesProperty, value); }

    /// <summary>The title of the horizontal axis, and the header of the time or <c>x</c> column of the table view. The tooltip of a scatter mark names its number with it.</summary>
    public string? XLabel { get => (string?)GetValue(XLabelProperty); set => SetValue(XLabelProperty, value); }

    /// <summary>The title of the value axis.</summary>
    public string? YLabel { get => (string?)GetValue(YLabelProperty); set => SetValue(YLabelProperty, value); }

    // The rows of the chart: one per category, time or number, and the axis they are placed on.
    private DashboardChartRows Rows => new(Categories, Times, XValues, FormatCulture);

    /// <summary>Whether the compact drawing is used: bars with a line series over them, or bars with their values.</summary>
    internal bool UsesCompactDrawing =>
        Type == DashboardChartType.Bar && Series is { Count: > 0 } series && (ShowLabels || (series.Any(IsLineSeries) && series.Any(s => !IsLineSeries(s))));

    /// <summary>The skeleton that matches the type.</summary>
    internal DashboardSkeletonKind SkeletonOf => Type == DashboardChartType.Donut ? DashboardSkeletonKind.Donut : Type is DashboardChartType.Line or DashboardChartType.Area or DashboardChartType.Scatter ? DashboardSkeletonKind.Lines : DashboardSkeletonKind.Bars;

    /// <summary>The compact drawing, for the tests.</summary>
    internal DashboardCompactChart Compact => _compact;

    private static bool IsLineSeries(DashboardChartSeries series) => series.Type == DashboardChartSeriesType.Line;

    private bool DrawsAsLine(DashboardChartSeries series) => Type == DashboardChartType.Line || IsLineSeries(series);

    private static double? ValueOrNull(DashboardChartSeries series, int index) => DashboardCompactChart.ValueOrNull(series, index);

    // A value of the chart, written by Formatter when there is one, else by Format.
    private string FormatValue(double value) => DashboardFormat.FormatWith(value, Formatter, Format, FormatCulture, Currency, Texts.CompactSuffixes);

    /// <inheritdoc />
    protected override void OnRefreshing()
    {
        var empty = Rows.Count == 0 || Series is not { Count: > 0 };
        if (IsEmpty != empty) IsEmpty = empty;
        if (Skeleton != SkeletonOf) Skeleton = SkeletonOf;
    }

    /// <inheritdoc />
    protected override View? BuildBody()
    {
        var stack = new VerticalStackLayout { Spacing = 12 };
        var rows = Rows;
        if (rows.Count == 0 || Series is not { Count: > 0 } series) return stack;

        // Above MaxPoints the drawing shows the rows the sampling keeps; the totals and the table view keep every row.
        var kept = rows.Drawn(series, MaxPoints, Type);
        var drawnRows = rows.Take(kept);
        var drawnSeries = DashboardChartRows.Take(series, kept, rows.Count);
        var drawnCategories = Enumerable.Range(0, drawnRows.Count).Select(drawnRows.Label).ToList();
        if (UsesCompactDrawing) BuildCompact(stack, drawnCategories, drawnSeries);
        else if (BuildChart(drawnRows, drawnCategories, drawnSeries) is { } chart) stack.Add(chart);

        if (_selected is not null && UsesCompactDrawing) stack.Add(BuildSelection(drawnCategories, drawnSeries));
        if (Totals != DashboardChartTotals.None) stack.Add(BuildTotals(series));
        return stack;
    }

    private View? BuildChart(DashboardChartRows drawn, IReadOnlyList<string> categories, IReadOnlyList<DashboardChartSeries> series)
    {
        var donut = Type == DashboardChartType.Donut;
        var shown = donut ? series.Where(s => !s.IsComparison).Take(1).ToList() : series.ToList();
        if (shown.Count == 0) return null;
        // A bar chart whose series are all lines is a line chart.
        var kind = Type switch
        {
            DashboardChartType.Line => KlyChartType.Line,
            DashboardChartType.Area => KlyChartType.Area,
            DashboardChartType.Donut => KlyChartType.Donut,
            DashboardChartType.Scatter => KlyChartType.Scatter,
            _ => shown.All(IsLineSeries) ? KlyChartType.Line : KlyChartType.Bar,
        };
        var kinds = shown.Select(s => new KlyChartCategory<int>(s.Key, i => ValueOrNull(s, i))
        {
            Label = s.Label,
            Size = kind == KlyChartType.Scatter && s.Sizes is { } sizes ? i => SizeOrNull(sizes, i) : null,
        }).ToList();
        // A comparison series is muted, the others keep the color of their position in Series. A donut colors its slices.
        var colors = donut
            ? categories.Select((_, i) => DashboardChartColors.ColorOf(i)).ToList()
            : shown.Select(s => s.IsComparison ? KlyColor.Neutral : DashboardChartColors.ColorOf(series.ToList().IndexOf(s))).ToList();
        var size = donut ? Math.Clamp(PlotHeight, 96, 240) : PlotHeight;

        var look = new PlotLook(kind, kinds, colors, size, donut, categories, series, shown);

        // Placed by time or by number, the rows sit at their position; a donut and a chart without times or numbers keep the slots of the categories.
        if (drawn.Axis == DashboardChartAxis.Time && !donut)
        {
            var times = drawn.Times!;
            return Plot(look, i => times[i], KlyChartIndexScale.Time,
                IndexReferencesOf<DateTime>(r => r.Time is { } t ? (true, t, r.ToTime is not null, r.ToTime ?? t) : default));
        }
        if (drawn.Axis == DashboardChartAxis.Number && !donut)
        {
            return Plot<double?>(look, drawn.X, KlyChartIndexScale.Linear,
                IndexReferencesOf<double?>(r => r.X is { } x && double.IsFinite(x) ? (true, x, r.ToX is { } y && double.IsFinite(y), r.ToX ?? x) : default));
        }
        return Plot(look, i => categories[i], null,
            IndexReferencesOf<string>(r => r.Category is { } c ? (true, c, r.ToCategory is not null, r.ToCategory ?? c) : (false, string.Empty, false, string.Empty)));
    }

    // What the drawing shows, whatever the axis.
    private sealed record PlotLook(KlyChartType Kind, List<KlyChartCategory<int>> Kinds, List<KlyColor> Colors, int Size, bool Donut,
        IReadOnlyList<string> Categories, IReadOnlyList<DashboardChartSeries> Series, List<DashboardChartSeries> Shown);

    private KlyChart<int, TIndex> Plot<TIndex>(PlotLook look, Func<int, TIndex> index, KlyChartIndexScale? scale, IReadOnlyList<KlyChartIndexReference<TIndex>>? indexReferences)
    {
        var chart = new KlyChart<int, TIndex>
        {
            Data = Enumerable.Range(0, look.Categories.Count).ToList(),
            Index = index,
            Categories = look.Kinds,
            Type = look.Kind,
            IndexScale = scale,
            TimeGap = TimeGap,
            References = look.Donut ? null : ValueReferences(),
            IndexReferences = look.Donut ? null : indexReferences,
            XLabel = XLabel,
            YLabel = YLabel,
            Horizontal = Horizontal && look.Kind == KlyChartType.Bar,
            Stacked = Stacked && look.Kind is KlyChartType.Bar or KlyChartType.Area,
            PlotHeight = look.Size,
            // The canvas draws at its real size: it fills the card, where the web drawing has to be capped to keep its text in proportion.
            PlotWidth = look.Donut ? look.Size : 4096,
            Legend = ShowLegend,
            Format = FormatValue,
            Culture = FormatCulture,
            Colors = look.Colors,
            AccessibleName = Title,
        };
        if (look.Donut) chart.Center = BuildDonutCenter(look.Categories, look.Shown[0]);
        chart.Selected += (_, e) => Pick(e.Row, e.SeriesIndex, look.Categories, look.Series, look.Shown);
        return chart;
    }

    // A size that is not a positive number draws the plain mark.
    private static double? SizeOrNull(IReadOnlyList<double> sizes, int index) =>
        index < sizes.Count && double.IsFinite(sizes[index]) && sizes[index] >= 0 ? sizes[index] : null;

    private static KlyColor? ColorNamed(string? color) => string.IsNullOrWhiteSpace(color) ? (KlyColor?)null : new KlyColor(color);

    // The value references the native chart draws; one at a value that is not a number is left out.
    private List<KlyChartReference>? ValueReferences()
    {
        if (References is not { Count: > 0 } references) return null;
        var list = new List<KlyChartReference>();
        foreach (var r in references)
        {
            if (!double.IsFinite(r.Value)) continue;
            list.Add(r.To is { } to && double.IsFinite(to)
                ? new KlyChartReference(r.Value, to, r.Label) { Color = ColorNamed(r.Color) }
                : new KlyChartReference(r.Value, r.Label) { Color = ColorNamed(r.Color) });
        }
        return list;
    }

    // The index references of the axis the chart is placed on: the ones that give no position on it are left out.
    private List<KlyChartIndexReference<T>>? IndexReferencesOf<T>(Func<DashboardChartIndexReference, (bool Has, T From, bool Band, T To)> position)
    {
        if (IndexReferences is not { Count: > 0 } references) return null;
        var list = new List<KlyChartIndexReference<T>>();
        foreach (var r in references)
        {
            var (has, from, band, to) = position(r);
            if (!has) continue;
            list.Add(band
                ? new KlyChartIndexReference<T>(from, to, r.Label) { Color = ColorNamed(r.Color) }
                : new KlyChartIndexReference<T>(from, r.Label) { Color = ColorNamed(r.Color) });
        }
        return list;
    }

    private View BuildDonutCenter(IReadOnlyList<string> categories, DashboardChartSeries first)
    {
        var total = categories.Select((_, i) => Math.Max(0, ValueOrNull(first, i) ?? 0)).Sum();
        var center = new VerticalStackLayout { Spacing = 0, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        var value = DashboardParts.NewLabel(20, KlyTheme.TextHighlighted, FontAttributes.Bold, LineBreakMode.NoWrap);
        value.Text = FormatValue(total);
        value.HorizontalTextAlignment = TextAlignment.Center;
        var name = DashboardParts.NewLabel(11, KlyTheme.TextMuted, lineBreak: LineBreakMode.TailTruncation);
        name.Text = first.Label;
        name.HorizontalTextAlignment = TextAlignment.Center;
        name.Padding = new Thickness(16, 0);
        center.Add(value);
        center.Add(name);
        return center;
    }

    // What KlyChart reports is a row and the series the pick landed on, and that series is what is reported, a comparison series included (its own key and value).
    // Only when the series cannot be told (the keyboard) or has no value in the row, the first non-comparison series with a value stands for the category;
    // a row with nothing to pick is ignored.
    internal void Pick(int row, int seriesIndex, IReadOnlyList<string> categories, IReadOnlyList<DashboardChartSeries> series, IReadOnlyList<DashboardChartSeries> shown)
    {
        if (row < 0 || row >= categories.Count) return;
        var picked = seriesIndex >= 0 && seriesIndex < shown.Count ? shown[seriesIndex] : null;
        if (picked is null || ValueOrNull(picked, row) is null)
        {
            picked = series.FirstOrDefault(s => !s.IsComparison && ValueOrNull(s, row) is not null);
        }
        if (picked is not null && ValueOrNull(picked, row) is { } value)
        {
            _selected?.Invoke(this, new DashboardChartSelection(categories[row], picked.Key, value));
        }
    }

    private void BuildCompact(VerticalStackLayout stack, IReadOnlyList<string> categories, IReadOnlyList<DashboardChartSeries> series)
    {
        var indexed = series.Select((s, i) => new DashboardCompactSeries(s, DashboardChartColors.ColorOf(i), DrawsAsLine(s))).ToList();
        if (ShowLegend) stack.Add(BuildCompactLegend(indexed));
        _compact.Set(categories, indexed, ShowLabels, FormatValue, PlotHeight);
        DashboardParts.Detach(_compact);
        SemanticProperties.SetDescription(_compact, Describe(categories, series));
        stack.Add(_compact);
    }

    private View BuildCompactLegend(IReadOnlyList<DashboardCompactSeries> indexed)
    {
        var legend = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var item in indexed)
        {
            var row = new HorizontalStackLayout { Spacing = 6, Margin = new Thickness(0, 0, 12, 4), VerticalOptions = LayoutOptions.Center };
            View swatch;
            if (item.Series.IsComparison)
            {
                var outline = new Border { StrokeThickness = item.IsLine ? 2 : 1, StrokeDashArray = [2, 2], Padding = 0, WidthRequest = item.IsLine ? 12 : 10, HeightRequest = item.IsLine ? 2 : 10, VerticalOptions = LayoutOptions.Center };
                outline.SetStroke(KlyTheme.TextMuted);
                outline.SetRadius(item.IsLine ? 0 : DashboardParts.Pill);
                swatch = outline;
            }
            else
            {
                var fill = new Border { StrokeThickness = 0, Padding = 0, WidthRequest = item.IsLine ? 12 : 10, HeightRequest = item.IsLine ? 2 : 10, VerticalOptions = LayoutOptions.Center };
                fill.SetRadius(item.IsLine ? 0 : DashboardParts.Pill);
                fill.SetThemeColor(BackgroundColorProperty, DashboardChartColors.Resolve(item.Color).Text);
                swatch = fill;
            }
            AutomationProperties.SetIsInAccessibleTree(swatch, false);
            var label = DashboardParts.NewLabel(12, KlyTheme.TextMuted, lineBreak: LineBreakMode.NoWrap);
            label.Text = item.Series.Label;
            label.VerticalOptions = LayoutOptions.Center;
            row.Add(swatch);
            row.Add(label);
            legend.Add(row);
        }
        return legend;
    }

    // One button per data point of the compact drawing: the keyboard and a screen reader reach what a touch reaches in a drawing.
    private View BuildSelection(IReadOnlyList<string> categories, IReadOnlyList<DashboardChartSeries> series)
    {
        var donut = Type == DashboardChartType.Donut;
        var shown = series.Where(s => !s.IsComparison).Take(donut ? 1 : int.MaxValue).ToList();
        var group = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        for (var i = 0; i < categories.Count; i++)
        {
            foreach (var s in shown)
            {
                if (ValueOrNull(s, i) is not { } value) continue;
                var category = categories[i];
                var key = s.Key;
                var text = shown.Count > 1 ? $"{category} · {s.Label}" : category;
                var button = new KlyButton { Text = $"{text}  {FormatValue(value)}", Color = KlyColor.Neutral, Variant = ButtonVariant.Soft, Size = KlySize.Xs, MinimumHeightRequest = 40, Margin = new Thickness(0, 0, 6, 6) };
                button.Clicked += (_, _) => _selected?.Invoke(this, new DashboardChartSelection(category, key, value));
                group.Add(button);
            }
        }
        return group;
    }

    private View BuildTotals(IReadOnlyList<DashboardChartSeries> series)
    {
        var box = new VerticalStackLayout { Spacing = 8 };
        box.Add(DashboardParts.Divider());
        var row = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };
        foreach (var s in series.Where(s => !s.IsComparison))
        {
            // A NaN or infinite value is a gap: it is in neither the sum nor the average. A series of gaps has no total.
            var finite = s.Values.Where(double.IsFinite).ToList();
            double? total = finite.Count == 0 ? null
                : Totals == DashboardChartTotals.Average ? finite.Average() : finite.Sum();
            var item = new HorizontalStackLayout { Spacing = 6, Margin = new Thickness(0, 0, 16, 4) };
            var name = DashboardParts.NewLabel(12, KlyTheme.TextMuted, lineBreak: LineBreakMode.NoWrap);
            name.Text = $"{s.Label}:";
            var value = DashboardParts.NewLabel(12, KlyTheme.TextHighlighted, FontAttributes.Bold, LineBreakMode.NoWrap);
            value.Text = DashboardFormat.FormatWith(total, Formatter, Format, FormatCulture, Currency, Texts.CompactSuffixes);
            item.Add(name);
            item.Add(value);
            row.Add(item);
        }
        box.Add(row);
        return box;
    }

    private string Describe(IReadOnlyList<string> categories, IEnumerable<DashboardChartSeries> series) =>
        string.Join("; ", series.Select(s =>
            $"{s.Label}: " + string.Join(", ", categories.Select((c, i) => (Category: c, Value: ValueOrNull(s, i)))
                .Where(p => p.Value is not null).Select(p => $"{p.Category} {FormatValue(p.Value!.Value)}"))));

    private DashboardDataTable BuildDataTable() => Rows.Table(Series, Texts, XLabel, Type == DashboardChartType.Scatter);

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(KlyDashboardChart), defaultValue, propertyChanged: (b, _, _) => ((KlyDashboardChart)b).InvalidateContent());
}
