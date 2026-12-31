using Bunit;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// A filter whose options are looked for while the user types (LoadItems): the latest search wins, and what was picked keeps its label.
public sealed class AsyncFilterTests : BunitContext
{
    /// <summary>The searches a filter made, each answered by the test when it wants.</summary>
    private sealed class Directory
    {
        public List<(string Text, CancellationToken Token, TaskCompletionSource<IReadOnlyList<DashboardOption>> Answer)> Searches { get; } = [];

        public Task<IReadOnlyList<DashboardOption>> Find(string text, CancellationToken token)
        {
            var answer = new TaskCompletionSource<IReadOnlyList<DashboardOption>>();
            Searches.Add((text, token, answer));
            return answer.Task;
        }

        public void Answer(int search, params DashboardOption[] options) => Searches[search].Answer.SetResult(options);
    }

    private static readonly DashboardOption Ada = new("1", "Ada"), Alan = new("2", "Alan"), Grace = new("3", "Grace");

    private readonly Directory _directory = new();
    private readonly ManualClock _clock = new();
    private readonly DashboardController _controller;

    public AsyncFilterTests()
    {
        Services.AddKlyrooDashboard();
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        _controller = new("sales", _clock);
    }

    private DashboardFilterControl Customer(DashboardFilterKind kind = DashboardFilterKind.Remote, bool multiple = false) =>
        _controller.AddFilter(new("customer", "Customer", kind, searchable: true, multiple: multiple) { LoadItems = _directory.Find });

    [Fact]
    public void Opening_the_menu_loads_the_first_options_once()
    {
        var filter = Customer();
        Assert.Empty(_directory.Searches);

        filter.Open = true;
        Assert.Equal("", Assert.Single(_directory.Searches).Text);
        Assert.True(filter.Loading);
        _directory.Answer(0, Ada, Alan);
        Assert.False(filter.Loading);
        Assert.Equal([Ada, Alan], filter.FilteredItems);

        filter.Open = false;
        filter.Open = true;
        Assert.Single(_directory.Searches);
    }

    [Fact]
    public void A_search_waits_for_the_user_to_stop_typing()
    {
        var filter = Customer();
        var changes = 0;
        _controller.Changed += () => changes++;

        filter.Search = "a";
        Assert.True(filter.Loading);
        Assert.Equal(1, changes);
        _clock.Advance(TimeSpan.FromMilliseconds(200));
        filter.Search = "ad";
        _clock.Advance(TimeSpan.FromMilliseconds(200));
        Assert.Empty(_directory.Searches);

        _clock.Advance(TimeSpan.FromMilliseconds(100));
        Assert.Equal("ad", Assert.Single(_directory.Searches).Text);
        // A space at the end is not another search.
        filter.Search = "ad ";
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Single(_directory.Searches);

        filter.SearchDebounce = TimeSpan.Zero;
        filter.Search = "ada";
        Assert.Equal(2, _directory.Searches.Count);
    }

    [Fact]
    public void The_latest_search_wins_and_the_token_of_the_replaced_one_is_cancelled()
    {
        var filter = Customer();
        filter.SearchDebounce = TimeSpan.Zero;
        filter.Search = "al";
        filter.Search = "gr";

        Assert.True(_directory.Searches[0].Token.IsCancellationRequested);
        Assert.False(_directory.Searches[1].Token.IsCancellationRequested);
        _directory.Answer(1, Grace);
        // The slow answer of the first search comes last, from a loader that ignores its token.
        _directory.Answer(0, Alan);

        Assert.Equal([Grace], filter.Items);
        Assert.False(filter.Loading);
        Assert.Null(filter.LoadError);
    }

    [Fact]
    public async Task A_failure_is_kept_until_the_options_are_asked_for_again()
    {
        var filter = Customer();
        filter.Open = true;
        _directory.Searches[0].Answer.SetException(new InvalidOperationException("The directory is down."));
        Assert.Equal("The directory is down.", filter.LoadError);
        Assert.False(filter.Loading);

        var again = filter.ReloadItemsAsync();
        Assert.Null(filter.LoadError);
        _directory.Answer(1, Ada);
        await again;
        Assert.Equal([Ada], filter.Items);
    }

