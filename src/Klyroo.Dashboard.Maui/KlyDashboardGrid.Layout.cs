using System.Globalization;

namespace Klyroo.Dashboard.Maui;

// The layout the user can edit: the blocks at the cells of a DashboardLayout, dragged, resized, or stepped with buttons. Every arrangement is computed by Klyroo.Dashboard.Core.
public partial class KlyDashboardGrid
{
    /// <summary>Identifies <see cref="Layout"/>.</summary>
    public static readonly BindableProperty LayoutProperty = BindableProperty.Create(nameof(Layout), typeof(DashboardLayout), typeof(KlyDashboardGrid), null, BindingMode.TwoWay, propertyChanged: (b, _, value) => ((KlyDashboardGrid)b).OnLayoutSet((DashboardLayout?)value));
    /// <summary>Identifies <see cref="Editable"/>.</summary>
    public static readonly BindableProperty EditableProperty = BindableProperty.Create(nameof(Editable), typeof(bool), typeof(KlyDashboardGrid), false, propertyChanged: (b, _, _) => ((KlyDashboardGrid)b).OnEditableSet());
    /// <summary>Identifies <see cref="RowHeight"/>.</summary>
    public static readonly BindableProperty RowHeightProperty = BindableProperty.Create(nameof(RowHeight), typeof(double), typeof(KlyDashboardGrid), 80d, propertyChanged: (b, _, _) => ((KlyDashboardGrid)b).Place());
    /// <summary>Identifies <see cref="Breakpoints"/>.</summary>
    public static readonly BindableProperty BreakpointsProperty = BindableProperty.Create(nameof(Breakpoints), typeof(IReadOnlyList<DashboardGridBreakpoint>), typeof(KlyDashboardGrid), null, propertyChanged: (b, _, _) => ((KlyDashboardGrid)b).Place());

    // The layout the blocks take their places from: the one the app gave, or the one the user is making.
    private DashboardLayout? _source;
    private DashboardLayout? _base;
    private (DashboardLayout Base, int Columns, DashboardLayout Shown)? _shown;
    private string? _grabbed;
    private DashboardLayout? _beforeGrab;
    private Drag? _drag;
    private DashboardGridSteps? _steps;

    // A drag in progress: the block as it was when it began, and the cell or the size it was last given.
    private sealed record Drag(DashboardLayout Before, DashboardLayoutItem Start, bool Resize, (int, int) Last);

    /// <summary>
    /// Raised with the new layout when the user drops a block they moved or resized (not at every step of the move), after <see cref="Layout"/> took it. The layout has the
    /// <see cref="Columns"/> of the grid; save it with <see cref="DashboardLayout.ToJson"/>. A layout the app sets does not raise it.
    /// </summary>
    public event EventHandler<DashboardLayout>? LayoutChanged;

    /// <summary>
    /// Opt-in: where each <see cref="KlyDashboardGridItem"/> sits, by its <see cref="KlyDashboardGridItem.ItemId"/>: column, row, width and height in cells of <see cref="Columns"/>
    /// columns and rows of <see cref="RowHeight"/> units, instead of the flow of the spans. A block the layout does not name is added at the first place, by row then column, where its
    /// <see cref="KlyDashboardGridItem.W"/> and <see cref="KlyDashboardGridItem.H"/> fit, a block of the layout that is not in the grid or not visible is left out, and the layout is
    /// normalized (no overlap, no empty row above a block). The user's changes are written back to it (it binds two-way by default). A child that is not a
    /// <see cref="KlyDashboardGridItem"/>, or an item without an identifier of its own, comes under the layout. <see langword="null"/> (the default) with <see cref="Editable"/> off keeps the flow of the spans.
    /// </summary>
    public new DashboardLayout? Layout { get => (DashboardLayout?)GetValue(LayoutProperty); set => SetValue(LayoutProperty, value); }

    /// <summary>
    /// Opt-in: the user can move and resize the blocks. Each <see cref="KlyDashboardGridItem"/> gets a grip to drag it by, a corner to drag its size by, and a button that picks it up and
    /// shows buttons to move it a cell left, right, up or down, make it wider, narrower, taller or shorter, drop it or put it back, so no gesture is needed. Every step of the buttons is
    /// announced to a screen reader. The blocks in the way move aside, and every block moves up as far as it can. Editing applies to the layout at the full <see cref="Columns"/>: at a
    /// narrower breakpoint (see <see cref="Breakpoints"/>) the reflowed layout is shown without handles. Turning it off drops a picked-up block where it is. Defaults to <see langword="false"/>.
    /// </summary>
    public bool Editable { get => (bool)GetValue(EditableProperty); set => SetValue(EditableProperty, value); }

