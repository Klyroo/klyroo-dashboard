using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Klyroo.Dashboard;

/// <summary>Lifecycle state of a dashboard query or derived resource.</summary>
public enum DashboardResourceState
{
    /// <summary>The resource has not loaded yet, or a <c>requires</c> gate kept it from loading and no default value was supplied.</summary>
    Idle,
    /// <summary>The first load is running and no data is available yet.</summary>
    Loading,
    /// <summary>Data is available. A refresh can still be running; check <see cref="IDashboardSource.Refreshing"/>.</summary>
    Ready,
    /// <summary>The last load threw. <see cref="IDashboardSource.Error"/> holds the message and the previous data, if any, is kept.</summary>
    Error,
    /// <summary>The <c>enabled</c> predicate returned <see langword="false"/>. The data is the default value and a card bound to the resource is not rendered.</summary>
    Disabled,
}

/// <summary>Execution stage of a dashboard query.</summary>
public enum DashboardQueryStage
{
    /// <summary>Loaded first, all resources of this stage in parallel. <see cref="DashboardController.State"/> only looks at these resources.</summary>
    Essential,
    /// <summary>Loaded once every <see cref="Essential"/> resource has settled, in parallel with the active deferred resources.</summary>
    Background,
    /// <summary>Not loaded by <see cref="DashboardController.RefreshAsync"/> until the resource is activated, by <see cref="IDashboardSource.ActivateAsync"/> or by the first render of a card bound to it. After that it is refreshed with the background stage.</summary>
    Deferred,
}

/// <summary>Block rendering phase determined by <c>KlyDashboardCard</c>.</summary>
public enum DashboardBlockPhase
{
    /// <summary>The source has not loaded yet. The card shows a skeleton, or nothing when the source is disabled.</summary>
    Idle,
    /// <summary>The source is loading for the first time. The card shows a skeleton.</summary>
    Loading,
    /// <summary>The source failed. The card shows the error message and a retry button.</summary>
    Error,
    /// <summary>The source is ready, or there is no source, but the block has nothing to show.</summary>
    Empty,
    /// <summary>The block content is rendered.</summary>
    Content,
}

/// <summary>Skeleton geometry kind rendered while a <c>KlyDashboardCard</c> is loading.</summary>
public enum DashboardSkeletonKind
{
    /// <summary>Generic list rows. Rendered as three lines.</summary>
    Rows,
    /// <summary>A large value and a caption, used by <c>KlyDashboardStat</c>.</summary>
    Stat,
    /// <summary>A grid of metrics, used by <c>KlyDashboardStats</c>. Rendered as three lines.</summary>
    Stats,
    /// <summary>A gauge, used by <c>KlyDashboardGauge</c>. Rendered as three lines.</summary>
    Gauge,
    /// <summary>A definition list, used by <c>KlyDashboardDetails</c>. Rendered as three lines.</summary>
    Details,
    /// <summary>Four vertical bars of different heights.</summary>
    Bars,
    /// <summary>Paired bars: three groups of two vertical bars.</summary>
    Paired,
    /// <summary>A funnel, used by <c>KlyDashboardBars</c> with the <c>funnel</c> variant. Rendered as three lines.</summary>
    Funnel,
    /// <summary>Stacked bars: three horizontal bars split into segments.</summary>
    Stack,
    /// <summary>A table, used by <c>KlyDashboardTable</c>. Rendered as three lines.</summary>
    Table,
    /// <summary>A timeline, used by <c>KlyDashboardFeed</c>. Rendered as three lines.</summary>
    Feed,
    /// <summary>Same shape as <see cref="Bars"/>, used by <c>KlyDashboardChart</c> when <c>Type</c> is <c>line</c>.</summary>
    Lines,
    /// <summary>A donut chart, used by <c>KlyDashboardChart</c> when <c>Type</c> is <c>donut</c>. Rendered as three lines.</summary>
    Donut,
}

/// <summary>Preset number formats supported by <c>DashboardFormat</c>.</summary>
public enum DashboardFormatPreset
{
    /// <summary>Grouped number with at most one decimal, switching to compact notation from 10,000 (<c>1,234.5</c>, <c>12.6K</c>).</summary>
    Number,
    /// <summary>Rounded to the nearest integer, midpoints to even, with group separators (<c>1,235</c>).</summary>
    Integer,
    /// <summary>Grouped number with at most one decimal and no compact notation (<c>1,234.5</c>).</summary>
    Decimal,
    /// <summary>Thousands, millions, billions and trillions with at most one decimal (<c>12.6K</c>, <c>2.4M</c>, <c>1.1B</c>, <c>3T</c>).</summary>
    Compact,
    /// <summary>A value already expressed in percent, with a percent sign placed as the culture places it (<c>14.2</c> gives <c>14.2%</c>, <c>14,2 %</c> in French).</summary>
    Percent,
    /// <summary>A fraction multiplied by 100, with a percent sign (<c>0.57</c> gives <c>57%</c>).</summary>
    Ratio,
    /// <summary>A signed percent change, with a plus sign when positive (<c>+14.2%</c>, <c>-4.5%</c>).</summary>
    Delta,
    /// <summary>A signed difference in percentage points (<c>+2.1 pts</c>, <c>+1 pt</c>).</summary>
    Points,
    /// <summary>A grouped number with a plus sign when positive (<c>+1,200</c>).</summary>
    Signed,
    /// <summary>
    /// An amount of money, with the symbol and the decimals of its currency, placed as the culture places them (<c>$1,234.50</c>, <c>1 234,50 €</c>, <c>¥1,235</c>).
    /// The currency is the ISO 4217 code the block or <c>DashboardFormat.Format</c> is given (<c>EUR</c>, <c>USD</c>), or the currency of the culture when there is none.
    /// </summary>
    Currency,
}

/// <summary>Comparison period mode for date ranges and KPI comparisons.</summary>
public enum DashboardComparisonMode
{
    /// <summary>No comparison.</summary>
    None,
    /// <summary>The period of the same length that ends the day before the range starts.</summary>
    Previous,
    /// <summary>The same dates one year earlier. February 29 becomes February 28 when the previous year is not a leap year.</summary>
    Year,
}

/// <summary>Filter control kind in a <c>DashboardController</c>. It picks the control drawn by the toolbar of <c>KlyDashboardPage</c>; the selection is always stored as strings, see <see cref="DashboardFilterControl"/>.</summary>
public enum DashboardFilterKind
{
    /// <summary>Free text, drawn as a text box. The text is applied when the box loses focus or the user presses Enter.</summary>
    String,
    /// <summary>A number, drawn as a number box and stored in the invariant culture (<c>1234.5</c>).</summary>
    Number,
    /// <summary>A yes or no choice, drawn as an option list. Without items it offers <see cref="DashboardFilterControl.BooleanOptions"/> (<c>true</c>, <c>false</c>).</summary>
    Boolean,
    /// <summary>A single date, drawn as a date picker and stored as <c>yyyy-MM-dd</c>.</summary>
    Date,
    /// <summary>A start and an end date, drawn as two date pickers and stored as two <c>yyyy-MM-dd</c> values, start then end. An open bound is an empty string.</summary>
    DateRange,
    /// <summary>One value out of a fixed set, drawn as an option list.</summary>
    Enum,
    /// <summary>A choice among <see cref="DashboardFilterControl.Items"/>, drawn as an option list. This is the default.</summary>
    Options,
    /// <summary>Options loaded from a remote source, drawn as an option list. Give <see cref="DashboardFilterControl.LoadItems"/> to look for them while the user types, or load them yourself and assign <see cref="DashboardFilterControl.Items"/>, which renders the toolbar again.</summary>
    Remote,
    /// <summary>A <see cref="DashboardComparisonMode"/> choice, drawn as an option list. Without items it offers <see cref="DashboardFilterControl.ComparisonOptions"/> (<c>none</c>, <c>previous</c>, <c>year</c>).</summary>
    Comparison,
    /// <summary>A control drawn by the host application through the <c>CustomFilter</c> template of <c>KlyDashboardPage</c>. Without the template the toolbar leaves the filter out.</summary>
    Custom,
}

/// <summary>Alert severity level for <c>KlyDashboardAlerts</c>.</summary>
public enum DashboardAlertSeverity
{
    /// <summary>A failure. Shown with the label <c>Critical</c> and sorted first.</summary>
    Error,
    /// <summary>Something that needs attention. Shown with the label <c>Warning</c>.</summary>
    Warning,
    /// <summary>Information. Shown with the label <c>Info</c>.</summary>
    Info,
    /// <summary>A resolved condition. Shown with the label <c>Resolved</c> and sorted last.</summary>
    Success,
}

/// <summary>
/// What drives a block: the state of some data and how to load it. <see cref="DashboardResource{TData}"/> loads it, <see cref="DashboardLiveSource{TData}"/> is pushed from elsewhere, and your own
/// class can implement it for the rest. Register it with <see cref="DashboardController"/>.
/// </summary>
public interface IDashboardSource
{
    /// <summary>
    /// Raised after every change of the state or of the data, on any thread. A source registered with a controller renders the page with it. Raise it in your own source: one that does not implement
    /// it shows a change only when the page renders for another reason.
    /// </summary>
    event Action? Changed
    {
        add { }
        remove { }
    }

    /// <summary>Identifier of the source, unique within a controller by convention.</summary>
    string Key { get; }
    /// <summary>The stage in which <see cref="DashboardController.RefreshAsync"/> loads the source.</summary>
    DashboardQueryStage Stage { get; }
    /// <summary>The lifecycle state of the source.</summary>
    DashboardResourceState State { get; }
    /// <summary>The message of the last failure, or <see langword="null"/> when the last load succeeded.</summary>
    string? Error { get; }
    /// <summary><see langword="true"/> while data that was already loaded is being reloaded. The old data stays visible.</summary>
    bool Refreshing { get; }
    /// <summary><see langword="true"/> while any load is running, first load or refresh.</summary>
    bool Fetching { get; }
    /// <summary>When data was last loaded successfully, or <see langword="null"/> if it never was.</summary>
    DateTimeOffset? UpdatedAt { get; }
    /// <summary><see langword="true"/> once the source has been activated or loaded. Deferred sources are refreshed by the controller only when active.</summary>
    bool Active { get; }
    /// <summary>Marks the source active and loads it if it has never loaded, or if it was disabled and is enabled again.</summary>
    Task ActivateAsync();
    /// <summary>Reloads the source. A load still running from an earlier call is cancelled and its result ignored.</summary>
    Task RefreshAsync();
}

/// <summary>
/// A source whose loaded data can be written as JSON text and read back, so that a render hands it to the next one instead of
/// loading it again: the prerender of a Blazor page to its interactive render, for example. The text is written with a
/// <see cref="JsonTypeInfo{T}"/> the app gives, never by reflection, so it works with trimming and NativeAOT.
/// </summary>
public interface IDashboardPersistentSource : IDashboardSource
{
    /// <summary>The loaded data as JSON text, or <see langword="null"/> when there is nothing to hand over: no <see cref="JsonTypeInfo{T}"/>, no successful load yet, or a load still running.</summary>
    string? ExportJson();

    /// <summary>
    /// Takes data written by <see cref="ExportJson"/> as if it had been loaded at <paramref name="updatedAt"/>, and sets <see cref="Restored"/>.
    /// Returns <see langword="false"/> and changes nothing when the source cannot take it: no <see cref="JsonTypeInfo{T}"/>, a load already
    /// started, a disabled or disposed source, a closed <c>requires</c> gate, or text that does not read as the data type.
    /// </summary>
    bool RestoreJson(string json, DateTimeOffset? updatedAt);

    /// <summary>
    /// <see langword="true"/> while the data is the one <see cref="RestoreJson"/> took back: <see cref="DashboardController.LoadAsync"/> keeps it
    /// instead of loading again. Any load, <c>SetData</c>, <c>SetError</c> or closed gate clears it.
    /// </summary>
    bool Restored { get; }
}

// The first load of a page (DashboardController.LoadAsync): a resource whose data was restored keeps it, once its gates pass.
internal interface IDashboardFirstLoad
{
    Task LoadKeepingRestoredAsync();

    /// <summary>A load was asked for, even one that a closed gate skipped.</summary>
    bool Asked { get; }
}

/// <summary>
/// A staged, optionally gated asynchronous data resource managed by a <c>DashboardController</c>.
/// </summary>
public sealed class DashboardResource<TData> : IDashboardPersistentSource, IDashboardFirstLoad, IDisposable
{
    private readonly Func<CancellationToken, Task<TData>>? _loader;
    private readonly Func<bool>? _enabled;
    private readonly Func<bool>? _requires;
    private readonly JsonTypeInfo<TData>? _json;
    private CancellationTokenSource? _load;
    private bool _asked;
    private bool _disposed;

