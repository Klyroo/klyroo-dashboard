namespace Klyroo.Dashboard;

/// <summary>
/// The built-in texts of the dashboard components: toolbar and card buttons, accessible names, empty and error states, column headers of the
/// table view and the CSV export, and relative times. There is one set per locale of Klyroo.UI (<see cref="DashboardLocales"/>), and a
/// component shows the set of its current locale, the one its <c>Messages</c> come from. Change a set with
/// <c>KlyrooDashboardOptions.Texts</c> in <c>AddKlyrooDashboard(o =&gt; ...)</c>.
/// </summary>
/// <remarks>
/// A text that contains a number or a name is a function, so a language can choose its own plural forms and word order.
/// Build a variant with a <c>with</c> expression. A new instance holds the English texts. Text you pass to the components
/// (titles, labels, values, filter options) is never translated.
/// </remarks>
/// <example>
/// <code>
/// builder.Services.AddKlyrooDashboard(o =&gt; o.Texts("fr", t =&gt; t with
/// {
///     Refresh = "Actualiser",
///     RelativeMinutes = n =&gt; $"il y a {n} min",
/// }));
/// </code>
/// </example>
public sealed record DashboardTexts
{
    /// <summary>Creates the texts with their English defaults.</summary>
    public DashboardTexts()
    {
    }

    // Page: header, toolbar

    /// <summary>The refresh button of the page (<c>"Refresh"</c>), also its accessible name.</summary>
    public string Refresh { get; init; } = "Refresh";

    /// <summary>The refresh button of the page while a load is running (<c>"Refreshing…"</c>).</summary>
    public string Refreshing { get; init; } = "Refreshing…";

    /// <summary>The freshness line of the page and of the cards, given the relative time (<c>"Updated 5 min ago"</c>).</summary>
    public Func<string, string> Updated { get; init; } = relative => $"Updated {relative}";

    /// <summary>The accessible name of the view tabs (<c>"Views"</c>).</summary>
    public string Views { get; init; } = "Views";

    /// <summary>The accessible name of the filter toolbar (<c>"Filters"</c>).</summary>
    public string Filters { get; init; } = "Filters";

    /// <summary>The button that restores every filter (<c>"Reset"</c>).</summary>
    public string ResetFilters { get; init; } = "Reset";

    /// <summary>The placeholder of the search box of a filter menu (<c>"Search…"</c>).</summary>
    public string SearchPlaceholder { get; init; } = "Search…";

    /// <summary>The accessible name of the search box of a filter menu, given the filter label (<c>"Search Region"</c>).</summary>
    public Func<string, string> SearchFilter { get; init; } = label => $"Search {label}";

    /// <summary>The accessible name of the button that clears a filter, given its label (<c>"Clear Region"</c>).</summary>
    public Func<string, string> ClearFilter { get; init; } = label => $"Clear {label}";

    /// <summary>The accessible name of the start box of a date range filter, given its label (<c>"Period from"</c>).</summary>
    public Func<string, string> FilterFrom { get; init; } = label => $"{label} from";

    /// <summary>The accessible name of the end box of a date range filter, given its label (<c>"Period to"</c>).</summary>
    public Func<string, string> FilterTo { get; init; } = label => $"{label} to";

    /// <summary>Shown in a filter menu while its options load (<c>"Loading…"</c>).</summary>
    public string LoadingOptions { get; init; } = "Loading…";

    /// <summary>Shown in a filter menu when no option matches the search (<c>"No results"</c>).</summary>
    public string NoOptions { get; init; } = "No results";

    /// <summary>The title of the message shown in a filter menu when its options failed to load (<c>"The options could not be loaded"</c>). The button under it is <see cref="Retry"/>.</summary>
    public string OptionsError { get; init; } = "The options could not be loaded";

    /// <summary>The first option of a Boolean filter created without options (<c>"Yes"</c>).</summary>
    public string Yes { get; init; } = "Yes";

    /// <summary>The second option of a Boolean filter created without options (<c>"No"</c>).</summary>
    public string No { get; init; } = "No";

    /// <summary>The option of a Comparison filter created without options that compares with nothing (<c>"No comparison"</c>).</summary>
    public string NoComparison { get; init; } = "No comparison";

    /// <summary>The option of a Comparison filter created without options that compares with the period just before (<c>"Previous period"</c>).</summary>
    public string PreviousPeriod { get; init; } = "Previous period";

    /// <summary>The option of a Comparison filter created without options that compares with the same dates a year before (<c>"Previous year"</c>).</summary>
    public string PreviousYear { get; init; } = "Previous year";

    // Card

    /// <summary>The toggle button that shows the block as a table (<c>"View as table"</c>). It keeps this name while the table is shown; <c>aria-pressed</c> tells the state.</summary>
    public string ViewAsTable { get; init; } = "View as table";

