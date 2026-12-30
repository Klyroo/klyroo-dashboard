using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Klyroo.Dashboard.Internal;

/// <summary>Says in the log, in Development and once per mistake, what makes a dashboard stay on its skeletons or its buttons do nothing without an error, and how to fix it.</summary>
internal sealed class DashboardWarnings(ILoggerFactory? loggers, Func<string?> environment, Action<Func<Task>>? later = null)
{
    private readonly ConcurrentDictionary<string, byte> _said = new(StringComparer.Ordinal);

    /// <summary>Only in Development: elsewhere nothing is checked.</summary>
    public bool Enabled { get; } = loggers is not null && string.Equals(environment(), "Development", StringComparison.OrdinalIgnoreCase);

    public static DashboardWarnings Create(IServiceProvider services) => new(
        services.GetService<ILoggerFactory>(),
        () => Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT"));

    /// <summary>Looks at a block after the time it may show its skeleton: for the first look, and between two looks.</summary>
    public void Later(Func<Task> look)
    {
        if (later is null) _ = LaterAsync(look);
        else later(look);
    }

    private static async Task LaterAsync(Func<Task> look)
    {
        await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        await look().ConfigureAwait(false);
    }

    /// <summary>A page with a refresh button, tabs or filters, without a render mode: they show, and a click does nothing.</summary>
    public void Static(string? title) => Say($"static|{title}",
        $"The refresh button, the tabs and the filters of KlyDashboardPage{(title is null ? "" : $" \"{title}\"")} do nothing: its page is rendered statically. Add @rendermode InteractiveServer (or InteractiveWebAssembly, InteractiveAuto) to the page, or hide them with ShowRefresh=\"false\", ShowTabs=\"false\" and ShowFilters=\"false\".");

    /// <summary>A block still shows its skeleton and nothing has asked for its data.</summary>
    public void NeverLoaded(string source, string? title) => Say($"idle|{source}|{title}",
        $"{Block(title)} still shows its skeleton: nothing has loaded its resource '{source}'. Call RefreshAsync() on the DashboardController once the resources are registered, usually at the end of OnInitializedAsync.");

    /// <summary>The data of a block is there, and the block still shows its skeleton because nothing rendered it again.</summary>
    public void NotRendered(string source, string? title) => Say($"stale|{source}|{title}",
        $"{Block(title)} still shows its skeleton although its resource '{source}' has loaded: nothing rendered the block again. Put it inside a KlyDashboardPage with its Dashboard set, or call "
        + "InvokeAsync(StateHasChanged) in your component when controller.Changed is raised.");

    private static string Block(string? title) => title is null ? "A dashboard block" : $"The dashboard block \"{title}\"";

    // Once per mistake, and never more than a page of them.
    private void Say(string key, string message)
    {
        if (_said.Count >= 50 || !_said.TryAdd(key, 0)) return;
        loggers!.CreateLogger("Klyroo.Dashboard").LogWarning("{Message}", message);
    }
}