    /// <summary>Creates a resource.</summary>
    /// <param name="key">Identifier of the resource.</param>
    /// <param name="loader">Loads the data. Its token is cancelled when a newer load starts, when the resource becomes disabled or its <paramref name="requires"/> gate closes, when <see cref="SetData"/> or <see cref="SetError"/> replaces the result, and when the resource is disposed; the result of a cancelled load is ignored. When <see langword="null"/>, <see cref="RefreshAsync"/> only marks the resource ready, and you feed it with <see cref="SetData"/>.</param>
    /// <param name="stage">The stage in which the controller loads the resource.</param>
    /// <param name="defaultValue">The data used before the first load, when the resource is disabled, and when <paramref name="requires"/> is not met.</param>
    /// <param name="enabled">Returns <see langword="false"/> to disable the resource. Evaluated here and on every activation and refresh.</param>
    /// <param name="requires">Returns <see langword="false"/> when a precondition is missing (for example a selected customer). Evaluated on every refresh: the loader is skipped and the data resets to <paramref name="defaultValue"/>.</param>
    /// <param name="json">
    /// Writes and reads the data as JSON, usually a property of a source-generated <c>JsonSerializerContext</c> (<c>AppJson.Default.Summary</c>).
    /// With it, the data a prerender loaded can be handed to the interactive render instead of being loaded twice (see <see cref="IDashboardPersistentSource"/>);
    /// without it, every render loads the data itself.
    /// </param>
    public DashboardResource(
        string key,
        Func<CancellationToken, Task<TData>>? loader = null,
        DashboardQueryStage stage = DashboardQueryStage.Essential,
        TData? defaultValue = default,
        Func<bool>? enabled = null,
        Func<bool>? requires = null,
        JsonTypeInfo<TData>? json = null)
    {
        Key = key;
        _loader = loader;
        _json = json;
        Stage = stage;
        DefaultValue = defaultValue;
        Data = defaultValue;
        _enabled = enabled;
        _requires = requires;
        if (_enabled is not null && !_enabled())
        {
            State = DashboardResourceState.Disabled;
        }
    }

    /// <summary>Raised after every state change of the resource, on the thread that made the change.</summary>
    public event Action? Changed;

    /// <summary>Identifier of the resource.</summary>
    public string Key { get; }
    /// <summary>The stage in which the controller loads the resource.</summary>
    public DashboardQueryStage Stage { get; }
    /// <summary>The data used before the first load, when disabled, and when the <c>requires</c> gate is closed.</summary>
    public TData? DefaultValue { get; }
    /// <summary>The current data. After a failed load it keeps the last successful value.</summary>
    public TData? Data { get; private set; }
    /// <summary>The lifecycle state of the resource.</summary>
    public DashboardResourceState State { get; private set; } = DashboardResourceState.Idle;
    /// <summary>The message of the last failure, or <see langword="null"/>.</summary>
    public string? Error { get; private set; }
    /// <summary><see langword="true"/> while data that was already loaded is being reloaded.</summary>
    public bool Refreshing { get; private set; }
    /// <summary><see langword="true"/> while the loader is running.</summary>
    public bool Fetching { get; private set; }
    /// <summary>When data was last set or loaded successfully (UTC).</summary>
    public DateTimeOffset? UpdatedAt { get; private set; }
    /// <summary><see langword="true"/> once the resource has been activated, loaded or fed with <see cref="SetData"/>.</summary>
    public bool Active { get; private set; }
    /// <inheritdoc />
    public bool Restored { get; private set; }

    /// <summary>Sets the resource data directly and transitions to <c>DashboardResourceState.Ready</c>. A load in progress is cancelled and its result ignored.</summary>
    public void SetData(TData? data)
    {
        CancelLoad();
        Restored = false;
        Data = data;
        Error = null;
        State = DashboardResourceState.Ready;
        Refreshing = false;
        Fetching = false;
        UpdatedAt = DateTimeOffset.UtcNow;
        Active = true;
        Changed?.Invoke();
    }

    /// <summary>Transitions the resource to <c>DashboardResourceState.Error</c>. A load in progress is cancelled and its result ignored.</summary>
    public void SetError(string message)
    {
        CancelLoad();
        Restored = false;
        Error = message;
        State = DashboardResourceState.Error;
        Refreshing = false;
        Fetching = false;
        Changed?.Invoke();
    }

    /// <summary>Marks the resource active and loads it when its state is <see cref="DashboardResourceState.Idle"/>, or <see cref="DashboardResourceState.Disabled"/> with an <c>enabled</c> predicate that now returns <see langword="true"/>. A resource that is still disabled stays <see cref="DashboardResourceState.Disabled"/> with its default value, and <see cref="Changed"/> is only raised when it was not disabled before.</summary>
    public async Task ActivateAsync()
    {
        if (_disposed) return;
        if (_enabled is not null && !_enabled())
        {
            MarkDisabled();
            return;
        }
        Active = true;
        if (State is DashboardResourceState.Idle or DashboardResourceState.Disabled)
        {
            await RefreshAsync();
        }
    }

    /// <summary>Runs the loader. A disabled resource goes to <see cref="DashboardResourceState.Disabled"/>. An unmet <c>requires</c> gate resets the data to the default value without calling the loader. Otherwise the state is <see cref="DashboardResourceState.Loading"/> on the first load, or stays <see cref="DashboardResourceState.Ready"/> with <see cref="Refreshing"/> set on later ones. An exception from the loader is caught and stored in <see cref="Error"/>.</summary>
    /// <remarks>A call cancels the load still running from an earlier call: the latest call wins, and the result of a superseded load is ignored even when its loader does not observe the token. After <see cref="Dispose"/> the call does nothing.</remarks>
    public Task RefreshAsync() => RefreshCoreAsync(keepRestored: false);

    Task IDashboardFirstLoad.LoadKeepingRestoredAsync() => RefreshCoreAsync(keepRestored: true);

    bool IDashboardFirstLoad.Asked => _asked;

    private async Task RefreshCoreAsync(bool keepRestored)
    {
        _asked = true;
        if (_disposed) return;
        if (_enabled is not null && !_enabled())
        {
            MarkDisabled();
            return;
        }

        if (_requires is not null && !_requires())
        {
            CancelLoad();
            Restored = false;
            State = DefaultValue is not null ? DashboardResourceState.Ready : DashboardResourceState.Idle;
            Data = DefaultValue;
            Refreshing = false;
            Fetching = false;
            Changed?.Invoke();
            return;
        }

        if (keepRestored && Restored)
        {
            // The first load of the page: the data came from the previous render a moment ago.
            return;
        }
        Restored = false;

        if (_loader is null)
        {
            State = DashboardResourceState.Ready;
            UpdatedAt ??= DateTimeOffset.UtcNow;
            Changed?.Invoke();
            return;
        }

        Active = true;
        var load = new CancellationTokenSource();
        // The new load becomes current before the old one is cancelled, so a continuation that runs inline in Cancel sees it is superseded.
        var previous = _load;
        _load = load;
        Cancel(previous);
        // A continuation of the old load that ran inline in Cancel may have settled the resource (SetData, SetError).
        if (!IsCurrent(load))
        {
            load.Dispose();
            return;
        }

        var wasReady = State == DashboardResourceState.Ready;
        Refreshing = wasReady;
        Fetching = true;
        if (!wasReady)
        {
            State = DashboardResourceState.Loading;
        }
        Error = null;
        Changed?.Invoke();

        try
        {
            var data = await _loader(load.Token);
            if (IsCurrent(load))
            {
                Data = data;
                State = DashboardResourceState.Ready;
                UpdatedAt = DateTimeOffset.UtcNow;
            }
        }
        catch (Exception ex)
        {
            if (IsCurrent(load))
            {
                Error = ex.Message;
                State = DashboardResourceState.Error;
            }
        }
        finally
        {
            if (IsCurrent(load))
            {
                _load = null;
                Refreshing = false;
                Fetching = false;
                Changed?.Invoke();
            }
            load.Dispose();
        }
    }

    /// <inheritdoc />
    public string? ExportJson()
    {
        if (_json is null || _disposed || State != DashboardResourceState.Ready || Fetching) return null;
        return JsonSerializer.Serialize(Data!, _json);
    }

    /// <inheritdoc />
    public bool RestoreJson(string json, DateTimeOffset? updatedAt)
    {
        ArgumentNullException.ThrowIfNull(json);
        if (_json is null || _disposed || _load is not null || State is DashboardResourceState.Disabled or DashboardResourceState.Loading) return false;
        if ((_enabled is not null && !_enabled()) || (_requires is not null && !_requires())) return false;
        TData? data;
        try
        {
            data = JsonSerializer.Deserialize(json, _json);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Written by another version of the type, or refused by a custom converter (which can throw anything): the resource loads as if nothing had been handed over.
            return false;
        }
        Data = data;
        Error = null;
        State = DashboardResourceState.Ready;
        Refreshing = false;
        Fetching = false;
        UpdatedAt = updatedAt ?? DateTimeOffset.UtcNow;
        Active = true;
        Restored = true;
        Changed?.Invoke();
        return true;
    }

    /// <summary>Cancels the load in progress and makes later calls to <see cref="RefreshAsync"/> and <see cref="ActivateAsync"/> do nothing. The state and the data are left as they are. <c>DashboardController.Dispose</c> disposes the resources registered with it.</summary>
    public void Dispose()
    {
        _disposed = true;
        CancelLoad();
    }

    private bool IsCurrent(CancellationTokenSource load) => !_disposed && ReferenceEquals(_load, load);

    private void MarkDisabled()
    {
        var wasBusy = _load is not null;
        CancelLoad();
        Restored = false;
        var changed = State != DashboardResourceState.Disabled || wasBusy;
        State = DashboardResourceState.Disabled;
        Data = DefaultValue;
        Refreshing = false;
        Fetching = false;
        if (changed)
        {
            Changed?.Invoke();
        }
    }

    private void CancelLoad()
    {
        var current = _load;
        _load = null;
        Cancel(current);
    }

    private static void Cancel(CancellationTokenSource? load)
    {
        if (load is null) return;
        try
        {
            load.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The load finished and disposed its source in the meantime.
        }
    }
}

/// <summary>An option item in a <c>DashboardFilterControl</c>.</summary>
/// <param name="Value">The value stored in the selection.</param>
/// <param name="Label">The text shown to the user.</param>
/// <param name="Description">A secondary line under the label in the option menu of the toolbar.</param>
/// <param name="Icon">The name of a Klyroo.UI icon (for example <c>globe</c> or <c>i-lucide-globe</c>) shown before the label in the option menu of the toolbar.</param>
/// <param name="Disabled">Whether the option cannot be selected.</param>
public sealed record DashboardOption(
    string Value,
    string Label,
    string? Description = null,
    string? Icon = null,
    bool Disabled = false);

/// <summary>A preset value in a <c>DashboardFilterControl</c>.</summary>
/// <param name="Label">The text of the preset button.</param>
/// <param name="Values">The values selected when the preset is applied, normalized as by <see cref="DashboardFilterControl.SetValues"/>.</param>
/// <param name="Icon">The name of a Klyroo.UI icon shown before the label of the preset button in the toolbar.</param>
public sealed record DashboardFilterPreset(
    string Label,
    IReadOnlyList<string> Values,
    string? Icon = null);

/// <summary>Interactive filter control state managed by <c>DashboardController</c>.</summary>
/// <remarks>
/// The selection is a list of strings whatever the kind. The toolbar of <c>KlyDashboardPage</c> writes them as follows:
/// <see cref="DashboardFilterKind.String"/> stores the text, <see cref="DashboardFilterKind.Number"/> an invariant-culture number
/// (<c>1234.5</c>), <see cref="DashboardFilterKind.Date"/> an ISO date (<c>yyyy-MM-dd</c>), <see cref="DashboardFilterKind.DateRange"/>
/// two ISO dates, start then end (an open bound is an empty string), <see cref="DashboardFilterKind.Boolean"/> <c>true</c> or
/// <c>false</c>, and <see cref="DashboardFilterKind.Comparison"/> <c>none</c>, <c>previous</c> or <c>year</c>, which
/// <c>Enum.TryParse&lt;DashboardComparisonMode&gt;(value, ignoreCase: true, out var mode)</c> reads back.
/// </remarks>
public sealed partial class DashboardFilterControl
{
    private readonly List<string> _values = [];
    private readonly List<string> _defaultValues = [];
    private IReadOnlyList<DashboardOption> _items;
    private bool _enabled = true;

    /// <summary>The options a <see cref="DashboardFilterKind.Boolean"/> filter gets when it is created without items: <c>true</c> (Yes) and <c>false</c> (No). The labels are English; the filter bar writes <see cref="DashboardTexts.Yes"/> and <see cref="DashboardTexts.No"/> of the locale (<see cref="FilteredItemsIn"/>).</summary>
    public static IReadOnlyList<DashboardOption> BooleanOptions { get; } =
        [new("true", "Yes"), new("false", "No")];

    /// <summary>The options a <see cref="DashboardFilterKind.Comparison"/> filter gets when it is created without items: <c>none</c>, <c>previous</c> and <c>year</c>, the names of the <see cref="DashboardComparisonMode"/> members in lowercase. The labels are English; the filter bar writes the ones of <see cref="DashboardTexts"/> in the locale (<see cref="FilteredItemsIn"/>).</summary>
    public static IReadOnlyList<DashboardOption> ComparisonOptions { get; } =
        [new("none", "No comparison"), new("previous", "Previous period"), new("year", "Previous year")];