    /// <summary>The button that returns from the table view to the block (<c>"Hide table"</c>). The native card of <c>Klyroo.Dashboard.Maui</c> shows it; the Blazor card keeps <see cref="ViewAsTable"/> on its toggle button.</summary>
    public string HideTable { get; init; } = "Hide table";

    /// <summary>The button that saves the block as a CSV file (<c>"Download CSV"</c>).</summary>
    public string DownloadCsv { get; init; } = "Download CSV";

    /// <summary>The button that enlarges the block in a dialog (<c>"Expand"</c>).</summary>
    public string Expand { get; init; } = "Expand";

    /// <summary>The button that closes the enlarged block (<c>"Collapse"</c>).</summary>
    public string Collapse { get; init; } = "Collapse";

    /// <summary>The accessible name of the button that removes a filter chip of a card, given the filter label (<c>"Remove Region"</c>).</summary>
    public Func<string, string> RemoveFilter { get; init; } = label => $"Remove {label}";

    /// <summary>The title of the message shown when a resource failed to load (<c>"This data could not be loaded"</c>).</summary>
    public string ErrorTitle { get; init; } = "This data could not be loaded";

    /// <summary>The text of the failed-load message when the resource gives no message of its own.</summary>
    public string ErrorMessage { get; init; } = "The rest of the dashboard is unaffected. Try again in a moment.";

    /// <summary>The button that loads a failed resource again (<c>"Retry"</c>).</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The title of an empty block (<c>"No data for this period"</c>).</summary>
    public string NoData { get; init; } = "No data for this period";

    /// <summary>The accessible name of a group of buttons that select a data point (<c>"Select a data point"</c>), for a drawing of your own. The blocks no longer use it: the bars, points and slices of their charts are selectable themselves.</summary>
    public string SelectPoint { get; init; } = "Select a data point";

    // Blocks

    /// <summary>The title of an empty Alerts block (<c>"Nothing needs attention"</c>).</summary>
    public string NothingNeedsAttention { get; init; } = "Nothing needs attention";

    /// <summary>The badge of an error alert (<c>"Critical"</c>).</summary>
    public string SeverityCritical { get; init; } = "Critical";

    /// <summary>The badge of a warning alert (<c>"Warning"</c>).</summary>
    public string SeverityWarning { get; init; } = "Warning";

    /// <summary>The badge of an informational alert (<c>"Info"</c>).</summary>
    public string SeverityInfo { get; init; } = "Info";

    /// <summary>The badge of a resolved alert (<c>"Resolved"</c>).</summary>
    public string SeverityResolved { get; init; } = "Resolved";

    /// <summary>The accessible name of a Gauge without a title, and its label in the table view (<c>"Gauge"</c>).</summary>
    public string Gauge { get; init; } = "Gauge";

    /// <summary>The target line of a Gauge, given the formatted target (<c>"Target: 80%"</c>).</summary>
    public Func<string, string> Target { get; init; } = value => $"Target: {value}";

    /// <summary>The goal line of a Stat, given the formatted goal (<c>"Goal 1,000"</c>).</summary>
    public Func<string, string> Goal { get; init; } = value => $"Goal {value}";

    /// <summary>The text alternative of the sparkline of a Stat, given its first, last and highest points, formatted (<c>"Trend from 10 to 14, highest 16"</c>).</summary>
    public Func<string, string, string, string> Trend { get; init; } = (first, last, highest) => $"Trend from {first} to {last}, highest {highest}";

    /// <summary>The caption of a Stat compared with a previous value, given the formatted value (<c>"vs 900 previous period"</c>).</summary>
    public Func<string, string> VersusPrevious { get; init; } = value => $"vs {value} previous period";

    /// <summary>The note of the first step of a funnel (<c>"base 100%"</c>).</summary>
    public string FunnelBase { get; init; } = "base 100%";

    /// <summary>The note of a later step of a funnel, given its share of the previous step in percent (<c>"60% of the previous step"</c>).</summary>
    public Func<int, string> FunnelStep { get; init; } = percent => $"{percent}% of the previous step";

    /// <summary>The day heading of a Feed for the current day (<c>"Today"</c>).</summary>
    public string Today { get; init; } = "Today";

    /// <summary>The day heading of a Feed for the previous day (<c>"Yesterday"</c>).</summary>
    public string Yesterday { get; init; } = "Yesterday";

    /// <summary>The accessible name of the copy button of a Details row, given the row label (<c>"Copy Order id"</c>).</summary>
    public Func<string, string> CopyValue { get; init; } = label => $"Copy {label}";

    /// <summary>The tooltip of the copy button of a Details row (<c>"Copy"</c>).</summary>
    public string Copy { get; init; } = "Copy";

