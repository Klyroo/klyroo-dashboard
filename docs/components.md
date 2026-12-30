# Components

7 pages, each with the live examples above their code, then the parameters, events and slots of its components. The [API reference](api-reference.md) lists every public type.

## All components

- [DashboardPage](components/dashboard-engine-page.md)\
  The page and the grid of an analytical dashboard.
- [DashboardLayout](components/dashboard-engine-layout.md)\
  A layout the user arranges: KlyDashboardGrid with a Layout, LayoutChanged and Editable places each block, wrapped in a KlyDashboardGridItem, on cells of the grid, and lets the user move and resize it with a pointer, the keyboard or step buttons.
- [DashboardCard](components/dashboard-engine-card.md)\
  The base of every block (KlyDashboardCard): a card with a title, an optional menu (View as table, Download CSV, Expand), a footer and a phase drawn from the state of its Source.
- [DashboardStats](components/dashboard-engine-stats.md)\
  Blocks for numbers: one metric with a change and a goal (KlyDashboardStat), several metrics in a block (KlyDashboardStats) and a value inside a range (KlyDashboardGauge).
- [DashboardCharts](components/dashboard-engine-charts.md)\
  A chart of series by category (KlyDashboardChart: bars, lines, areas or a donut), any chart of Klyroo.Charts (KlyDashboardPlot) and a list of horizontal bars (KlyDashboardBars) with a funnel variant.
- [DashboardTable](components/dashboard-engine-table.md)\
  A sortable table of rows of your own type (KlyDashboardTable&lt;TRow>) and a ranked list (KlyDashboardList) with a value, a percentage and a change per row.
- [DashboardAlerts](components/dashboard-engine-alerts.md)\
  Blocks for what is happening: alerts ordered by severity (KlyDashboardAlerts), a timeline of events (KlyDashboardFeed) and a list of labeled values (KlyDashboardDetails).
