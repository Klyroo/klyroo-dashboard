namespace Klyroo.Dashboard;

/// <summary>Makes a <see cref="DashboardLiveSource{TData}"/>, with the type of the data taken from <c>value</c>.</summary>
public static class DashboardLiveSource
{
    /// <summary>
    /// Makes a source from anything that has a current value and tells when it changes: a live query, a cache, an options monitor, a hub connection. Register it with
    /// <see cref="DashboardController.RegisterResource{TSource}(TSource)"/>: each change renders the page, and disposing the controller ends the subscription.
    /// </summary>
    /// <typeparam name="TData">The type of the data.</typeparam>
    /// <param name="key">Identifier of the source.</param>
    /// <param name="value">Reads the current value. It runs while the page renders, which can be on another thread than the change: return something that does not change afterwards, such as an immutable list.</param>
    /// <param name="subscribe">Starts to listen: call the action it receives after each change, on any thread, and return what stops listening (<c>() =&gt; feed.Changed -= handler</c>, or the <c>Dispose</c> of a subscription).</param>
    /// <param name="state">Reads the state, for a value that is not there at once. Always <see cref="DashboardResourceState.Ready"/> when <see langword="null"/>. Call the action of <paramref name="subscribe"/> when it changes too.</param>
    /// <param name="error">Reads the message of the last failure, shown when the state is <see cref="DashboardResourceState.Error"/>.</param>
    /// <param name="refresh">Fetches the value again, for the refresh button of the page and the Retry button of a block. When <see langword="null"/> they do nothing: the source is always up to date.</param>
    /// <param name="stage">The stage of the source. A <see cref="DashboardQueryStage.Deferred"/> one starts to listen when its block is shown, the others at once.</param>
    /// <returns>The source.</returns>
    /// <example>
    /// <code>
    /// var price = dashboard.RegisterResource(DashboardLiveSource.Create("price", () =&gt; feed.Last, changed =&gt;
    /// {
    ///     feed.Changed += changed;
    ///     return () =&gt; feed.Changed -= changed;
    /// }));
    /// </code>
    /// </example>
    public static DashboardLiveSource<TData> Create<TData>(
        string key,
        Func<TData> value,
        Func<Action, Action> subscribe,
        Func<DashboardResourceState>? state = null,
        Func<string?>? error = null,
        Func<CancellationToken, Task>? refresh = null,
        DashboardQueryStage stage = DashboardQueryStage.Essential) =>
        new(key, value, subscribe, state, error, refresh, stage);
}

/// <summary>
/// A source that is pushed to the dashboard instead of being loaded by it: it reads a value that lives elsewhere and raises <see cref="Changed"/> when that value changes. Make
/// one with <see cref="DashboardLiveSource.Create"/>. To push single values from your own code, a <see cref="DashboardResource{TData}"/> without a loader and its
/// <see cref="DashboardResource{TData}.SetData"/> are enough.
/// </summary>
/// <typeparam name="TData">The type of the data.</typeparam>
public sealed class DashboardLiveSource<TData> : IDashboardSource, IDashboardFirstLoad, IDisposable
{
    private readonly Func<TData> _value;
    private readonly Func<Action, Action> _subscribe;
    private readonly Func<DashboardResourceState>? _state;
    private readonly Func<string?>? _error;
    private readonly Func<CancellationToken, Task>? _refresh;
    private readonly Lock _gate = new();
    private Action? _unsubscribe;
    private CancellationTokenSource? _load;
    private string? _refreshError;
    private long _updatedAt;
    private volatile bool _started;
    private volatile bool _disposed;