    /// <summary>
    /// The suffixes of the <c>Compact</c> format and of the large values of the <c>Number</c> format, for thousands, millions, billions and trillions (<c>K</c>, <c>M</c>, <c>B</c>,
    /// <c>T</c>: <c>12.5K</c>). A suffix is written right after the number, so give it the no-break space the language puts before it (<c>"\u00a0k"</c> in French gives
    /// <c>12,5 k</c>). Four suffixes; the number is always divided by 1,000 per step.
    /// </summary>
    public IReadOnlyList<string> CompactSuffixes { get; init; } = ["K", "M", "B", "T"];

    /// <summary>
    /// A difference in percentage points of the <see cref="DashboardFormatPreset.Points"/> format (<c>"+2.1 pts"</c>), given the difference, to choose a plural form, and the number already written with its sign
    /// and the separators of the culture. Put a no-break space before the unit where the language sets it apart.
    /// </summary>
    public Func<double, string, string> Points { get; init; } = DashboardFormat.EnglishPoints;

    /// <summary>The accessible name of the page buttons of a Table with <c>PageSize</c>, given the title of the table (<c>"Pages of Regions"</c>). A table without a title uses the name of the pagination of Klyroo.UI.</summary>
    public Func<string, string> TablePages { get; init; } = title => $"Pages of {title}";

    // A grid whose blocks the user moves and resizes (KlyDashboardGrid with Editable)

    /// <summary>The accessible name of the handle that picks up a block, given its label (<c>"Move Revenue"</c>).</summary>
    public Func<string, string> MoveBlock { get; init; } = label => $"Move {label}";

    /// <summary>How to move and resize a block with the keyboard, read with the handle.</summary>
    public string LayoutInstructions { get; init; } = "Press Enter to pick up the block. Then use the arrow keys to move it, Shift and the arrow keys to resize it, Enter to drop it and Escape to cancel.";

    /// <summary>Announced when a block is picked up, given its label (<c>"Revenue picked up."</c>).</summary>
    public Func<string, string> BlockGrabbed { get; init; } = label => $"{label} picked up.";

    /// <summary>Announced after a move, given the label, the column and the row, counted from 1 (<c>"Revenue moved to column 3, row 2."</c>).</summary>
    public Func<string, string, string, string> BlockMoved { get; init; } = (label, column, row) => $"{label} moved to column {column}, row {row}.";

    /// <summary>Announced after a resize, given the label, the width in columns and the height in rows (<c>"Revenue resized to 6 columns by 4 rows."</c>).</summary>
    public Func<string, string, string, string> BlockResized { get; init; } = (label, width, height) => $"{label} resized to {width} {(width == "1" ? "column" : "columns")} by {height} {(height == "1" ? "row" : "rows")}.";

    /// <summary>Announced when a block is dropped, given the label, the column and the row, counted from 1 (<c>"Revenue dropped at column 3, row 2."</c>).</summary>
    public Func<string, string, string, string> BlockDropped { get; init; } = (label, column, row) => $"{label} dropped at column {column}, row {row}.";

    /// <summary>Announced when a move is canceled with Escape, given the label (<c>"Move of Revenue canceled."</c>).</summary>
    public Func<string, string> BlockMoveCanceled { get; init; } = label => $"Move of {label} canceled.";

    /// <summary>The button that moves a picked-up block one column to the left (<c>"Move left"</c>).</summary>
    public string MoveLeft { get; init; } = "Move left";

    /// <summary>The button that moves a picked-up block one column to the right (<c>"Move right"</c>).</summary>
    public string MoveRight { get; init; } = "Move right";

    /// <summary>The button that moves a picked-up block one row up (<c>"Move up"</c>).</summary>
    public string MoveUp { get; init; } = "Move up";

    /// <summary>The button that moves a picked-up block one row down (<c>"Move down"</c>).</summary>
    public string MoveDown { get; init; } = "Move down";

    /// <summary>The button that makes a picked-up block one column wider (<c>"Wider"</c>).</summary>
    public string Wider { get; init; } = "Wider";

    /// <summary>The button that makes a picked-up block one column narrower (<c>"Narrower"</c>).</summary>
    public string Narrower { get; init; } = "Narrower";

    /// <summary>The button that makes a picked-up block one row taller (<c>"Taller"</c>).</summary>
    public string Taller { get; init; } = "Taller";

    /// <summary>The button that makes a picked-up block one row shorter (<c>"Shorter"</c>).</summary>
    public string Shorter { get; init; } = "Shorter";

    /// <summary>The button that drops a picked-up block where it is (<c>"Done"</c>).</summary>
    public string DoneMoving { get; init; } = "Done";

