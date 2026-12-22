using System.Text.Json;
using Xunit;

namespace Klyroo.Dashboard.Tests;

// The layout engine of the editable grid: moves and resizes resolve their collisions, every block floats up, and a layout reflows to fewer columns.
public sealed class DashboardLayoutTests
{
    private static DashboardLayout Two() => new([new("a", 0, 0, 6, 2), new("b", 6, 0, 6, 2), new("c", 0, 2, 12, 1)]);

    private static (int X, int Y, int W, int H) Cell(DashboardLayout layout, string id) =>
        layout.Find(id) is { } i ? (i.X, i.Y, i.W, i.H) : throw new InvalidOperationException(id);

    [Fact]
    public void Normalize_clamps_to_the_columns_resolves_overlaps_and_floats_every_block_up()
    {
        var messy = new DashboardLayout([new("a", 10, 5, 6, 0), new("b", 0, 3, 20, 2) { MaxW = 8 }, new("c", 2, 9, 2, 2)], 12).Normalize();

        // b is the first by row: it floats to the top, cut to its MaxW; a and c float up under it.
        Assert.Equal((0, 0, 8, 2), Cell(messy, "b"));
        Assert.Equal((6, 2, 6, 1), Cell(messy, "a"));
        Assert.Equal((2, 2, 2, 2), Cell(messy, "c"));
        Assert.Equal(4, messy.Rows);
        Assert.Equal(["a", "b", "c"], messy.Items.Select(i => i.Id));
    }

    [Fact]
    public void Moving_a_block_down_onto_another_swaps_them()
    {
        var layout = new DashboardLayout([new("a", 0, 0, 4, 1), new("b", 0, 1, 4, 1)]);

        var moved = layout.Move("a", 0, 1);

        Assert.Equal((0, 0, 4, 1), Cell(moved, "b"));
        Assert.Equal((0, 1, 4, 1), Cell(moved, "a"));
    }

    [Fact]
    public void Moving_a_block_one_column_onto_its_neighbor_puts_the_neighbor_in_its_place()
    {
        var layout = new DashboardLayout([new("a", 0, 0, 1, 1), new("b", 1, 0, 1, 1)]);

        var moved = layout.Move("a", 1, 0);

        Assert.Equal((1, 0, 1, 1), Cell(moved, "a"));
        Assert.Equal((0, 0, 1, 1), Cell(moved, "b"));
    }

    [Fact]
    public void A_block_in_the_way_with_no_room_to_swap_moves_down()
    {
        var moved = Two().Move("a", 4, 0);

        Assert.Equal((4, 0, 6, 2), Cell(moved, "a"));
        Assert.Equal((6, 2, 6, 2), Cell(moved, "b"));
        Assert.Equal((0, 4, 12, 1), Cell(moved, "c"));
    }

    [Fact]
    public void A_move_is_clamped_to_the_grid_and_a_block_cannot_stay_below_empty_rows()
    {
        var layout = Two();

        Assert.Equal((6, 0, 6, 2), Cell(layout.Move("a", 40, 0), "a"));
        Assert.Equal((0, 0, 6, 2), Cell(layout.Move("a", -3, -3), "a"));
        // Down into nothing: the block floats back up.
        Assert.Equal((0, 0, 6, 2), Cell(new DashboardLayout([new("a", 0, 0, 6, 2)]).Move("a", 0, 5), "a"));
        Assert.Same(layout, layout.Move("missing", 1, 1));
    }

    [Fact]
    public void A_static_block_holds_its_place_and_a_move_onto_it_is_refused()
    {
        var layout = new DashboardLayout([new("a", 0, 0, 6, 2), new("s", 6, 0, 6, 2) { Static = true }]);

        Assert.Same(layout, layout.Move("a", 6, 0));
        Assert.Same(layout, layout.Move("s", 0, 0));
        Assert.Same(layout, layout.Resize("a", 8, 2));
        Assert.Same(layout, layout.Resize("s", 2, 2));
    }

    [Fact]
    public void A_resize_keeps_the_limits_and_pushes_the_blocks_below_down()
    {
        var layout = new DashboardLayout([new("a", 0, 0, 6, 2) { MinW = 3, MaxH = 3 }, new("b", 0, 2, 6, 2)]);

        Assert.Equal((0, 0, 3, 2), Cell(layout.Resize("a", 1, 2), "a"));
        Assert.Equal((0, 0, 12, 3), Cell(layout.Resize("a", 40, 9), "a"));
        var taller = layout.Resize("a", 6, 3);
        Assert.Equal((0, 3, 6, 2), Cell(taller, "b"));
        Assert.Same(layout, layout.Resize("a", 6, 2));
    }

    [Fact]
    public void Reflow_scales_the_blocks_to_fewer_columns_and_stacks_them_in_reading_order_on_one()
    {
        var layout = Two();

        var six = layout.Reflow(6);
        Assert.Equal(6, six.Columns);
        Assert.Equal((0, 0, 3, 2), Cell(six, "a"));
        Assert.Equal((3, 0, 3, 2), Cell(six, "b"));
        Assert.Equal((0, 2, 6, 1), Cell(six, "c"));

        var one = layout.Reflow(1);
        Assert.Equal((0, 0, 1, 2), Cell(one, "a"));
        Assert.Equal((0, 2, 1, 2), Cell(one, "b"));
        Assert.Equal((0, 4, 1, 1), Cell(one, "c"));

        Assert.Same(layout, layout.Reflow(12));
        Assert.Same(layout, layout.Reflow(24));
    }

    [Fact]
    public void A_layout_round_trips_through_json_with_its_limits()
    {
        var layout = new DashboardLayout([new("a", 0, 0, 6, 2) { MinW = 2, MaxH = 4 }, new("b", 6, 0, 6, 2) { Static = true }], 12);

        var json = layout.ToJson();
        var read = DashboardLayout.FromJson(json);

        Assert.Contains("\"id\":\"a\"", json);
        Assert.DoesNotContain("rows", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("maxW", json);
        Assert.True(read.SameAs(layout));
        Assert.Equal(4, read.Find("a")!.MaxH);
        Assert.True(read.Find("b")!.Static);
        Assert.Throws<JsonException>(() => DashboardLayout.FromJson("null"));
        Assert.Throws<JsonException>(() => DashboardLayout.FromJson("{\"columns\":12}"));
    }

    [Fact]
    public void Same_as_compares_the_arrangement_whatever_the_order()
    {
        var layout = Two();
        var reversed = new DashboardLayout(layout.Items.Reverse().ToList());

        Assert.True(layout.SameAs(reversed));
        Assert.False(layout.SameAs(layout.Resize("a", 4, 2)));
        Assert.False(layout.SameAs(null));
        Assert.False(layout.SameAs(layout with { Columns = 6 }));
    }
}
