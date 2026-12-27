namespace Klyroo.Dashboard.Maui;

/// <summary>
/// The line of a <see cref="KlyDashboardStat"/>: a polyline through the points, scaled to their range and to the width of the view, in the primary text color.
/// A NaN or infinite point is a gap, as in the Blazor sparkline: it is left out of the scale and breaks the line.
/// </summary>
internal sealed class DashboardSparkline : ThemedGraphicsView
{
    // The margins of the web drawing: a box of 100 by 30 units where the line spans 24 of the 30 units, 4 above and 2 below.
    private const double Top = 4d / 30;
    private const double Span = 24d / 30;

    private IReadOnlyList<double> _points = [];

    public DashboardSparkline()
    {
        HeightRequest = 32;
        HorizontalOptions = LayoutOptions.Fill;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>The series. A series of fewer than two points draws nothing.</summary>
    public IReadOnlyList<double> Points
    {
        get => _points;
        set
        {
            _points = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The points of the line in a box of the given size: x spreads evenly, y goes from the highest finite point (top) to the lowest.
    /// A NaN or infinite point keeps its x and gets a NaN y, so that it reads as a gap.
    /// </summary>
    public static PointF[] Project(IReadOnlyList<double> points, float width, float height)
    {
        if (points.Count < 2) return [];
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        foreach (var point in points)
        {
            if (!double.IsFinite(point)) continue;
            min = Math.Min(min, point);
            max = Math.Max(max, point);
        }
        var range = max - min > 0 ? max - min : 1;
        var result = new PointF[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var x = (float)(i * (double)width / (points.Count - 1));
            var y = double.IsFinite(points[i]) ? (float)(height * (Top + Span - (points[i] - min) / range * Span)) : float.NaN;
            result[i] = new PointF(x, y);
        }
        return result;
    }

    /// <summary>The runs of the line: the projected points split at each gap. A lone point between two gaps draws nothing, as in the polyline of the Blazor sparkline.</summary>
    public static IReadOnlyList<PointF[]> Lines(IReadOnlyList<double> points, float width, float height)
    {
        var lines = new List<PointF[]>();
        var run = new List<PointF>();
        foreach (var point in Project(points, width, height))
        {
            if (float.IsNaN(point.Y))
            {
                if (run.Count > 0) lines.Add([.. run]);
                run.Clear();
                continue;
            }
            run.Add(point);
        }
        if (run.Count > 0) lines.Add([.. run]);
        return lines;
    }

    public override void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.StrokeColor = DashboardParts.PrimaryText.Resolve();
        canvas.StrokeSize = 2;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        foreach (var line in Lines(_points, dirtyRect.Width, dirtyRect.Height))
        {
            if (line.Length < 2) continue;
            var path = new PathF(line[0]);
            for (var i = 1; i < line.Length; i++) path.LineTo(line[i]);
            canvas.DrawPath(path);
        }
    }
}
