using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// One opening (R, H) of an original parent [S, E] in its own lane: release at R, new head at H.
// H is always an original head instant (no anchor from synthetic segments). R comes from an
// exact typed retrigger gap with its own witnesses. Several gap rows can materialize to the
// same R; they stay listed separately and the cut's support counts distinct witnesses.
internal sealed record ArticulationCut(string ParentId, int ReleaseMs, int HeadMs,
    ImmutableArray<string> AnchorIds, ImmutableArray<RetriggerGapEvidence> Gaps,
    int HeldLanesAtHead, int KeyCount, bool LegacyWindowSupported)
{
    // Computed once: dense charts carry thousands of witnesses per gap row.
    internal int Support { get; } = Gaps.Length == 1 ? Gaps[0].Witnesses.Length
        : Gaps.SelectMany(g => g.WitnessIds).Distinct(StringComparer.Ordinal).Count();
    internal bool HasLnToLnGap => Gaps.Any(g => g.Type == TransitionType.LnReleaseToLnHead);
    internal bool HasSameLaneLnToLnGap => Gaps.Any(g =>
        g is { Type: TransitionType.LnReleaseToLnHead, Scope: RetriggerScope.SameLane } && g.Count > 0);
    internal bool HasSameLaneGap => Gaps.Any(g => g.Scope == RetriggerScope.SameLane);
    internal int NonHeldColumns => KeyCount - HeldLanesAtHead;
    internal (int, int) Key => (HeadMs, ReleaseMs);
}

internal sealed record ArticulationSegment(int Start, int End, bool DurationObservedInOriginals);

// An atomic plan for one original parent. The parent stays immutable evidence; the output
// replaces its full interval by the segments. m cuts -> m + 1 segments, m net objects,
// m new heads, m new releases, m retriggers (not counted again as interactions).
internal sealed record ParentArticulationPlan(MsObject Parent, ImmutableArray<ArticulationCut> Cuts,
    ImmutableArray<ArticulationSegment> Segments)
{
    internal string ParentId => Parent.Id;
    internal int NetObjects => Cuts.Length;
    internal int AddedHeads => Cuts.Length;
    internal int AddedReleases => Cuts.Length;
    internal int AddedRetriggers => Cuts.Length;
    internal long HeldMsDelta => -Cuts.Sum(c => (long)(c.HeadMs - c.ReleaseMs));
    internal int Support => Cuts.Sum(c => c.Support);

    internal ImmutableArray<MsObject> SegmentObjects => Segments
        .Select((s, i) => new MsObject(Parent.Lane, s.Start, s.End, $"{Parent.Id}#s{i}", false)).ToImmutableArray();

    // S < R1 < H1 < R2 < ... < Hm < E on materialized ms, plus every segment has End > Start.
    internal bool IsWellFormed()
    {
        if (!Parent.Original || Parent.End is not int end || Cuts.IsDefaultOrEmpty || Segments.Length != Cuts.Length + 1)
            return false;

        int start = Parent.Start;
        for (int i = 0; i < Cuts.Length; i++)
        {
            var cut = Cuts[i];
            var segment = Segments[i];
            if (cut.ParentId != Parent.Id || start >= cut.ReleaseMs || cut.ReleaseMs >= cut.HeadMs
                || segment.Start != start || segment.End != cut.ReleaseMs)
                return false;
            start = cut.HeadMs;
        }

        return start < end && Segments[^1].Start == start && Segments[^1].End == end;
    }

    internal static ParentArticulationPlan Build(MsObject parent, IEnumerable<ArticulationCut> cuts,
        IReadOnlySet<int> observedDurationsMs)
    {
        var ordered = cuts.OrderBy(c => c.HeadMs).ThenBy(c => c.ReleaseMs).ToImmutableArray();
        var segments = ImmutableArray.CreateBuilder<ArticulationSegment>();
        int start = parent.Start;
        foreach (var cut in ordered)
        {
            segments.Add(new(start, cut.ReleaseMs, observedDurationsMs.Contains(cut.ReleaseMs - start)));
            start = cut.HeadMs;
        }
        segments.Add(new(start, parent.End!.Value, observedDurationsMs.Contains(parent.End!.Value - start)));
        return new(parent, ordered, segments.ToImmutable());
    }
}

internal sealed record CutOptions(
    Availability Availability = Availability.Retrospective,
    bool AllowLnToTapGaps = true,
    bool AllowCrossLaneGaps = true,
    decimal? WindowBeats = null);

internal sealed record PlanOptions(int Cuts, bool RequireObservedSegmentDurations = false,
    int MinimumCutSupport = 1);

internal static class Articulation
{
    internal static IReadOnlySet<int> ObservedDurations(ManiaChart chart) =>
        chart.OriginalObjects.Where(o => o.EndTime.HasValue).Select(o => o.EndTime!.Value - o.StartTime).ToHashSet();

