using System.Text.Json;
using System.Text.Json.Serialization;

namespace Klyroo.Dashboard;

/// <summary>
/// Where one block sits in a <see cref="DashboardLayout"/>: its column and row (from 0), and its width and height in columns and rows. A user who moves or resizes the block
/// changes <see cref="X"/>, <see cref="Y"/>, <see cref="W"/> and <see cref="H"/>; the limits stay as given.
/// </summary>
/// <param name="Id">The identifier of the block, the <c>Id</c> of its <c>KlyDashboardGridItem</c>. Unique in a layout.</param>
/// <param name="X">The first column of the block, from 0 at the start of the line (the left in a left-to-right page, the right in a right-to-left one).</param>
/// <param name="Y">The first row of the block, from 0 at the top.</param>
/// <param name="W">The width in columns, at least 1.</param>
/// <param name="H">The height in rows, at least 1.</param>
public sealed record DashboardLayoutItem(string Id, int X, int Y, int W, int H)
{
    /// <summary>The narrowest the block can be resized to, in columns. Defaults to 1.</summary>
    public int MinW { get; init; } = 1;

    /// <summary>The lowest the block can be resized to, in rows. Defaults to 1.</summary>
    public int MinH { get; init; } = 1;

    /// <summary>The widest the block can be resized to, in columns. <see langword="null"/> (the default) is the whole grid.</summary>
    public int? MaxW { get; init; }

    /// <summary>The highest the block can be resized to, in rows. <see langword="null"/> (the default) has no limit.</summary>
    public int? MaxH { get; init; }

    /// <summary>A block that is neither moved nor resized, by the user or by another block: the others flow around it. Defaults to <see langword="false"/>.</summary>
    public bool Static { get; init; }

    /// <summary>Whether this block and <paramref name="other"/> share a cell.</summary>
    /// <param name="other">The other block.</param>
    /// <returns><see langword="true"/> when the two rectangles overlap.</returns>
    public bool Overlaps(DashboardLayoutItem other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return X < other.X + other.W && other.X < X + W && Y < other.Y + other.H && other.Y < Y + H;
    }
}

/// <summary>
/// The arrangement of the blocks of a <c>KlyDashboardGrid</c> that the user can move and resize: a list of <see cref="DashboardLayoutItem"/> on a grid of
/// <see cref="Columns"/> columns and as many rows as they need. It is a value: every change returns a new layout, with the blocks it pushed out of the way moved down and
/// every block moved up as far as it can go (vertical compaction), so a layout never has an overlap or an empty row above a block. Save it with <see cref="ToJson"/> and
/// read it back with <see cref="FromJson"/>; both are trimming and NativeAOT safe.
/// </summary>
/// <param name="Items">The blocks. Their order does not matter: the layout reads them by row, then column.</param>
/// <param name="Columns">The number of columns, at least 1. Defaults to 12, the columns of <c>KlyDashboardGrid</c>.</param>
public sealed record DashboardLayout(IReadOnlyList<DashboardLayoutItem> Items, int Columns = 12)
{
    /// <summary>The number of rows the blocks take, from the top to the bottom of the lowest one.</summary>
    [JsonIgnore]
    public int Rows => Items.Count == 0 ? 0 : Items.Max(i => i.Y + i.H);

    /// <summary>The block with the identifier <paramref name="id"/>, or <see langword="null"/>.</summary>
    /// <param name="id">The identifier of the block.</param>
    /// <returns>The block, or <see langword="null"/> when the layout has none with that identifier.</returns>
    public DashboardLayoutItem? Find(string id) => Items.FirstOrDefault(i => i.Id == id);

    /// <summary>
    /// The layout with every block inside the columns and within its limits, the overlaps resolved (a later block, by row then column, moves down below an earlier
    /// one) and the blocks moved up as far as they go. A layout read from storage, or written by hand, is normalized this way before it is shown.
    /// </summary>
    /// <returns>The normalized layout.</returns>
    public DashboardLayout Normalize()
    {
        var columns = Math.Max(1, Columns);
        var fitted = Items.Select(i => Fit(i, columns)).ToList();
        return new DashboardLayout(Compact(Resolve(fitted, null)), columns);
    }

    /// <summary>
    /// The layout with the block <paramref name="id"/> moved so that its first cell is at column <paramref name="x"/> and row <paramref name="y"/> (clamped to the grid).
    /// A block in the way moves above the moved one when there is room there (so moving a block down past another swaps them), else below it; then every block moves up as
    /// far as it goes. A static block does not move, and a move onto one is refused: the layout is returned unchanged.
    /// </summary>
    /// <param name="id">The identifier of the block to move.</param>
    /// <param name="x">The new first column.</param>
    /// <param name="y">The new first row.</param>
    /// <returns>The new layout, or this one when the block is static, unknown, or the place is taken by a static block.</returns>
    public DashboardLayout Move(string id, int x, int y)
    {
        var columns = Math.Max(1, Columns);
        if (Find(id) is not { Static: false } item) return this;
        var moved = item with { X = Math.Clamp(x, 0, Math.Max(0, columns - item.W)), Y = Math.Max(0, y) };
        if (moved == item) return this;
        return Place(item, moved, columns);
    }