    /// <summary>Creates a filter control.</summary>
    /// <param name="key">Identifier of the filter.</param>
    /// <param name="label">Text shown on the filter pill.</param>
    /// <param name="kind">What the control selects. It picks the control the toolbar of <c>KlyDashboardPage</c> draws.</param>
    /// <param name="items">The selectable options. A <see cref="DashboardFilterKind.Boolean"/> or <see cref="DashboardFilterKind.Comparison"/> filter created without items gets <see cref="BooleanOptions"/> or <see cref="ComparisonOptions"/>.</param>
    /// <param name="defaultValues">The values selected at the start and restored by <see cref="Reset"/>.</param>
    /// <param name="multiple">Whether several values can be selected.</param>
    /// <param name="searchable">Whether the option list shows a search box.</param>
    /// <param name="max">The maximum number of selected values when <paramref name="multiple"/> is set. <see cref="Toggle"/>, <see cref="ApplyPreset"/> and <see cref="SetValues"/> enforce it.</param>
    /// <param name="placeholder">Text shown when nothing is selected.</param>
    /// <param name="headless">When set, the filter is not drawn by the toolbar, never counts as changed and is not touched by <see cref="DashboardController.ResetFilters"/>. Use it for a value your code drives.</param>
    /// <param name="presets">Shortcuts that select a set of values in one click.</param>
    public DashboardFilterControl(
        string key,
        string label,
        DashboardFilterKind kind = DashboardFilterKind.Options,
        IReadOnlyList<DashboardOption>? items = null,
        IReadOnlyList<string>? defaultValues = null,
        bool multiple = false,
        bool searchable = false,
        int? max = null,
        string placeholder = "All",
        bool headless = false,
        IReadOnlyList<DashboardFilterPreset>? presets = null)
    {
        Key = key;
        Label = label;
        Kind = kind;
        _items = items is { Count: > 0 } ? items
            : kind == DashboardFilterKind.Boolean ? BooleanOptions
            : kind == DashboardFilterKind.Comparison ? ComparisonOptions
            : items ?? [];
        Multiple = multiple;
        Searchable = searchable;
        Max = max;
        Placeholder = placeholder;
        Headless = headless;
        Presets = presets ?? [];

        if (defaultValues is { Count: > 0 })
        {
            _defaultValues.AddRange(defaultValues);
            _values.AddRange(defaultValues);
        }
    }

    /// <summary>Raised after the selection changes through <see cref="Value"/>, <see cref="Toggle"/>, <see cref="ApplyPreset"/>, <see cref="SetValues"/> or <see cref="Reset"/>, and when <see cref="Enabled"/> changes the values the filter reports. Resources do not reload on their own: subscribe here to call <see cref="DashboardController.RefreshAsync"/>.</summary>
    public event Action? ChangedEvent;

    /// <summary>Raised when <see cref="Enabled"/>, <see cref="Items"/>, <see cref="Loading"/>, <see cref="LoadError"/> or a label changes without changing the reported values, so that the controller can tell the page to render again.</summary>
    internal event Action? MetaChanged;

    /// <summary>Identifier of the filter.</summary>
    public string Key { get; }
    /// <summary>Text shown on the filter pill.</summary>
    public string Label { get; }
    /// <summary>What the control selects. The toolbar of <c>KlyDashboardPage</c> draws a text box for <see cref="DashboardFilterKind.String"/>, a number box for <see cref="DashboardFilterKind.Number"/>, a date picker for <see cref="DashboardFilterKind.Date"/>, two for <see cref="DashboardFilterKind.DateRange"/>, your <c>CustomFilter</c> template for <see cref="DashboardFilterKind.Custom"/>, and the option list for the other kinds.</summary>
    public DashboardFilterKind Kind { get; }
    /// <summary>Whether several values can be selected.</summary>
    public bool Multiple { get; }
    /// <summary>Whether the option list shows a search box.</summary>
    public bool Searchable { get; }
    /// <summary>The maximum number of selected values in multiple mode, or <see langword="null"/> for no limit.</summary>
    public int? Max { get; }
    /// <summary>Text shown when nothing is selected.</summary>
    public string Placeholder { get; }
    /// <summary>Whether the filter is driven by code: hidden from the toolbar and ignored by <see cref="Changed"/> and by <see cref="DashboardController.ResetFilters"/>.</summary>
    public bool Headless { get; }
    /// <summary>When <see langword="false"/> the filter is hidden, ignores changes and reports its default values. Changing it closes the option menu and raises <see cref="ChangedEvent"/> when the reported values change; the controller's <c>Changed</c> is raised either way, so the page renders again.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            var before = Values.ToList();
            _enabled = value;
            Open = false;
            if (!value) CancelLoads();
            if (before.SequenceEqual(Values, StringComparer.Ordinal))
            {
                MetaChanged?.Invoke();
            }
            else
            {
                ChangedEvent?.Invoke();
            }
        }
    }
    /// <summary>The selectable options. Replace the list to update the options, for example after loading them; the controller's <c>Changed</c> is raised so the page renders again. With <see cref="LoadItems"/>, each search replaces it. <see langword="null"/> is stored as an empty list.</summary>
    public IReadOnlyList<DashboardOption> Items
    {
        get => _items;
        set
        {
            if (ReferenceEquals(_items, value)) return;
            ReplaceItems(value);
            MetaChanged?.Invoke();
        }
    }
    /// <summary>Shortcuts that select a set of values in one click.</summary>
    public IReadOnlyList<DashboardFilterPreset> Presets { get; }
    /// <summary>The text typed in the search box. Filters <see cref="FilteredItems"/>, or starts <see cref="LoadItems"/> when the filter has one.</summary>
    public string Search
    {
        get => _search;
        set
        {
            var before = _search.Trim();
            _search = value ?? "";
            if (LoadItems is not null && !string.Equals(before, _search.Trim(), StringComparison.Ordinal)) _ = LoadAsync(SearchDebounce);
        }
    }
    /// <summary>Whether the option menu is open in the toolbar. Opening it starts <see cref="LoadItems"/> when the filter has one and its options are not loaded.</summary>
    public bool Open
    {
        get => _open;
        set
        {
            if (_open == value) return;
            _open = value;
            if (value && !Loading && (!_loaded || LoadError is not null)) _ = LoadAsync(TimeSpan.Zero);
        }
    }

    /// <summary>The selected values, or the default values when <see cref="Enabled"/> is <see langword="false"/>.</summary>
    public IReadOnlyList<string> Values => Enabled ? _values : _defaultValues;
    /// <summary>The first selected value. Setting it replaces the selection with that value; <see langword="null"/> or an empty string restores the default values. Ignored when <see cref="Enabled"/> is <see langword="false"/>.</summary>
    public string? Value
    {
        get => Values.Count > 0 ? Values[0] : null;
        set
        {
            if (!Enabled) return;
            _values.Clear();
            if (!string.IsNullOrEmpty(value))
            {
                _values.Add(value);
            }
            else if (_defaultValues.Count > 0)
            {
                _values.AddRange(_defaultValues);
            }
            ChangedEvent?.Invoke();
        }
    }

    /// <summary><see langword="true"/> when the filter is enabled, not headless and its selection differs from the default values (same values in the same order).</summary>
    public bool Changed =>
        Enabled && !Headless && !_values.SequenceEqual(_defaultValues, StringComparer.Ordinal);

    /// <summary>The text of the filter pill: the placeholder when nothing is selected, <c>start – end</c> for a <see cref="DashboardFilterKind.DateRange"/> (with <c>…</c> for an open bound), the labels joined by commas for one or two values, otherwise the first label followed by the number of others (for example <c>EMEA +2</c>).</summary>
    public string Display => Show(null);

    /// <summary><see cref="Display"/> with the options of <see cref="BooleanOptions"/> and <see cref="ComparisonOptions"/> in the words of <paramref name="texts"/> (<c>Oui</c>, <c>Période précédente</c>), as the filter bar shows it. The options you gave keep their label, and the placeholder is yours too.</summary>
    /// <param name="texts">The words, for example a set of <see cref="DashboardLocales.Tables"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="texts"/> is <see langword="null"/>.</exception>
    public string DisplayIn(DashboardTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return Show(texts);
    }

    private string Show(DashboardTexts? texts)
    {
        var current = Values;
        if (current.Count == 0) return Placeholder;
        if (Kind == DashboardFilterKind.DateRange)
        {
            var start = current[0];
            var end = current.Count > 1 ? current[1] : "";
            if (string.IsNullOrEmpty(start) && string.IsNullOrEmpty(end)) return Placeholder;
            return $"{(string.IsNullOrEmpty(start) ? "…" : start)} – {(string.IsNullOrEmpty(end) ? "…" : end)}";
        }
        var labels = current
            .Select(v => LabelOf(v, texts) ?? v)
            .ToList();
        if (labels.Count <= 2) return string.Join(", ", labels);
        return $"{labels[0]} +{labels.Count - 1}";
    }

    /// <summary>The options whose label contains <see cref="Search"/>, ignoring case; all options when the search is blank, or when <see cref="LoadItems"/> has already searched.</summary>
    public IReadOnlyList<DashboardOption> FilteredItems => Matching(Items);

    /// <summary><see cref="FilteredItems"/> with the options of <see cref="BooleanOptions"/> and <see cref="ComparisonOptions"/> in the words of <paramref name="texts"/>, as the menu of the filter bar lists them. <see cref="Search"/> then looks in those words. The options you gave keep their label.</summary>
    /// <param name="texts">The words, for example a set of <see cref="DashboardLocales.Tables"/>.</param>
    /// <exception cref="ArgumentNullException"><paramref name="texts"/> is <see langword="null"/>.</exception>
    public IReadOnlyList<DashboardOption> FilteredItemsIn(DashboardTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        return Matching(Items.Any(i => BuiltInLabel(i, texts) is not null)
            ? Items.Select(i => BuiltInLabel(i, texts) is { } label ? i with { Label = label } : i).ToList()
            : Items);
    }

    private IReadOnlyList<DashboardOption> Matching(IReadOnlyList<DashboardOption> items) =>
        LoadItems is not null || string.IsNullOrWhiteSpace(Search)
            ? items
            : items.Where(i => i.Label.Contains(Search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

    // The label of an option of this library in the given words, or null for an option of the app, even one with the same value and the same label.
    private static string? BuiltInLabel(DashboardOption option, DashboardTexts texts)
    {
        if (!BooleanOptions.Any(o => ReferenceEquals(o, option)) && !ComparisonOptions.Any(o => ReferenceEquals(o, option))) return null;
        return option.Value switch
        {
            "true" => texts.Yes,
            "false" => texts.No,
            "none" => texts.NoComparison,
            "previous" => texts.PreviousPeriod,
            _ => texts.PreviousYear,
        };
    }

    /// <summary>Whether <paramref name="value"/> is selected.</summary>
    /// <param name="value">The option value to look for (ordinal comparison).</param>
    public bool IsSelected(string value) => Values.Contains(value, StringComparer.Ordinal);

    /// <summary>Selects or deselects a value. In single mode the value replaces the selection and the menu closes; it cannot be deselected. In multiple mode the value is added unless <see cref="Max"/> is reached, or removed if already selected. <see cref="ChangedEvent"/> is raised even when nothing changed.</summary>
    /// <param name="value">The option value.</param>
    public void Toggle(string value)
    {
        if (!Enabled) return;
        RememberLabel(value);
        if (!Multiple)
        {
            _values.Clear();
            _values.Add(value);
            Open = false;
            ChangedEvent?.Invoke();
            return;
        }

        if (_values.Contains(value, StringComparer.Ordinal))
        {
            _values.Remove(value);
        }
        else if (Max is null || _values.Count < Max.Value)
        {
            _values.Add(value);
        }
        ChangedEvent?.Invoke();
    }

    /// <summary>Replaces the selection with the values of a preset, normalized as by <see cref="SetValues"/>: one value in single mode, two for a <see cref="DashboardFilterKind.DateRange"/>, at most <see cref="Max"/> in multiple mode.</summary>
    /// <param name="preset">The preset to apply.</param>
    /// <exception cref="ArgumentNullException"><paramref name="preset"/> is <see langword="null"/>.</exception>
    public void ApplyPreset(DashboardFilterPreset preset)
    {
        ArgumentNullException.ThrowIfNull(preset);
        SetValues(preset.Values);
    }

    /// <summary>Replaces the selection and raises <see cref="ChangedEvent"/>. In single mode only the first value is kept, except for a <see cref="DashboardFilterKind.DateRange"/>, which keeps the first two (start and end). In multiple mode duplicates are dropped and at most <see cref="Max"/> values are kept. A list whose values are all empty clears the selection. Ignored when <see cref="Enabled"/> is <see langword="false"/>.</summary>
    /// <param name="values">The new selection, in order.</param>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    public void SetValues(IEnumerable<string> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (!Enabled) return;
        var list = values.Select(v => v ?? "").ToList();
        if (list.All(string.IsNullOrEmpty))
        {
            list.Clear();
        }
        else if (Kind == DashboardFilterKind.DateRange)
        {
            list = list.Take(2).ToList();
        }
        else if (!Multiple)
        {
            list = list.Take(1).ToList();
        }
        else
        {
            list = list.Where(v => v.Length > 0).Distinct(StringComparer.Ordinal).ToList();
            if (Max is { } max)
            {
                list = list.Take(Math.Max(0, max)).ToList();
            }
        }
        _values.Clear();
        _values.AddRange(list);
        ChangedEvent?.Invoke();
    }

    /// <summary>Restores the default values.</summary>
    public void Reset()
    {
        if (!Enabled) return;
        _values.Clear();
        _values.AddRange(_defaultValues);
        ChangedEvent?.Invoke();
    }
}

/// <summary>Metadata for a named dashboard view tab.</summary>
public sealed class DashboardViewMeta
{
    private string? _badge;
    private bool _enabled = true;

    /// <summary>Raised when <see cref="Badge"/> or <see cref="Enabled"/> changes, so that the controller can pick another current view and tell the page to render again.</summary>
    internal event Action? MetaChanged;