    /// <summary>The button that puts a picked-up block back where it was (<c>"Cancel"</c>). The native grid of <c>Klyroo.Dashboard.Maui</c> shows it; in the Blazor grid the Escape key does it.</summary>
    public string CancelMoving { get; init; } = "Cancel";

    /// <summary>What the button that picks up a block does, read after its name in the native grid of <c>Klyroo.Dashboard.Maui</c>. The Blazor grid reads <see cref="LayoutInstructions"/>.</summary>
    public string LayoutButtonHint { get; init; } = "Shows the buttons that move and resize the block.";

    // Relative times (the freshness lines and the times of a Feed)

    /// <summary>A moment under 45 seconds ago (<c>"just now"</c>).</summary>
    public string RelativeJustNow { get; init; } = "just now";

    /// <summary>A moment less than 45 minutes ago, given the minutes (<c>"5 min ago"</c>).</summary>
    public Func<int, string> RelativeMinutes { get; init; } = n => $"{n} min ago";

    /// <summary>A moment less than 22 hours ago, given the hours (<c>"3 hr ago"</c>).</summary>
    public Func<int, string> RelativeHours { get; init; } = n => $"{n} hr ago";

    /// <summary>A moment about a day ago (<c>"yesterday"</c>).</summary>
    public string RelativeYesterday { get; init; } = "yesterday";

    /// <summary>A moment less than a week ago, given the days (<c>"3 days ago"</c>).</summary>
    public Func<int, string> RelativeDays { get; init; } = n => $"{n} days ago";

    // Column headers of the table view and the CSV export

    /// <summary>The first column of a chart table (<c>"Category"</c>).</summary>
    public string ColumnCategory { get; init; } = "Category";

    /// <summary>The name column of the table view of Bars, List, Stat, Stats and Gauge (<c>"Label"</c>).</summary>
    public string ColumnLabel { get; init; } = "Label";

    /// <summary>The value column (<c>"Value"</c>).</summary>
    public string ColumnValue { get; init; } = "Value";

    /// <summary>The percent change column (<c>"Change (%)"</c>).</summary>
    public string ColumnChangePercent { get; init; } = "Change (%)";

    /// <summary>The change column of a Stat whose change is neither a percent nor points (<c>"Change"</c>).</summary>
    public string ColumnChange { get; init; } = "Change";

    /// <summary>The change column of a Stat compared in points (<c>"Change (pts)"</c>).</summary>
    public string ColumnChangePoints { get; init; } = "Change (pts)";

    /// <summary>The previous value column of a Stat (<c>"Previous"</c>).</summary>
    public string ColumnPrevious { get; init; } = "Previous";

    /// <summary>The goal column of a Stat (<c>"Goal"</c>).</summary>
    public string ColumnGoal { get; init; } = "Goal";

    /// <summary>The minimum column of a Gauge (<c>"Minimum"</c>).</summary>
    public string ColumnMinimum { get; init; } = "Minimum";

    /// <summary>The maximum column of a Gauge (<c>"Maximum"</c>).</summary>
    public string ColumnMaximum { get; init; } = "Maximum";

    /// <summary>The target column of a Gauge (<c>"Target"</c>).</summary>
    public string ColumnTarget { get; init; } = "Target";

    /// <summary>The percent column of a List (<c>"Percent (%)"</c>).</summary>
    public string ColumnPercent { get; init; } = "Percent (%)";

    /// <summary>The description column of List, Feed and Alerts (<c>"Description"</c>).</summary>
    public string ColumnDescription { get; init; } = "Description";

    /// <summary>The time column of a Feed, and of a Chart placed by its <c>Times</c> without an <c>XLabel</c> (<c>"Time"</c>).</summary>
    public string ColumnTime { get; init; } = "Time";

    /// <summary>The column of the bubble sizes of a series of a scatter Chart, given the label of the series (<c>"Size of Revenue"</c>).</summary>
    public Func<string, string> ColumnSizeOf { get; init; } = label => $"Size of {label}";

    /// <summary>The event column of a Feed (<c>"Event"</c>).</summary>
    public string ColumnEvent { get; init; } = "Event";

    /// <summary>The severity column of Alerts (<c>"Severity"</c>).</summary>
    public string ColumnSeverity { get; init; } = "Severity";

    /// <summary>The alert column of Alerts (<c>"Alert"</c>).</summary>
    public string ColumnAlert { get; init; } = "Alert";

    /// <summary>The relative times as the <c>DashboardFormat.FormatRelativeTime</c> overload takes them.</summary>
    public DashboardRelativeTimeTexts RelativeTime => new()
    {
        JustNow = RelativeJustNow,
        MinutesAgo = RelativeMinutes,
        HoursAgo = RelativeHours,
        Yesterday = RelativeYesterday,
        DaysAgo = RelativeDays,
    };
}