    // Enumerates every evidence-backed cut of every original parent. No NonHeld gate, no cap,
    // no minimum segment length, no one-beat cut; the legacy gates are recorded as properties.
    internal static ImmutableArray<ArticulationCut> EnumerateCuts(ManiaChart chart, RetriggerVocabulary vocabulary,
        CutOptions options) => StreamCuts(chart, vocabulary, options).ToImmutableArray();

    // Same cuts, streamed: lets aggregate-only callers count without retaining every witness row.
    internal static IEnumerable<ArticulationCut> StreamCuts(ManiaChart chart, RetriggerVocabulary vocabulary,
        CutOptions options)
    {
        var timeline = new BeatTimeline(chart.TimingPoints);
        var objects = MaterializedAudit.Originals(chart).ToArray();
        var headGroups = objects.GroupBy(o => o.Start).ToDictionary(g => g.Key, g => g.Select(o => o.Id).ToImmutableArray());
        var headTimes = headGroups.Keys.Order().ToArray();
        var lns = objects.Where(o => o.IsLn).ToArray();
        var starts = lns.Select(o => o.Start).Order().ToArray();
        var ends = lns.Select(o => o.End!.Value).Order().ToArray();
        foreach (var parent in lns)
        {
            int from = LowerBound(headTimes, parent.Start + 2);
            for (int i = from; i < headTimes.Length && headTimes[i] < parent.End; i++)
            {
                int h = headTimes[i];
                var hBeat = timeline.ToBeatDecimal(h);
                var gaps = vocabulary.Query(parent.Lane, h, hBeat, options.Availability, options.WindowBeats,
                        new HashSet<string> { parent.Id })
                    .Where(g => options.AllowLnToTapGaps || g.Type == TransitionType.LnReleaseToLnHead)
                    .Where(g => options.AllowCrossLaneGaps || g.Scope == RetriggerScope.SameLane);
                var legacyWindow = vocabulary.Query(parent.Lane, h, hBeat, Availability.Retrospective, 4m,
                    new HashSet<string> { parent.Id });
                bool legacySupported = LegacySupported(legacyWindow);
                // Held lanes at h over half-open [start, end): starts <= h minus ends <= h.
                int held = LowerBound(starts, h + 1) - LowerBound(ends, h + 1);
                foreach (var byRelease in gaps
                             .Select(g => (Gap: g, R: timeline.ToTimeMilliseconds(hBeat - g.GapBeats)))
                             .Where(x => parent.Start < x.R && x.R < h)
                             .GroupBy(x => x.R))
                {
                    yield return new(parent.Id, byRelease.Key, h, headGroups[h],
                        byRelease.Select(x => x.Gap).ToImmutableArray(), held, chart.KeyCount, legacySupported);
                }
            }
        }
    }

    // Legacy LocalRetriggerGapAnalyzer: same-lane gaps (<= 1 beat) with support >= 2 in +-4 beats,
    // else cross-lane. Recorded only to audit which cuts the inherited gate would have removed.
    private static bool LegacySupported(ImmutableArray<RetriggerGapEvidence> window)
    {
        bool Supported(RetriggerScope scope) => window.Where(g => g.Scope == scope && g.GapBeats <= 1)
            .GroupBy(g => g.GapBeats).Any(g => g.Sum(x => x.Count) >= 2);
        return Supported(RetriggerScope.SameLane) || Supported(RetriggerScope.CrossLane);
    }

    // Exact dynamic programming over the temporal cut graph for an objective that decomposes per
    // cut (sum of distinct gap witnesses) and per segment (optional observed-duration predicate).
    // Ties break on the lexicographically earliest (H, R) sequence. Returns null when no chain of
    // exactly options.Cuts cuts exists. Not articulating (0 cuts) is always available to callers.
    internal static ParentArticulationPlan? Plan(MsObject parent, IReadOnlyList<ArticulationCut> cuts,
        PlanOptions options, IReadOnlySet<int> observedDurationsMs) =>
        options.Cuts <= 0 ? null : PlanAll(parent, cuts, options.Cuts, options, observedDurationsMs)[options.Cuts];

