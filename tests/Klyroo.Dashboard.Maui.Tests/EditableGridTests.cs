using System.Globalization;
using static Klyroo.Dashboard.Maui.Tests.TestHelpers;

namespace Klyroo.Dashboard.Maui.Tests;

// The layout the user edits: the blocks at their cells, the drag of the grip and of the corner, the buttons, the limits, the breakpoints and the announcements.
public class EditableGridTests
{
    // 12 columns of 84 units with 16 between them, and rows of 80 with 16 between them: a cell every 100 across and 96 down.
    private const double Wide = 1184;
    private const double Column = 100;
    private const double Row = 96;

    private static KlyDashboardGridItem Item(string? id, int w = 6, int h = 2) => new() { ItemId = id, Label = id is null ? null : char.ToUpperInvariant(id[0]) + id[1..], W = w, H = h, Body = new KlyDashboardCard { Title = id } };

    private static KlyDashboardGrid NewGrid(params KlyDashboardGridItem[] items)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en");
        var grid = new KlyDashboardGrid { Editable = true };
        foreach (var item in items) grid.Children.Add(item);
        Resize(grid, Wide);
        return grid;
    }

    private static void Resize(KlyDashboardGrid grid, double width)
    {
        ((IView)grid).Arrange(new Rect(0, 0, width, 800));
        grid.Place();
    }

    private static List<DashboardLayout> Listen(KlyDashboardGrid grid)
    {
        var changes = new List<DashboardLayout>();
        grid.LayoutChanged += (_, layout) => changes.Add(layout);
        return changes;
    }

    private static (int X, int Y, int W, int H) At(View view) => (Grid.GetColumn(view), Grid.GetRow(view), Grid.GetColumnSpan(view), Grid.GetRowSpan(view));

    private static void Drag(DashboardGridGrip? grip, double x, double y, GestureStatus end = GestureStatus.Completed)
    {
        grip!.SendPan(GestureStatus.Started);
        grip.SendPan(GestureStatus.Running, x / 2, y / 2);
        grip.SendPan(GestureStatus.Running, x, y);
        grip.SendPan(end);
    }

    private static void Press(KlyButton button) => button.SendClicked();

    // --- the layout ------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Without_a_layout_an_item_flows_with_the_span_of_its_block()
    {
        var a = new KlyDashboardGridItem { ItemId = "a", Body = new KlyDashboardCard { Span = 8 } };
        var b = new KlyDashboardGridItem { ItemId = "b", Body = new KlyDashboardCard { Span = 4 } };
        var grid = new KlyDashboardGrid { Children = { a, b } };

        Assert.False(grid.IsLayout);
        Assert.Equal((0, 0, 8, 1), At(a));
        Assert.Equal((8, 0, 4, 1), At(b));
        Assert.Equal(GridLength.Auto, Assert.Single(grid.Inner.RowDefinitions).Height);
        Assert.Empty(All<ScrollView>(a));
        Assert.Same(grid.Inner, grid.Content);

        // A block that hides itself leaves no gap, as a block without an item.
        a.Body!.IsVisible = false;
        Assert.Equal((0, 0, 4, 1), At(b));
    }

    [Fact]
    public void A_layout_places_the_items_at_their_cells_in_rows_of_a_fixed_height()
    {
        var a = Item("a");
        var b = Item("b");
        var grid = new KlyDashboardGrid { Layout = new DashboardLayout([new("a", 4, 0, 8, 3), new("b", 0, 0, 4, 2)]), RowHeight = 60, Children = { a, b } };

        Assert.Equal((4, 0, 8, 3), At(a));
        Assert.Equal((0, 0, 4, 2), At(b));
        Assert.Equal([60d, 60d, 60d], grid.Inner.RowDefinitions.Select(r => r.Height.Value));
        Assert.All(grid.Inner.RowDefinitions, r => Assert.True(r.Height.IsAbsolute));
        // Not editable: no handles, and no layer for the buttons.
        Assert.Null(a.Grip);
        Assert.Null(grid.Steps);
        Assert.Same(grid.Inner, grid.Content);
    }

    [Fact]
    public void An_item_the_layout_does_not_name_takes_the_first_free_place_and_one_that_is_gone_is_left_out()
    {
        var a = Item("a", 6);
        var fresh = Item("fresh", 5, 1);
        var grid = new KlyDashboardGrid { Layout = new DashboardLayout([new("a", 0, 0, 6, 2), new("gone", 6, 0, 6, 9)]), Children = { a, fresh } };

        Assert.Equal((6, 0, 5, 1), At(fresh));
        Assert.Equal(2, grid.Inner.RowDefinitions.Count);
        Assert.Null(grid.BaseLayout.Find("gone"));
    }

    [Fact]
    public void Children_without_an_identifier_of_their_own_come_under_the_layout()
    {
        var a = Item("a");
        var unnamed = Item(null);
        var twin = Item("a");
        var plain = new KlyDashboardCard { Span = 6 };
        var grid = NewGrid(a, unnamed, twin);
        grid.Children.Add(plain);

        Assert.Equal((0, 0, 6, 2), At(a));
        Assert.Equal(2, Grid.GetRow(unnamed));
        Assert.Equal(3, Grid.GetRow(twin));
        Assert.Equal(4, Grid.GetRow(plain));
        Assert.Equal(GridLength.Auto, grid.Inner.RowDefinitions[4].Height);
        Assert.False(unnamed.ToolsShown);
        Assert.False(twin.ToolsShown);
    }

    [Fact]
    public void A_card_in_an_item_sees_the_grid_and_goes_back_to_the_flow_when_the_layout_is_removed()
    {
        var a = Item("a");
        var card = (KlyDashboardCard)a.Body!;
        var grid = new KlyDashboardGrid { Freshness = true, Layout = new DashboardLayout([new("a", 3, 0, 6, 2)]), Children = { a } };
        Assert.Same(grid, card.ParentGrid);
        Assert.True(card.EffectiveFreshness);
        Assert.Same(card, Assert.Single(All<ScrollView>(a)).Content);

        grid.Layout = null;
        Assert.Equal((0, 0, 12, 1), At(a));
        Assert.Empty(All<ScrollView>(a));
        Assert.Contains(card, All<KlyDashboardCard>(a));
    }

    [Fact]
    public void The_page_finds_the_blocks_inside_the_items()
    {
        var page = new KlyDashboardPage { Body = NewGrid(Item("a"), Item("b")) };

        Assert.Equal(2, page.CardsCount());
    }

    // --- dragging --------------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void Dragging_the_grip_moves_the_block_by_whole_cells_and_reports_the_layout_once_on_the_drop()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a, Item("b", 4));
        var changes = Listen(grid);

        a.Grip!.SendPan(GestureStatus.Started);
        Assert.Equal("a", grid.Grabbed);
        Assert.True(a.Lifted);
        // Less than half a cell: nothing moves yet.
        a.Grip.SendPan(GestureStatus.Running, Column * 0.4, 0);
        Assert.Equal((0, 0, 4, 2), At(a));
        a.Grip.SendPan(GestureStatus.Running, Column * 7.6, 0);
        Assert.Equal((8, 0, 4, 2), At(a));
        Assert.Empty(changes);
        Assert.Null(grid.Layout);
        // The drag needs no buttons, and the grip stays under the finger.
        Assert.False(grid.Steps!.IsVisible);
        Assert.True(a.ToolsShown);

        a.Grip.SendPan(GestureStatus.Completed);
        Assert.Equal(8, Assert.Single(changes).Find("a")!.X);
        Assert.Same(changes[0], grid.Layout);
        Assert.Null(grid.Grabbed);
        Assert.False(a.Lifted);
        Assert.Equal("A dropped at column 9, row 1.", grid.Announcement);
    }

    // Android cancels a touch when its view leaves the tree, and MAUI applies a new ZIndex, or a new place among the children, by removing the view and adding it back.
    [Fact]
    public void A_drag_keeps_the_block_where_it_is_in_the_tree_of_views()
    {
        var a = Item("a");
        var b = Item("b");
        var c = Item("c", 12);
        var grid = NewGrid(a, b, c);
        var changes = Listen(grid);
        var order = grid.Children.ToArray();
        var moved = new List<string?>();
        a.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(View.ZIndex) or nameof(View.Parent)) moved.Add(e.PropertyName); };
        c.PropertyChanged += (_, e) => { if (e.PropertyName is nameof(View.ZIndex) or nameof(View.Parent)) moved.Add(e.PropertyName); };

        Drag(a.Grip, 6 * Column, 0);
        Drag(c.Grip, 0, -2 * Row);

        Assert.Equal(2, changes.Count);
        Assert.Equal((0, 0, 12, 2), At(c));
        Assert.Empty(moved);
        Assert.Equal(order, grid.Children);
    }

    [Fact]
    public void A_block_dragged_onto_another_takes_its_place_whatever_cells_it_crossed()
    {
        var a = Item("a");
        var b = Item("b");
        var grid = NewGrid(a, b);
        var before = grid.BaseLayout;

        Drag(a.Grip, 6 * Column, 0);

        Assert.Equal((6, 0, 6, 2), At(a));
        // Halfway, the block covered the other one, which moved down; at the end the two have swapped.
        Assert.Equal((0, 0, 6, 2), At(b));
        Assert.True(grid.Layout!.SameAs(before.Move("a", 6, 0)));
    }

    [Fact]
    public void Dragging_the_corner_resizes_within_the_limits_of_the_item()
    {
        var a = Item("a", 4);
        (a.MinW, a.MaxW, a.MinH, a.MaxH) = (3, 6, 2, 4);
        var grid = NewGrid(a);
        var changes = Listen(grid);

        Drag(a.Corner, 1 * Column, 1 * Row);
        Assert.Equal((0, 0, 5, 3), At(a));
        Drag(a.Corner, 9 * Column, 9 * Row);
        Assert.Equal((0, 0, 6, 4), At(a));
        Drag(a.Corner, -9 * Column, -9 * Row);
        Assert.Equal((0, 0, 3, 2), At(a));
        Assert.Equal(3, changes.Count);
        Assert.Equal(3, changes[^1].Find("a")!.MinW);
    }

    [Fact]
    public void A_canceled_drag_puts_the_block_back_and_reports_nothing()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);
        var changes = Listen(grid);

        Drag(a.Grip, 3 * Column, 0, GestureStatus.Canceled);

        Assert.Equal((0, 0, 4, 2), At(a));
        Assert.Empty(changes);
        Assert.Equal("Move of A canceled.", grid.Announcement);
    }

    [Fact]
    public void A_drag_that_comes_back_to_its_place_reports_nothing()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);
        var changes = Listen(grid);

        a.Grip!.SendPan(GestureStatus.Started);
        a.Grip.SendPan(GestureStatus.Running, 3 * Column, 0);
        a.Grip.SendPan(GestureStatus.Running, 0, 0);
        a.Grip.SendPan(GestureStatus.Completed);

        Assert.Empty(changes);
        Assert.Null(grid.Layout);
    }

    [Fact]
    public void A_drag_without_a_start_begins_with_its_first_step()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);

        a.Grip!.SendPan(GestureStatus.Running, 2 * Column, 0);
        a.Grip.SendPan(GestureStatus.Completed);

        Assert.Equal(2, grid.Layout!.Find("a")!.X);
    }

    [Fact]
    public void In_a_right_to_left_grid_a_drag_to_the_left_goes_to_the_later_columns()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);
        grid.FlowDirection = FlowDirection.RightToLeft;

        Drag(a.Grip, -2 * Column, 0);
        Assert.Equal(2, grid.Layout!.Find("a")!.X);

        a.MoveButton!.SendTap();
        Press(grid.Steps!.MoveLeft);
        Assert.Equal(3, Grid.GetColumn(a));
        Press(grid.Steps.MoveRight);
        Assert.Equal(2, Grid.GetColumn(a));
    }

    [Theory]
    [InlineData(49, 100, 0)]
    [InlineData(51, 100, 1)]
    [InlineData(-149, 100, -1)]
    [InlineData(-151, 100, -2)]
    [InlineData(500, 0, 0)]
    [InlineData(double.NaN, 100, 0)]
    public void A_distance_is_rounded_to_the_nearest_cell(double distance, double pitch, int cells) =>
        Assert.Equal(cells, KlyDashboardGrid.Cells(distance, pitch));

    // --- the buttons -----------------------------------------------------------------------------------------------------------------------

    [Fact]
    public void The_button_of_a_block_has_a_name_and_picks_it_up_to_show_the_steps()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);

        Assert.Equal("Move A", a.MoveButton!.Description);
        Assert.Equal("Shows the buttons that move and resize the block.", a.MoveButton.Hint);
        Assert.False(AutomationProperties.GetIsInAccessibleTree(a.Grip!));
        Assert.False(grid.Steps!.IsVisible);

        a.MoveButton.SendTap();

        Assert.True(grid.Steps.IsVisible);
        Assert.True(a.Lifted);
        Assert.False(a.ToolsShown);
        Assert.Equal("A picked up.", grid.Announcement);
        Assert.Equal(["Move left", "Move right", "Move up", "Move down", "Narrower", "Wider", "Shorter", "Taller", "Done", "Cancel"],
            All<KlyButton>(grid.Steps).Select(SemanticProperties.GetDescription));
    }

    [Fact]
    public void Each_step_moves_or_resizes_by_one_cell_and_is_announced()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a, Item("b", 12, 1));
        var changes = Listen(grid);
        a.MoveButton!.SendTap();
        var steps = grid.Steps!;

        Press(steps.MoveRight);
        Assert.Equal((1, 0, 4, 2), At(a));
        Assert.Equal("A moved to column 2, row 1.", grid.Announcement);
        Press(steps.MoveLeft);
        Assert.Equal((0, 0, 4, 2), At(a));
        // A single row down would float back up: the step goes past the block below, and the step up comes back.
        Press(steps.MoveDown);
        Assert.Equal((0, 1, 4, 2), At(a));
        Assert.Equal("A moved to column 1, row 2.", grid.Announcement);
        Press(steps.MoveUp);
        Assert.Equal((0, 0, 4, 2), At(a));
        Press(steps.Wider);
        Press(steps.Taller);
        Assert.Equal((0, 0, 5, 3), At(a));
        Assert.StartsWith("A resized to 5 ", grid.Announcement, StringComparison.Ordinal);
        Press(steps.Narrower);
        Press(steps.Shorter);
        Press(steps.Shorter);
        Assert.Equal((0, 0, 4, 1), At(a));
        Assert.Empty(changes);

        Press(steps.Done);
        Assert.Equal(1, Assert.Single(changes).Find("a")!.H);
        Assert.False(steps.IsVisible);
        Assert.True(a.ToolsShown);
        Assert.Equal("A dropped at column 1, row 1.", grid.Announcement);
    }

    [Fact]
    public void Cancel_puts_the_block_back()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);
        var changes = Listen(grid);

        a.MoveButton!.SendTap();
        Press(grid.Steps!.MoveRight);
        Press(grid.Steps.Wider);
        Press(grid.Steps.Cancel);

        Assert.Equal((0, 0, 4, 2), At(a));
        Assert.Empty(changes);
        Assert.False(grid.Steps.IsVisible);
        Assert.Equal("Move of A canceled.", grid.Announcement);
    }

    [Fact]
    public void Picking_up_another_block_drops_the_first()
    {
        var a = Item("a", 4);
        var b = Item("b", 4);
        var grid = NewGrid(a, b);
        var changes = Listen(grid);

        a.MoveButton!.SendTap();
        Press(grid.Steps!.Taller);
        b.MoveButton!.SendTap();

        Assert.Equal(3, Assert.Single(changes).Find("a")!.H);
        Assert.Equal("b", grid.Grabbed);
        Assert.False(a.Lifted);
        Assert.True(b.Lifted);
    }

    [Fact]
    public void The_steps_sit_at_the_block_on_its_side_of_the_grid()
    {
        var a = Item("a", 4);
        var b = Item("b", 4);
        var grid = NewGrid(a, b);
        grid.Layout = new DashboardLayout([new("a", 0, 0, 4, 2), new("b", 7, 0, 4, 2)]);

        a.MoveButton!.SendTap();
        Assert.Equal(LayoutOptions.Start, grid.Steps!.HorizontalOptions);
        Assert.Equal(new Thickness(0), grid.Steps.Margin);
        Press(grid.Steps.Done);

        b.MoveButton!.SendTap();
        Assert.Equal(LayoutOptions.End, grid.Steps.HorizontalOptions);
        Assert.Equal(Column, grid.Steps.Margin.Right, 3);
    }

    // --- limits, breakpoints and changes from the app -----------------------------------------------------------------------------------------

    [Fact]
    public void A_static_block_has_no_handles_and_is_not_moved_by_another()
    {
        var a = Item("a", 4);
        var fixedItem = Item("fixed", 4);
        fixedItem.Static = true;
        var grid = NewGrid(a, fixedItem);
        var changes = Listen(grid);

        Assert.False(fixedItem.ToolsShown);
        Assert.Null(fixedItem.Grip);
        grid.Toggle(fixedItem);
        Assert.Null(grid.Grabbed);

        Drag(a.Grip, 4 * Column, 0);
        Assert.Equal((4, 0, 4, 2), At(fixedItem));
        // The place is taken: the drag stops before it.
        Assert.True(Grid.GetColumn(a) + Grid.GetColumnSpan(a) <= 4 || Grid.GetRow(a) >= 2);
        Assert.All(changes, c => Assert.Equal(4, c.Find("fixed")!.X));

        // It becomes static while the grid is shown: its handles go.
        a.Static = true;
        Assert.False(a.ToolsShown);
        Assert.False(a.Corner!.IsVisible);
    }

    [Fact]
    public void Below_640_units_of_grid_the_layout_is_one_column_without_handles_and_an_open_move_is_canceled()
    {
        var a = Item("a", 6);
        var b = Item("b", 6);
        var grid = NewGrid(a, b);
        var changes = Listen(grid);
        a.MoveButton!.SendTap();
        Press(grid.Steps!.Taller);

        Resize(grid, 400);

        Assert.Single(grid.Inner.ColumnDefinitions);
        Assert.Equal((0, 0, 1, 2), At(a));
        Assert.Equal((0, 2, 1, 2), At(b));
        Assert.False(a.ToolsShown);
        Assert.False(grid.Steps.IsVisible);
        Assert.Null(grid.Grabbed);
        Assert.Empty(changes);
        a.Grip!.SendPan(GestureStatus.Started);
        Assert.Null(grid.Grabbed);

        Resize(grid, Wide);
        Assert.Equal((6, 0, 6, 2), At(b));
        Assert.True(a.ToolsShown);
    }

    [Fact]
    public void The_breakpoints_reflow_the_layout_and_an_empty_list_keeps_a_phone_editable()
    {
        var a = Item("a", 6);
        var b = Item("b", 6);
        var grid = NewGrid(a, b);
        grid.Breakpoints = [new(0, 2), new(1000, 12)];
        Resize(grid, 500);

        Assert.Equal((1, 0, 1, 2), At(b));
        Assert.True(grid.ShownLayout.SameAs(grid.BaseLayout.Reflow(2)));
        Assert.False(grid.CanEdit);

        grid.Breakpoints = [];
        Assert.Equal((6, 0, 6, 2), At(b));
        Assert.True(a.ToolsShown);
    }

    [Fact]
    public void A_layout_set_by_the_app_replaces_the_one_of_the_user_without_an_event()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);
        var changes = Listen(grid);
        a.Grip!.SendPan(GestureStatus.Started);
        a.Grip.SendPan(GestureStatus.Running, 2 * Column, 0);

        grid.Layout = new DashboardLayout([new("a", 5, 0, 3, 1)]);

        Assert.Equal((5, 0, 3, 1), At(a));
        Assert.Null(grid.Grabbed);
        // The rest of the gesture has nothing to move.
        a.Grip.SendPan(GestureStatus.Running, 3 * Column, 0);
        a.Grip.SendPan(GestureStatus.Completed);
        Assert.Equal((5, 0, 3, 1), At(a));
        Assert.Empty(changes);
    }

    [Fact]
    public void Turning_editing_off_keeps_and_reports_the_move()
    {
        var a = Item("a", 4);
        var grid = NewGrid(a);
        var changes = Listen(grid);
        a.MoveButton!.SendTap();
        Press(grid.Steps!.MoveRight);

        grid.Editable = false;

        Assert.Equal(1, Assert.Single(changes).Find("a")!.X);
        Assert.Equal((1, 0, 4, 2), At(a));
        Assert.False(a.ToolsShown);
        Assert.False(grid.Steps.IsVisible);
    }

    [Fact]
    public void Removing_or_hiding_the_picked_up_block_ends_its_move()
    {
        var a = Item("a", 4);
        var b = Item("b", 4);
        var grid = NewGrid(a, b);

        a.MoveButton!.SendTap();
        grid.Children.Remove(a);
        Assert.Null(grid.Grabbed);
        Assert.False(grid.Steps!.IsVisible);
        Assert.Equal((0, 0, 4, 2), At(b));

        b.MoveButton!.SendTap();
        b.IsVisible = false;
        Assert.Null(grid.Grabbed);
        Assert.False(grid.IsVisible);
    }

    [Fact]
    public void The_layout_binds_two_way_and_survives_its_json()
    {
        var model = new Model();
        var a = Item("a", 4);
        var grid = NewGrid(a);
        grid.SetBinding(KlyDashboardGrid.LayoutProperty, new Binding(nameof(Model.Layout), source: model));

        Drag(a.Grip, 2 * Column, 0);
        Assert.Equal(2, model.Layout!.Find("a")!.X);

        var again = Item("a", 4);
        var restored = new KlyDashboardGrid { Layout = DashboardLayout.FromJson(model.Layout.ToJson()), Children = { again } };
        Assert.Equal((2, 0, 4, 2), At(again));
        Assert.True(restored.BaseLayout.SameAs(model.Layout));
    }

    [Fact]
    public void The_handles_and_the_announcements_speak_the_language_of_the_app()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            var a = Item("a", 4);
            var grid = NewGrid(a);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
            grid.Place();

            Assert.Equal("Déplacer A", a.MoveButton!.Description);
            a.MoveButton.SendTap();
            Assert.Equal("Terminé", grid.Steps!.Done.Text);
            Assert.Equal("Annuler", grid.Steps.Cancel.Text);
            Press(grid.Steps.MoveRight);
            Assert.Equal("A déplacé en colonne 2, ligne 1.", grid.Announcement);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    private sealed class Model
    {
        public DashboardLayout? Layout { get; set; }
    }
}
