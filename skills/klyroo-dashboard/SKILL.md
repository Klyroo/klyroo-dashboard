---
name: klyroo-dashboard
description: Klyroo Analytical Dashboard controller, staged queries, filters, formatters, and KPI blocks for .NET, Blazor, and MAUI.
---

# Klyroo.Dashboard Skill

- Use `Klyroo.Dashboard.Core` (`DashboardController`, `DashboardResource<T>`, `DashboardFilterControl`, `DashboardFormat`) for headless analytical state and formatting.
- Use `Klyroo.Dashboard` (`AddKlyrooDashboard()`, `KlyDashboardPage`, `KlyDashboardGrid`, `KlyDashboardCard`, `KlyDashboardStat`, `KlyDashboardTable<TRow>`, `KlyDashboardChart`, `KlyDashboardPlot`) for Blazor and MAUI Hybrid UIs.
- `KlyDashboardChart` draws bars, lines, areas, a donut or a scatter from `Categories` and `Series`. For anything else (heatmap, histogram, box plot, radar, several kinds of marks), give `KlyDashboardPlot` a `ChartDefinition` of Klyroo.Charts (`@using Klyroo.Charts`), kept in a field and rebuilt when the data changes.
- `KlyDashboardTable<TRow>` takes rows of your own type and columns made with `DashboardTableColumn.For<TRow, TValue>(key, label, r => r.Revenue, format, kind)`; there are no dictionary rows. `OnRowClick` receives the `TRow`.
- For a filter with many options, set `LoadItems = (text, ct) => ...` (and `LoadSelectedItems` for the values of a URL) instead of loading `Items`.
- For data that is pushed (a live query, a hub), register `DashboardLiveSource.Create(key, () => value, changed => { subscribe; return () => unsubscribe; })` instead of polling with `AutoRefresh`.
- To avoid loading twice on a prerendered page, pass `json: AppJson.Default.MyData` to `DashboardResource<T>` call `DashboardPersistence.Attach(controller, AssignedRenderMode)` after registering the resources and setting the filters, then `await controller.LoadAsync()` (not `RefreshAsync`) for the first load.
