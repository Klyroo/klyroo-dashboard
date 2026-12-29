using Bunit;
using Klyroo.Dashboard.Internal;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Klyroo.Dashboard.Tests;

/// <summary>What the log tells a developer about a mistake that renders without an error.</summary>
public class DashboardWarningsTests
{
    private sealed class LogLines : ILoggerFactory, ILogger
    {
        public List<string> Lines { get; } = [];
        public void AddProvider(ILoggerProvider provider) { }
        public ILogger CreateLogger(string categoryName) => this;
        public void Dispose() { }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            lock (Lines) Lines.Add($"{logLevel}: {formatter(state, exception)}");
        }
    }

    private static (BunitContext Context, LogLines Log) Start(bool interactive, string environment = "Development")
    {
        var log = new LogLines();
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddSingleton(new DashboardWarnings(log, () => environment, TimeSpan.FromMilliseconds(20)));
        context.Services.AddKlyrooDashboard();
        context.SetRendererInfo(new RendererInfo(interactive ? "Server" : "Static", interactive));
        return (context, log);
    }

    private static readonly TimeSpan Longer = TimeSpan.FromMilliseconds(200);

    private static DashboardResource<int> Resource(Func<bool>? requires = null, TaskCompletionSource<int>? load = null) =>
        new("orders", _ => load?.Task ?? Task.FromResult(3), requires: requires);

    [Fact]
    public async Task A_page_with_controls_and_no_render_mode_is_said_once()
    {
        var (context, log) = Start(interactive: false);
        await using var _ = context;
        for (var i = 0; i < 2; i++) context.Render<KlyDashboardPage>(p => p.Add(d => d.Dashboard, new DashboardController("a")).Add(d => d.Title, "Sales"));
        Assert.StartsWith("Warning: The refresh button, the tabs and the filters of KlyDashboardPage \"Sales\" do nothing", Assert.Single(log.Lines));
    }

    [Fact]
    public async Task A_static_page_without_controls_and_a_prerendered_one_say_nothing()
    {
        var (context, log) = Start(interactive: false);
        await using var _ = context;
        context.Render<KlyDashboardPage>(p => p.Add(d => d.Dashboard, new DashboardController("a")).Add(d => d.ShowRefresh, false));
        context.Render<KlyDashboardPage>(p => { p.SetAssignedRenderMode(RenderMode.InteractiveServer); p.Add(d => d.Dashboard, new DashboardController("a")); });
        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task A_block_whose_data_nothing_asked_for_is_said()
    {
        var (context, log) = Start(interactive: true);
        await using var _ = context;
        context.Render<KlyDashboardStat>(p => p.Add(s => s.Source, Resource()).Add(s => s.Label, "Orders"));
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        Assert.StartsWith("Warning: The dashboard block \"Orders\" still shows its skeleton: nothing has loaded its resource 'orders'. Call RefreshAsync()", Assert.Single(log.Lines));
    }

    [Fact]
    public async Task A_block_that_nothing_renders_again_is_said()
    {
        var (context, log) = Start(interactive: true);
        await using var _ = context;
        var load = new TaskCompletionSource<int>();
        var resource = Resource(load: load);
        var refresh = resource.RefreshAsync();
        context.Render<KlyDashboardStat>(p => p.Add(s => s.Source, resource).Add(s => s.Label, "Orders"));
        load.SetResult(3);
        await refresh;
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        Assert.StartsWith("Warning: The dashboard block \"Orders\" still shows its skeleton although its resource 'orders' has loaded", Assert.Single(log.Lines));
    }

    [Fact]
    public async Task A_closed_gate_a_slow_load_and_a_block_that_left_say_nothing()
    {
        var (context, log) = Start(interactive: true);
        await using var _ = context;
        var gated = Resource(requires: () => false);
        await gated.RefreshAsync();
        context.Render<KlyDashboardStat>(p => p.Add(s => s.Source, gated));
        var slow = Resource(load: new TaskCompletionSource<int>());
        var pending = slow.RefreshAsync();
        context.Render<KlyDashboardStat>(p => p.Add(s => s.Source, slow));
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        Assert.False(pending.IsCompleted);

        context.Render<KlyDashboardStat>(p => p.Add(s => s.Source, Resource()));
        await context.DisposeComponentsAsync();
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task Nothing_is_said_outside_Development()
    {
        var (context, log) = Start(interactive: false, environment: "Production");
        await using var _ = context;
        context.Render<KlyDashboardPage>(p => p.Add(d => d.Dashboard, new DashboardController("a")));
        context.Render<KlyDashboardStat>(p => p.Add(s => s.Source, Resource()));
        await Task.Delay(Longer, Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(log.Lines);
    }
}
