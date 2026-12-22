using System.Globalization;

namespace Klyroo.Dashboard;

/// <summary>The axis the categories of a <c>KlyDashboardChart</c> are placed on.</summary>
internal enum DashboardChartAxis
{
    /// <summary>One even slot per category, in the order given.</summary>
    Category,
    /// <summary>At the <c>Times</c> of the categories.</summary>
    Time,
    /// <summary>At the <c>XValues</c> of the categories.</summary>
    Number,
}

/// <summary>
/// The rows of a <c>KlyDashboardChart</c>, one per category: the axis they are placed on, their label, the ones drawn under <c>MaxPoints</c>, and the table view. The Blazor
/// and the native charts share it, so they place, name and export a row the same way.
/// </summary>
internal sealed class DashboardChartRows
{
    private readonly CultureInfo _culture;
    private readonly bool _timeOfDay;

    public DashboardChartRows(IReadOnlyList<string>? categories, IReadOnlyList<DateTime>? times, IReadOnlyList<double>? xs, CultureInfo culture)
    {
        Categories = categories;
        Times = times is { Count: > 0 } ? times : null;
        Xs = Times is null && xs is { Count: > 0 } ? xs : null;
        _culture = culture;
        Axis = Times is not null ? DashboardChartAxis.Time : Xs is not null ? DashboardChartAxis.Number : DashboardChartAxis.Category;
        Count = Times?.Count ?? Xs?.Count ?? categories?.Count ?? 0;
        _timeOfDay = Times?.Any(t => t.TimeOfDay != TimeSpan.Zero) ?? false;
    }

    public IReadOnlyList<string>? Categories { get; }
    public IReadOnlyList<DateTime>? Times { get; }
    public IReadOnlyList<double>? Xs { get; }
    public DashboardChartAxis Axis { get; }
    public int Count { get; }

    /// <summary>The number of a row on a number axis, or null when it is not a finite number (the chart leaves the row out of the drawing).</summary>
    public double? X(int row) => Xs is not null && row < Xs.Count && double.IsFinite(Xs[row]) ? Xs[row] : null;

    /// <summary>The name of a row: its category, else its time or number written for the culture.</summary>
    public string Label(int row)
    {
        if (Categories is not null && row < Categories.Count && !string.IsNullOrEmpty(Categories[row])) return Categories[row];
        return Axis switch
        {
            DashboardChartAxis.Time => Times![row].ToString(_timeOfDay ? "g" : "d", _culture),
            DashboardChartAxis.Number => X(row) is { } x ? (x == 0 ? 0 : x).ToString("#,0.##", _culture) : string.Empty,
            _ => string.Empty,
        };
    }

    /// <summary>The time of a row as the table view and the CSV export write it: ISO 8601, with the time of day when one of the times has it.</summary>
    public string Iso(DateTime time) => time.ToString(_timeOfDay ? "yyyy'-'MM'-'dd'T'HH':'mm':'ss" : "yyyy'-'MM'-'dd", CultureInfo.InvariantCulture);

    /// <summary>
    /// The rows the chart draws, ascending: every row without <paramref name="maxPoints"/>, for a donut, or when they fit; otherwise the rows LTTB keeps in each series
    /// (<see cref="DashboardSampling.Categories"/>), or for a scatter chart the evenly spaced sample of <see cref="DashboardSampling.Spread"/>.
    /// </summary>
    public IReadOnlyList<int> Drawn(IReadOnlyList<DashboardChartSeries> series, int? maxPoints, DashboardChartType type)
    {
        if (maxPoints is not { } requested || type == DashboardChartType.Donut || Count <= Math.Max(3, requested)) return Enumerable.Range(0, Count).ToList();
        var max = Math.Max(3, requested);
        return type == DashboardChartType.Scatter
            ? DashboardSampling.Spread(Xs, series.Select(s => s.Values).ToList(), Count, max)
            : DashboardSampling.Categories(series.Select(s => s.Values).ToList(), Count, max);
    }

    /// <summary>These rows cut to <paramref name="kept"/>.</summary>
    public DashboardChartRows Take(IReadOnlyList<int> kept)
    {
        if (kept.Count == Count) return this;
        return new DashboardChartRows(
            Categories is null ? null : kept.Select(i => i < Categories.Count ? Categories[i] : string.Empty).ToList(),
            Times is null ? null : kept.Select(i => Times[i]).ToList(),
            Xs is null ? null : kept.Select(i => Xs[i]).ToList(),
            _culture);
    }

    /// <summary>The series cut to <paramref name="kept"/>, sizes included; a value or size the series does not hold is a gap.</summary>
    public static IReadOnlyList<DashboardChartSeries> Take(IReadOnlyList<DashboardChartSeries> series, IReadOnlyList<int> kept, int count) =>
        kept.Count == count ? series : series.Select(s => s with
        {
            Values = kept.Select(i => i < s.Values.Count ? s.Values[i] : double.NaN).ToList(),
            Sizes = s.Sizes is null ? null : kept.Select(i => i < s.Sizes.Count ? s.Sizes[i] : double.NaN).ToList(),
        }).ToList();

    /// <summary>
    /// The table view and the CSV export: the category (when there are categories, or the chart is placed by category), the time (ISO 8601) or the number, then one column per
    /// series and one per series of sizes, every row in the order given.
    /// </summary>
    public DashboardDataTable Table(IReadOnlyList<DashboardChartSeries>? series, DashboardTexts texts, string? indexLabel, bool scatter)
    {
        var columns = new List<DashboardDataColumn>();
        var named = Axis == DashboardChartAxis.Category || Categories is { Count: > 0 };
        if (named) columns.Add(new DashboardDataColumn("category", texts.ColumnCategory));
        if (Axis == DashboardChartAxis.Time) columns.Add(new DashboardDataColumn("time", indexLabel ?? texts.ColumnTime));
        if (Axis == DashboardChartAxis.Number) columns.Add(new DashboardDataColumn("x", indexLabel ?? "x", Numeric: true));
        var sized = scatter ? (series ?? []).Where(s => s.Sizes is not null).ToList() : [];
        foreach (var s in series ?? [])
        {
            columns.Add(new DashboardDataColumn(s.Key, s.Label, Numeric: true));
            if (sized.Contains(s)) columns.Add(new DashboardDataColumn($"{s.Key}.size", texts.ColumnSizeOf(s.Label), Numeric: true));
        }

        var rows = new List<IReadOnlyDictionary<string, string?>>(Count);
        for (var i = 0; i < Count; i++)
        {
            var row = new Dictionary<string, string?>();
            if (named) row["category"] = Categories is not null && i < Categories.Count ? Categories[i] : null;
            if (Axis == DashboardChartAxis.Time) row["time"] = Iso(Times![i]);
            if (Axis == DashboardChartAxis.Number) row["x"] = DashboardFormat.FormatInvariant(Xs![i]);
            foreach (var s in series ?? [])
            {
                row[s.Key] = DashboardFormat.FormatInvariant(i < s.Values.Count ? s.Values[i] : null);
                if (sized.Contains(s)) row[$"{s.Key}.size"] = DashboardFormat.FormatInvariant(i < s.Sizes!.Count ? s.Sizes[i] : null);
            }
            rows.Add(row);
        }
        return new DashboardDataTable(columns, rows);
    }
}