    // Best plan for every size 1..maxCuts in one pass. Index 0 is unused (no articulation).
    // Without a segment predicate the predecessors of cut j are exactly the cuts whose H precedes
    // R_j, an H-sorted prefix, so a running prefix best replaces the quadratic scan.
    internal static ParentArticulationPlan?[] PlanAll(MsObject parent, IReadOnlyList<ArticulationCut> cuts,
        int maxCuts, PlanOptions options, IReadOnlySet<int> observedDurationsMs)
    {
        var plans = new ParentArticulationPlan?[maxCuts + 1];
        var c = cuts.Where(x => x.ParentId == parent.Id && x.Support >= options.MinimumCutSupport)
            .OrderBy(x => x.HeadMs).ThenBy(x => x.ReleaseMs).ToArray();
        if (maxCuts <= 0 || c.Length == 0)
            return plans;
        bool predicate = options.RequireObservedSegmentDurations;
        bool SegmentOk(int start, int end) => end > start && (!predicate || observedDurationsMs.Contains(end - start));
        int m = maxCuts;
        var best = new (int Score, int[] Path)?[c.Length, m + 1];
        var prefix = new (int Score, int[] Path)?[c.Length + 1, m + 1];
        var heads = c.Select(x => x.HeadMs).ToArray();
        for (int j = 0; j < c.Length; j++)
        {
            if (SegmentOk(parent.Start, c[j].ReleaseMs))
                best[j, 1] = (c[j].Support, [j]);
            int p = LowerBound(heads, c[j].ReleaseMs);   // cuts [0, p) have H < R_j
            for (int k = 2; k <= m; k++)
            {
                if (!predicate)
                {
                    if (prefix[p, k - 1] is { } prev)
                        best[j, k] = (prev.Score + c[j].Support, [.. prev.Path, j]);
                    continue;
                }
                for (int i = 0; i < p; i++)
                {
                    if (best[i, k - 1] is not { } prev || !SegmentOk(c[i].HeadMs, c[j].ReleaseMs))
                        continue;
                    (int, int[]) candidate = (prev.Score + c[j].Support, [.. prev.Path, j]);
                    if (best[j, k] is not { } current || Better(candidate, current, c))
                        best[j, k] = candidate;
                }
            }
            for (int k = 1; k <= m; k++)
                prefix[j + 1, k] = best[j, k] is { } b && (prefix[j, k] is not { } a || Better(b, a, c)) ? b : prefix[j, k];
        }
        for (int k = 1; k <= m; k++)
        {
            (int Score, int[] Path)? answer = null;
            for (int j = 0; j < c.Length; j++)
                if (best[j, k] is { } full && SegmentOk(c[j].HeadMs, parent.End!.Value)
                    && (answer is not { } a || Better(full, a, c)))
                    answer = full;
            plans[k] = answer is { } found ? ParentArticulationPlan.Build(parent, found.Path.Select(i => c[i]), observedDurationsMs) : null;
        }
        return plans;
    }

    // Longest chain of mutually compatible cuts (strictly separated [R, H] intervals): greedy by H.
    internal static int MaxChain(IEnumerable<ArticulationCut> cuts)
    {
        int count = 0, lastHead = int.MinValue;
        foreach (var cut in cuts.OrderBy(x => x.HeadMs).ThenByDescending(x => x.ReleaseMs))
            if (cut.ReleaseMs > lastHead) { count++; lastHead = cut.HeadMs; }
        return count;
    }

    private static bool Better((int Score, int[] Path) x, (int Score, int[] Path) y, ArticulationCut[] c)
    {
        if (x.Score != y.Score)
            return x.Score > y.Score;
        for (int i = 0; i < Math.Min(x.Path.Length, y.Path.Length); i++)
        {
            var kx = c[x.Path[i]].Key;
            var ky = c[y.Path[i]].Key;
            if (kx != ky)
                return kx.CompareTo(ky) < 0;
        }
        return false;
    }

    // Exhaustive oracle for small fixtures: every subset of exactly m cuts.
    internal static ParentArticulationPlan? PlanExhaustive(MsObject parent, IReadOnlyList<ArticulationCut> cuts,
        PlanOptions options, IReadOnlySet<int> observedDurationsMs)
    {
        var c = cuts.Where(x => x.ParentId == parent.Id && x.Support >= options.MinimumCutSupport)
            .OrderBy(x => x.HeadMs).ThenBy(x => x.ReleaseMs).ToArray();
        if (c.Length > 16)
            throw new ArgumentOutOfRangeException(nameof(cuts));
        (int Score, int[] Path)? answer = null;
        for (int mask = 1; mask < 1 << c.Length; mask++)
        {
            if (System.Numerics.BitOperations.PopCount((uint)mask) != options.Cuts)
                continue;
            var path = Enumerable.Range(0, c.Length).Where(i => (mask & (1 << i)) != 0).ToArray();
            var plan = ParentArticulationPlan.Build(parent, path.Select(i => c[i]), observedDurationsMs);
            if (!plan.IsWellFormed() || (options.RequireObservedSegmentDurations
                    && plan.Segments.Any(s => !s.DurationObservedInOriginals)))
                continue;
            var item = (path.Sum(i => c[i].Support), path);
            if (answer is not { } a || Better(item, a, c))
                answer = item;
        }
        return answer is { } found ? ParentArticulationPlan.Build(parent, found.Path.Select(i => c[i]), observedDurationsMs) : null;
    }

    private static int LowerBound(int[] sorted, int value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid] < value) lo = mid + 1; else hi = mid; }
        return lo;
    }
}