    /// <summary>Identifier of the view, the value of <see cref="DashboardController.CurrentView"/> when it is shown.</summary>
    public required string Key { get; init; }
    /// <summary>Text of the view tab.</summary>
    public required string Label { get; init; }
    /// <summary>Small text shown next to the label, such as a count. Hidden when empty or <c>0</c>. Setting it raises the controller's <c>Changed</c>, so the page renders again.</summary>
    public string? Badge
    {
        get => _badge;
        set
        {
            if (string.Equals(_badge, value, StringComparison.Ordinal)) return;
            _badge = value;
            MetaChanged?.Invoke();
        }
    }
    /// <summary>Disabled views are left out of <see cref="DashboardController.Views"/> and cannot become current. Disabling the current view makes the next enabled view current (wrapping to the first), and enabling a view when none is current makes the first enabled view current. Setting it raises the controller's <c>Changed</c>.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (_enabled == value) return;
            _enabled = value;
            MetaChanged?.Invoke();
        }
    }
    /// <summary><see langword="true"/> once the view has been current. Use it to render the content of a tab only after the first visit.</summary>
    public bool Opened { get; set; }
}

/// <summary>
/// Central controller for an analytical dashboard: coordinates filters, views, staged resources
/// (<c>DashboardQueryStage.Essential</c>, <c>DashboardQueryStage.Background</c>, <c>DashboardQueryStage.Deferred</c>)
/// and refresh. It has no UI dependency. Dispose it with the page that owns it: that stops <see cref="AutoRefresh"/> and cancels the loads in progress.
/// </summary>
public sealed partial class DashboardController : IDisposable
{
    private readonly List<DashboardFilterControl> _controls = [];
    private readonly List<DashboardViewMeta> _views = [];
    private readonly List<IDashboardSource> _resources = [];
    private readonly TimeProvider _timeProvider;
    private string? _currentView;
    private int _autoRefresh;
    private CancellationTokenSource? _autoRefreshLoop;
    private bool _disposed;

    /// <summary>Creates a controller.</summary>
    /// <param name="key">Identifier of the dashboard.</param>
    /// <param name="timeProvider">The clock of the <see cref="AutoRefresh"/> timer and of the <see cref="DashboardFilterControl.SearchDebounce"/> of the filters. <see cref="TimeProvider.System"/> when <see langword="null"/>; pass a fake one in tests.</param>
    public DashboardController(string key = "dashboard", TimeProvider? timeProvider = null)
    {
        Key = key;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>Raised when a filter, a view or the current view, or a registered resource changes, and at the end of <see cref="RefreshAsync"/> and <see cref="ResetFilters"/>. It can be raised from any thread, and often several times for one change.</summary>
    public event Action? Changed;

    /// <summary>Identifier of the dashboard.</summary>
    public string Key { get; }
    /// <summary>The filters, in the order they were added.</summary>
    public IReadOnlyList<DashboardFilterControl> Controls => _controls;
    /// <summary>The enabled views, in the order they were added. A new list is built on every call.</summary>
    public IReadOnlyList<DashboardViewMeta> Views => _views.Where(v => v.Enabled).ToList();
    /// <summary>The registered resources, in the order they were registered.</summary>
    public IReadOnlyList<IDashboardSource> Resources => _resources;

    /// <summary>Seconds between two automatic calls to <see cref="RefreshAsync"/>, or 0 (the default) for none. A positive value starts a timer and 0 or a negative value stops it. A tick waits for the refresh it started to finish, so refreshes started by the timer never overlap. The timer resumes on the synchronization context that set the value, if any, and stops when the controller is disposed. Setting it on a disposed controller does nothing. A refresh that throws does not stop the timer.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is larger than <see cref="MaxAutoRefreshSeconds"/>.</exception>
    public int AutoRefresh
    {
        get => _autoRefresh;
        set
        {
            var seconds = Math.Max(0, value);
            // A page can set it after it was disposed, for example when the user leaves during the first load: do nothing.
            if (_disposed) return;
            ArgumentOutOfRangeException.ThrowIfGreaterThan(seconds, MaxAutoRefreshSeconds, nameof(value));
            if (seconds == _autoRefresh && _autoRefreshLoop is not null) return;
            _autoRefresh = seconds;
            StopAutoRefresh();
            if (seconds > 0)
            {
                var loop = new CancellationTokenSource();
                _autoRefreshLoop = loop;
                _ = RunAutoRefreshAsync(TimeSpan.FromSeconds(seconds), loop);
            }
        }
    }

    /// <summary>The key of the view being shown. Setting a key that is unknown or disabled is ignored. Setting a valid key marks the view as opened and raises <see cref="Changed"/>. The first enabled view added becomes current, and when the current view is disabled the next enabled one takes its place.</summary>
    public string? CurrentView
    {
        get => _currentView;
        set
        {
            var target = _views.FirstOrDefault(v => v.Key == value && v.Enabled);
            if (target is null) return;
            _currentView = target.Key;
            target.Opened = true;
            Changed?.Invoke();
        }
    }

    /// <summary><see langword="true"/> when at least one filter differs from its default values.</summary>
    public bool Filtered => _controls.Any(c => c.Changed);
    /// <summary><see langword="true"/> while any resource is loading or refreshing.</summary>
    public bool Refreshing => _resources.Any(r => r.Refreshing || r.Fetching);

    /// <summary>The oldest <see cref="IDashboardSource.UpdatedAt"/> among the resources that have one, or <see langword="null"/> when none has loaded.</summary>
    public DateTimeOffset? UpdatedAt
    {
        get
        {
            var dates = _resources.Where(r => r.UpdatedAt.HasValue).Select(r => r.UpdatedAt!.Value).ToList();
            return dates.Count > 0 ? dates.Min() : null;
        }
    }

    /// <summary>The combined state of the <see cref="DashboardQueryStage.Essential"/> resources, computed by <see cref="CombineStates"/>. Background and deferred resources are ignored.</summary>
    public DashboardResourceState State =>
        CombineStates(_resources.Where(r => r.Stage == DashboardQueryStage.Essential).Select(r => r.State));

    /// <summary>Adds a filter and forwards its changes, including changes of <see cref="DashboardFilterControl.Enabled"/> and <see cref="DashboardFilterControl.Items"/> and the loads of its options, to <see cref="Changed"/>.</summary>
    /// <param name="filter">The filter to add.</param>
    /// <returns>The same filter.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="filter"/> is <see langword="null"/>.</exception>
    public DashboardFilterControl AddFilter(DashboardFilterControl filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        filter.ChangedEvent += () =>
        {
            ApplyDeferredQuery();
            Changed?.Invoke();
        };
        filter.MetaChanged += () =>
        {
            ApplyDeferredQuery();
            Changed?.Invoke();
        };
        filter.Clock = _timeProvider;
        _controls.Add(filter);
        return filter;
    }

    /// <summary>Adds a view tab. The first enabled view added becomes the current one. Later changes of its <c>Badge</c> and <c>Enabled</c> raise <see cref="Changed"/>.</summary>
    /// <param name="key">Identifier of the view.</param>
    /// <param name="label">Text of the tab.</param>
    /// <param name="badge">Small text shown next to the label.</param>
    /// <param name="enabled">Whether the view is available.</param>
    /// <returns>The view, which you can update later (badge, enabled).</returns>
    public DashboardViewMeta AddView(string key, string label, string? badge = null, bool enabled = true)
    {
        var meta = new DashboardViewMeta { Key = key, Label = label, Badge = badge, Enabled = enabled };
        meta.MetaChanged += OnViewChanged;
        _views.Add(meta);
        if (_currentView is null && enabled)
        {
            _currentView = key;
            meta.Opened = true;
        }
        return meta;
    }

    /// <summary>Registers a resource so that <see cref="RefreshAsync"/> loads it, its changes are forwarded to <see cref="Changed"/> and <see cref="Dispose"/> disposes it.</summary>
    /// <typeparam name="TData">The type of the resource data.</typeparam>
    /// <param name="resource">The resource to register.</param>
    /// <returns>The same resource.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resource"/> is <see langword="null"/>.</exception>
    public DashboardResource<TData> RegisterResource<TData>(DashboardResource<TData> resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        Add(resource);
        return resource;
    }

    /// <summary>
    /// Registers any other source, such as a <see cref="DashboardLiveSource{TData}"/> or your own <see cref="IDashboardSource"/>, as a resource: <see cref="RefreshAsync"/> refreshes it, its
    /// <see cref="IDashboardSource.Changed"/> is forwarded to <see cref="Changed"/>, and <see cref="Dispose"/> stops listening to it and disposes it when it is disposable. A source that several
    /// dashboards share must therefore not be disposable: give each its own, over what they share.
    /// </summary>
    /// <typeparam name="TSource">The type of the source.</typeparam>
    /// <param name="source">The source to register.</param>
    /// <returns>The same source.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    public TSource RegisterResource<TSource>(TSource source) where TSource : class, IDashboardSource
    {
        ArgumentNullException.ThrowIfNull(source);
        Add(source);
        return source;
    }

    private void Add(IDashboardSource source)
    {
        source.Changed += OnSourceChanged;
        _resources.Add(source);
    }

    private void OnSourceChanged() => Changed?.Invoke();

    /// <summary>Restores the default values of every enabled filter that is not headless.</summary>
    public void ResetFilters()
    {
        foreach (var control in _controls)
        {
            if (control.Enabled && !control.Headless)
            {
                control.Reset();
            }
        }
        Changed?.Invoke();
    }

    /// <summary>Loads all <see cref="DashboardQueryStage.Essential"/> resources in parallel, waits for them, then loads the <see cref="DashboardQueryStage.Background"/> resources and the already active <see cref="DashboardQueryStage.Deferred"/> ones in parallel. A resource still loading from an earlier call is cancelled and loaded again. After <see cref="Dispose"/> it does nothing.</summary>
    /// <returns>A task that completes when both stages have settled. Loader failures do not throw: they end up in <see cref="IDashboardSource.Error"/>.</returns>
    public Task RefreshAsync() => LoadStagesAsync(keepRestored: false);

    /// <summary>
    /// The first load of a page: like <see cref="RefreshAsync"/>, except that a resource whose data was handed over by an earlier render
    /// (<see cref="IDashboardPersistentSource.Restored"/>) keeps it instead of loading again. Call it once where the page loads its data,
    /// and <see cref="RefreshAsync"/> for every later reload. Without restored data, it is the same as <see cref="RefreshAsync"/>.
    /// </summary>
    /// <returns>A task that completes when both stages have settled.</returns>
    public Task LoadAsync() => LoadStagesAsync(keepRestored: true);

    private async Task LoadStagesAsync(bool keepRestored)
    {
        if (_disposed) return;
        Task Load(IDashboardSource r) => keepRestored && r is IDashboardFirstLoad first ? first.LoadKeepingRestoredAsync() : r.RefreshAsync();
        var essentials = _resources.Where(r => r.Stage == DashboardQueryStage.Essential).ToList();
        await Task.WhenAll(essentials.Select(Load));
        var backgrounds = _resources.Where(r => r.Stage == DashboardQueryStage.Background).ToList();
        var activeDeferred = _resources.Where(r => r.Stage == DashboardQueryStage.Deferred && r.Active).ToList();
        await Task.WhenAll(backgrounds.Concat(activeDeferred).Select(Load));
        if (_disposed) return;
        Changed?.Invoke();
    }

    /// <summary>
    /// A text that changes when a filter value changes: the keys and values of the filters. <c>DashboardPersistence</c> stores it with the
    /// handed-over data and refuses the data when the next render starts from other filter values.
    /// </summary>
    public string FilterFingerprint()
    {
        var text = new StringBuilder();
        foreach (var control in _controls)
        {
            text.Append(control.Key.Length).Append(':').Append(control.Key).Append('=');
            // Each value is written with its length, so no value can be mistaken for two.
            foreach (var value in control.Values) text.Append(value.Length).Append(':').Append(value);
            text.Append(';');
        }
        return text.ToString();
    }

    /// <summary>Stops the <see cref="AutoRefresh"/> timer and disposes the registered resources that are disposable, which cancels their loads, and cancels the loads of the filters. Later calls to <see cref="RefreshAsync"/> do nothing.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopAutoRefresh();
        _autoRefresh = 0;
        foreach (var resource in _resources)
        {
            resource.Changed -= OnSourceChanged;
            (resource as IDisposable)?.Dispose();
        }
        foreach (var control in _controls)
        {
            control.CloseLoads();
        }
    }

    /// <summary>The largest <see cref="AutoRefresh"/> interval, one day in seconds.</summary>
    public const int MaxAutoRefreshSeconds = 86_400;

    private async Task RunAutoRefreshAsync(TimeSpan interval, CancellationTokenSource loop)
    {
        var cancellationToken = loop.Token;
        using var timer = new PeriodicTimer(interval, _timeProvider);
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                try
                {
                    await RefreshAsync();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A failing source or Changed subscriber must not stop the timer; the next tick tries again.
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // AutoRefresh was changed or the controller was disposed.
        }
        finally
        {
            if (ReferenceEquals(_autoRefreshLoop, loop)) _autoRefreshLoop = null;
            loop.Dispose();
        }
    }

    private void StopAutoRefresh()
    {
        var loop = _autoRefreshLoop;
        _autoRefreshLoop = null;
        if (loop is null) return;
        try
        {
            loop.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The loop already ended.
        }
    }

    private void OnViewChanged()
    {
        var current = _views.FirstOrDefault(v => v.Key == _currentView);
        if (current is not { Enabled: true })
        {
            DashboardViewMeta? next;
            if (current is null)
            {
                next = _views.FirstOrDefault(v => v.Enabled);
            }
            else
            {
                var index = _views.IndexOf(current);
                next = _views.Skip(index + 1).Concat(_views.Take(index)).FirstOrDefault(v => v.Enabled);
            }
            _currentView = next?.Key;
            if (next is not null)
            {
                next.Opened = true;
            }
        }
        Changed?.Invoke();
    }

