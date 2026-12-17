using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// Descriptive saturation of an intact original chart. No threshold defines "Full" or "Near-Full":
// the whole held-lane histogram is reported. LN ratio is not treated as saturation.
internal sealed record SaturationProfile(
    int KeyCount, int Objects, int LongNotes, decimal LnObjectRatio,
    int SpanMs, long HeldLaneMs, decimal HeldLaneFraction,
    ImmutableArray<long> MsByHeldLanes, decimal FullWallFraction,
    decimal? LnDurationBeatsP10, decimal? LnDurationBeatsP50, decimal? LnDurationBeatsP90,
    ImmutableArray<long> FreeMsByLane, int FreeIntervals, int FreeIntervalsFittingShortestLn,
    int FreeIntervalsFittingMedianLn, long DurationFitPairs,
    int HeadInstants, int TapSlots, int LnSlotsShortestDuration, long AnchoredLnDurationSlots,
    int ParentsWithInteriorHead, int InteriorHeadCuts);

internal static class Saturation
{
    internal static SaturationProfile Profile(ManiaChart chart)
    {
        var timeline = new BeatTimeline(chart.TimingPoints);
        var objects = MaterializedAudit.Originals(chart).ToArray();
        var lns = objects.Where(o => o.IsLn).ToArray();
        int k = chart.KeyCount;
        int first = objects.Min(o => o.Start), last = objects.Max(o => o.Last);
        int span = Math.Max(0, last - first);

        // Sweep of held lanes over half-open [start, end).
        var deltas = new SortedDictionary<int, int>();
        foreach (var ln in lns)
        {
            deltas[ln.Start] = deltas.GetValueOrDefault(ln.Start) + 1;
            deltas[ln.End!.Value] = deltas.GetValueOrDefault(ln.End!.Value) - 1;
        }
        var histogram = new long[k + 1];
        int held = 0, cursor = first;
        foreach (var (time, delta) in deltas)
        {
            if (time > cursor)
                histogram[Math.Min(held, k)] += time - cursor;
            cursor = Math.Max(cursor, time);
            held += delta;
        }
        if (last > cursor)
            histogram[Math.Min(held, k)] += last - cursor;

        var durationsBeats = lns.Select(o => timeline.ToBeatDecimal(o.End!.Value) - timeline.ToBeatDecimal(o.Start))
            .Order().ToArray();
        var durationsMs = lns.Select(o => o.End!.Value - o.Start).Distinct().Order().ToArray();
        int shortest = durationsMs.Length == 0 ? int.MaxValue : durationsMs[0];
        int median = durationsMs.Length == 0 ? int.MaxValue : lns.Select(o => o.End!.Value - o.Start).Order().ElementAt(lns.Length / 2);

        var state = new MsLaneState(k, objects);
        var free = new long[k];
        int intervals = 0, fitShort = 0, fitMedian = 0;
        long fitPairs = 0;
        for (int lane = 0; lane < k; lane++)
        {
            var items = state.Lane(lane);
            for (int i = 1; i < items.Count; i++)
            {
                // An LN of duration d fits strictly inside the gap with integer ms iff d <= gap - 2.
                int gap = items[i].Start - items[i - 1].Last;
                if (gap <= 0)
                    continue;
                intervals++;
                free[lane] += gap;
                if (shortest <= gap - 2) fitShort++;
                if (median <= gap - 2) fitMedian++;
                fitPairs += UpperBound(durationsMs, gap - 2);
            }
        }

        var heads = objects.Select(o => o.Start).Distinct().Order().ToArray();
        int tapSlots = 0, lnSlots = 0;
        long anchored = 0;
        foreach (int h in heads)
        {
            for (int lane = 0; lane < k; lane++)
            {
                var tap = new MsObject(lane, h, null, "probe", false);
                if (!state.CanPlace(tap))
                    continue;
                tapSlots++;
                int room = NextStart(state.Lane(lane), h) is int n ? n - h - 1 : int.MaxValue;
                int fitting = UpperBound(durationsMs, room);
                if (fitting > 0) lnSlots++;
                anchored += fitting;
            }
        }

        int parents = 0, cuts = 0;
        foreach (var ln in lns)
        {
            int inside = CountStrictlyInside(heads, ln.Start + 1, ln.End!.Value);
            if (inside > 0) { parents++; cuts += inside; }
        }

        return new(k, objects.Length, lns.Length, objects.Length == 0 ? 0 : (decimal)lns.Length / objects.Length,
            span, lns.Sum(o => (long)(o.End!.Value - o.Start)), span == 0 ? 0 : lns.Sum(o => (decimal)(o.End!.Value - o.Start)) / (k * (decimal)span),
            histogram.ToImmutableArray(), span == 0 ? 0 : histogram[k] / (decimal)span,
            Quantile(durationsBeats, 0.1m), Quantile(durationsBeats, 0.5m), Quantile(durationsBeats, 0.9m),
            free.ToImmutableArray(), intervals, fitShort, fitMedian, fitPairs,
            heads.Length, tapSlots, lnSlots, anchored, parents, cuts);
    }

    private static int? NextStart(IReadOnlyList<MsObject> lane, int after)
    {
        int lo = 0, hi = lane.Count;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (lane[mid].Start <= after) lo = mid + 1; else hi = mid; }
        return lo < lane.Count ? lane[lo].Start : null;
    }

    // Heads h with from <= h < toExclusive; from = S + 1 leaves room for a release R with S < R < h.
    private static int CountStrictlyInside(int[] sorted, int from, int toExclusive)
    {
        int lo = LowerBound(sorted, from + 1), hi = LowerBound(sorted, toExclusive);
        return Math.Max(0, hi - lo);
    }

    private static int LowerBound(int[] sorted, int value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid] < value) lo = mid + 1; else hi = mid; }
        return lo;
    }

    private static int UpperBound(int[] sorted, int value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid] <= value) lo = mid + 1; else hi = mid; }
        return lo;
    }

    private static decimal? Quantile(decimal[] sorted, decimal q) =>
        sorted.Length == 0 ? null : sorted[(int)Math.Min(sorted.Length - 1, Math.Floor(q * (sorted.Length - 1)))];
}
