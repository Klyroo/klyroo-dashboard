using System.Collections.Concurrent;

namespace Klyroo.Dashboard;

// The options of a filter that your code looks for while the user types: a list too long to load, or one that lives behind a service.
public sealed partial class DashboardFilterControl
{
    // The labels of the values selected so far: a later search replaces Items, and the pill keeps the name of what was picked.
    private readonly ConcurrentDictionary<string, string> _labels = new(StringComparer.Ordinal);
    // The values LoadSelectedItems was asked for: one it does not know is asked for once.
    private readonly HashSet<string> _asked = new(StringComparer.Ordinal);
    private CancellationTokenSource? _load;
    private CancellationTokenSource? _selectedLoad;
    private string _search = "";
    private bool _open;
    private bool _loaded;
    private bool _closed;

    /// <summary>
    /// Looks for the options, given the text of the search box without its outer spaces (empty for the first options). It runs when the menu opens for the first time and, after
    /// <see cref="SearchDebounce"/>, when the user types, and its result replaces <see cref="Items"/>. The latest search wins: the token of the one it replaces is cancelled and
    /// its result is ignored. An exception ends in <see cref="LoadError"/>. Set <c>searchable</c> to show the search box. <see langword="null"/>, the default, shows
    /// <see cref="Items"/> and filters them by their label.
    /// </summary>
    public Func<string, CancellationToken, Task<IReadOnlyList<DashboardOption>>>? LoadItems { get; init; }

    /// <summary>
    /// Looks for the options of values that are selected but were never loaded, such as the ones of a URL, so that the filter shows their label instead of the value. It runs once
    /// for such a value, when the page shows the filter, and does not change <see cref="Items"/>. Without it, the first options of <see cref="LoadItems"/> are loaded instead,
    /// which is enough when they hold every value.
    /// </summary>
    public Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<DashboardOption>>>? LoadSelectedItems { get; init; }

    /// <summary>How long the user must stop typing before <see cref="LoadItems"/> runs. 300 milliseconds by default; zero runs it at every key.</summary>
    public TimeSpan SearchDebounce { get; set; } = TimeSpan.FromMilliseconds(300);

    /// <summary><see langword="true"/> from the moment <see cref="LoadItems"/> is needed until it has answered, the <see cref="SearchDebounce"/> included. <see cref="Items"/> still holds the options of the previous search.</summary>
    public bool Loading { get; private set; }

    /// <summary>The message of the last failure of <see cref="LoadItems"/> or <see cref="LoadSelectedItems"/>, or <see langword="null"/>. The next search clears it, and so does opening the menu again, which loads the options again.</summary>
    public string? LoadError { get; private set; }

    /// <summary>The clock of <see cref="SearchDebounce"/>: the one of the controller.</summary>
    internal TimeProvider Clock { get; set; } = TimeProvider.System;

    /// <summary>Runs <see cref="LoadItems"/> again for the current <see cref="Search"/>, without waiting: after a failure, or when something else it reads has changed, such as another filter. Without <see cref="LoadItems"/> it does nothing.</summary>
    /// <returns>A task that completes when the options are loaded, or when a later search has replaced this one. A failure does not throw: it ends up in <see cref="LoadError"/>.</returns>
    public Task ReloadItemsAsync()
    {
        _asked.Clear();
        return LoadAsync(TimeSpan.Zero);
    }

    /// <summary>Loads the labels of the selected values that have none yet. A page calls it each time it shows the filter: it does something once per value.</summary>
    internal Task ResolveLabelsAsync()
    {
        if (_closed || !Enabled || Headless || (LoadItems is null && LoadSelectedItems is null)) return Task.CompletedTask;
        var unknown = Values.Where(v => v.Length > 0 && LabelOf(v) is null).ToList();
        if (unknown.Count == 0) return Task.CompletedTask;
        if (LoadSelectedItems is null)
        {
            // Loaded already: they are not among the first options, and loading those again would not find them. After a failure, the user asks for another try.
            return _loaded || Loading || LoadError is not null ? Task.CompletedTask : LoadAsync(TimeSpan.Zero);
        }
        unknown.RemoveAll(v => !_asked.Add(v));
        return unknown.Count == 0 ? Task.CompletedTask : LoadSelectedAsync(LoadSelectedItems, unknown);
    }

    /// <summary>Cancels the loads in progress for good: the controller is disposed.</summary>
    internal void CloseLoads()
    {
        _closed = true;
        CancelLoads();
    }

    private void CancelLoads()
    {
        var (load, selected) = (_load, _selectedLoad);
        (_load, _selectedLoad) = (null, null);
        Loading = false;
        _asked.Clear();
        Cancel(load);
        Cancel(selected);
    }

    private async Task LoadAsync(TimeSpan delay)
    {
        if (LoadItems is not { } loadItems || _closed || !Enabled) return;
        var load = new CancellationTokenSource();
        // The new search becomes current before the old one is cancelled, so a continuation that runs inline in Cancel sees it is replaced.
        var previous = _load;
        _load = load;
        Cancel(previous);
        try
        {
            if (!ReferenceEquals(_load, load)) return;
            var shown = Loading && LoadError is null;
            Loading = true;
            LoadError = null;
            if (!shown) MetaChanged?.Invoke();
            if (delay > TimeSpan.Zero) await Task.Delay(delay, Clock, load.Token);
            load.Token.ThrowIfCancellationRequested();
            var items = await loadItems(Search.Trim(), load.Token);
            if (ReferenceEquals(_load, load))
            {
                ReplaceItems(items);
                _loaded = true;
            }
        }
        catch (Exception ex)
        {
            if (ReferenceEquals(_load, load))
            {
                LoadError = ex.Message;
                _loaded = false;
            }
        }
        finally
        {
            if (ReferenceEquals(_load, load))
            {
                _load = null;
                Loading = false;
                MetaChanged?.Invoke();
            }
            load.Dispose();
        }
    }

    private async Task LoadSelectedAsync(Func<IReadOnlyList<string>, CancellationToken, Task<IReadOnlyList<DashboardOption>>> loadSelected, List<string> values)
    {
        // Not replaced by the next one: with several values, each call asks for those the others did not.
        var load = _selectedLoad ??= new CancellationTokenSource();
        try
        {
            foreach (var option in await loadSelected(values, load.Token) ?? [])
            {
                _labels[option.Value] = option.Label;
            }
        }
        catch (Exception ex)
        {
            if (load.IsCancellationRequested) return;
            LoadError = ex.Message;
        }
        if (!load.IsCancellationRequested) MetaChanged?.Invoke();
    }

    private void ReplaceItems(IReadOnlyList<DashboardOption>? items)
    {
        foreach (var value in _values.Concat(_defaultValues)) RememberLabel(value);
        _items = items ?? [];
    }

    // Before the options that hold it are replaced.
    private void RememberLabel(string value)
    {
        if (LoadItems is not null && _items.FirstOrDefault(i => i.Value == value) is { } option) _labels[value] = option.Label;
    }

    private string? LabelOf(string value, DashboardTexts? texts = null)
    {
        if (_items.FirstOrDefault(i => i.Value == value) is not { } option) return _labels.GetValueOrDefault(value);
        return (texts is null ? null : BuiltInLabel(option, texts)) ?? option.Label;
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