    /// <summary>The height of a row of the <see cref="Layout"/>, in device-independent units. Defaults to 80; a block of 4 rows is then 4 rows and 3 gaps high. A block higher than its cells scrolls.</summary>
    public double RowHeight { get => (double)GetValue(RowHeightProperty); set => SetValue(RowHeightProperty, value); }

    /// <summary>
    /// The breakpoints of the <see cref="Layout"/>: from each <c>MinWidth</c> of the grid (not of the page), the layout is reflowed to that many columns (see <see cref="DashboardLayout.Reflow"/>).
    /// <see langword="null"/> (the default) shows one column below 640 units and <see cref="Columns"/> above. An empty list always shows the full <see cref="Columns"/>, which also lets the user edit on a phone.
    /// </summary>
    public IReadOnlyList<DashboardGridBreakpoint>? Breakpoints { get => (IReadOnlyList<DashboardGridBreakpoint>?)GetValue(BreakpointsProperty); set => SetValue(BreakpointsProperty, value); }

    /// <summary>Whether the blocks are placed by a layout rather than by the flow of their spans.</summary>
    internal bool IsLayout => Layout is not null || Editable;

    /// <summary>The columns the layout is shown on: those of the breakpoint the width of the grid falls in, else <see cref="EffectiveColumns"/>.</summary>
    internal int ShownColumns => InnerWidth is > 0 and var width ? DashboardGridLayout.ColumnsFor(width, Breakpoints, EffectiveColumns) : EffectiveColumns;

    /// <summary>Whether the user can move and resize the blocks now: <see cref="Editable"/>, at the full columns.</summary>
    internal bool CanEdit => Editable && ShownColumns >= EffectiveColumns;

    /// <summary>The layout at the full columns: the given or edited one, with the visible items and their limits, normalized.</summary>
    internal DashboardLayout BaseLayout
    {
        get
        {
            if (_base is null || _base.Columns != EffectiveColumns) _base = DashboardGridLayout.Compose(_source, LayoutItems().Select(i => i.ToLayoutItem()).ToList(), EffectiveColumns);
            return _base;
        }
    }

    /// <summary>The layout as shown: <see cref="BaseLayout"/>, reflowed to the columns of the breakpoint.</summary>
    internal DashboardLayout ShownLayout
    {
        get
        {
            var layout = BaseLayout;
            var columns = ShownColumns;
            if (_shown is { } cached && ReferenceEquals(cached.Base, layout) && cached.Columns == columns) return cached.Shown;
            var shown = layout.Reflow(columns);
            _shown = (layout, columns, shown);
            return shown;
        }
    }

    /// <summary>The identifier of the block that is picked up, or <see langword="null"/>.</summary>
    internal string? Grabbed => _grabbed;

    /// <summary>The buttons of the picked-up block, for the tests. <see langword="null"/> until a grid is editable.</summary>
    internal DashboardGridSteps? Steps => _steps;

    /// <summary>The last message given to the screen reader, for the tests.</summary>
    internal string? Announcement { get; private set; }

    private static DashboardTexts Texts => KlyDashboardTexts.Resolve();

    private double EffectiveRowHeight => Math.Max(1, RowHeight);

    // The width the columns share: the grid without its frame.
    private double InnerWidth => Width - Padding.HorizontalThickness - 2 * StrokeThickness;

    // The columns count from the right in a right-to-left page, where the platform mirrors the grid: a drag and the left and right buttons go the other way along them.
    private bool Rtl => ((IVisualElementController)this).EffectiveFlowDirection.HasFlag(EffectiveFlowDirection.RightToLeft);

    private IEnumerable<KlyDashboardGridItem> LayoutItems() =>
        _grid.Children.OfType<KlyDashboardGridItem>().Where(i => i.IsVisible && !string.IsNullOrWhiteSpace(i.ItemId)).DistinctBy(i => i.ItemId);

    private KlyDashboardGridItem? Item(string id) => LayoutItems().FirstOrDefault(i => i.ItemId == id);

    /// <summary>An item changed its identifier, its limits or its size: the layout is composed again.</summary>
    internal void ItemChanged(KlyDashboardGridItem item, string? previousId = null)
    {
        if (previousId is not null && _grabbed == previousId) EndGrab();
        InvalidateLayout();
        Place();
    }