    /// <summary>
    /// The layout with the block <paramref name="id"/> resized to <paramref name="w"/> columns and <paramref name="h"/> rows, within its limits and the columns left from its
    /// first column. The blocks in the way move down, then every block moves up as far as it goes. A static block is not resized, and a size that would cover one is refused.
    /// </summary>
    /// <param name="id">The identifier of the block to resize.</param>
    /// <param name="w">The new width in columns.</param>
    /// <param name="h">The new height in rows.</param>
    /// <returns>The new layout, or this one when the block is static, unknown, or the size would cover a static block.</returns>
    public DashboardLayout Resize(string id, int w, int h)
    {
        var columns = Math.Max(1, Columns);
        if (Find(id) is not { Static: false } item) return this;
        var resized = item with { W = ClampWidth(item, w, columns - item.X), H = ClampHeight(item, h) };
        if (resized == item) return this;
        return Place(item, resized, columns);
    }

    /// <summary>
    /// The layout a drag shows with the block at a cell, computed from the layout <paramref name="before"/> the drag: the result depends on where the block is, not on the
    /// cells it crossed, and a block dragged back leaves everything as it was. Over a static block, this layout (the last one shown) stays.
    /// </summary>
    internal DashboardLayout DragTo(DashboardLayout before, string id, int x, int y) =>
        before.Find(id) is not { } item ? this
        : before.Blocks(item with { X = Math.Clamp(x, 0, Math.Max(0, Math.Max(1, before.Columns) - item.W)), Y = Math.Max(0, y) }) ? this
        : before.Move(id, x, y);

    /// <summary>The layout the drag of a corner shows with the block at a size, as <see cref="DragTo"/> does for its place.</summary>
    internal DashboardLayout DragSizeTo(DashboardLayout before, string id, int w, int h) =>
        before.Find(id) is not { } item ? this
        : before.Blocks(item with { W = ClampWidth(item, w, Math.Max(1, before.Columns) - item.X), H = ClampHeight(item, h) }) ? this
        : before.Resize(id, w, h);

    // Whether a static block is where this block would go.
    private bool Blocks(DashboardLayoutItem after) => Items.Any(o => o.Static && o.Id != after.Id && o.Overlaps(after));

    /// <summary>
    /// This layout laid out on <paramref name="columns"/> columns, as a narrower screen shows it: each block keeps its share of the width (at least its <see cref="DashboardLayoutItem.MinW"/>,
    /// at most the new columns), its column is scaled the same way, and the blocks are placed again by row then column, so on one column they stack in their reading order.
    /// A layout of as many columns or more is returned as it is.
    /// </summary>
    /// <param name="columns">The number of columns to lay out on, at least 1.</param>
    /// <returns>The reflowed layout, whose <see cref="Columns"/> is <paramref name="columns"/>, or this one.</returns>
    public DashboardLayout Reflow(int columns)
    {
        columns = Math.Max(1, columns);
        var from = Math.Max(1, Columns);
        if (columns >= from) return this;
        var scaled = Order(Items).Select(i =>
        {
            var w = Math.Clamp((int)Math.Round(i.W * columns / (double)from, MidpointRounding.AwayFromZero), Math.Min(i.MinW, columns), columns);
            var x = Math.Clamp((int)Math.Round(i.X * columns / (double)from, MidpointRounding.AwayFromZero), 0, columns - w);
            // A static block keeps its place among the others: on fewer columns nothing is held, every block flows.
            return i with { X = x, W = w, Static = false };
        }).ToList();
        return new DashboardLayout(Compact(Resolve(scaled, null)), columns);
    }

    /// <summary>The layout as JSON: <c>{"items":[{"id":"sales","x":0,"y":0,"w":6,"h":4,...}],"columns":12}</c>.</summary>
    /// <returns>The JSON text.</returns>
    public string ToJson() => JsonSerializer.Serialize(this, DashboardLayoutJson.Default.DashboardLayout);

