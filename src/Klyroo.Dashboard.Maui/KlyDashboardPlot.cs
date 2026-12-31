using Klyroo.Charts;
using Klyroo.Charts.Maui;
using Klyroo.Dashboard.Internal;

namespace Klyroo.Dashboard.Maui;

/// <summary>
/// Any chart of Klyroo.Charts in the frame of a block: a <see cref="ChartDefinition"/> composed of marks, scales and transforms, drawn by <see cref="KlyPlot"/>, with the loading, error and
/// empty states, the table view, the CSV and the dialog of the other blocks. For bars, lines, areas or a donut of series by category, <see cref="KlyDashboardChart"/> takes less code.
/// </summary>
public class KlyDashboardPlot : KlyDashboardCard
{
    /// <summary>Identifies <see cref="Definition"/>.</summary>
    public static readonly BindableProperty DefinitionProperty = Prop<ChartDefinition?>(nameof(Definition), null);
    /// <summary>Identifies <see cref="PlotHeight"/>.</summary>
    public static readonly BindableProperty PlotHeightProperty = Prop(nameof(PlotHeight), 220);
    /// <summary>Identifies <see cref="LegendToggle"/>.</summary>
    public static readonly BindableProperty LegendToggleProperty = Prop(nameof(LegendToggle), true);
    /// <summary>Identifies <see cref="ChartTexts"/>.</summary>
    public static readonly BindableProperty ChartTextsProperty = Prop<ChartTexts?>(nameof(ChartTexts), null);

    private DashboardPlotData? _data;
    // The chart of the refresh that runs, when finding out whether it is empty has already drawn it.
    private KlyPlot? _drawn;

    /// <summary>Creates an empty chart: set <see cref="Definition"/>.</summary>
    public KlyDashboardPlot()
    {
        Span = 8;
        Skeleton = DashboardSkeletonKind.Bars;
        Tabulate = () => Data.Table();
    }

    /// <summary>
    /// Raised when the user taps the chart, with the group and the value nearest to the finger, whose <c>Datum</c> is your own row. Use it to drill down, for example by setting a filter of the
    /// <see cref="DashboardController"/>.
    /// </summary>
    public event EventHandler<ChartSelection>? Selected;

    /// <summary>The chart: any <see cref="ChartDefinition"/> of Klyroo.Charts, the same one as in Blazor. The block shows its empty state when it is <see langword="null"/>, or when its marks have nothing to draw.</summary>
    public ChartDefinition? Definition { get => (ChartDefinition?)GetValue(DefinitionProperty); set => SetValue(DefinitionProperty, value); }

    /// <summary>The height of the drawing in device units, without the legend. The drawing takes the width of the card. Defaults to 220.</summary>
    public int PlotHeight { get => (int)GetValue(PlotHeightProperty); set => SetValue(PlotHeightProperty, value); }

    /// <summary>Whether a tap on the legend hides and shows a series (<see langword="true"/> by default). The table view and the CSV keep every series.</summary>
    public bool LegendToggle { get => (bool)GetValue(LegendToggleProperty); set => SetValue(LegendToggleProperty, value); }

    /// <summary>The words the chart writes by itself, such as its description for a screen reader. They are in English by default, as in <see cref="KlyPlot"/>; the words of the block follow the locale.</summary>
    public ChartTexts? ChartTexts { get => (ChartTexts?)GetValue(ChartTextsProperty); set => SetValue(ChartTextsProperty, value); }

    private DashboardPlotData Data => _data = DashboardPlotData.For(_data, Definition, FormatCulture, Texts);

    /// <inheritdoc />
    protected override void OnRefreshing()
    {
        _drawn = null;
        // Without its data the block shows a skeleton or an error, and a chart built from nothing yet is not laid out.
        if (Source is not (null or { State: DashboardResourceState.Ready })) return;
        var data = Data;
        if (data.IsEmpty is null)
        {
            // Whoever is about to show the data tells whether there is any: the table, or the chart, which is laid out once and is the one the body then shows.
            if (ShowingTable) data.Table();
            else data.IsEmpty = ShowsNothing(_drawn = NewPlot());
        }
        IsEmpty = data.IsEmpty == true;
    }

    /// <inheritdoc />
    protected override View? BuildBody() => Definition is null ? null : _drawn ?? NewPlot();

    private KlyPlot NewPlot()
    {
        // The definition is last: each property set after it would lay the chart out again.
        var plot = new KlyPlot
        {
            PlotHeight = PlotHeight, LegendToggle = LegendToggle, Culture = FormatCulture, Texts = ChartTexts, AccessibleName = Title, EmptyContent = new ContentView(), Definition = Definition,
        };
        plot.Selected += (_, e) => Selected?.Invoke(this, e.Selection);
        return plot;
    }

    // KlyPlot shows its EmptyContent when it has nothing to draw, and hides the view that holds it otherwise.
    private static bool ShowsNothing(KlyPlot plot) => plot.EmptyContent is { Parent: VisualElement { IsVisible: true } };

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(KlyDashboardPlot), defaultValue, propertyChanged: (b, _, _) => ((KlyDashboardPlot)b).InvalidateContent());
}