    internal DashboardLiveSource(string key, Func<TData> value, Func<Action, Action> subscribe, Func<DashboardResourceState>? state, Func<string?>? error, Func<CancellationToken, Task>? refresh, DashboardQueryStage stage)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(subscribe);
        Key = key;
        Stage = stage;
        (_value, _subscribe, _state, _error, _refresh) = (value, subscribe, state, error, refresh);
        if (stage != DashboardQueryStage.Deferred) Start();
    }

    /// <summary>Raised after every change of the value or of the state, on the thread that made the change.</summary>
    public event Action? Changed;

    /// <inheritdoc />
    public string Key { get; }
    /// <inheritdoc />
    public DashboardQueryStage Stage { get; }
    /// <summary>The current value, read from where it lives at each call.</summary>
    public TData Data => _value();
    /// <inheritdoc />
    public DashboardResourceState State =>
        !_started ? DashboardResourceState.Idle : _refreshError is not null ? DashboardResourceState.Error : _state?.Invoke() ?? DashboardResourceState.Ready;
    /// <inheritdoc />
    public string? Error => _refreshError ?? _error?.Invoke();
    /// <inheritdoc />
    public bool Refreshing => _load is not null;
    /// <inheritdoc />
    public bool Fetching => _load is not null || State == DashboardResourceState.Loading;
    /// <summary>When the value last changed while the source was ready (UTC), or when the source started to listen if it was ready then. <see langword="null"/> before.</summary>
    public DateTimeOffset? UpdatedAt => Interlocked.Read(ref _updatedAt) is var ticks and not 0 ? new DateTimeOffset(ticks, TimeSpan.Zero) : null;
    /// <summary><see langword="true"/> once the source listens to the changes.</summary>
    public bool Active => _started;

    bool IDashboardFirstLoad.Asked => _started;

    /// <summary>Starts to listen, for a <see cref="DashboardQueryStage.Deferred"/> source. It does nothing the next times, and after <see cref="Dispose"/>.</summary>
    /// <returns>A completed task.</returns>
    public Task ActivateAsync()
    {
        if (Start()) Changed?.Invoke();
        return Task.CompletedTask;
    }

    /// <summary>Runs the <c>refresh</c> the source was created with, if any. A call cancels the one still running. An exception is caught: the state is <see cref="DashboardResourceState.Error"/>, with its message, until the value changes or a refresh succeeds.</summary>
    /// <returns>A task that completes when the refresh has ended.</returns>
    public async Task RefreshAsync()
    {
        if (_disposed) return;
        var started = Start();
        if (_refresh is null)
        {
            if (started) Changed?.Invoke();
            return;
        }
        using var load = new CancellationTokenSource();
        Cancel(Interlocked.Exchange(ref _load, load));
        Changed?.Invoke();
        string? error = null;
        try
        {
            await _refresh(load.Token);
        }
        catch (Exception ex)
        {
            error = ex.Message;
        }
        // Replaced by a later refresh, or disposed: the result is not for this one to tell.
        if (Interlocked.CompareExchange(ref _load, null, load) != load || _disposed) return;
        _refreshError = error;
        if (error is null) Stamp();
        Changed?.Invoke();
    }

    // The first load of a page: the value is there, or on its way, without asking for it.
    Task IDashboardFirstLoad.LoadKeepingRestoredAsync() => ActivateAsync();

    /// <summary>Stops listening and cancels a refresh in progress. What <see cref="Data"/> reads is left as it is, and stays yours to dispose. <c>DashboardController.Dispose</c> disposes the sources registered with it.</summary>
    public void Dispose()
    {
        Action? unsubscribe;
        lock (_gate)
        {
            _disposed = true;
            (unsubscribe, _unsubscribe) = (_unsubscribe, null);
        }
        Cancel(Interlocked.Exchange(ref _load, null));
        unsubscribe?.Invoke();
    }

    private bool Start()
    {
        lock (_gate)
        {
            if (_started || _disposed) return false;
            _started = true;
        }
        // Outside the lock: what it subscribes to may have a lock of its own, and may raise a change at once.
        var unsubscribe = _subscribe(OnChanged);
        Stamp();
        bool late;
        lock (_gate)
        {
            late = _disposed;
            if (!late) _unsubscribe = unsubscribe;
        }
        // Disposed in the meantime by another thread.
        if (late) unsubscribe?.Invoke();
        return true;
    }

    private void OnChanged()
    {
        if (_disposed) return;
        _refreshError = null;
        Stamp();
        Changed?.Invoke();
    }

    private void Stamp()
    {
        if (State == DashboardResourceState.Ready) Interlocked.Exchange(ref _updatedAt, DateTimeOffset.UtcNow.Ticks);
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
            // The refresh ended in the meantime.
        }
    }
}