    /// <summary>Reads a layout written by <see cref="ToJson"/>. It is not normalized: the grid does that when it shows it, or call <see cref="Normalize"/>.</summary>
    /// <param name="json">The JSON text.</param>
    /// <returns>The layout.</returns>
    /// <exception cref="JsonException">The text is not a layout.</exception>
    public static DashboardLayout FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var layout = JsonSerializer.Deserialize(json, DashboardLayoutJson.Default.DashboardLayout) ?? throw new JsonException("The JSON holds no layout.");
        return layout.Items is null ? throw new JsonException("The layout has no items.") : layout;
    }

    /// <summary>Whether this layout places the same blocks at the same cells with the same sizes and limits as <paramref name="other"/>, in any order.</summary>
    /// <param name="other">The other layout.</param>
    /// <returns><see langword="true"/> when the two are the same arrangement.</returns>
    public bool SameAs(DashboardLayout? other) =>
        other is not null && other.Columns == Columns && other.Items.Count == Items.Count && Items.All(i => other.Find(i.Id) == i);

    private static int ClampWidth(DashboardLayoutItem item, int w, int room) =>
        Math.Max(1, Math.Min(Math.Min(Math.Max(w, item.MinW), item.MaxW ?? int.MaxValue), Math.Max(1, room)));

    private static int ClampHeight(DashboardLayoutItem item, int h) => Math.Max(1, Math.Min(Math.Max(h, item.MinH), item.MaxH ?? int.MaxValue));

    // A block inside the columns and within its limits.
    private static DashboardLayoutItem Fit(DashboardLayoutItem item, int columns)
    {
        var w = ClampWidth(item, item.W, columns);
        return item with { W = w, H = ClampHeight(item, item.H), X = Math.Clamp(item.X, 0, columns - w), Y = Math.Max(0, item.Y) };
    }

    private static IEnumerable<DashboardLayoutItem> Order(IEnumerable<DashboardLayoutItem> items) => items.OrderBy(i => i.Y).ThenBy(i => i.X);

    // The block moved or resized by the user takes its new place; the static blocks hold theirs; the others make room.
    private DashboardLayout Place(DashboardLayoutItem before, DashboardLayoutItem after, int columns)
    {
        var others = Items.Where(i => i.Id != before.Id).ToList();
        if (others.Any(o => o.Static && o.Overlaps(after))) return this;
        var placed = Resolve(Items.Select(i => i.Id == before.Id ? after : i).ToList(), after, before, columns);
        return new DashboardLayout(Compact(placed), columns);
    }

    // Removes the overlaps: the static blocks and the block the user acts on keep their place, the others are taken by row then column. One that overlaps the moved
    // block takes the room it left when it fits there (a swap: one step right onto a neighbor puts the neighbor where the block was), or, for a move down, the room above
    // it; else it moves down to the first row where it overlaps nothing.
    private static List<DashboardLayoutItem> Resolve(List<DashboardLayoutItem> items, DashboardLayoutItem? acting, DashboardLayoutItem? before = null, int columns = int.MaxValue)
    {
        var fixedIds = items.Where(i => i.Static || (acting is not null && i.Id == acting.Id)).Select(i => i.Id).ToHashSet();
        var placed = items.Where(i => fixedIds.Contains(i.Id)).ToList();
        bool Free(DashboardLayoutItem candidate) =>
            candidate.X >= 0 && candidate.Y >= 0 && candidate.X + candidate.W <= columns && !placed.Any(p => p.Overlaps(candidate));
        foreach (var item in Order(items.Where(i => !fixedIds.Contains(i.Id))))
        {
            var current = item;
            if (placed.Any(p => p.Overlaps(current)))
            {
                if (acting is not null && before is not null && acting.Overlaps(current) && (acting.X != before.X || acting.Y != before.Y))
                {
                    var swapped = current with { X = current.X - (acting.X - before.X), Y = current.Y - (acting.Y - before.Y) };
                    if (Free(swapped))
                    {
                        placed.Add(swapped);
                        continue;
                    }
                    var above = current with { Y = acting.Y - current.H };
                    if (acting.Y > before.Y && Free(above))
                    {
                        placed.Add(above);
                        continue;
                    }
                }
                while (placed.Any(p => p.Overlaps(current))) current = current with { Y = current.Y + 1 };
            }
            placed.Add(current);
        }
        return items.Select(i => placed.First(p => p.Id == i.Id)).ToList();
    }

    // Vertical compaction: by row then column, each block that is not static moves up while the row above is free.
    private static List<DashboardLayoutItem> Compact(List<DashboardLayoutItem> items)
    {
        var placed = items.Where(i => i.Static).ToList();
        foreach (var item in Order(items.Where(i => !i.Static)))
        {
            var current = item;
            while (current.Y > 0)
            {
                var up = current with { Y = current.Y - 1 };
                if (placed.Any(p => p.Overlaps(up))) break;
                current = up;
            }
            while (placed.Any(p => p.Overlaps(current))) current = current with { Y = current.Y + 1 };
            placed.Add(current);
        }
        // The order of the items as given, so a layout keeps the order its owner wrote.
        return items.Select(i => placed.First(p => p.Id == i.Id)).ToList();
    }
}

/// <summary>A breakpoint of a <c>KlyDashboardGrid</c> with a <see cref="DashboardLayout"/>: from <paramref name="MinWidth"/> pixels of grid width, the layout is shown on <paramref name="Columns"/> columns.</summary>
/// <param name="MinWidth">The narrowest width of the grid, in CSS pixels, at which the breakpoint applies.</param>
/// <param name="Columns">The number of columns the layout is reflowed to (see <see cref="DashboardLayout.Reflow"/>).</param>
public sealed record DashboardGridBreakpoint(int MinWidth, int Columns);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(DashboardLayout))]
internal sealed partial class DashboardLayoutJson : JsonSerializerContext;