    /// <summary>Combines several states into one. Disabled states are ignored. No state gives <see cref="DashboardResourceState.Ready"/>, only disabled states give <see cref="DashboardResourceState.Disabled"/>, then any error wins, then any loading, then all idle gives <see cref="DashboardResourceState.Idle"/>, otherwise <see cref="DashboardResourceState.Ready"/>.</summary>
    /// <param name="states">The states to combine.</param>
    /// <returns>The combined state.</returns>
    public static DashboardResourceState CombineStates(IEnumerable<DashboardResourceState> states)
    {
        var list = states.ToList();
        if (list.Count == 0) return DashboardResourceState.Ready;
        var active = list.Where(s => s != DashboardResourceState.Disabled).ToList();
        if (active.Count == 0) return DashboardResourceState.Disabled;
        if (active.Contains(DashboardResourceState.Error)) return DashboardResourceState.Error;
        if (active.Contains(DashboardResourceState.Loading)) return DashboardResourceState.Loading;
        if (active.All(s => s == DashboardResourceState.Idle)) return DashboardResourceState.Idle;
        return DashboardResourceState.Ready;
    }
}

/// <summary>Tabular view and CSV export representation of a dashboard block.</summary>
/// <param name="Key">The key of the cell in each row.</param>
/// <param name="Label">The column header.</param>
/// <param name="Numeric">Whether cells hold numbers: right-aligned in the table view, and written unquoted by the CSV export when they read as a number. The ready-made blocks write them with <see cref="DashboardFormat.FormatInvariant"/>.</param>
public sealed record DashboardDataColumn(string Key, string Label, bool Numeric = false);

/// <summary>Tabular representation of a dashboard block used by "View as table" and "Download CSV".</summary>
/// <param name="Columns">The columns, in display order.</param>
/// <param name="Rows">The rows: the text of each cell by column key, <see langword="null"/> for an empty cell. The ready-made blocks put raw invariant-culture numbers in numeric columns (<c>12600</c>, not <c>12.6K</c>) and the rows they show, after their <c>Limit</c>. The table view and the CSV file both use them, unless <see cref="Display"/> or <see cref="Raw"/> gives one of the two its own.</param>
public sealed record DashboardDataTable(
    IReadOnlyList<DashboardDataColumn> Columns,
    IReadOnlyList<IReadOnlyDictionary<string, string?>> Rows)
{
    private readonly IReadOnlyList<IReadOnlyDictionary<string, string?>>? _display, _raw;

    /// <summary>The rows "View as table" shows, for a reader: <c>12.6K</c>, <c>Mar 2, 2026</c>. They are <see cref="Rows"/> unless you set them, with the same rows in the same order.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, string?>> Display { get => _display ?? Rows; init => _display = value; }

    /// <summary>The rows <see cref="DashboardFormat.ExportCsv"/> writes, for a program: full precision in the invariant culture (<see cref="DashboardFormat.FormatInvariant"/>), dates in ISO 8601. They are <see cref="Rows"/> unless you set them.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, string?>> Raw { get => _raw ?? Rows; init => _raw = value; }
}

/// <summary>The words <see cref="DashboardFormat.FormatRelativeTime(DateTimeOffset?, DateTimeOffset?, DashboardRelativeTimeTexts)"/> uses. A new instance holds the English words.</summary>
public sealed record DashboardRelativeTimeTexts
{
    /// <summary>The English words, the ones <see cref="DashboardFormat.FormatRelativeTime(DateTimeOffset?, DateTimeOffset?)"/> uses.</summary>
    public static DashboardRelativeTimeTexts English { get; } = new();

    /// <summary>A moment under 45 seconds ago.</summary>
    public string JustNow { get; init; } = "just now";

    /// <summary>A moment less than 45 minutes ago, given the number of minutes (at least 1).</summary>
    public Func<int, string> MinutesAgo { get; init; } = n => $"{n} min ago";

    /// <summary>A moment less than 22 hours ago, given the number of hours (at least 1).</summary>
    public Func<int, string> HoursAgo { get; init; } = n => $"{n} hr ago";

    /// <summary>A moment about a day ago.</summary>
    public string Yesterday { get; init; } = "yesterday";

    /// <summary>A moment less than a week ago, given the number of days.</summary>
    public Func<int, string> DaysAgo { get; init; } = n => $"{n} days ago";
}

/// <summary>
/// Number, delta, relative-time, comparison-range and CSV helpers. Numbers use the invariant culture and the words are English unless you pass others, so a result never depends on the machine; the components pass
/// the format culture of Klyroo.UI (the current culture in .NET MAUI) and the <see cref="DashboardTexts"/> of the locale. <see cref="FormatInvariant"/> is always invariant.
/// </summary>
public static class DashboardFormat
{
    /// <summary>The placeholder shown for a missing, <c>NaN</c> or infinite number: an em dash.</summary>
    public const string MissingValue = "—";

    /// <summary>Formats a number with a preset. A <see langword="null"/>, <c>NaN</c> or infinite value gives <see cref="MissingValue"/>.</summary>
    /// <param name="value">The number to format.</param>
    /// <param name="preset">The format to apply.</param>
    /// <param name="culture">The culture for separators. The invariant culture when <see langword="null"/>, not the current culture.</param>
    /// <returns>The formatted text.</returns>
    public static string Format(double? value, DashboardFormatPreset preset = DashboardFormatPreset.Number, CultureInfo? culture = null) =>
        Format(value, preset, culture, null);

    /// <summary>Formats a number with a preset, and an amount of money in the given currency. A <see langword="null"/>, <c>NaN</c> or infinite value gives <see cref="MissingValue"/>.</summary>
    /// <param name="value">The number to format.</param>
    /// <param name="preset">The format to apply.</param>
    /// <param name="culture">The culture for separators, and for the place of the currency symbol. The invariant culture when <see langword="null"/>, not the current culture.</param>
    /// <param name="currency">The ISO 4217 code of the currency (<c>EUR</c>, <c>USD</c>, <c>JPY</c>) of the <see cref="DashboardFormatPreset.Currency"/> preset; the other presets ignore it. When <see langword="null"/>, the currency of <paramref name="culture"/>. A code without a known symbol is written as is (<c>SEK 1,234.50</c>).</param>
    /// <returns>The formatted text.</returns>
    public static string Format(double? value, DashboardFormatPreset preset, CultureInfo? culture, string? currency) =>
        Format(value, preset, culture, currency, null);

    /// <summary>Formats a number with a preset, an amount of money in the given currency, and a compact number with the given suffixes. A <see langword="null"/>, <c>NaN</c> or infinite value gives <see cref="MissingValue"/>.</summary>
    /// <param name="value">The number to format.</param>
    /// <param name="preset">The format to apply.</param>
    /// <param name="culture">The culture for separators, and for the place of the currency symbol. The invariant culture when <see langword="null"/>, not the current culture.</param>
    /// <param name="currency">The ISO 4217 code of the currency of the <see cref="DashboardFormatPreset.Currency"/> preset; the other presets ignore it. When <see langword="null"/>, the currency of <paramref name="culture"/>.</param>
    /// <param name="compactSuffixes">The suffixes of thousands, millions, billions and trillions of the <see cref="DashboardFormatPreset.Compact"/> preset and of the large values of <see cref="DashboardFormatPreset.Number"/>, as <see cref="DashboardTexts.CompactSuffixes"/> holds them. <c>K</c>, <c>M</c>, <c>B</c> and <c>T</c> when <see langword="null"/>.</param>
    /// <returns>The formatted text.</returns>
    /// <exception cref="ArgumentException"><paramref name="compactSuffixes"/> does not hold four suffixes.</exception>
    public static string Format(double? value, DashboardFormatPreset preset, CultureInfo? culture, string? currency, IReadOnlyList<string>? compactSuffixes)
    {
        if (compactSuffixes is not null) CheckSuffixes(compactSuffixes);
        return Write(value, preset, culture, currency, compactSuffixes ?? DefaultCompactSuffixes, EnglishPoints);
    }

    /// <summary>
    /// Formats a number with a preset and the words of a set of texts, as the blocks do: the suffixes of <see cref="DashboardTexts.CompactSuffixes"/> and the points of <see cref="DashboardTexts.Points"/>
    /// (<c>DashboardFormat.Format(DashboardLocales.Fr, 2.1, DashboardFormatPreset.Points, CultureInfo.GetCultureInfo("fr-FR"))</c> gives <c>+2,1 pts</c>). The texts do not choose the separators: give the culture too.
    /// A <see langword="null"/>, <c>NaN</c> or infinite value gives <see cref="MissingValue"/>.
    /// </summary>
    /// <param name="texts">The words, for example a set of <see cref="DashboardLocales.Tables"/>.</param>
    /// <param name="value">The number to format.</param>
    /// <param name="preset">The format to apply.</param>
    /// <param name="culture">The culture for separators, and for the place of the currency symbol. The invariant culture when <see langword="null"/>, not the current culture.</param>
    /// <param name="currency">The ISO 4217 code of the currency of the <see cref="DashboardFormatPreset.Currency"/> preset; the other presets ignore it. When <see langword="null"/>, the currency of <paramref name="culture"/>.</param>
    /// <returns>The formatted text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="texts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><see cref="DashboardTexts.CompactSuffixes"/> does not hold four suffixes.</exception>
    public static string Format(DashboardTexts texts, double? value, DashboardFormatPreset preset = DashboardFormatPreset.Number, CultureInfo? culture = null, string? currency = null)
    {
        ArgumentNullException.ThrowIfNull(texts);
        CheckSuffixes(texts.CompactSuffixes);
        return Write(value, preset, culture, currency, texts.CompactSuffixes, texts.Points);
    }

