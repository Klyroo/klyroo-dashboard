using Bunit;
using Microsoft.AspNetCore.Components;
using Xunit;
using TestContext = Xunit.TestContext;

namespace Klyroo.Dashboard.Tests;

// Sources the dashboard does not load: a value that lives elsewhere and tells when it changes, and a source of the app.
public sealed class LiveSourceTests : BunitContext
{
    /// <summary>A value with a change event, such as a live query.</summary>
    private sealed class Feed
    {
        public event EventHandler? Changed;
        public IReadOnlyList<int> Rows { get; private set; } = [];
        public DashboardResourceState State { get; private set; } = DashboardResourceState.Loading;
        public string? Error { get; private set; }
        public int Listeners => Changed?.GetInvocationList().Length ?? 0;

        public void Push(params int[] rows)
        {
            (Rows, State) = (rows, DashboardResourceState.Ready);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Fail(string error)
        {
            (Error, State) = (error, DashboardResourceState.Error);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public DashboardLiveSource<IReadOnlyList<int>> Source(Func<CancellationToken, Task>? refresh = null, DashboardQueryStage stage = DashboardQueryStage.Essential) =>
            DashboardLiveSource.Create("orders", () => Rows, Listen, () => State, () => Error, refresh, stage);

        private Action Listen(Action changed)
        {
            void Handler(object? sender, EventArgs e) => changed();
            Changed += Handler;
            return () => Changed -= Handler;
        }
    }

    [Fact]
    public void A_pushed_value_reaches_the_dashboard_with_its_state()
    {
        var feed = new Feed();
        using var dashboard = new DashboardController();
        var orders = dashboard.RegisterResource(feed.Source());
        var changes = 0;
        dashboard.Changed += () => changes++;

        Assert.Equal(DashboardResourceState.Loading, dashboard.State);
        Assert.True(orders.Fetching);
        Assert.Null(orders.UpdatedAt);

        feed.Push(1, 2);
        Assert.Equal(1, changes);
        Assert.Equal(DashboardResourceState.Ready, dashboard.State);
        Assert.Equal([1, 2], orders.Data);
        Assert.False(orders.Fetching);
        Assert.NotNull(dashboard.UpdatedAt);

        feed.Fail("The feed was closed.");
        Assert.Equal((DashboardResourceState.Error, "The feed was closed."), (orders.State, orders.Error));
    }

    [Fact]
    public void Disposing_the_controller_ends_the_subscription_and_leaves_the_feed_alone()
    {
        var feed = new Feed();
        var dashboard = new DashboardController();
        var orders = dashboard.RegisterResource(feed.Source());
        var changes = 0;
        dashboard.Changed += () => changes++;
        Assert.Equal(1, feed.Listeners);

        dashboard.Dispose();
        Assert.Equal(0, feed.Listeners);
        feed.Push(1);
        Assert.Equal(0, changes);
        Assert.Equal([1], orders.Data);
    }

    [Fact]
    public async Task A_deferred_source_listens_once_its_block_is_shown()
    {
        var feed = new Feed();
        using var dashboard = new DashboardController();
        var orders = dashboard.RegisterResource(feed.Source(stage: DashboardQueryStage.Deferred));
        await dashboard.LoadAsync();
        Assert.Equal((0, DashboardResourceState.Idle, false), (feed.Listeners, orders.State, orders.Active));

        await orders.ActivateAsync();
        await orders.ActivateAsync();
        Assert.Equal((1, DashboardResourceState.Loading, true), (feed.Listeners, orders.State, orders.Active));
    }

    [Fact]
    public async Task The_first_load_does_not_fetch_again_and_the_refresh_button_does()
    {
        var feed = new Feed();
        feed.Push(1);
        var fetches = new List<(CancellationToken Token, TaskCompletionSource Done)>();
        using var dashboard = new DashboardController();
        var orders = dashboard.RegisterResource(feed.Source(token =>
        {
            fetches.Add((token, new()));
            return fetches[^1].Done.Task;
        }));

        await dashboard.LoadAsync();
        Assert.Empty(fetches);

        var first = orders.RefreshAsync();
        Assert.True(orders.Refreshing);
        var second = orders.RefreshAsync();
        Assert.True(fetches[0].Token.IsCancellationRequested);
        fetches[0].Done.SetException(new InvalidOperationException("Replaced."));
        await first;
        Assert.True(orders.Refreshing);
        Assert.Null(orders.Error);

        fetches[1].Done.SetException(new InvalidOperationException("Offline."));
        await second;
        Assert.Equal((false, DashboardResourceState.Error, "Offline."), (orders.Refreshing, orders.State, orders.Error));
        // The next push says that the value is good again.
        feed.Push(2);
        Assert.Equal((DashboardResourceState.Ready, null), (orders.State, orders.Error));
    }

    [Fact]
    public async Task Changes_from_other_threads_all_arrive_and_none_after_the_end()
    {
        var value = 0;
        Action? raise = null;
        using var dashboard = new DashboardController();
        var source = dashboard.RegisterResource(DashboardLiveSource.Create("count", () => Volatile.Read(ref value), changed =>
        {
            raise = changed;
            return () => { };
        }));
        var changes = 0;
        dashboard.Changed += () => Interlocked.Increment(ref changes);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 100; i++)
            {
                Interlocked.Increment(ref value);
                raise!();
            }
        }, TestContext.Current.CancellationToken)));
        Assert.Equal((800, 800), (source.Data, changes));

        source.Dispose();
        raise!();
        Assert.Equal(800, changes);
    }

    [Fact]
    public async Task A_change_on_another_thread_renders_the_block()
    {
        Services.AddKlyrooDashboard();
        var feed = new Feed();
        using var dashboard = new DashboardController();
        var orders = dashboard.RegisterResource(feed.Source());
        RenderFragment body = b =>
        {
            b.OpenComponent<KlyDashboardStat>(0);
            b.AddAttribute(1, "Source", orders);
            b.AddAttribute(2, "Label", "Orders");
            b.AddAttribute(3, "Value", (double?)orders.Data.Count);
            b.CloseComponent();
        };
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, dashboard).Add(x => x.ChildContent, body));
        Assert.Equal("loading", cut.Find("[data-slot=dashboard-card]").GetAttribute("data-phase"));

        await Task.Run(() => feed.Push(4, 5, 6), TestContext.Current.CancellationToken);
        cut.WaitForAssertion(() => Assert.Equal("3", cut.Find("[data-slot=dashboard-stat-value]").TextContent.Trim()));
    }

    private class Clock : IDashboardSource
    {
        public int Refreshes { get; private set; }
        public string Key => "clock";
        public DashboardQueryStage Stage => DashboardQueryStage.Essential;
        public DashboardResourceState State => DashboardResourceState.Ready;
        public string? Error => null;
        public bool Refreshing => false;
        public bool Fetching => false;
        public DateTimeOffset? UpdatedAt => null;
        public bool Active => true;
        public Task ActivateAsync() => Task.CompletedTask;
        public Task RefreshAsync()
        {
            Refreshes++;
            return Task.CompletedTask;
        }
    }

    private sealed class TickingClock : Clock, IDashboardSource, IDisposable
    {
        public event Action? Changed;
        public bool Disposed { get; private set; }
        public bool Heard => Changed is not null;
        public void Tick() => Changed?.Invoke();
        public void Dispose() => Disposed = true;
    }

    [Fact]
    public async Task A_source_of_the_app_is_refreshed_heard_and_disposed_by_the_controller()
    {
        var dashboard = new DashboardController();
        var clock = dashboard.RegisterResource(new TickingClock());
        // One written before Changed was in the interface still works, without telling anything.
        var silent = dashboard.RegisterResource(new Clock());
        var changes = 0;
        dashboard.Changed += () => changes++;

        clock.Tick();
        Assert.Equal(1, changes);
        await dashboard.RefreshAsync();
        Assert.Equal((1, 1), (clock.Refreshes, silent.Refreshes));

        dashboard.Dispose();
        Assert.True(clock.Disposed);
        Assert.False(clock.Heard);
    }
}
