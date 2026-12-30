# Contributing to klyroo-dashboard

Thanks for helping build Klyroo. This guide takes you from a fresh clone to a merged pull request: what kind of help is most useful, how to get a working build, where the code lives, and what a reviewer looks for. Klyroo is a family of independent repositories, each with its own issues, tests, versions and releases, so a change usually belongs to exactly one of them. This one is **Klyroo.Dashboard**, the dashboards.

## Ways to contribute

You do not need to write C# to make a difference here, and none of these needs permission first:

| Contribution | Where to start | Good to know |
| :--- | :--- | :--- |
| Fix a small, well-scoped problem | Issues labelled [good first issue](https://github.com/Klyroo/klyroo-dashboard/issues?q=is%3Aopen+label%3A%22good+first+issue%22) | Each one names the files involved and how to check the result. Comment on it to say you are taking it. |
| Review a translation | `src/Klyroo.Dashboard.Core/Localization` | Only `en`, `fr` and `de` are listed in `DashboardLocales.ReviewedCodes`; the other nine sets are marked as drafts. A native speaker's review of one file, and adding its code to that list, is a complete pull request. |
| Improve the docs | `README.md` and `docs/` | Every page of [dashboard.klyroo.xyz](https://dashboard.klyroo.xyz/) links to its source with "Edit this page". A clearer sentence, a missing step or a fixed example all count. |
| Add a test | `tests/Klyroo.Dashboard.Tests` (bUnit and xUnit) and `tests/Klyroo.Dashboard.Maui.Tests` | A test that pins down a behavior the docs promise but no test checks is always welcome. |
| Bring the native MAUI views closer to Blazor | `src/Klyroo.Dashboard.Maui` | The native controls mirror the Blazor blocks, and [their README](src/Klyroo.Dashboard.Maui/README.md) lists the known differences. A missing property or a different behavior that is not on that list is a good issue to open, then fix. |
| Help someone else | [Discord](https://klyroo.xyz/discord/), [Discussions](https://github.com/Klyroo/klyroo-dashboard/discussions) and open issues | Reproducing a reported bug, or answering a question you know the answer to, saves a maintainer time. |

For anything larger than a bug fix (a new block, a new parameter, a change of behavior), open an issue or a discussion first so the design is agreed before you write code. That conversation avoids a pull request that cannot be merged as written.

## Your first pull request

1. **Clone the repository next to its siblings.** Projects reference `klyroo-ui` and `klyroo-charts` by relative path (`../klyroo-ui`), CI checks out every sibling the same way, and the documentation preview needs `klyroo-stack`, so the simplest setup is the whole family in one folder:

   ```bash
   mkdir klyroo && cd klyroo
   for r in ui charts query db table form dashboard display spreadsheet guides agent hotkey stack; do
     git clone https://github.com/klyroo/klyroo-$r.git
   done
   cd klyroo-dashboard
   ```

   Fork `klyroo-dashboard` on GitHub first if you do not have write access, and clone your fork in its place.

2. **Install the .NET 11 SDK.** `global.json` pins 11.0.100 and rolls forward to a newer major. Install it from [dot.net](https://dot.net). The libraries also target `net10.0`, and CI installs the .NET 10 SDK next to it.

3. **Build and run the tests** to confirm your setup before you change anything:

   ```bash
   dotnet build Klyroo.Dashboard.slnx -c Release
   dotnet test Klyroo.Dashboard.slnx -c Release --no-build
   ```

4. **Branch, change, test.** Name the branch after the change (`fix/gauge-target-label`, `docs/deferred-tab-example`), make the change with a test, and run the tests again.

5. **Format and open the pull request.** Run `dotnet format Klyroo.Dashboard.slnx --include src/ tests/` on the files you touched, push, and open a pull request against `main`. The template lists what the reviewer will check.

## How the code is organised

```mermaid
flowchart LR
    DC["Klyroo.Dashboard.Core<br/>controller, resources, filters, formatting, texts"] --> D["Klyroo.Dashboard<br/>Blazor blocks"]
    UI["Klyroo.UI<br/>(klyroo-ui)"] --> D
    CH["Klyroo.Charts<br/>(klyroo-charts)"] --> D
    DC --> DM["Klyroo.Dashboard.Maui<br/>native MAUI views"]
    UIM["Klyroo.UI.Maui<br/>(klyroo-ui)"] --> DM
    CHM["Klyroo.Charts.Maui<br/>(klyroo-charts)"] --> DM
```

`Klyroo.Dashboard.Core` has no package dependency and is checked by the NativeAOT and trimming analyzers in CI, so code there must not use reflection that the trimmer cannot see. `Klyroo.Dashboard` holds the Razor components and depends on Klyroo.UI for the base component class, badges, skeletons and `KlyChart`, and on Klyroo.Charts for the drawing of `KlyDashboardPlot`. `Klyroo.Dashboard.Maui` draws the same blocks with the native controls of Klyroo.UI.Maui, over the same Core.

| Path | What lives there |
| :--- | :--- |
| `src/Klyroo.Dashboard.Core/DashboardModels.cs` | The headless model: `DashboardController`, `DashboardResource<T>` and its stages, `DashboardFilterControl`, `DashboardViewMeta`, `DashboardFormat` (numbers, relative times, comparison ranges, CSV) and the item records the blocks consume. |
| `src/Klyroo.Dashboard.Core/DashboardController.Query.cs` | The filters in the URL: `ToQuery`, `ApplyQuery` and `MergeQuery`. |
| `src/Klyroo.Dashboard.Core/DashboardTexts.cs`, `Localization/` | `DashboardTexts` (every built-in text of the blocks) and one set per locale in `DashboardLocales`, with `ReviewedCodes`. |
| `src/Klyroo.Dashboard/KlyDashboardPage.razor`, `KlyDashboardGrid.razor` | The page (title, refresh, view tabs, filter controls, `SyncUrl`) and the grid (12 columns by default). |
| `src/Klyroo.Dashboard/KlyDashboardCard.razor` | The frame of every block: header, menu (View as table, Download CSV, Expand), skeleton, error with retry, empty state. |
| `src/Klyroo.Dashboard/KlyDashboard*.razor` | The eleven blocks: stat, stats, gauge, bars, chart, plot, list, table, details, feed and alerts. |
| `src/Klyroo.Dashboard/Internal/DashboardPlotData.cs` | The empty state and the table of `KlyDashboardPlot`, compiled in the native views too. |
| `src/Klyroo.Dashboard/DashboardPersistence.cs` | The hand-over of prerendered data to the interactive render. |
| `src/Klyroo.Dashboard/KlyrooDashboardOptions.cs`, `KlyrooDashboardServiceCollectionExtensions.cs` | `AddKlyrooDashboard()` and the options, including `Texts`. |
| `src/Klyroo.Dashboard/DashboardComponentDocs.cs` | The XML documentation summaries of the Razor components. |
| `src/Klyroo.Dashboard/wwwroot` | The stylesheet and the download helper (see below). |
| `build/build-css.sh` | Regenerates `klyroo-dashboard.css` from the sources with the Tailwind CLI (see [The stylesheet](#the-stylesheet-and-the-browser-module)). |
| `src/Klyroo.Dashboard.Maui` | The native .NET MAUI views over `Klyroo.Dashboard.Core` and `Klyroo.UI.Maui`. It needs the MAUI workload and is not in `Klyroo.Dashboard.slnx`. |
| `tests/Klyroo.Dashboard.Tests` | bUnit tests of the components and xUnit tests of the core. |
| `tests/Klyroo.Dashboard.Maui.Tests` | xUnit tests of the native views on the plain `net11.0` target, with no device. |
| `examples/HeadlessDashboardExample` | A console app that uses `Klyroo.Dashboard.Core` alone. |
| `skills/klyroo-dashboard/SKILL.md` | A short usage guide for AI coding agents. |
| `docs/` | The pages of [dashboard.klyroo.xyz](https://dashboard.klyroo.xyz/). `docs/api-reference.md` is generated: do not edit it by hand. |

[Concepts](docs/concepts.md) explains how a resource moves through its states and how the controller orders the stages, and is the best page to read before a change to the loading.

## Build, test, format

```bash
dotnet build Klyroo.Dashboard.slnx -c Release
dotnet test Klyroo.Dashboard.slnx -c Release --no-build
dotnet format Klyroo.Dashboard.slnx --include src/ tests/   # fix formatting of the files you touched
```

The build treats warnings as errors and nullable reference types are enabled everywhere: fix a warning instead of suppressing it, and justify any `#pragma` or `[SuppressMessage]` in the code.

## The native MAUI views

`src/Klyroo.Dashboard.Maui` is built apart from the solution. Its own `Directory.Build.props` stops the one at the root from being imported (no central package versions), and its own `global.json` pins the .NET 11 SDK. It needs the MAUI workload (`dotnet workload install maui-android` on Linux, plus Java 17 for Android), and it targets `net11.0` (the target the tests run on) and `net11.0-android`, plus iOS and Mac Catalyst outside Linux and Windows on Windows. Run the commands from its folder:

```bash
cd src/Klyroo.Dashboard.Maui
dotnet build -f net11.0 -c Release
dotnet build -f net11.0-android -c Release
dotnet run --project ../../tests/Klyroo.Dashboard.Maui.Tests -c Release
```

`.github/workflows/maui.yml` runs the same build and tests on Linux, and builds the iOS, Mac Catalyst and Windows targets on macOS and Windows runners. A change to a Blazor block that changes its behavior should say in the pull request whether the native view needs the same change.

## The stylesheet and the browser module

`src/Klyroo.Dashboard/wwwroot/klyroo-dashboard.css` is generated: the Tailwind CSS v4 theme variables and the utility classes that the sources of `src/Klyroo.Dashboard` and of Klyroo.Charts (`../klyroo-charts`) use, so an app needs no Tailwind build of its own. Do not edit it by hand. When your change adds or removes a utility class, run `build/build-css.sh` and commit the stylesheet with the change. The script compiles with the Tailwind CLI 4.3.5 that the Klyroo.UI build caches under `~/.klyroo/tailwind/` (building the documentation site fetches it), and its header explains how to point it at another binary. `klyroo-dashboard.js` is plain readable source (the download helper behind Download CSV).

## Documentation site

`README.md` and the pages of `docs/` are published as a site at https://dashboard.klyroo.xyz/ by `.github/workflows/docs.yml`, on every push to `main` that touches them. The site reads the files as they are (the title of a page is its first heading), so edit the Markdown. What the Markdown cannot say is in `docs/site.yml`: the title and tagline of the home page, the install command, the NuGet packages linked from the header, the order and grouping of the pages and the accent color. The site itself is built from the klyroo-stack repository (`docs-site/`, whose README lists every setting). `docs/components.md`, the pages of `docs/components/` and the generated navigation block of `docs/site.yml` were produced by the docs bundle of klyroo-stack (`build/Klyroo.Stack.DocsBundle`).

A few rules keep the README and the site in agreement:

- The site does not render raw HTML, so write plain Markdown.
- The home page reads the `Features` list, the `Packages` table and the `Klyroo ecosystem` table of the README: keep their headings and their shape.
- A line made only of linked images (the badges, the screenshot, the contributors) is shown on GitHub and left out of the site, which has its own header and demonstration.
- Images use absolute `https://` addresses, and an image stored in the repository is linked through `https://raw.githubusercontent.com/...`: the site does not serve files from the repository.

Preview it from the folder that holds this repository, `klyroo-stack` and `klyroo-ui`:

```bash
dotnet run -c Release --project klyroo-stack/docs-site/Klyroo.Docs.Site -- --repo klyroo-dashboard   # http://localhost:5000/
```

The build of the site stops on a link, an anchor or a file that leads nowhere, so a link to another page of `docs/` or to a file of the repository has to be right.

## Workflow

1. **Discuss first** for anything larger than a bug fix: open an issue (or comment on an existing one) so the design is agreed before you write code.
2. **Fork and branch** from `main`. Name the branch after the change: `feat/<short-topic>`, `fix/<short-topic>`, `docs/<short-topic>`, `refactor/...`, `test/...`, `ci/...` or `chore/...`.
3. **Commit** with [Conventional Commits](https://www.conventionalcommits.org/):

   ```text
   <type>(<optional scope>): <summary in the imperative, lower case, no period>

   <body: what and why, wrapped at 100 columns>

   BREAKING CHANGE: <what breaks and how to migrate>   # only when it applies
   ```

   Types: `feat`, `fix`, `docs`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`. A `!` after the type (`feat!:`) or a `BREAKING CHANGE:` footer marks a breaking change.
4. **Open a pull request** against `main` and fill in the template. A draft pull request is a good way to ask for early feedback on a direction.

## What a pull request needs

- **One concern per pull request.** Unrelated refactors or reformatting go in their own pull request.
- **Tests.** A bug fix comes with a test that fails without it; a feature comes with tests of its public behavior. Never delete or disable a test to make a build pass: fix the cause, or explain in the pull request why the test was wrong.
- **Public API.** Every public type and member has XML documentation. A change to a public API is called out in the pull request; a breaking one needs a `BREAKING CHANGE:` footer and an entry in `CHANGELOG.md`.
- **Documentation.** Update `README.md` and `docs/` when behavior or usage changes. Examples must compile against the real API: never document an API that does not exist.
- **Changelog.** Add a line under `## [Unreleased]` in `CHANGELOG.md` for any user-visible change.
- **CI is green**: restore, build, tests, formatting, NativeAOT/trimming analyzers where they apply, and packaging.

## Review

A maintainer reviews every pull request. Expect questions about the public API, render modes (Static SSR, Interactive Server, WebAssembly, MAUI Blazor Hybrid), accessibility and NativeAOT compatibility: they are the places where a change that works in one app can break another. At least one maintainer approval and a green CI are required; the pull request is squash-merged, so its title must be a valid Conventional Commit. If a review asks for changes, push new commits to the same branch rather than force-pushing, so the reviewer can see what changed since their last pass.

## Versioning and releases

Klyroo.Dashboard follows [Semantic Versioning](https://semver.org/). While the version is `0.x`, minor versions may contain breaking changes, always listed in the changelog. [Versioning and migration](https://github.com/Klyroo/klyroo-stack/blob/main/docs/versioning.md) has the full policy: what the promise covers and how an API is removed. The version lives in `build/Version.props` (`VersionPrefix` / `VersionSuffix`) and is the same in all the Klyroo repositories, which release together. Maintainers release by bumping it in each of them, moving the `Unreleased` changelog entries under the new version, and running `build/tag-release.sh` from klyroo-stack: it checks that every repository is clean, on an up-to-date `main`, at that version and with a changelog section for it, then `--tag` creates the `v<version>` tags without pushing them. Pushing the tags starts the release workflows. Each one waits for the same tag in the sibling repositories and builds them at that tag, checks that the tag matches the version, builds, tests, packs, and waits for approval before publishing to NuGet and creating the GitHub Release.

## Issues

- **Bug**: use the bug template, with the package version, the render mode or platform, and a minimal reproduction.
- **Feature**: use the feature template and describe the problem before the solution.
- **Documentation**: use the documentation template, with the page and what is wrong or missing.
- **Security**: never in a public issue; follow [SECURITY.md](./SECURITY.md).
- **Question**: ask on [Discord](https://klyroo.xyz/discord/) for a quick answer, or in [GitHub Discussions](https://github.com/Klyroo/klyroo-dashboard/discussions) when the answer should stay findable.

## Recognition

Once your first pull request is merged, your name appears in the [contributor graph](https://github.com/Klyroo/klyroo-dashboard/graphs/contributors) of the repository, and in the contributors image of the README the next time contrib.rocks refreshes it.

By contributing you agree that your contribution is licensed under the [MIT License](./LICENSE) and that you follow the [Code of Conduct](./CODE_OF_CONDUCT.md).
