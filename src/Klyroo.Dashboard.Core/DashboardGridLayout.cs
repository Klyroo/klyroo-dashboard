namespace Klyroo.Dashboard;

/// <summary>What the Blazor and the native <c>KlyDashboardGrid</c> compute the same way over a <see cref="DashboardLayout"/>: the layout of the blocks on the page, the columns of a width, and one step of a block.</summary>
internal static class DashboardGridLayout
{
    /// <summary>
    /// The layout of the blocks of a grid: each one at its place in <paramref name="source"/> when it has one, else at the first place, by row then column, where its size fits.
    /// The limits are those of the block, and the result is normalized.
    /// </summary>
    /// <param name="source">The layout given by the app or left by the user, or <see langword="null"/>.</param>
    /// <param name="blocks">The blocks of the grid, each with a different identifier: their size when the source does not name them, and their limits. Their column and row are not read.</param>
    /// <param name="columns">The columns of the grid, at least 1.</param>
    public static DashboardLayout Compose(DashboardLayout? source, IReadOnlyList<DashboardLayoutItem> blocks, int columns)
    {
        static DashboardLayoutItem Limits(DashboardLayoutItem block, DashboardLayoutItem entry) =>
            entry with { MinW = Math.Max(1, block.MinW), MinH = Math.Max(1, block.MinH), MaxW = block.MaxW, MaxH = block.MaxH, Static = block.Static };
        var placed = blocks.Select(b => source?.Find(b.Id) is { } known ? Limits(b, known) : null).ToList();
        var taken = placed.OfType<DashboardLayoutItem>().ToList();
        for (var n = 0; n < blocks.Count; n++)
        {
            if (placed[n] is not null) continue;
            var block = blocks[n];
            var w = Math.Clamp(block.W, 1, columns);
            var h = Math.Max(1, block.H);
            DashboardLayoutItem? spot = null;
            for (var y = 0; spot is null; y++)
            {
                for (var x = 0; x + w <= columns && spot is null; x++)
                {
                    var candidate = new DashboardLayoutItem(block.Id, x, y, w, h);
                    if (!taken.Any(t => t.Overlaps(candidate))) spot = candidate;
                }
            }
            placed[n] = Limits(block, spot);
            taken.Add(placed[n]!);
        }
        return new DashboardLayout(placed.OfType<DashboardLayoutItem>().ToList(), columns).Normalize();
    }

    /// <summary>The columns a grid of <paramref name="columns"/> columns shows its layout on at a width: those of the widest breakpoint it reaches, one below 640 without breakpoints.</summary>
    /// <param name="width">The width of the grid.</param>
    /// <param name="breakpoints">The breakpoints of the grid, or <see langword="null"/> for the default ones.</param>
    /// <param name="columns">The columns of the grid, at least 1.</param>
    public static int ColumnsFor(double width, IReadOnlyList<DashboardGridBreakpoint>? breakpoints, int columns)
    {
        breakpoints ??= [new DashboardGridBreakpoint(0, 1), new DashboardGridBreakpoint(640, columns)];
        var match = breakpoints.Where(b => b.MinWidth <= width).OrderByDescending(b => b.MinWidth).FirstOrDefault();
        return Math.Clamp(match?.Columns ?? columns, 1, columns);
    }

    /// <summary>The layout with a block moved by a number of columns and rows, as an arrow key or a button does.</summary>
    /// <param name="layout">The layout.</param>
    /// <param name="id">The identifier of the block.</param>
    /// <param name="columns">The columns to move by, negative toward the start.</param>
    /// <param name="rows">The rows to move by, negative toward the top.</param>
    public static DashboardLayout Step(DashboardLayout layout, string id, int columns, int rows)
    {
        if (layout.Find(id) is not { } current) return layout;
        var moved = layout.Move(id, current.X + columns, current.Y + rows);
        // Every block floats up, so a block stepped one row down onto the block below floats back where it was: the step goes on until the block
        // passes it (a drag gets there as the pointer goes further).
        for (var dy = rows + Math.Sign(rows); rows != 0 && moved.Find(id)?.Y == current.Y && current.Y + dy >= 0 && current.Y + dy <= layout.Rows; dy += Math.Sign(rows))
        {
            moved = layout.Move(id, current.X + columns, current.Y + dy);
        }
        return moved;
    }
}