    private static string Write(double? value, DashboardFormatPreset preset, CultureInfo? culture, string? currency, IReadOnlyList<string> suffixes, Func<double, string, string> points)
    {
        if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value))
        {
            return MissingValue;
        }
        var v = value.Value;
        var c = culture ?? CultureInfo.InvariantCulture;
        if (preset == DashboardFormatPreset.Currency)
        {
            return FormatMoney(v, c, currency);
        }
        // A value that rounds to zero at the precision shown is a plain zero: no "-0", and no sign that tells a change where the text shows none.
        if (RoundsToZero(preset switch
        {
            DashboardFormatPreset.Integer => Math.Round(v),
            DashboardFormatPreset.Ratio => v * 100.0,
            _ => v,
        }, preset == DashboardFormatPreset.Integer ? 0 : 1))
        {
            v = 0;
        }
        return preset switch
        {
            DashboardFormatPreset.Integer => Math.Round(v).ToString("#,0", c),
            DashboardFormatPreset.Decimal => v.ToString("#,0.#", c),
            DashboardFormatPreset.Compact => Compact(v, c, suffixes),
            DashboardFormatPreset.Percent => FormatPercent(v, c, signed: false),
            DashboardFormatPreset.Ratio => FormatPercent(v * 100.0, c, signed: false),
            DashboardFormatPreset.Delta => FormatPercent(v, c, signed: true),
            DashboardFormatPreset.Points => points(v, (v > 0 ? "+" : "") + v.ToString("0.#", c)),
            DashboardFormatPreset.Signed => (v > 0 ? "+" : "") + v.ToString("#,0.#", c),
            _ => Math.Abs(v) >= 10_000 ? Compact(v, c, suffixes) : v.ToString("#,0.#", c),
        };
    }

    private static readonly string[] DefaultCompactSuffixes = ["K", "M", "B", "T"];

    internal static string EnglishPoints(double value, string number) => number + (Math.Abs(Math.Abs(value) - 1.0) < 0.0001 ? " pt" : " pts");

    private static void CheckSuffixes(IReadOnlyList<string> suffixes)
    {
        if (suffixes.Count != 4) throw new ArgumentException("Give four suffixes: thousands, millions, billions and trillions.", nameof(suffixes));
    }

    /// <summary>Formats a number with the <c>K</c>, <c>M</c>, <c>B</c> and <c>T</c> suffixes and at most one decimal. The suffix is chosen after rounding, so <c>999,999</c> gives <c>1M</c>, not <c>1000K</c>.</summary>
    /// <param name="value">The number to format.</param>
    /// <param name="culture">The culture for separators. The invariant culture when <see langword="null"/>.</param>
    /// <returns>The formatted text, or <see cref="MissingValue"/>.</returns>
    public static string FormatCompact(double? value, CultureInfo? culture = null) =>
        FormatCompact(value, culture, DefaultCompactSuffixes);

    /// <summary>
    /// Formats a number with the given suffixes of thousands, millions, billions and trillions and at most one decimal, as <see cref="DashboardTexts.CompactSuffixes"/> of the locale
    /// holds them (<c>1,2 k</c> and <c>3,4 Md</c> in French, <c>1,2 Tsd.</c> in German). A suffix is written right after the number: give it its leading no-break space when the
    /// language sets one. The suffix is chosen after rounding, so <c>999,999</c> gives <c>1M</c>, not <c>1000K</c>.
    /// </summary>
    /// <param name="value">The number to format.</param>
    /// <param name="culture">The culture for separators. The invariant culture when <see langword="null"/>.</param>
    /// <param name="suffixes">The four suffixes, for thousands, millions, billions and trillions.</param>
    /// <returns>The formatted text, or <see cref="MissingValue"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="suffixes"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="suffixes"/> does not hold four suffixes.</exception>
    public static string FormatCompact(double? value, CultureInfo? culture, IReadOnlyList<string> suffixes)
    {
        ArgumentNullException.ThrowIfNull(suffixes);
        CheckSuffixes(suffixes);
        if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value)) return MissingValue;
        return Compact(value.Value, culture ?? CultureInfo.InvariantCulture, suffixes);
    }

    private static string Compact(double value, CultureInfo culture, IReadOnlyList<string> suffixes)
    {
        var tier = 0;
        var scaled = value;
        while (tier < suffixes.Count && Math.Abs(scaled) >= 1_000)
        {
            scaled /= 1_000;
            tier++;
        }
        var rounded = Math.Round(scaled, 1, MidpointRounding.AwayFromZero);
        if (tier < suffixes.Count && Math.Abs(rounded) >= 1_000)
        {
            rounded = Math.Round(rounded / 1_000, 1, MidpointRounding.AwayFromZero);
            tier++;
        }
        // A negative value that rounds to zero is written 0, not -0.
        return (rounded == 0 ? 0 : rounded).ToString("0.#", culture) + (tier == 0 ? "" : suffixes[tier - 1]);
    }

    // The percent patterns of NumberFormatInfo.PercentPositivePattern and PercentNegativePattern: n is the number, % the symbol,
    // - the minus sign. The space is a no-break space, so the sign never goes to the next line.
    private static readonly string[] PositivePercentPatterns = ["n %", "n%", "%n", "% n"];
    private static readonly string[] NegativePercentPatterns = ["-n %", "-n%", "-%n", "%-n", "%n-", "n-%", "n%-", "-% n", "n %-", "% n-", "% -n", "n- %"];

    // A percent with at most one decimal, written as the culture writes it (12.5%, 12,5 %, %12,5); the invariant culture keeps 12.5%.
    private static string FormatPercent(double value, CultureInfo culture, bool signed)
    {
        var digits = Math.Abs(value).ToString("0.#", culture);
        var f = culture.NumberFormat;
        var plus = signed && value > 0;
        string pattern;
        if (culture.Name.Length == 0)
        {
            pattern = value < 0 ? "-n%" : "n%";
        }
        else if (value < 0)
        {
            pattern = f.PercentNegativePattern is >= 0 and < 12 ? NegativePercentPatterns[f.PercentNegativePattern] : "-n%";
        }
        else
        {
            pattern = f.PercentPositivePattern is >= 0 and < 4 ? PositivePercentPatterns[f.PercentPositivePattern] : "n%";
        }
        var text = new StringBuilder(plus ? f.PositiveSign : "");
        foreach (var ch in pattern)
        {
            text.Append(ch switch
            {
                'n' => digits,
                '%' => f.PercentSymbol,
                '-' => f.NegativeSign,
                _ => "\u00A0",
            });
        }
        return text.ToString();
    }

    // The symbols of the most used currencies, written where the culture is not of their country, as Intl.NumberFormat writes them in English.
    private static readonly Dictionary<string, string> CurrencySymbols = new(StringComparer.OrdinalIgnoreCase)
    {
        ["EUR"] = "€",
        ["USD"] = "$",
        ["GBP"] = "£",
        ["JPY"] = "¥",
        ["CNY"] = "CN¥",
        ["INR"] = "₹",
        ["KRW"] = "₩",
        ["BRL"] = "R$",
        ["CAD"] = "CA$",
        ["AUD"] = "A$",
        ["NZD"] = "NZ$",
        ["MXN"] = "MX$",
        ["HKD"] = "HK$",
        ["TWD"] = "NT$",
        ["ILS"] = "₪",
        ["VND"] = "₫",
    };

    // The currencies whose minor unit is not the cent (ISO 4217).
    private static readonly Dictionary<string, int> CurrencyDecimals = new(StringComparer.OrdinalIgnoreCase)
    {
        ["JPY"] = 0,
        ["KRW"] = 0,
        ["VND"] = 0,
        ["CLP"] = 0,
        ["ISK"] = 0,
        ["PYG"] = 0,
        ["UGX"] = 0,
        ["RWF"] = 0,
        ["KMF"] = 0,
        ["GNF"] = 0,
        ["DJF"] = 0,
        ["BIF"] = 0,
        ["VUV"] = 0,
        ["XAF"] = 0,
        ["XOF"] = 0,
        ["XPF"] = 0,
        ["BHD"] = 3,
        ["IQD"] = 3,
        ["JOD"] = 3,
        ["KWD"] = 3,
        ["LYD"] = 3,
        ["OMR"] = 3,
        ["TND"] = 3,
    };

    private static string FormatMoney(double value, CultureInfo culture, string? currency)
    {
        var format = (NumberFormatInfo)culture.NumberFormat.Clone();
        if (currency is { Length: > 0 })
        {
            var code = currency.Trim().ToUpperInvariant();
            format.CurrencySymbol = RegionCurrency(culture) == code ? culture.NumberFormat.CurrencySymbol : CurrencySymbols.GetValueOrDefault(code, code);
            format.CurrencyDecimalDigits = CurrencyDecimals.GetValueOrDefault(code, 2);
        }
        // A symbol made of letters (CHF, SEK) is kept apart from the number, and a negative amount has a minus sign, not the
        // parentheses of accounting (the invariant culture writes (¤1.00)), so it reads like the other numbers of the dashboard.
        var letters = format.CurrencySymbol.Length > 0 && char.IsLetter(format.CurrencySymbol[^1]);
        if (letters && format.CurrencyPositivePattern == 0) format.CurrencyPositivePattern = 2;
        format.CurrencyNegativePattern = format.CurrencyNegativePattern switch
        {
            0 => letters ? 9 : 1,
            14 => 9,
            4 => 5,
            15 => 8,
            1 when letters => 9,
            var pattern => pattern,
        };
        var amount = RoundsToZero(value, format.CurrencyDecimalDigits) ? 0 : value;
        return amount.ToString("C", format);
    }

    // The ISO code of the currency of the culture's country, or null for a culture without one (the invariant culture, a neutral culture).
    private static string? RegionCurrency(CultureInfo culture)
    {
        if (culture.Name.Length == 0 || culture.IsNeutralCulture) return null;
        try
        {
            return new RegionInfo(culture.Name).ISOCurrencySymbol;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    // The text of a number of a block: the formatter of the block when it has one, else the preset. A missing value is the placeholder.
    internal static string FormatWith(double? value, Func<double, string>? formatter, DashboardFormatPreset preset, CultureInfo culture, string? currency, DashboardTexts texts)
    {
        if (value is not { } v || !double.IsFinite(v)) return MissingValue;
        return formatter is not null ? formatter(v) : Format(texts, v, preset, culture, currency);
    }

    // Whether the value is written as zero once rounded to that many decimals.
    private static bool RoundsToZero(double value, int decimals) =>
        Math.Round(value, decimals, MidpointRounding.AwayFromZero) == 0;

    /// <summary>Writes a number as the cells of a <see cref="DashboardDataTable"/> carry it: in the invariant culture, without grouping and with every significant digit (<c>12600</c>, <c>-4.25</c>), so that it keeps full precision. <see cref="ExportCsv"/> writes it with a decimal comma for the cultures that use one.</summary>
    /// <param name="value">The number to write.</param>
    /// <returns>The text, or <see langword="null"/> for a <see langword="null"/>, <c>NaN</c> or infinite value (an empty cell).</returns>
    public static string? FormatInvariant(double? value)
    {
        if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value)) return null;
        return value.Value.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Formats an amount with the currency symbol in front and at most two decimals. The symbol position does not follow the culture.</summary>
    /// <param name="value">The amount.</param>
    /// <param name="currencySymbol">The text put before the amount.</param>
    /// <param name="culture">The culture for separators. The invariant culture when <see langword="null"/>.</param>
    /// <returns>The formatted text, or <see cref="MissingValue"/>.</returns>
    public static string FormatCurrency(double? value, string currencySymbol = "€", CultureInfo? culture = null)
    {
        if (value is null || double.IsNaN(value.Value) || double.IsInfinity(value.Value)) return MissingValue;
        var c = culture ?? CultureInfo.InvariantCulture;
        var amount = RoundsToZero(value.Value, 2) ? 0 : value.Value;
        return $"{currencySymbol}{amount.ToString("#,0.##", c)}";
    }

    /// <summary>Describes how long ago something happened: <c>just now</c> under 45 seconds, then minutes, and hours under 22 hours. After that it counts calendar days: hours for a moment of the same day, <c>yesterday</c>, days under a week, and an ISO date (<c>yyyy-MM-dd</c>) beyond that. The days are those of the offset of <paramref name="now"/>, so the text agrees with the day headings of <c>KlyDashboardFeed</c>. The text is English: pass <see cref="DashboardRelativeTimeTexts"/> to the overload for another language.</summary>
    /// <param name="value">The moment to describe.</param>
    /// <param name="now">The reference moment. The current UTC time when <see langword="null"/>.</param>
    /// <returns>The text, or an empty string when <paramref name="value"/> is <see langword="null"/>.</returns>
    public static string FormatRelativeTime(DateTimeOffset? value, DateTimeOffset? now = null) =>
        FormatRelativeTime(value, now, DashboardRelativeTimeTexts.English);

    /// <summary>Describes how long ago something happened like <see cref="FormatRelativeTime(DateTimeOffset?, DateTimeOffset?)"/>, with the wording of <paramref name="texts"/>. Past a week the text is still an ISO date.</summary>
    /// <param name="value">The moment to describe.</param>
    /// <param name="now">The reference moment. The current UTC time when <see langword="null"/>.</param>
    /// <param name="texts">The words to use, for example those of another language.</param>
    /// <returns>The text, or an empty string when <paramref name="value"/> is <see langword="null"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="texts"/> is <see langword="null"/>.</exception>
    public static string FormatRelativeTime(DateTimeOffset? value, DateTimeOffset? now, DashboardRelativeTimeTexts texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        if (value is null) return "";
        var reference = now ?? DateTimeOffset.UtcNow;
        var diff = reference - value.Value;
        if (diff.TotalSeconds < 45) return texts.JustNow;
        if (diff.TotalMinutes < 45) return texts.MinutesAgo(Math.Max(1, (int)Math.Round(diff.TotalMinutes)));
        // From here the text names a day, so it counts calendar days and not periods of 24 hours: 23 hours ago can be today, and 46 hours ago yesterday.
        var day = value.Value.ToOffset(reference.Offset).Date;
        var days = (reference.Date - day).Days;
        if (diff.TotalHours < 22 || days == 0) return texts.HoursAgo(Math.Max(1, (int)Math.Round(diff.TotalHours)));
        if (days == 1) return texts.Yesterday;
        if (days < 7) return texts.DaysAgo(days);
        return day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>Computes the comparison range of a date range. <see cref="DashboardComparisonMode.Previous"/> gives the range of the same number of days that ends the day before the start. <see cref="DashboardComparisonMode.Year"/> shifts both bounds back one year, clamping February 29.</summary>
    /// <param name="range">The current range, inclusive of both days.</param>
    /// <param name="comparison">The comparison mode.</param>
    /// <returns>The comparison range, or <see langword="null"/> when <paramref name="range"/> is <see langword="null"/> or the mode is <see cref="DashboardComparisonMode.None"/>.</returns>
    public static (DateTimeOffset Start, DateTimeOffset End)? ResolveComparisonRange(
        (DateTimeOffset Start, DateTimeOffset End)? range,
        DashboardComparisonMode comparison)
    {
        if (range is null || comparison == DashboardComparisonMode.None) return null;
        var (start, end) = range.Value;
        if (comparison == DashboardComparisonMode.Year)
        {
            return (ShiftYearBack(start), ShiftYearBack(end));
        }

        var days = Math.Max(1, (int)Math.Round((end.UtcDateTime.Date - start.UtcDateTime.Date).TotalDays) + 1);
        return (start.AddDays(-days), start.AddDays(-1));
    }

    // AddYears clamps February 29 to February 28 and keeps the fraction of a second, so the end of a day (23:59:59.9999999) stays the end of a day.
    private static DateTimeOffset ShiftYearBack(DateTimeOffset dt) => dt.AddYears(-1);

    /// <summary>Turns a title into a file name: lowercase, accents removed, anything that is not a letter or digit collapsed into one hyphen. Falls back to <c>dashboard</c> when nothing is left.</summary>
    /// <param name="title">The block title.</param>
    /// <param name="extension">The extension, without the dot.</param>
    /// <returns>The file name, for example <c>monthly-revenue.csv</c>.</returns>
    public static string ResolveFileName(string? title, string extension = "csv")
    {
        if (string.IsNullOrWhiteSpace(title)) return $"dashboard.{extension}";
        var formD = title.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        var prevHyphen = false;
        foreach (var ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(ch))
            {
                sb.Append(char.ToLowerInvariant(ch));
                prevHyphen = false;
            }
            else if (!prevHyphen && sb.Length > 0)
            {
                sb.Append('-');
                prevHyphen = true;
            }
        }
        var slug = sb.ToString().Trim('-');
        return string.IsNullOrEmpty(slug) ? $"dashboard.{extension}" : $"{slug}.{extension}";
    }

    /// <summary>Serializes the <see cref="DashboardDataTable.Raw"/> rows of a table to CSV. The text starts with a UTF-8 byte order mark, uses <c>;</c> as delimiter when the culture has a comma as decimal separator and <c>,</c> otherwise, and ends every line, the header included, with <c>\r\n</c>. Headers and text cells are quoted. A cell of a numeric column that reads as a number is written bare, with a decimal comma instead of the invariant point when the delimiter is <c>;</c>, unless it contains the delimiter, a quote or a line break, in which case it is quoted too. Any other cell that starts with <c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, a tab or a carriage return gets a leading apostrophe, so that a spreadsheet does not run it as a formula.</summary>
    /// <param name="table">The table to export.</param>
    /// <param name="culture">The culture that picks the delimiter and, with the invariant culture, decides whether a numeric cell reads as a number. The invariant culture when <see langword="null"/>.</param>
    /// <returns>The CSV text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="table"/> is <see langword="null"/>.</exception>
    public static string ExportCsv(DashboardDataTable table, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(table);
        var c = culture ?? CultureInfo.InvariantCulture;
        var delimiter = c.NumberFormat.NumberDecimalSeparator == "," ? ';' : ',';
        var sb = new StringBuilder();
        sb.Append('\uFEFF');

        sb.Append(string.Join(delimiter, table.Columns.Select(col => QuoteCsv(NeutralizeFormula(col.Label))))).Append("\r\n");
        foreach (var row in table.Raw)
        {
            var cells = new List<string>(table.Columns.Count);
            foreach (var col in table.Columns)
            {
                row.TryGetValue(col.Key, out var val);
                if (val is null)
                {
                    cells.Add("");
                }
                else if (col.Numeric && IsNumber(val, c))
                {
                    // A spreadsheet that reads ';' files (decimal-comma cultures) reads "4,25" as a number and "4.25" as text.
                    var number = delimiter == ';' && InvariantPlainNumber(val) ? val.Replace('.', ',') : val;
                    cells.Add(NeedsQuoting(number, delimiter) ? QuoteCsv(number) : number);
                }
                else
                {
                    cells.Add(QuoteCsv(NeutralizeFormula(val)));
                }
            }
            sb.Append(string.Join(delimiter, cells)).Append("\r\n");
        }
        return sb.ToString();
    }

    private static bool InvariantPlainNumber(string text) =>
        text.Length > 0 && text.AsSpan().TrimStart('-').Length > 0
        && text.AsSpan().TrimStart('-').IndexOfAnyExcept("0123456789.") < 0
        && text.Count(ch => ch == '.') <= 1;

    private static bool IsNumber(string text, CultureInfo culture) =>
        double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out _)
        || double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, culture, out _);

    private static string NeutralizeFormula(string text) =>
        text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + text : text;

    private static bool NeedsQuoting(string text, char delimiter) =>
        text.Contains(delimiter) || text.AsSpan().IndexOfAny('"', '\r', '\n') >= 0;

    private static string QuoteCsv(string text) =>
        $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
}

