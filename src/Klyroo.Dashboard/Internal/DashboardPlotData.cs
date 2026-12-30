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

    private readonly bool _hasDefinition;

    private DashboardPlotData(ChartDefinition? definition, CultureInfo culture, DashboardTexts texts)
    {
        Definition = definition;
        Culture = culture;
        Texts = texts;
        _hasDefinition = definition is not null;
        if (definition is null) return;
        var scene = definition.Render(Width, Height, new() { Culture = culture, Texts = new() { Category = texts.ColumnCategory, Value = texts.ColumnValue } });
        IsEmpty = scene.IsEmpty;
        Chart = scene.Table;
    }

    private ChartDefinition? Definition { get; }
    private CultureInfo Culture { get; }
    private DashboardTexts Texts { get; }
    private ChartTable Chart { get; } = new([], []);

    /// <summary>Whether there is no chart, or a chart with nothing to draw.</summary>
    public bool IsEmpty { get; } = true;

    /// <summary>The data of a chart, computed once per definition: <paramref name="current"/> is returned as it is while nothing it depends on changed.</summary>
    public static DashboardPlotData For(DashboardPlotData? current, ChartDefinition? definition, CultureInfo culture, DashboardTexts texts) =>
        current is not null && ReferenceEquals(current.Definition, definition) && current.Culture.Equals(culture) && Equals(current.Texts, texts)
            ? current
            : new(definition, culture, texts);

    /// <summary>The table view and the CSV export. A column of numbers holds them with full precision in the invariant culture, and dates are in ISO 8601, as in the other blocks.</summary>
    public DashboardDataTable Table()
    {
        if (!_hasDefinition) return new([], []);
        var values = Chart.Values;
        var columns = Chart.Headers.Select((header, c) =>
        {
            var known = values.Select(row => row[c]).Where(v => !v.IsNone).ToList();
            var kind = known.Count > 0 && known.TrueForAll(v => v.Kind == known[0].Kind) ? known[0].Kind : ChartValueKind.Category;
            return (Column: new DashboardDataColumn("c" + c.ToString(CultureInfo.InvariantCulture), header, kind == ChartValueKind.Number), Kind: kind, TimeOfDay: known.Exists(v => v.Kind == ChartValueKind.Time && v.Time.TimeOfDay != TimeSpan.Zero));
        }).ToList();
        return new(
            columns.Select(c => c.Column).ToList(),
            values.Select((row, r) => (IReadOnlyDictionary<string, string?>)columns.Select((column, c) => (column.Column.Key, Text: Write(column.Kind, column.TimeOfDay, row[c], Chart.Rows[r][c]))).ToDictionary(cell => cell.Key, cell => cell.Text)).ToList());
    }

    private static string? Write(ChartValueKind kind, bool timeOfDay, ChartValue value, string text) =>
        value.IsNone ? null
        : kind == ChartValueKind.Number ? DashboardFormat.FormatInvariant(value.Number)
        : kind == ChartValueKind.Time ? value.Time.ToString(timeOfDay ? "yyyy'-'MM'-'dd'T'HH':'mm':'ss" : "yyyy'-'MM'-'dd", CultureInfo.InvariantCulture)
        : text;
}