    private void InvalidateLayout()
    {
        _base = null;
        _shown = null;
    }

    // A block that leaves the grid while it is picked up is no longer moved.
    private void Forget(KlyDashboardGridItem item)
    {
        if (_grabbed is not null && _grabbed == item.ItemId) EndGrab();
    }

    private void OnLayoutSet(DashboardLayout? layout)
    {
        // The layout the grid writes back after a drop is the one it already shows; another one replaces what the user did.
        var same = layout is not null && _base is not null && layout.SameAs(_base);
        _source = layout;
        if (!same)
        {
            EndGrab();
            InvalidateLayout();
        }
        Place();
    }

    private void OnEditableSet()
    {
        if (!Editable && _grabbed is not null) Drop();
        Place();
    }

    private void PlaceLayout()
    {
        // The grid became too narrow to edit in the middle of a move: the block goes back.
        if (_grabbed is not null && Editable && !CanEdit)
        {
            Cancel();
            return;
        }

        var layout = ShownLayout;
        var editable = CanEdit;
        var placed = new HashSet<View>();
        SyncColumns(layout.Columns);
        foreach (var item in LayoutItems())
        {
            if (layout.Find(item.ItemId!) is not { } cell) continue;
            placed.Add(item);
            Microsoft.Maui.Controls.Grid.SetRow(item, cell.Y);
            Microsoft.Maui.Controls.Grid.SetColumn(item, cell.X);
            Microsoft.Maui.Controls.Grid.SetRowSpan(item, cell.H);
            Microsoft.Maui.Controls.Grid.SetColumnSpan(item, cell.W);
            item.ShowInLayout(editable && !item.Static, _grabbed == item.ItemId, _grabbed == item.ItemId && _drag is null, Rtl);
        }

        var others = _grid.Children.OfType<View>().Where(v => !placed.Contains(v)).ToList();
        foreach (var item in others.OfType<KlyDashboardGridItem>()) item.ShowInFlow();
        SyncRows(Flow(others, layout.Rows, layout.Columns, layout.Columns == 1), layout.Rows);
        PlaceSteps(layout);
    }

    // The buttons of the picked-up block lie over the grid, at the top of the block and on its side of the grid, so a small block does not cut them.
    private void PlaceSteps(DashboardLayout layout)
    {
        if (_steps is null)
        {
            // Only an editable grid has the layer of the buttons: the others keep their tree of views.
            if (!CanEdit) return;
            _steps = new DashboardGridSteps(this);
            Content = null;
            Content = new Grid { Children = { _grid, _steps } };
        }
        if (_grabbed is null || _drag is not null || layout.Find(_grabbed) is not { } cell)
        {
            _steps.Hide();
            return;
        }
        var (column, row) = Pitch;
        var atStart = 2 * cell.X + cell.W <= layout.Columns;
        _steps.HorizontalOptions = atStart ? LayoutOptions.Start : LayoutOptions.End;
        _steps.Margin = new Thickness(atStart ? cell.X * column : 0, cell.Y * row, atStart ? 0 : (layout.Columns - cell.X - cell.W) * column, 0);
        _steps.Show(Texts);
    }

    // The width of a column and the height of a row, each with its gap.
    private (double Column, double Row) Pitch => (Math.Max(0, (InnerWidth + _grid.ColumnSpacing) / EffectiveColumns), EffectiveRowHeight + _grid.RowSpacing);

    /// <summary>The number of cells a distance crosses, to the nearest: the block follows the finger once it is past half a cell.</summary>
    internal static int Cells(double distance, double pitch) => pitch > 0 && double.IsFinite(distance) ? (int)Math.Round(distance / pitch, MidpointRounding.AwayFromZero) : 0;

    // Picking up and dropping

    /// <summary>Picks a block up, or drops it when it is the one picked up: the button of the block.</summary>
    internal void Toggle(KlyDashboardGridItem item)
    {
        if (_grabbed == item.ItemId)
        {
            Drop();
            return;
        }
        if (!Grab(item)) return;
        Place();
        Say(Texts.BlockGrabbed(item.Name));
        _steps?.FocusFirst();
    }

    private bool Grab(KlyDashboardGridItem item)
    {
        if (item.ItemId is not { } id || !CanEdit || BaseLayout.Find(id) is not { Static: false }) return false;
        if (_grabbed == id) return true;
        if (_grabbed is not null) Drop();
        // The owner may have answered the drop with another state.
        if (!CanEdit || BaseLayout.Find(id) is not { Static: false }) return false;
        _grabbed = id;
        _beforeGrab = BaseLayout;
        return true;
    }