/// <summary>Status pill shown on a <c>KlyDashboardStat</c> or <c>DashboardStatsItem</c>.</summary>
/// <param name="Label">The text of the pill.</param>
/// <param name="Color">A semantic color name such as <c>success</c>, <c>warning</c>, <c>error</c>, <c>info</c> or <c>primary</c>; neutral when <see langword="null"/>. It must not be empty.</param>
public sealed record DashboardStatus(string Label, string? Color = null);

/// <summary>One metric entry inside <c>KlyDashboardStats</c>.</summary>
/// <param name="Key">Identifier of the metric.</param>
/// <param name="Label">The metric name.</param>
/// <param name="Value">The value, or <see langword="null"/> to show a dash.</param>
/// <param name="Format">How the value is formatted.</param>
/// <param name="Delta">The change in percent, shown next to the value.</param>
/// <param name="InvertDelta">When set, a negative delta is shown as good news (for churn or cost).</param>
/// <param name="Caption">A line of text under the value.</param>
/// <param name="Progress">A progress bar from 0 to 100.</param>
/// <param name="Status">A status pill.</param>
public sealed record DashboardStatsItem(
    string Key,
    string Label,
    double? Value,
    DashboardFormatPreset Format = DashboardFormatPreset.Number,
    double? Delta = null,
    bool InvertDelta = false,
    string? Caption = null,
    double? Progress = null,
    DashboardStatus? Status = null)
{
    /// <summary>Writes the value instead of <see cref="Format"/>, as a chart's <c>valueFormatter</c> does. It is not called for a missing, <c>NaN</c> or infinite value, which shows the placeholder.</summary>
    public Func<double, string>? Formatter { get; init; }

    /// <summary>The ISO 4217 code of the currency (<c>EUR</c>, <c>USD</c>) when <see cref="Format"/> is <see cref="DashboardFormatPreset.Currency"/>. The currency of the page culture when <see langword="null"/>.</summary>
    public string? Currency { get; init; }
}

/// <summary>One definition row inside <c>KlyDashboardDetails</c>.</summary>
/// <param name="Key">Identifier of the row.</param>
/// <param name="Label">The term.</param>
/// <param name="Value">The text of the definition. An empty value is shown as the missing-value placeholder.</param>
/// <param name="Hint">A line of help text under the value.</param>
/// <param name="Mono">Whether the value uses a monospaced font.</param>
/// <param name="Copy">Whether a button after the value copies it to the clipboard. It needs an interactive render mode.</param>
/// <param name="Href">When set, the value is a link. A <c>javascript:</c>, <c>vbscript:</c> or <c>data:</c> address is not drawn as a link.</param>
/// <param name="FullSpan">Whether the row spans both columns on wide screens.</param>
/// <param name="Hidden">Whether the row is left out.</param>
public sealed record DashboardDetailsItem(
    string Key,
    string Label,
    string? Value,
    string? Hint = null,
    bool Mono = false,
    bool Copy = false,
    string? Href = null,
    bool FullSpan = false,
    bool Hidden = false);

/// <summary>One horizontal bar entry in <c>KlyDashboardBars</c>.</summary>
/// <param name="Label">The name of the bar.</param>
/// <param name="Value">The value that sets the bar length.</param>
/// <param name="Tag">A small monospaced tag next to the label.</param>
/// <param name="Meta">A text shown instead of the formatted value.</param>
/// <param name="Selected">Marks the row as selected (<c>data-selected</c>).</param>
public sealed record DashboardBarItem(
    string Label,
    double Value,
    string? Tag = null,
    string? Meta = null,
    bool Selected = false);

/// <summary>One ranked row in <c>KlyDashboardList</c>.</summary>
/// <param name="Label">The name of the row.</param>
/// <param name="Description">A line of text under the label.</param>
/// <param name="Value">The value, formatted with the list <c>Format</c>.</param>
/// <param name="Percent">A percentage shown before the value.</param>
/// <param name="Delta">A percent change, green when positive, red when negative and muted when it is zero. A NaN or infinite change is not shown.</param>
/// <param name="LeadingText">Short text in a circle before the label, such as initials or a rank.</param>
/// <param name="Href">When set, the label is a link. A <c>javascript:</c>, <c>vbscript:</c> or <c>data:</c> address is not drawn as a link: the row then behaves as one without an address.</param>
/// <param name="Selected">Marks the row as selected (<c>data-selected</c>).</param>
public sealed record DashboardListItem(
    string Label,
    string? Description = null,
    double? Value = null,
    double? Percent = null,
    double? Delta = null,
    string? LeadingText = null,
    string? Href = null,
    bool Selected = false);

/// <summary>How a <see cref="DashboardTableColumn{TRow}"/> shows and sorts its values.</summary>
public enum DashboardTableColumnKind
{
    /// <summary>The value as text. A string is shown as it is; a date or a number is formatted with the culture of the page on screen, and written invariantly (ISO 8601 dates, <c>.</c> as the decimal mark) in the table view and the CSV export. Strings sort ignoring case, other comparable values (a date) by value, and values of different types (a column of <see cref="object"/>) by their text.</summary>
    Text,
    /// <summary>A number formatted with the <see cref="DashboardTableColumn{TRow}.Format"/> of the column, right-aligned, sorted by value.</summary>
    Number,
    /// <summary>A percent change: <c>+12.5%</c>, green when positive and red when negative (reversed by <see cref="DashboardTableColumn{TRow}.InvertDelta"/>).</summary>
    Delta,
    /// <summary>A percentage.</summary>
    Percent,
    /// <summary>A number with a bar scaled to the largest value of the column.</summary>
    Bar,
}

/// <summary>Creates the columns of <c>KlyDashboardTable&lt;TRow&gt;</c>. The column reads its value from the row with a delegate, so nothing is looked up by name and a wrong type does not compile.</summary>
public static class DashboardTableColumn
{
    /// <summary>Creates a column that shows <paramref name="value"/> of each row.</summary>
    /// <typeparam name="TRow">The row type of the table.</typeparam>
    /// <typeparam name="TValue">The type the column reads, such as <see cref="string"/>, <see cref="double"/>, <see cref="decimal"/>, <see cref="int"/> or a nullable number. A <see langword="null"/> shows the missing-value placeholder and sorts last.</typeparam>
    /// <param name="key">The key of the column: the sort key (<see cref="DashboardTableSort.Key"/>), the column of the table view and of the CSV export.</param>
    /// <param name="label">The column header.</param>
    /// <param name="value">Reads the value from a row, <c>r =&gt; r.Revenue</c>.</param>
    /// <param name="format">The number format of <see cref="DashboardTableColumnKind.Number"/> and <see cref="DashboardTableColumnKind.Bar"/> cells. Delta and percent cells use their own format.</param>
    /// <param name="kind">How the column shows its values. When <see langword="null"/>, a number type gives <see cref="DashboardTableColumnKind.Number"/> and any other type <see cref="DashboardTableColumnKind.Text"/>.</param>
    /// <param name="invertDelta">When set, a negative <see cref="DashboardTableColumnKind.Delta"/> is shown as good news.</param>
    /// <param name="sortable">Whether the header is a sort button.</param>
    /// <returns>The column, to pass in <c>KlyDashboardTable&lt;TRow&gt;.Columns</c>.</returns>
    /// <exception cref="ArgumentException"><paramref name="kind"/> is a number kind (<see cref="DashboardTableColumnKind.Number"/>, <see cref="DashboardTableColumnKind.Delta"/>, <see cref="DashboardTableColumnKind.Percent"/> or <see cref="DashboardTableColumnKind.Bar"/>) and <typeparamref name="TValue"/> is not a number type.</exception>
    public static DashboardTableColumn<TRow> For<TRow, TValue>(
        string key,
        string label,
        Func<TRow, TValue> value,
        DashboardFormatPreset format = DashboardFormatPreset.Number,
        DashboardTableColumnKind? kind = null,
        bool invertDelta = false,
        bool sortable = true)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(value);
        var numeric = IsNumberType(typeof(TValue));
        var resolved = kind ?? (numeric ? DashboardTableColumnKind.Number : DashboardTableColumnKind.Text);
        if (resolved != DashboardTableColumnKind.Text && !numeric)
        {
            throw new ArgumentException($"The column \"{key}\" is a {resolved} column, which needs a number type, and its values are {typeof(TValue).Name}.", nameof(kind));
        }
        return new TypedDashboardTableColumn<TRow, TValue>(key, label, resolved, format, invertDelta, sortable, value);
    }

    private static bool IsNumberType(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        return type == typeof(double) || type == typeof(decimal) || type == typeof(float) || type == typeof(int) || type == typeof(long)
            || type == typeof(short) || type == typeof(sbyte) || type == typeof(byte) || type == typeof(uint) || type == typeof(ulong) || type == typeof(ushort);
    }
}

/// <summary>A column of <c>KlyDashboardTable&lt;TRow&gt;</c>. Create one with <see cref="DashboardTableColumn.For{TRow, TValue}"/>.</summary>
/// <typeparam name="TRow">The row type of the table.</typeparam>
public abstract class DashboardTableColumn<TRow>
{
    internal DashboardTableColumn(string key, string label, DashboardTableColumnKind kind, DashboardFormatPreset format, bool invertDelta, bool sortable)
    {
        Key = key;
        Label = label;
        Kind = kind;
        Format = format;
        InvertDelta = invertDelta;
        Sortable = sortable;
    }

    /// <summary>The key of the column: the sort key, and the column of the table view and of the CSV export.</summary>
    public string Key { get; }

    /// <summary>The column header.</summary>
    public string Label { get; }

    /// <summary>How the column shows and sorts its values.</summary>
    public DashboardTableColumnKind Kind { get; }

    /// <summary>The number format of <see cref="DashboardTableColumnKind.Number"/> and <see cref="DashboardTableColumnKind.Bar"/> cells.</summary>
    public DashboardFormatPreset Format { get; }

    /// <summary>Whether a negative <see cref="DashboardTableColumnKind.Delta"/> is shown as good news.</summary>
    public bool InvertDelta { get; }

    /// <summary>Whether the header is a sort button.</summary>
    public bool Sortable { get; }

    /// <summary>Writes the <see cref="DashboardTableColumnKind.Number"/> and <see cref="DashboardTableColumnKind.Bar"/> cells instead of <see cref="Format"/>. Set it with <see cref="WithFormatter"/>.</summary>
    public Func<double, string>? Formatter { get; private set; }

    /// <summary>The ISO 4217 code of the currency when <see cref="Format"/> is <see cref="DashboardFormatPreset.Currency"/>; the currency of the page culture when <see langword="null"/>. Set it with <see cref="WithCurrency"/>.</summary>
    public string? Currency { get; private set; }

