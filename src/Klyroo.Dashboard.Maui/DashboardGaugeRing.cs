namespace Klyroo.Dashboard.Maui;

/// <summary>The ring of a <see cref="KlyDashboardGauge"/>: a track, an arc of <see cref="Share"/> of the circle from the top, clockwise, with a round cap, and a notch at <see cref="TargetShare"/> that stands out on both sides of the track.</summary>
internal sealed class DashboardGaugeRing : ThemedGraphicsView
{
    // The proportions of the web drawing: a box of 100 units, a circle of radius 42 and a stroke of 8.
    private const float BoxSize = 100;
    private const float Radius = 42;
    private const float StrokeWidth = 8;

    // The notch of the target: it passes the stroke by 2 units on each side.
    private const float NotchStart = 36;
    private const float NotchEnd = 48;
    private const float NotchWidth = 1.5f;
    private const float NotchHalo = 4.5f;

    private double _share;
    private double? _target;

    public DashboardGaugeRing()
    {
        WidthRequest = 140;
        HeightRequest = 140;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Center;
        AutomationProperties.SetIsInAccessibleTree(this, false);
    }

    /// <summary>The filled fraction of the ring, from 0 to 1. Zero draws no arc at all: a round cap on an empty arc would leave a dot.</summary>
    public double Share
    {
        get => _share;
        set
        {
            _share = Math.Clamp(value, 0, 1);
            Invalidate();
        }
    }

    /// <summary>The position of the target on the circle, from 0 to 1, or <see langword="null"/> for no notch.</summary>
    public double? TargetShare
    {
        get => _target;
        set
        {
            _target = value;
            Invalidate();
        }
    }

    /// <summary>The two ends of the notch at <paramref name="share"/> of the circle, from the inner one, in a ring drawn at <paramref name="scale"/>.</summary>
    public static (PointF Inner, PointF Outer) Notch(float centerX, float centerY, float scale, double share)
    {
        var angle = Math.Clamp(share, 0, 1) * 2 * Math.PI;
        var (sin, cos) = ((float)Math.Sin(angle), (float)Math.Cos(angle));
        return (new PointF(centerX + NotchStart * scale * sin, centerY - NotchStart * scale * cos),
            new PointF(centerX + NotchEnd * scale * sin, centerY - NotchEnd * scale * cos));
    }

    /// <summary>The path of an arc: points every 2 degrees from the top, clockwise, so no angle convention of a platform is involved.</summary>
    public static PathF ArcPath(float centerX, float centerY, float radius, double share)
    {
        var sweep = Math.Clamp(share, 0, 1) * 360;
        var steps = Math.Max(1, (int)Math.Ceiling(sweep / 2));
        PathF? path = null;
        for (var i = 0; i <= steps; i++)
        {
            var angle = sweep * i / steps * Math.PI / 180;
            var point = new PointF(centerX + radius * (float)Math.Sin(angle), centerY - radius * (float)Math.Cos(angle));
            if (path is null) path = new PathF(point);
            else path.LineTo(point);
        }
        return path!;
    }

    public override void Draw(ICanvas canvas, RectF dirtyRect)
    {
        var scale = Math.Min(dirtyRect.Width, dirtyRect.Height) / BoxSize;
        var centerX = dirtyRect.Center.X;
        var centerY = dirtyRect.Center.Y;
        canvas.StrokeSize = StrokeWidth * scale;
        canvas.StrokeColor = KlyMauiTheme.BackgroundMuted.Resolve();
        canvas.DrawCircle(centerX, centerY, Radius * scale);
        canvas.StrokeLineCap = LineCap.Round;
        if (_share > 0)
        {
            canvas.StrokeColor = DashboardParts.PrimaryFill.Resolve();
            canvas.DrawPath(ArcPath(centerX, centerY, Radius * scale, _share));
        }
        if (_target is { } target)
        {
            var (inner, outer) = Notch(centerX, centerY, scale, target);
            // The wider line in the color of the card sets the notch apart from the fill, which can be as light as it.
            canvas.StrokeLineCap = LineCap.Butt;
            canvas.StrokeSize = NotchHalo * scale;
            canvas.StrokeColor = KlyMauiTheme.Background.Resolve();
            canvas.DrawLine(inner, outer);
            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeSize = NotchWidth * scale;
            canvas.StrokeColor = KlyMauiTheme.TextHighlighted.Resolve();
            canvas.DrawLine(inner, outer);
        }
    }
}