    /// <summary>Drops the block where it is, and raises <see cref="LayoutChanged"/> when the layout differs from the one before it was picked up.</summary>
    internal void Drop()
    {
        if (_grabbed is not { } id) return;
        var before = _beforeGrab;
        var layout = BaseLayout;
        var item = Item(id);
        EndGrab();
        Place();
        if (item is not null && layout.Find(id) is { } placed) Say(Texts.BlockDropped(item.Name, Number(placed.X + 1), Number(placed.Y + 1)));
        if (layout.SameAs(before)) return;
        Layout = layout;
        LayoutChanged?.Invoke(this, layout);
    }

    /// <summary>Puts the block back where it was picked up.</summary>
    internal void Cancel()
    {
        if (_grabbed is not { } id) return;
        var item = Item(id);
        _source = _beforeGrab ?? _source;
        InvalidateLayout();
        EndGrab();
        Place();
        if (item is not null) Say(Texts.BlockMoveCanceled(item.Name));
    }

    /// <summary>Ends the move from the buttons and gives the focus back to the button of the block.</summary>
    internal void EndSteps(bool cancel)
    {
        var item = _grabbed is { } id ? Item(id) : null;
        if (cancel) Cancel();
        else Drop();
        item?.FocusButton();
    }

    private void EndGrab()
    {
        _grabbed = null;
        _beforeGrab = null;
        _drag = null;
    }

    // Moving and resizing

    /// <summary>Moves the picked-up block one cell, as the buttons do: <paramref name="right"/> and <paramref name="down"/> are the directions on the screen.</summary>
    internal void MoveStep(int right, int down)
    {
        if (_grabbed is not { } id || Item(id) is not { } item) return;
        Apply(DashboardGridLayout.Step(BaseLayout, id, Rtl ? -right : right, down));
        if (BaseLayout.Find(id) is { } moved) Say(Texts.BlockMoved(item.Name, Number(moved.X + 1), Number(moved.Y + 1)));
    }

    /// <summary>Resizes the picked-up block by columns and rows.</summary>
    internal void ResizeStep(int columns, int rows)
    {
        if (_grabbed is not { } id || Item(id) is not { } item || BaseLayout.Find(id) is not { } current) return;
        Apply(BaseLayout.Resize(id, current.W + columns, current.H + rows));
        if (BaseLayout.Find(id) is { } resized) Say(Texts.BlockResized(item.Name, Number(resized.W), Number(resized.H)));
    }

    /// <summary>A pan of the grip (a move) or of the corner (a resize) of a block, with the distance from where it began.</summary>
    internal void Pan(KlyDashboardGridItem item, bool resize, GestureStatus status, double totalX, double totalY)
    {
        switch (status)
        {
            case GestureStatus.Started:
                if (!Grab(item) || BaseLayout.Find(_grabbed!) is not { } start) return;
                _drag = new Drag(BaseLayout, start, resize, resize ? (start.W, start.H) : (start.X, start.Y));
                Place();
                break;
            case GestureStatus.Running when _drag is { } drag && _grabbed == item.ItemId:
                var (column, row) = Pitch;
                var across = Cells(Rtl ? -totalX : totalX, column);
                var down = Cells(totalY, row);
                var target = drag.Resize ? (drag.Start.W + across, drag.Start.H + down) : (drag.Start.X + across, drag.Start.Y + down);
                if (target == drag.Last) return;
                _drag = drag with { Last = target };
                // From the layout before the drag, so the result depends on where the block is, not on the cells it crossed.
                Apply(drag.Resize
                    ? BaseLayout.DragSizeTo(drag.Before, drag.Start.Id, target.Item1, target.Item2)
                    : BaseLayout.DragTo(drag.Before, drag.Start.Id, target.Item1, target.Item2));
                break;
            // A drag that the grid ended itself (a new layout, a narrower grid) has nothing left to drop.
            case GestureStatus.Completed when _drag is not null && _grabbed == item.ItemId:
                Drop();
                break;
            case GestureStatus.Canceled when _drag is not null && _grabbed == item.ItemId:
                Cancel();
                break;
        }
    }

    private void Apply(DashboardLayout layout)
    {
        if (ReferenceEquals(layout, _base)) return;
        _source = layout;
        _base = layout;
        _shown = null;
        Place();
    }

    private void Say(string message)
    {
        Announcement = message;
        DashboardParts.Announce(message);
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