    /// <summary>Returns a copy of the column whose number cells are written by <paramref name="formatter"/>, as a chart's <c>valueFormatter</c> does. A missing, <c>NaN</c> or infinite value still shows the placeholder.</summary>
    /// <param name="formatter">Writes a value, <c>v =&gt; v.ToString("0.00 kg")</c>.</param>
    /// <returns>The new column. This column is not changed.</returns>
    public DashboardTableColumn<TRow> WithFormatter(Func<double, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        var copy = (DashboardTableColumn<TRow>)MemberwiseClone();
        copy.Formatter = formatter;
        return copy;
    }

    /// <summary>Returns a copy of the column whose amounts are in <paramref name="currency"/>, for the <see cref="DashboardFormatPreset.Currency"/> format.</summary>
    /// <param name="currency">The ISO 4217 code of the currency, <c>EUR</c> or <c>USD</c>.</param>
    /// <returns>The new column. This column is not changed.</returns>
    public DashboardTableColumn<TRow> WithCurrency(string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        var copy = (DashboardTableColumn<TRow>)MemberwiseClone();
        copy.Currency = currency;
        return copy;
    }

    internal bool IsNumeric => Kind != DashboardTableColumnKind.Text;

    // Whether the row has no value in this column: it shows the placeholder and sorts last.
    internal abstract bool IsMissing(TRow row);

    // The value of a number column as a double, for the formatting, the scale of a bar and the delta.
    internal abstract double? Number(TRow row);

    // The text of a value that is not formatted as a number, as the page shows it: formatted with the culture of the page.
    internal abstract string? Display(TRow row, CultureInfo culture);

    // The same text for the table view and the CSV export: invariant, with ISO dates, like the numbers.
    internal abstract string? DisplayInvariant(TRow row);

    // The order of two rows that both have a value.
    internal abstract int Compare(TRow left, TRow right);
}

internal sealed class TypedDashboardTableColumn<TRow, TValue>(
    string key,
    string label,
    DashboardTableColumnKind kind,
    DashboardFormatPreset format,
    bool invertDelta,
    bool sortable,
    Func<TRow, TValue> value) : DashboardTableColumn<TRow>(key, label, kind, format, invertDelta, sortable)
{
    internal override bool IsMissing(TRow row) => value(row) is null;

    internal override double? Number(TRow row) => value(row) switch
    {
        null => null,
        double d => d,
        float f => f,
        decimal m => (double)m,
        int i => i,
        long l => l,
        short s => s,
        sbyte sb => sb,
        byte b => b,
        uint ui => ui,
        ulong ul => ul,
        ushort us => us,
        _ => null,
    };

    internal override string? Display(TRow row, CultureInfo culture) => value(row) switch
    {
        null => null,
        string text => text,
        IFormattable formattable => formattable.ToString(null, culture),
        var other => other.ToString(),
    };

    internal override string? DisplayInvariant(TRow row) => value(row) switch
    {
        null => null,
        string text => text,
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime stamp => stamp.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture),
        DateTimeOffset moment => moment.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture),
        TimeOnly time => time.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        var other => other.ToString(),
    };

    internal override int Compare(TRow left, TRow right)
    {
        if (IsNumeric)
        {
            return (Number(left) ?? 0).CompareTo(Number(right) ?? 0);
        }
        var a = value(left);
        var b = value(right);
        if (a is string sa && b is string sb) return string.Compare(sa, sb, StringComparison.OrdinalIgnoreCase);
        // Values of one runtime type that know their order sort by it. With TValue = object the two values can be of different types, or of a type with no
        // order, and then they sort by their text, so a mixed column never throws.
        if (a is IComparable comparable && b is not null && a.GetType() == b.GetType()) return comparable.CompareTo(b);
        return string.Compare(DisplayInvariant(left), DisplayInvariant(right), StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>Active sort state of <c>KlyDashboardTable&lt;TRow&gt;</c>.</summary>
/// <param name="Key">The key of the sorted column.</param>
/// <param name="Descending">Whether the order is descending.</param>
public sealed record DashboardTableSort(string Key, bool Descending);

/// <summary>One alert row in <c>KlyDashboardAlerts</c>.</summary>
/// <param name="Severity">The severity, which sets the badge and the order.</param>
/// <param name="Label">The title of the alert.</param>
/// <param name="Description">A line of text under the label.</param>
/// <param name="Value">A short value on the right, such as a count.</param>
/// <param name="ActionLabel">The text of the action on the right: a link when <paramref name="ActionHref"/> is set, a button when <c>KlyDashboardAlerts.OnAction</c> has a handler, otherwise nothing is rendered.</param>
/// <param name="ActionHref">The target of the action link. A <c>javascript:</c>, <c>vbscript:</c> or <c>data:</c> address is not drawn as a link: the action then behaves as one without an address.</param>
public sealed record DashboardAlertItem(
    DashboardAlertSeverity Severity,
    string Label,
    string? Description = null,
    string? Value = null,
    string? ActionLabel = null,
    string? ActionHref = null);

/// <summary>One timeline activity event in <c>KlyDashboardFeed</c>.</summary>
/// <param name="Label">What happened.</param>
/// <param name="Time">When it happened.</param>
/// <param name="Description">A line of text under the label.</param>
/// <param name="AvatarText">Short text in a circle, such as initials.</param>
public sealed record DashboardFeedItem(
    string Label,
    DateTimeOffset Time,
    string? Description = null,
    string? AvatarText = null);

/// <summary>How one <see cref="DashboardChartSeries"/> is drawn in a <see cref="DashboardChartType.Bar"/> chart.</summary>
public enum DashboardChartSeriesType
{
    /// <summary>Bars, side by side with the other bar series of each category.</summary>
    Bar,
    /// <summary>A line. In a bar chart it is drawn over the bars.</summary>
    Line,
}

/// <summary>The drawing of a <c>KlyDashboardChart</c>.</summary>
public enum DashboardChartType
{
    /// <summary>One bar per series in each category, side by side.</summary>
    Bar,
    /// <summary>Every series as a line.</summary>
    Line,
    /// <summary>Every series as a line with the area under it filled.</summary>
    Area,
    /// <summary>The first series that is not a comparison as a ring of slices, one per category, with the total in the middle.</summary>
    Donut,
    /// <summary>
    /// One mark per value, placed by the number (<c>XValues</c>) or the date (<c>Times</c>) of its category across and by its value up: the relation between two measures.
    /// A series with <see cref="DashboardChartSeries.Sizes"/> is drawn as bubbles whose area grows with the size.
    /// </summary>
    Scatter,
}

/// <summary>The totals row under a <c>KlyDashboardChart</c>.</summary>
public enum DashboardChartTotals
{
    /// <summary>No totals row.</summary>
    None,
    /// <summary>The sum of each series. Comparison series are left out, and a series without a finite value shows the missing-value placeholder, as with <see cref="Average"/>.</summary>
    Sum,
    /// <summary>The average of each series. Comparison series are left out.</summary>
    Average,
}

/// <summary>The layout of a <c>KlyDashboardStats</c> block.</summary>
public enum DashboardStatsVariant
{
    /// <summary>The metrics side by side with no frame.</summary>
    Plain,
    /// <summary>Each metric in a bordered tile.</summary>
    Tiles,
}

/// <summary>How <c>KlyDashboardStat</c> computes the delta from its previous value.</summary>
public enum DashboardCompareMode
{
    /// <summary>The percent change from the previous value. Nothing is shown when the previous value is zero.</summary>
    Change,
    /// <summary>The raw difference, multiplied by 100 for the <see cref="DashboardFormatPreset.Ratio"/> format.</summary>
    Difference,
}

/// <summary>The layout of a <c>KlyDashboardGrid</c>.</summary>
public enum DashboardGridVariant
{
    /// <summary>Separate cards with a gap.</summary>
    Cards,
    /// <summary>The cards joined into one bordered panel with thin dividers.</summary>
    Panels,
}

/// <summary>The drawing of a <c>KlyDashboardGauge</c>.</summary>
public enum DashboardGaugeVariant
{
    /// <summary>A circular gauge with the value in the middle and a notch at the target.</summary>
    Ring,
    /// <summary>A horizontal meter with the value above it, the minimum and maximum under it and a marker at the target.</summary>
    Bar,
}

/// <summary>The layout of a <c>KlyDashboardBars</c> block.</summary>
public enum DashboardBarsVariant
{
    /// <summary>One bar per item.</summary>
    Bars,
    /// <summary>A funnel: every bar is scaled to the first one and shows its share of the previous step.</summary>
    Funnel,
}

/// <summary>Which bars of <c>KlyDashboardBars</c> are colored.</summary>
public enum DashboardBarsEmphasis
{
    /// <summary>Every bar is colored.</summary>
    All,
    /// <summary>The first bar is colored and the others are muted.</summary>
    First,
}

/// <summary>The order of the alerts of <c>KlyDashboardAlerts</c>.</summary>
public enum DashboardAlertOrder
{
    /// <summary>Errors first and successes last.</summary>
    Severity,
    /// <summary>The order of the items.</summary>
    AsGiven,
}

/// <summary>One series definition for <c>KlyDashboardChart</c>.</summary>
/// <param name="Key">Identifier of the series, used as the column key in the table view and in the CSV export.</param>
/// <param name="Label">The name in the legend.</param>
/// <param name="Values">One value per category.</param>
/// <param name="Type">How the series is drawn. In a chart whose type is <see cref="DashboardChartType.Bar"/>, a <see cref="DashboardChartSeriesType.Line"/> series is drawn as a line over the bars. A <see cref="DashboardChartType.Line"/> chart draws every series as a line and a <see cref="DashboardChartType.Donut"/> chart draws the first series that is not a comparison, so this value only matters in bar charts.</param>
/// <param name="IsComparison">Marks a comparison series: drawn in a muted color (dashed when it is a line), dashed in the legend, and left out of the totals and of a donut.</param>
public sealed record DashboardChartSeries(
    string Key,
    string Label,
    IReadOnlyList<double> Values,
    DashboardChartSeriesType Type = DashboardChartSeriesType.Bar,
    bool IsComparison = false)
{
    /// <summary>
    /// Opt-in, for a <see cref="DashboardChartType.Scatter"/> chart: one size per category, which turns the marks of the series into bubbles whose area grows with the size
    /// (the largest is about three times as wide as the smallest). A missing, <c>NaN</c>, infinite or negative size draws the plain mark. The sizes are in the tooltip, the
    /// table view and the CSV export (a <c>{Key}.size</c> column). Other chart types ignore it.
    /// </summary>
    public IReadOnlyList<double>? Sizes { get; init; }
}

/// <summary>
/// A line at a value of the value axis of a <c>KlyDashboardChart</c> (a target, a limit), or a band between two values (a normal range) when <see cref="To"/> is set.
/// The value axis stretches to include it, a band lies behind the series and a dashed line over them, its label is drawn at the end, and the description of the chart
/// names it with its value for a screen reader. A donut has no value axis and leaves it out.
/// </summary>
/// <param name="Value">The value of the line, or one end of the band.</param>
/// <param name="Label">The text drawn at the line and read with it, <c>"Target"</c>. <see langword="null"/> reads as Reference.</param>
public sealed record DashboardChartReference(double Value, string? Label = null)
{
    /// <summary>The other end of a band. <see langword="null"/> (the default) is a line at <see cref="Value"/>.</summary>
    public double? To { get; init; }

    /// <summary>The Klyroo color of the line or band (<c>"success"</c>, <c>"error"</c>, <c>"chart-2"</c>). <see langword="null"/> (the default) is neutral.</summary>
    public string? Color { get; init; }
}

/// <summary>
/// A line across the categories of a <c>KlyDashboardChart</c> (a release, today), or a band between two of them (a weekend, a campaign). Give the position the chart's axis
/// uses: <see cref="Time"/> with <c>Times</c>, <see cref="X"/> with <c>XValues</c>, <see cref="Category"/> otherwise (the line sits at the middle of that category). A reference
/// whose position the axis does not have (a category that is not there, a time on a chart without <c>Times</c>) is left out.
/// </summary>
/// <example><code>new DashboardChartIndexReference { Time = new DateTime(2026, 3, 2), Label = "Release" }</code></example>
public sealed record DashboardChartIndexReference
{
    /// <summary>The category of the line, or the first category of the band, on a chart placed by category.</summary>
    public string? Category { get; init; }

    /// <summary>The last category of a band on a chart placed by category.</summary>
    public string? ToCategory { get; init; }

    /// <summary>The time of the line, or the start of the band, on a chart with <c>Times</c>.</summary>
    public DateTime? Time { get; init; }

    /// <summary>The end of a band on a chart with <c>Times</c>.</summary>
    public DateTime? ToTime { get; init; }

    /// <summary>The number of the line, or the start of the band, on a chart with <c>XValues</c>.</summary>
    public double? X { get; init; }

    /// <summary>The end of a band on a chart with <c>XValues</c>.</summary>
    public double? ToX { get; init; }

    /// <summary>The text drawn at the line and read with it, <c>"Release"</c>. <see langword="null"/> reads as Reference.</summary>
    public string? Label { get; init; }

    /// <summary>The Klyroo color of the line or band (<c>"warning"</c>, <c>"chart-3"</c>). <see langword="null"/> (the default) is neutral.</summary>
    public string? Color { get; init; }
}

/// <summary>The data point a user selected in a <c>KlyDashboardChart</c>, as <c>OnSelect</c> receives it.</summary>
/// <param name="Category">The category (the label of the slice for a donut).</param>
/// <param name="Series">The <see cref="DashboardChartSeries.Key"/> of the series.</param>
/// <param name="Value">The value of the series in the category, as given to the chart.</param>
public sealed record DashboardChartSelection(string Category, string Series, double Value);
