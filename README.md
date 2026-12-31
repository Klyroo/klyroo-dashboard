# Klyroo.Dashboard

Analytical dashboards for .NET developers: a headless controller for filters, views and staged queries, and Blazor blocks that render them.

[![CI](https://github.com/klyroo/klyroo-dashboard/actions/workflows/ci.yml/badge.svg)](https://github.com/klyroo/klyroo-dashboard/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/Klyroo.Dashboard.svg)](https://www.nuget.org/packages/Klyroo.Dashboard)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/klyroo/klyroo-dashboard/blob/main/LICENSE) [![Docs](https://img.shields.io/badge/docs-dashboard.klyroo.xyz-8b5cf6)](https://dashboard.klyroo.xyz/) [![Discord](https://img.shields.io/badge/discord-join%20the%20community-5865F2?logo=discord&logoColor=white)](https://klyroo.xyz/discord/) [![Good first issues](https://img.shields.io/github/issues/Klyroo/klyroo-dashboard/good%20first%20issue?label=good%20first%20issues&color=7057ff)](https://github.com/Klyroo/klyroo-dashboard/issues?q=is%3Aopen+label%3A%22good+first+issue%22)

[![The Klyroo.Dashboard playground: a sales dashboard with a filter bar, revenue, orders and average order statistics, a monthly revenue chart and revenue by region, the knobs on the left and the Razor code on the right](https://raw.githubusercontent.com/Klyroo/klyroo-dashboard/main/.github/assets/playground-light.png)](https://klyroo.xyz/playground/dashboard/)

**[Documentation](https://dashboard.klyroo.xyz/)** · **[Open the playground](https://klyroo.xyz/playground/dashboard/)** · [Getting started](docs/getting-started.md) · [Guides](docs/guides.md) · [Contributing](CONTRIBUTING.md) · **[Discord](https://klyroo.xyz/discord/)**

A dashboard usually fires a dozen queries and one slow or failing query should not blank the page. Klyroo.Dashboard
tracks each query as a resource with its own state, loads the important ones first, and gives every block its own
loading, error and empty states. The state lives in `Klyroo.Dashboard.Core`, which has no UI dependency, so you can
test it without a renderer. The Blazor components run in a Blazor Web App and in .NET MAUI Blazor Hybrid.

## Why Klyroo.Dashboard

One `DashboardController` and a few `DashboardResource<T>` give you the loading logic you would otherwise rewrite for every dashboard, including the parts that usually get skipped:

- **One failing query costs one card.** Each block draws a skeleton, the error message with a Retry button, or an empty state from the state of its `Source`, so a query that times out leaves the rest of the page readable.
- **The headline numbers load first.** A resource is Essential, Background or Deferred: the figures that matter load in parallel, the heavier queries start once they settle, and a Deferred query waits until a tab or a block activates it.
- **The latest request wins.** A new load cancels the one it supersedes and ignores its result even when the loader does not observe the cancellation token, so an older, slower answer never overwrites the one for the filters on screen.
- **Filters survive a reload and a shared link.** `KlyDashboardPage.SyncUrl` keeps the filters in the query string, in static SSR too, and `ApplyQuery` ignores a value that does not fit its filter, so a hand-edited address cannot hand your loaders a selection they never offered.
- **A prerendered page loads its data once.** A resource created with a `JsonTypeInfo` hands the data the prerender loaded to the interactive render through `DashboardPersistence`, so the same queries do not run twice for one page view.
- **The state is testable without a browser.** The controller and the resources live in `Klyroo.Dashboard.Core`, so a plain xUnit test can drive the stages and the failure path, as [Test a dashboard](docs/guides.md#test-a-dashboard) shows.

The [playground](https://klyroo.xyz/playground/dashboard/) runs a sales dashboard over sample data in your browser: raise the query latency to watch the essential and background stages fill in, turn on the block menus, click a bar, a point or a row to drill down, and read the filters it writes in the address, while the Razor and controller code beside it follow the knobs.

## What you can build

| You want | Start with |
| :--- | :--- |
| A KPI page that shows its headline numbers before the slow charts | [Load data in two stages](docs/guides.md#load-data-in-two-stages) |
| A dashboard that reloads when the user picks a region or a period | [Reload when a filter changes](docs/guides.md#reload-when-a-filter-changes) |
| Tabs whose expensive queries run only when the tab opens | [Load a block only when its tab opens](docs/guides.md#load-a-block-only-when-its-tab-opens) |
| Revenue next to the previous period or the same dates last year | [Compare with the previous period](docs/guides.md#compare-with-the-previous-period) |
| A filtered dashboard that colleagues can bookmark and share | [Keep the filters in the URL](docs/guides.md#keep-the-filters-in-the-url) |
| A chart or a ranking that filters the rest of the page on a click | [Drill down from a block](docs/guides.md#drill-down-from-a-block) |
| Daily figures placed by date, with a target line and the day of a release | [Plot values over time](docs/guides.md#plot-values-over-time) and [Mark a target, a range or a date](docs/guides.md#mark-a-target-a-range-or-a-date-on-a-chart) |
| Price against sales, one bubble per product | [Show the relation between two measures](docs/guides.md#show-the-relation-between-two-measures) |
| A heatmap, a histogram, a radar or any other chart of Klyroo.Charts as a block | [Show any chart of Klyroo.Charts](docs/guides.md#show-any-chart-of-klyroocharts) |
| A dashboard each user arranges by dragging, with the keyboard too | [Let users arrange the blocks](docs/guides.md#let-users-arrange-the-blocks) |
| A sortable table of your own rows with bar and delta cells | [DashboardTable](docs/components/dashboard-engine-table.md) |
| The same dashboard as native .NET MAUI views, without a web view | [Klyroo.Dashboard.Maui](src/Klyroo.Dashboard.Maui/README.md) |

## Features

- **Staged loading**: a resource is Essential (loaded first, in parallel), Background (loaded once the essential ones settle) or Deferred (loaded only when something activates it). A new load cancels the one it supersedes, and `AutoRefresh` reloads on a timer.
- **Live sources**: `DashboardLiveSource` follows anything that has a value and a change notification, such as a live query of [Klyroo.DB](https://db.klyroo.xyz/), with nothing to load.
- **Per-block states**: every block shows a skeleton while loading, the error message with a retry button when its query fails, and an empty state, so one failing query leaves the rest of the page intact.
- **Filters and views**: `DashboardFilterControl` supports single and multiple selection with a maximum, presets, default values and reset detection, drawn as option lists, text, number and date inputs or your own template. An option list can search a service while the user types. Views appear as tabs with optional badges.
- **Filters in the URL**: `DashboardController.ToQuery`, `ApplyQuery` and `MergeQuery` are pure, deterministic and AOT-safe, and `KlyDashboardPage.SyncUrl` keeps the filters in the query string, in static SSR too, without filling the history.
- **Drill-down**: `OnSelect` on bars and charts and `OnRowClick` on tables and lists hand the pick to your code: a click or Enter on a bar, point or slice of a chart, and real buttons the keyboard reaches in the other blocks.
- **Eleven blocks on a grid of 12 columns by default**: stat, stats, gauge (ring or bar), bars (with a funnel variant), chart (bars, lines, areas, donut or scatter and bubbles, on category, time or number axes, with reference lines and bands, drawn by the `KlyChart` of Klyroo.Charts), plot (any chart definition of [Klyroo.Charts](https://github.com/klyroo/klyroo-charts), with zoom and selection), list, table, details, feed and alerts, wrapped by a page, a grid and a card. The grid can also take a saved layout that users rearrange by dragging, with the keyboard or with single taps.
- **Comparisons**: a stat computes its delta from a previous value, and `DashboardFormat.ResolveComparisonRange` gives the previous period or the same dates one year earlier.
- **Number formatting**: nine presets (compact, percent, ratio, delta, points and more), relative times and currency, with an explicit culture.
- **CSV export**: every block with a menu downloads what it shows, with raw numbers; `DashboardFormat.ExportCsv` writes a UTF-8 byte order mark, picks the delimiter from the culture and neutralizes spreadsheet formulas.
- **Prerender without a second load**: resources created with a `JsonTypeInfo` hand the data the prerender loaded to the interactive render through `DashboardPersistence`, without reflection.
- **Renders only what changed, on request**: a block with a `RenderKey` skips the renders of the page while its key, its source state and its layout stay the same, so a refresh of one source does not draw every block again.
- **Headless core**: `Klyroo.Dashboard.Core` marks itself trimmable and AOT compatible.

## Packages

| Package | Description |
| :--- | :--- |
| [`Klyroo.Dashboard.Core`](https://www.nuget.org/packages/Klyroo.Dashboard.Core) | Controller, resources, filters, views and formatting. No UI dependency. |
| [`Klyroo.Dashboard`](https://www.nuget.org/packages/Klyroo.Dashboard) | Blazor components for Blazor Web Apps and .NET MAUI Blazor Hybrid. Depends on `Klyroo.Dashboard.Core` and `Klyroo.UI`. |

For native .NET MAUI apps without a `BlazorWebView`, the repository also includes [`Klyroo.Dashboard.Maui`](src/Klyroo.Dashboard.Maui/README.md) (built from source over `Klyroo.Dashboard.Core` and `Klyroo.UI.Maui`).

## Prerequisites

To use the library in an app:

- **The .NET 10 or .NET 11 SDK**, and an app that targets `net10.0` or `net11.0`. The packages are prereleases, so every `dotnet add package` command needs `--prerelease`.
- **`Klyroo.Dashboard.Core`** alone (controller, resources, formatting, CSV) runs in any .NET 10 or .NET 11 app.
- **A Blazor app** for `Klyroo.Dashboard`: a Blazor Web App or a .NET MAUI Blazor Hybrid app. Tabs, filters, refresh, sorting and the card menu need an interactive render mode (Interactive Server, WebAssembly or Auto). In a WebAssembly or Auto app, register the services in the server project and in the `.Client` project.
- **Klyroo.UI set up in the app.** `Klyroo.Dashboard` brings the Klyroo.UI and Klyroo.Charts packages, and `AddKlyrooDashboard()` registers their services, but the layout still needs the Klyroo.UI stylesheets in `<head>` and `<KlyApp>` around the body, as described in the [Klyroo.UI installation](https://github.com/klyroo/klyroo-ui#installation).
- **A browser with the native popover API**, which Klyroo.UI uses: Chrome and Edge 114, Safari 17 or Firefox 125, or later. In a .NET MAUI app, that means iOS or Mac Catalyst 17, or an Android System WebView 114 or later.
- **Network access on the first build** only if your app self-hosts web fonts (`KlyrooFont`), uses icons outside the built-in set, or compiles Tailwind (`KlyrooTailwind`): the build downloads them once and caches them under `obj/klyroo`. Node.js is not needed.

To build this repository you need the .NET 11 SDK (a newer SDK works too, see `global.json`) and clones of `klyroo-ui` and `klyroo-charts` in the same parent folder: some projects reference them by relative path (`../klyroo-ui/...`). See [Contributing](https://github.com/klyroo/klyroo-dashboard/blob/main/CONTRIBUTING.md).

## Installation

```bash
dotnet add package Klyroo.Dashboard --prerelease
```

For headless use only, install `Klyroo.Dashboard.Core` instead.

Register the services in `Program.cs` of a Blazor Web App (and of the `.Client` project when you use WebAssembly or Auto), or in `MauiProgram.cs`:

```csharp
using Klyroo.Dashboard;

builder.Services.AddKlyrooDashboard();
```

Add the namespaces to `_Imports.razor`:

```razor
@using Klyroo.UI
@using Klyroo.Dashboard
```

Load the Klyroo.UI styles and the dashboard stylesheet in the `<head>` of `App.razor`. The dashboard stylesheet only contains the utilities the dashboard markup uses and reads the tokens that Klyroo.UI defines, so it comes after them:

```razor
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.preflight.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.UI/klyroo.css"]" />
<link rel="stylesheet" href="@Assets["_content/Klyroo.Dashboard/klyroo-dashboard.css"]" />
```

## Quick start

Headless first. Two resources, one per stage, loaded by a single call:

```csharp
using Klyroo.Dashboard;

var controller = new DashboardController("sales");

var revenue = controller.RegisterResource(new DashboardResource<double>(
    "revenue", async _ => { await Task.Delay(50); return 48_500; }));

var regions = controller.RegisterResource(new DashboardResource<string[]>(
    "regions", _ => Task.FromResult(new[] { "EMEA", "AMER" }), DashboardQueryStage.Background));

await controller.RefreshAsync();

Console.WriteLine(DashboardFormat.Format(revenue.Data, DashboardFormatPreset.Compact)); // 48.5K
Console.WriteLine(string.Join(", ", regions.Data!));                                      // EMEA, AMER
```

Then the same idea in Blazor. `SalesService`, `Summary` and `RegionSales` stand for your own data access and records ([Getting started](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/getting-started.md) has a version you can paste):

```razor
@inject SalesService Sales

<KlyDashboardPage Dashboard="_dashboard" Title="Sales" Description="Revenue and orders by region">
    <KlyDashboardGrid Freshness="true">
        <KlyDashboardStat Source="_summary" Label="Revenue" Span="4"
                          Value="_summary.Data?.Revenue" Compare="_summary.Data?.PreviousRevenue"
                          Format="DashboardFormatPreset.Compact" />
        <KlyDashboardStat Source="_summary" Label="Orders" Span="4"
                          Value="_summary.Data?.Orders" Format="DashboardFormatPreset.Integer" />
        <KlyDashboardGauge Source="_summary" Title="Quota" Span="4" Value="84" Target="90"
                           Format="DashboardFormatPreset.Percent" />
        <KlyDashboardBars Source="_regions" Title="Revenue by region" Span="12"
                          Items="_regions.Data?.Select(r => new DashboardBarItem(r.Region, r.Revenue)).ToList()"
                          Format="DashboardFormatPreset.Compact" />
    </KlyDashboardGrid>
</KlyDashboardPage>

@code {
    private readonly DashboardController _dashboard = new("sales");
    private DashboardResource<Summary> _summary = default!;
    private DashboardResource<IReadOnlyList<RegionSales>> _regions = default!;

    protected override async Task OnInitializedAsync()
    {
        _summary = _dashboard.RegisterResource(
            new DashboardResource<Summary>("summary", ct => Sales.GetSummaryAsync(null, ct)));
        _regions = _dashboard.RegisterResource(
            new DashboardResource<IReadOnlyList<RegionSales>>(
                "regions", ct => Sales.GetRegionsAsync(null, ct), DashboardQueryStage.Background));

        await _dashboard.RefreshAsync();
    }
}
```

A block does not read the data of its `Source`: the source only drives the loading, error and empty states, and you pass the values through the block parameters.

## Documentation

| | |
| :--- | :--- |
| [Getting started](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/getting-started.md) | Step-by-step first integration |
| [Guides](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/guides.md) | Task-oriented recipes |
| [Concepts](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/concepts.md) | How the library works |
| [Platforms](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/platforms.md) | Render modes, .NET MAUI, NativeAOT |
| [API reference](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/api-reference.md) | Every public type and member |
| [FAQ](https://github.com/klyroo/klyroo-dashboard/blob/main/docs/faq.md) | Troubleshooting and limitations |

## Compatibility

- .NET 10 and .NET 11: the packages target `net10.0` and `net11.0`, and building this repository needs the .NET 11 SDK (`global.json`).
- `Klyroo.Dashboard.Core` runs in any .NET 10 or .NET 11 app (minimal APIs, workers, console apps, MAUI view models) and declares `IsTrimmable` and `IsAotCompatible`.
- `Klyroo.Dashboard` needs a Blazor Web App or a .NET MAUI Blazor Hybrid app. It declares `IsTrimmable` but not `IsAotCompatible`, and declares the supported platforms `browser`, `ios`, `android`, `maccatalyst` and `windows`.
- Static SSR renders the blocks, but tabs, filter controls, the refresh button, the table sort and the copy and CSV buttons need an interactive render mode (Interactive Server, WebAssembly or Auto).
- The block texts (Refresh, View as table, Retry and so on) follow the Klyroo.UI locale in the 12 languages of Klyroo.UI, English, French and German reviewed and the others drafts. Change them with `KlyrooDashboardOptions.Texts` (see [Guides](docs/guides.md#translate-or-change-the-built-in-texts)).

## Klyroo ecosystem

Klyroo is a family of independent .NET libraries that compose. Each one has its own repository, versions and releases.

| Library | Description |
| :--- | :--- |
| [Klyroo.UI](https://github.com/klyroo/klyroo-ui) | Accessible Blazor components for the web and .NET MAUI Blazor Hybrid, styled with Tailwind CSS v4 |
| [Klyroo.Query](https://github.com/klyroo/klyroo-query) | Typed query model, URL state sync, and IQueryable / EF Core execution |
| [Klyroo.Table](https://github.com/klyroo/klyroo-table) | Data lists with table and card-grid layouts, filters, selection and actions |
| [Klyroo.Form](https://github.com/klyroo/klyroo-form) | Schema-driven forms, validation and wizards |
| [Klyroo.Charts](https://github.com/klyroo/klyroo-charts) | Composable charts in .NET: one typed definition drawn as SVG by Blazor, on a native canvas by .NET MAUI, or to an SVG file |
| **[Klyroo.Dashboard](https://github.com/klyroo/klyroo-dashboard)** | Dashboard controller, filters and Blazor blocks: stats, gauges, charts, tables and feeds |
| [Klyroo.Display](https://github.com/klyroo/klyroo-display) | Code highlighting, secret and file list components, media player controls and file preview |
| [Klyroo.Spreadsheet](https://github.com/klyroo/klyroo-spreadsheet) | Import wizard for CSV, TSV, Excel and pasted data, with column and value mapping |
| [Klyroo.Guides](https://github.com/klyroo/klyroo-guides) | In-app guides: step-by-step tours across pages, a getting started checklist and progress per user |
| [Klyroo.Agent](https://github.com/klyroo/klyroo-agent) | Bridge that lets AI agents read and act on Klyroo forms, dashboards and imports |
| [Klyroo.Hotkey](https://github.com/klyroo/klyroo-hotkey) | Server-side .NET client for Hotkey cloud browsers, human handoffs and signed webhooks |
| [Klyroo.Stack](https://github.com/klyroo/klyroo-stack) | Meta-package, MCP documentation server and `dotnet new` templates |

## Contributing

Klyroo.Dashboard is built in the open, and a contribution of any size helps, from a typo in a guide to a new kind of block. A few places to start:

- **Pick a [good first issue](https://github.com/Klyroo/klyroo-dashboard/issues?q=is%3Aopen+label%3A%22good+first+issue%22).** Each one names the files to touch and how to check the result, and you can ask questions on the issue itself.
- **Review a translation.** Only the English, French and German texts have been reviewed by a native speaker (`DashboardLocales.ReviewedCodes`). If you read Arabic, Chinese, Dutch, Italian, Japanese, Portuguese, Russian or Spanish, a review of one file in `src/Klyroo.Dashboard.Core/Localization` is a complete pull request.
- **Improve the documentation.** Every page of [dashboard.klyroo.xyz](https://dashboard.klyroo.xyz/) has an "Edit this page" link to its Markdown file in `docs/`.
- **Join the community on [Discord](https://klyroo.xyz/discord/).** Ask for help, show what you build with Klyroo, and talk with the people who write it.
- **Report what surprised you.** A bug report with a minimal reproduction, or a question in [Discussions](https://github.com/Klyroo/klyroo-dashboard/discussions), shows us where the library or its docs fall short.

[CONTRIBUTING.md](https://github.com/klyroo/klyroo-dashboard/blob/main/CONTRIBUTING.md) walks you from a fresh clone to an open pull request, with a map of the code. Please follow the [code of conduct](https://github.com/klyroo/klyroo-dashboard/blob/main/CODE_OF_CONDUCT.md), and report security issues privately as described in [SECURITY.md](https://github.com/klyroo/klyroo-dashboard/blob/main/SECURITY.md).

The [contributor graph](https://github.com/Klyroo/klyroo-dashboard/graphs/contributors) lists everyone who has helped build Klyroo.Dashboard.

[![Contributors to Klyroo.Dashboard](https://contrib.rocks/image?repo=Klyroo/klyroo-dashboard)](https://github.com/Klyroo/klyroo-dashboard/graphs/contributors)

## License

[MIT](https://github.com/klyroo/klyroo-dashboard/blob/main/LICENSE)
