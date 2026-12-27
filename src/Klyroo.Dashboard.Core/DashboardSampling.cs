namespace Klyroo.Dashboard;

/// <summary>
/// Picks the points of a long series that keep its shape, with the Largest-Triangle-Three-Buckets algorithm (Steinarsson, 2013): the first and the last point stay, and each
/// bucket in between keeps the point that forms the largest triangle with the point kept before it and the average of the next bucket. Peaks and troughs survive, flat runs
/// shrink. <c>KlyDashboardChart.MaxPoints</c> draws a chart of thousands of categories with it.
/// </summary>
public static class DashboardSampling
{
    /// <summary>
    /// The indexes of the points of <paramref name="values"/> to draw, in ascending order: every index when there are at most <paramref name="maxPoints"/> values; otherwise
    /// <paramref name="maxPoints"/> of the finite values chosen by LTTB (all of them when there are fewer), plus the first index of each run of <c>NaN</c> or infinite values, so
    /// a gap in the line stays a gap.
    /// </summary>
    /// <param name="values">The values, one per category. <c>NaN</c> and infinite values are gaps.</param>
    /// <param name="maxPoints">The number of finite points to keep, at least 3.</param>
    /// <returns>The indexes to keep, ascending.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPoints"/> is less than 3.</exception>
    public static IReadOnlyList<int> LargestTriangleThreeBuckets(IReadOnlyList<double> values, int maxPoints)
    {
        ArgumentNullException.ThrowIfNull(values);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPoints, 3);

        var finite = new List<int>(values.Count);
        var gaps = new List<int>();
        for (var i = 0; i < values.Count; i++)
        {
            if (double.IsFinite(values[i])) finite.Add(i);
            else if (i == 0 || double.IsFinite(values[i - 1])) gaps.Add(i);
        }
        if (values.Count <= maxPoints) return Enumerable.Range(0, values.Count).ToList();
        if (finite.Count <= maxPoints)
        {
            finite.AddRange(gaps);
            finite.Sort();
            return finite;
        }

        var kept = new List<int>(maxPoints + gaps.Count) { finite[0] };
        // The points between the first and the last are split into maxPoints - 2 buckets of equal size (as fractions of the point count).
        var bucket = (finite.Count - 2) / (double)(maxPoints - 2);
        var previous = finite[0];
        for (var b = 0; b < maxPoints - 2; b++)
        {
            var start = (int)Math.Floor(b * bucket) + 1;
            var end = Math.Min((int)Math.Floor((b + 1) * bucket) + 1, finite.Count - 1);
            var nextStart = end;
            var nextEnd = Math.Min((int)Math.Floor((b + 2) * bucket) + 1, finite.Count);
            double avgX = 0, avgY = 0;
            for (var j = nextStart; j < nextEnd; j++)
            {
                avgX += finite[j];
                avgY += values[finite[j]];
            }
            var span = Math.Max(1, nextEnd - nextStart);
            avgX /= span;
            avgY /= span;

            var best = finite[start];
            var bestArea = -1.0;
            double ax = previous, ay = values[previous];
            for (var j = start; j < end; j++)
            {
                var x = finite[j];
                var area = Math.Abs((ax - avgX) * (values[x] - ay) - (ax - x) * (avgY - ay));
                if (area > bestArea)
                {
                    bestArea = area;
                    best = x;
                }
            }
            kept.Add(best);
            previous = best;
        }
        kept.Add(finite[^1]);
        kept.AddRange(gaps);
        kept.Sort();
        return kept;
    }

    /// <summary>
    /// The categories to draw for several series over the same categories: the union of the points <see cref="LargestTriangleThreeBuckets"/> keeps in each series, each
    /// series getting an equal share of <paramref name="maxPoints"/> (at least 3), so the result stays near <paramref name="maxPoints"/>. Every category when there are at
    /// most <paramref name="maxPoints"/>.
    /// </summary>
    /// <param name="series">The values of each series, one per category; a series shorter than <paramref name="count"/> has gaps at the end.</param>
    /// <param name="count">The number of categories.</param>
    /// <param name="maxPoints">The number of categories to keep, about; at least 3.</param>
    /// <returns>The indexes of the categories to keep, ascending.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPoints"/> is less than 3 or <paramref name="count"/> is negative.</exception>
    public static IReadOnlyList<int> Categories(IReadOnlyList<IReadOnlyList<double>> series, int count, int maxPoints)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPoints, 3);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count <= maxPoints || series.Count == 0) return Enumerable.Range(0, count).ToList();

        var share = Math.Max(3, maxPoints / series.Count);
        var kept = new SortedSet<int> { 0, count - 1 };
        foreach (var values in series)
        {
            var padded = new double[count];
            for (var i = 0; i < count; i++) padded[i] = i < values.Count ? values[i] : double.NaN;
            kept.UnionWith(LargestTriangleThreeBuckets(padded, share));
        }
        return kept.ToList();
    }

    /// <summary>
    /// The points of a scatter chart to draw, when there are more than <paramref name="maxPoints"/>: LTTB keeps the shape of a line, which a cloud of points does not have, so
    /// this keeps every k-th point (an even sample, which keeps the density of the cloud) plus, in each measure, the point with the smallest and the one with the largest
    /// value, so the extent of the cloud stays. Every index when there are at most <paramref name="maxPoints"/>.
    /// </summary>
    /// <param name="xs">The number of each point across, or <see langword="null"/>. <c>NaN</c> and infinite values are not extremes.</param>
    /// <param name="series">The values of each series, one per point.</param>
    /// <param name="count">The number of points.</param>
    /// <param name="maxPoints">The number of points to keep, about; at least 3. The extremes can add up to four per measure.</param>
    /// <returns>The indexes of the points to keep, ascending.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="series"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPoints"/> is less than 3 or <paramref name="count"/> is negative.</exception>
    public static IReadOnlyList<int> Spread(IReadOnlyList<double>? xs, IReadOnlyList<IReadOnlyList<double>> series, int count, int maxPoints)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxPoints, 3);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count <= maxPoints) return Enumerable.Range(0, count).ToList();

        var kept = new SortedSet<int>();
        var stride = count / (double)maxPoints;
        for (var k = 0; k < maxPoints; k++) kept.Add(Math.Min(count - 1, (int)Math.Floor(k * stride)));
        void Extremes(IReadOnlyList<double> values)
        {
            int low = -1, high = -1;
            for (var i = 0; i < Math.Min(count, values.Count); i++)
            {
                if (!double.IsFinite(values[i])) continue;
                if (low < 0 || values[i] < values[low]) low = i;
                if (high < 0 || values[i] > values[high]) high = i;
            }
            if (low >= 0) kept.Add(low);
            if (high >= 0) kept.Add(high);
        }
        if (xs is not null) Extremes(xs);
        foreach (var values in series) Extremes(values);
        return kept.ToList();
    }
}
