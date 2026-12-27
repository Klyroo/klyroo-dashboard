using Klyroo.UI.Theming;
using Microsoft.AspNetCore.Components;

namespace Klyroo.Dashboard;

/// <summary>
/// The base of <see cref="KlyDashboardCard"/> and of the dashboard blocks (<c>KlyDashboardStat</c>, <c>KlyDashboardChart</c>, <c>KlyDashboardTable</c>...). It adds
/// <see cref="RenderKey"/>, the opt-in way to skip the renders a parent causes when the data of the block did not change.
/// </summary>
public abstract class KlyDashboardBlockBase : KlyComponentBase
{
    private bool _settingParameters;
    private RenderStamp? _rendered;
    private int _renders;

    private protected KlyDashboardBlockBase()
    {
    }

    /// <summary>
    /// Opt-in: a value that changes whenever the data of the block changes, such as a version number your page increments, the <c>UpdatedAt</c> of the source the data comes
    /// from, or a record of the values shown. While it is set, a render of the parent (the page that re-renders when any of its sources changes, a timer, an unrelated field)
    /// renders the block again only when the key is not equal to the one of the last render (<see cref="object.Equals(object?, object?)"/>), or when its <c>Source</c> changed
    /// state, its locale, its culture or its <c>Class</c> changed. The rest of the parameters (the values, the items, the formatter...) are not compared: change the key when
    /// they change, or the block keeps showing the previous values. The block always renders for its own events, such as a sort, the table view or the expand dialog.
    /// <para>
    /// <see langword="null"/>, the default, renders the block on every render of its parent, as Blazor does. A key of a mutable collection compares by reference: pass a
    /// version, a date or a record, not the list you change in place. The <c>Updated</c> footer of a card is written when the card renders, so with a key it is refreshed
    /// when the source loads again, not by the other renders of the page.
    /// </para>
    /// </summary>
    [Parameter] public object? RenderKey { get; set; }

    /// <summary>The key a block passes to its <see cref="KlyDashboardCard"/>: <see langword="null"/> without <see cref="RenderKey"/>, otherwise a value that changes with each render of the block, so the card follows the block.</summary>
    private protected object? CardRenderKey => RenderKey is null ? null : new CardKey(RenderKey, _renders);

    /// <summary>The source whose state is part of the comparison: the <c>Source</c> parameter of the block.</summary>
    private protected virtual IDashboardSource? RenderSource => null;

    /// <summary>More values the block depends on besides its parameters, compared with <see cref="object.Equals(object?, object?)"/>: the layout of the enclosing grid for the card.</summary>
    private protected virtual object? RenderContext => null;

    /// <inheritdoc />
    public override Task SetParametersAsync(ParameterView parameters)
    {
        // ComponentBase applies the parameters, runs OnParametersSet and calls StateHasChanged synchronously: ShouldRender knows the render comes from the parent while this flag
        // is up. A render that follows an asynchronous OnParametersSetAsync, and every render the block asks for itself, happen with the flag down and are never skipped.
        _settingParameters = true;
        Task task;
        try
        {
            task = base.SetParametersAsync(parameters);
        }
        finally
        {
            _settingParameters = false;
        }
        _rendered ??= Stamp();
        return task;
    }

    /// <inheritdoc />
    protected override bool ShouldRender()
    {
        var stamp = RenderKey is null ? (RenderStamp?)null : Stamp();
        if (_settingParameters && stamp is { } current && _rendered is { } previous && current.Equals(previous) && !AwaitsActivation(RenderSource)) return false;
        _rendered = stamp;
        _renders++;
        return true;
    }

    // The card activates a Deferred source on its first render and asks a disabled one again on every render (KlyDashboardCard.OnParametersSetAsync): a block whose source
    // waits for that is never skipped, or a page render would no longer reach the card that loads it once its enabled predicate turns true.
    private static bool AwaitsActivation(IDashboardSource? source) =>
        source is { Stage: DashboardQueryStage.Deferred, Active: false } or { State: DashboardResourceState.Disabled };

    private RenderStamp Stamp()
    {
        var source = RenderSource;
        return new RenderStamp(
            RenderKey,
            source,
            source?.State,
            source?.Fetching ?? false,
            source?.Refreshing ?? false,
            source?.UpdatedAt,
            source?.Error,
            CurrentLocale,
            FormatCulture.Name,
            Class,
            RenderContext);
    }

    private readonly record struct RenderStamp(
        object? Key,
        IDashboardSource? Source,
        DashboardResourceState? State,
        bool Fetching,
        bool Refreshing,
        DateTimeOffset? UpdatedAt,
        string? Error,
        KlyLocale Locale,
        string Culture,
        string? Class,
        object? Context);

    private sealed record CardKey(object Key, int Render);
}
