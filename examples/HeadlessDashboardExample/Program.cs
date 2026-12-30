using System.Globalization;
using Klyroo.Dashboard;

// Klyroo.Dashboard.Core without a page: the controller, its filters and its resources drive a console report,
// as they would drive a view model or a test. Run it with: dotnet run --project examples/HeadlessDashboardExample
var culture = CultureInfo.InvariantCulture;
RegionSales[] november = [new("EMEA", 21_300, 18_100), new("AMER", 18_900, 19_400), new("APAC", 8_300, 4_500)];

using var dashboard = new DashboardController("sales");
var region = dashboard.AddFilter(new DashboardFilterControl(
    "region", "Region", items: [new("EMEA", "Europe"), new("AMER", "Americas"), new("APAC", "Asia")]));

// The headline is essential: it loads first. The regions load after it, in the background stage.
var revenue = dashboard.RegisterResource(new DashboardResource<Revenue?>("revenue", async ct =>
{
    await Task.Delay(20, ct); // your query goes here
    var rows = november.Where(r => region.Value is null || r.Region == region.Value).ToArray();
    return new Revenue(rows.Sum(r => r.Current), rows.Sum(r => r.Previous));
}));
var regions = dashboard.RegisterResource(new DashboardResource<IReadOnlyList<RegionSales>>(
    "regions", _ => Task.FromResult<IReadOnlyList<RegionSales>>(november), DashboardQueryStage.Background, defaultValue: []));

// A query that fails keeps its error to itself: the state of the dashboard only follows the essential resources.
var forecast = dashboard.RegisterResource(new DashboardResource<double>(
    "forecast", _ => throw new InvalidOperationException("The forecast service is not reachable."), DashboardQueryStage.Background));

await dashboard.RefreshAsync();
Console.WriteLine($"Dashboard: {dashboard.State}, forecast: {forecast.State} ({forecast.Error})");
Print("All regions");

// A filter is read by the loaders on the next refresh, and its value can live in the URL.
region.Value = "APAC";
await dashboard.RefreshAsync();
Print("Asia only");
Console.WriteLine($"Link to this view: /sales?{dashboard.ToQuery()}");

// The dates to compare with: the same number of days, just before.
var range = (new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero));
if (DashboardFormat.ResolveComparisonRange(range, DashboardComparisonMode.Previous) is var (from, to))
{
    Console.WriteLine($"Compared with: {from:yyyy-MM-dd} to {to:yyyy-MM-dd}");
}

// The table behind a block, as the file its Download CSV button gives.
var table = new DashboardDataTable(
    [new("region", "Region"), new("revenue", "Revenue", Numeric: true)],
    (regions.Data ?? []).Select(r => (IReadOnlyDictionary<string, string?>)new Dictionary<string, string?>
    {
        ["region"] = r.Region,
        ["revenue"] = DashboardFormat.FormatInvariant(r.Current),
    }).ToList());
Console.WriteLine();
Console.WriteLine($"{DashboardFormat.ResolveFileName("Revenue by region")}:");
Console.WriteLine(DashboardFormat.ExportCsv(table, culture).TrimStart('\uFEFF').TrimEnd());

void Print(string title)
{
    var data = revenue.Data!;
    var change = (data.Current - data.Previous) / data.Previous;
    Console.WriteLine($"{title}: {DashboardFormat.Format(data.Current, DashboardFormatPreset.Compact, culture)}, " +
        $"{change.ToString("+0.0%;-0.0%", culture)} on the previous period");
}

public sealed record Revenue(double Current, double Previous);

public sealed record RegionSales(string Region, double Current, double Previous);