    [Fact]
    public void What_was_picked_keeps_its_label_when_a_later_search_does_not_return_it()
    {
        var filter = Customer(multiple: true);
        filter.SearchDebounce = TimeSpan.Zero;
        filter.Search = "a";
        _directory.Answer(0, Ada, Alan);
        filter.Toggle("1");
        filter.Search = "g";
        _directory.Answer(1, Grace);
        filter.Toggle("3");

        Assert.Equal("Ada, Grace", filter.Display);
        filter.Toggle("1");
        Assert.Equal("Grace", filter.Display);
        filter.SetValues(["1"]);
        Assert.Equal("Ada", filter.Display);
    }

    [Fact]
    public void A_value_of_the_url_is_accepted_whatever_is_loaded_and_gets_its_label()
    {
        var filter = Customer(DashboardFilterKind.Options);
        filter.Open = true;
        _directory.Answer(0, Ada);
        filter.Open = false;
        Assert.True(_controller.ApplyQuery("customer=9"));
        Assert.Equal("9", filter.Display);
    }

    [Fact]
    public void The_page_gives_a_value_of_the_url_its_label_from_the_first_options()
    {
        var filter = Customer();
        _controller.ApplyQuery("customer=2");
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));

        Assert.Equal("2", cut.Find("[data-slot=dashboard-filter-display]").TextContent);
        _directory.Answer(0, Ada, Alan);
        cut.WaitForAssertion(() => Assert.Equal("Alan", cut.Find("[data-slot=dashboard-filter-display]").TextContent));

        // A value that is not among them stays as it is, and does not load them for ever.
        filter.Value = "77";
        cut.WaitForAssertion(() => Assert.Equal("77", cut.Find("[data-slot=dashboard-filter-display]").TextContent));
        Assert.Single(_directory.Searches);
    }

    [Fact]
    public void The_page_asks_for_the_options_of_the_values_that_were_never_loaded()
    {
        var asked = new List<string[]>();
        _controller.AddFilter(new("customer", "Customer", DashboardFilterKind.Remote, multiple: true)
        {
            LoadItems = _directory.Find,
            LoadSelectedItems = (values, _) =>
            {
                asked.Add([.. values]);
                return Task.FromResult<IReadOnlyList<DashboardOption>>([new("8", "Barbara")]);
            },
        });
        _controller.ApplyQuery("customer=8&customer=404");
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));

        cut.WaitForAssertion(() => Assert.Equal("Barbara, 404", cut.Find("[data-slot=dashboard-filter-display]").TextContent));
        cut.Render();
        Assert.Equal(["8", "404"], Assert.Single(asked));
        Assert.Empty(_directory.Searches);
    }

    [Fact]
    public async Task A_static_render_waits_for_the_label()
    {
        _controller.AddFilter(new("customer", "Customer", defaultValues: ["8"])
        {
            LoadSelectedItems = async (_, token) =>
            {
                await Task.Delay(20, token);
                return [new("8", "Barbara")];
            },
        });
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddKlyrooDashboard();
        services.AddSingleton<NavigationManager>(new StillNavigation());
        await using var provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());
        var html = await renderer.Dispatcher.InvokeAsync(async () =>
            (await renderer.RenderComponentAsync<KlyDashboardPage>(ParameterView.FromDictionary(new Dictionary<string, object?> { ["Dashboard"] = _controller }))).ToHtmlString());

        Assert.Contains(">Barbara<", html);
    }

    private sealed class StillNavigation : NavigationManager
    {
        public StillNavigation() => Initialize("https://app.test/", "https://app.test/");
    }

    [Fact]
    public void A_failure_does_not_make_the_page_load_for_ever()
    {
        var calls = 0;
        _controller.AddFilter(new("customer", "Customer", defaultValues: ["1"])
        {
            LoadItems = (_, _) =>
            {
                calls++;
                throw new InvalidOperationException("Down.");
            },
        });
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));
        cut.Render();
        Assert.Equal(1, calls);
    }

    [Fact]
    public void The_menu_says_that_it_loads_that_it_failed_and_that_nothing_matches()
    {
        var filter = Customer();
        filter.SearchDebounce = TimeSpan.Zero;
        var cut = Render<KlyDashboardPage>(p => p.Add(x => x.Dashboard, _controller));
        cut.Find("[data-slot=dashboard-filter-popover]").TriggerEvent("onklytoggle", new KlyToggleEventArgs { Open = true, Sequence = 1 });

        cut.WaitForAssertion(() => Assert.Equal("Loading…", cut.Find("[data-slot=dashboard-filter-status]").TextContent.Trim()));
        Assert.Equal("status", cut.Find("[data-slot=dashboard-filter-status]").GetAttribute("role"));
        Assert.Equal("true", cut.Find("[role=listbox]").GetAttribute("aria-busy"));

        _directory.Searches[0].Answer.SetException(new InvalidOperationException("The directory is down."));
        cut.WaitForAssertion(() => Assert.Contains("The directory is down.", cut.Find("[data-slot=dashboard-filter-error][role=alert]").TextContent));
        cut.Find("[data-slot=dashboard-filter-retry]").Click();
        _directory.Answer(1, Ada);
        cut.WaitForAssertion(() => Assert.Equal("Ada", cut.Find("[role=option] .truncate").TextContent));
        Assert.Empty(cut.FindAll("[data-slot=dashboard-filter-error]"));
        Assert.Equal("", cut.Find("[data-slot=dashboard-filter-status]").TextContent.Trim());

        cut.Find("[data-slot=dashboard-filter-search]").Input("zz");
        Assert.Equal("zz", _directory.Searches[2].Text);
        _directory.Answer(2);
        cut.WaitForAssertion(() => Assert.Equal("No results", cut.Find("[data-slot=dashboard-filter-status]").TextContent.Trim()));
    }

    [Fact]
    public void Disabling_the_filter_or_leaving_the_page_cancels_the_search()
    {
        var filter = Customer();
        filter.Open = true;
        filter.Enabled = false;
        Assert.True(_directory.Searches[0].Token.IsCancellationRequested);
        Assert.False(filter.Loading);

        filter.Enabled = true;
        filter.Open = true;
        _controller.Dispose();
        Assert.True(_directory.Searches[1].Token.IsCancellationRequested);
        filter.Search = "late";
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(2, _directory.Searches.Count);
    }

    [Fact]
    public void Without_LoadItems_the_search_filters_the_options_at_once()
    {
        var filter = _controller.AddFilter(new("customer", "Customer", items: [Ada, Grace], searchable: true));
        filter.Open = true;
        filter.Search = "gr";
        Assert.Equal([Grace], filter.FilteredItems);
        Assert.False(filter.Loading);
    }

    /// <summary>A clock the test moves: <c>Task.Delay</c> completes when its time has passed.</summary>
    private sealed class ManualClock : TimeProvider
    {
        private readonly List<Timer> _timers = [];
        private long _now;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _now;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new Timer(() => callback(state)) { Due = _now + dueTime.Ticks };
            _timers.Add(timer);
            return timer;
        }

        public void Advance(TimeSpan by)
        {
            _now += by.Ticks;
            foreach (var timer in _timers.Where(t => t.Due <= _now).ToList())
            {
                _timers.Remove(timer);
                timer.Fire();
            }
        }

        private sealed class Timer(Action fire) : ITimer
        {
            public long Due { get; set; }
            public void Fire()
            {
                if (Due != long.MaxValue) fire();
            }
            public bool Change(TimeSpan dueTime, TimeSpan period) => true;
            public void Dispose() => Due = long.MaxValue;
            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }
}
