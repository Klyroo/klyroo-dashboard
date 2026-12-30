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
        // Without its data the block shows a skeleton or an error, and a chart built from nothing yet is not laid out.
        if (Source is null or { State: DashboardResourceState.Ready }) IsEmpty = Data.IsEmpty;
    }

    /// <inheritdoc />
    protected override View? BuildBody()
    {
        if (Definition is null) return null;
        var plot = new KlyPlot { Definition = Definition, PlotHeight = PlotHeight, LegendToggle = LegendToggle, Culture = FormatCulture, Texts = ChartTexts, AccessibleName = Title };
        plot.Selected += (_, e) => Selected?.Invoke(this, e.Selection);
        return plot;
    }

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(KlyDashboardPlot), defaultValue, propertyChanged: (b, _, _) => ((KlyDashboardPlot)b).InvalidateContent());
}
