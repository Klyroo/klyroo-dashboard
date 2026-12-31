using System.Globalization;
using Klyroo.Charts;

namespace Klyroo.Dashboard.Internal;

/// <summary>
/// What a card needs to know of a chart of Klyroo.Charts besides its drawing: whether it is empty, and its data as the table of the block. The same file is compiled in
/// Klyroo.Dashboard and in Klyroo.Dashboard.Maui, so that Klyroo.Dashboard.Core has no dependency on Klyroo.Charts.
/// </summary>
internal sealed class DashboardPlotData
{
    // The table does not depend on the size, any one gives it.
    private const double Width = 640, Height = 320;

    private DashboardDataTable? _table;

    private DashboardPlotData(ChartDefinition? definition, CultureInfo culture, DashboardTexts texts)
    {
        Definition = definition;
        Culture = culture;
        Texts = texts;
        IsEmpty = definition is null ? true : null;
    }

    private ChartDefinition? Definition { get; }
    private CultureInfo Culture { get; }
    private DashboardTexts Texts { get; }

    /// <summary>
    /// Whether there is no chart, or a chart with nothing to draw. Only a layout tells the second, and one just for that would double the work of the page: it is
    /// <see langword="null"/> until the KlyPlot of the block, or <see cref="Table"/>, has laid the chart out.
    /// </summary>
    public bool? IsEmpty { get; set; }

    /// <summary>The data of a chart, one per definition: <paramref name="current"/> is returned as it is while nothing it depends on changed.</summary>
    public static DashboardPlotData For(DashboardPlotData? current, ChartDefinition? definition, CultureInfo culture, DashboardTexts texts) =>
        current is not null && ReferenceEquals(current.Definition, definition) && current.Culture.Equals(culture) && Equals(current.Texts, texts)
            ? current
            : new(definition, culture, texts);

    /// <summary>
    /// The table view and the CSV export, computed the first time one of them is asked for. The table view has the formats of the axes. In the CSV file, a column of numbers holds
    /// them with full precision in the invariant culture, and dates are in ISO 8601, as in the other blocks.
    /// </summary>
    public DashboardDataTable Table() => _table ??= Build();

    private DashboardDataTable Build()
    {
        if (Definition is null) return new([], []);
        var scene = Definition.Render(Width, Height, new() { Culture = Culture, Texts = new() { Category = Texts.ColumnCategory, Value = Texts.ColumnValue } });
        IsEmpty = scene.IsEmpty;
        var chart = scene.Table;
        var values = chart.Values;
        var columns = chart.Headers.Select((header, c) =>
        {
            var known = values.Select(row => row[c]).Where(v => !v.IsNone).ToList();
            var kind = known.Count > 0 && known.TrueForAll(v => v.Kind == known[0].Kind) ? known[0].Kind : ChartValueKind.Category;
            return (Column: new DashboardDataColumn("c" + c.ToString(CultureInfo.InvariantCulture), header, kind == ChartValueKind.Number), Kind: kind, TimeOfDay: known.Exists(v => v.Kind == ChartValueKind.Time && v.Time.TimeOfDay != TimeSpan.Zero));
        }).ToList();
        return new(columns.Select(c => c.Column).ToList(), Cells((r, c) => Write(columns[c].Kind, columns[c].TimeOfDay, values[r][c], chart.Rows[r][c])))
        {
            Display = Cells((r, c) => values[r][c].IsNone ? null : chart.Rows[r][c]),
        };

        List<IReadOnlyDictionary<string, string?>> Cells(Func<int, int, string?> text) =>
            Enumerable.Range(0, values.Count).Select(r => (IReadOnlyDictionary<string, string?>)Enumerable.Range(0, columns.Count).ToDictionary(c => columns[c].Column.Key, c => text(r, c))).ToList();
    }

    private static string? Write(ChartValueKind kind, bool timeOfDay, ChartValue value, string text) =>
        value.IsNone ? null
        : kind == ChartValueKind.Number ? DashboardFormat.FormatInvariant(value.Number)
        : kind == ChartValueKind.Time ? value.Time.ToString(timeOfDay ? "yyyy'-'MM'-'dd'T'HH':'mm':'ss" : "yyyy'-'MM'-'dd", CultureInfo.InvariantCulture)
        : text;
}
