using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

internal enum Relation { RiceRice, RiceLn, LnLn, LnClockOnly, UnscopedLn, LnHeadGroup }
internal enum Support { ContextualJoint, StructuralJoint, MarginalOnly, Absent, Contradiction, OutsideDomain }

internal readonly record struct Shape(int Lane, int Head, int? Release)
{
    internal ManiaObject ToObject(int sequence) => Release is int end
        ? ManiaObject.Ln(Lane, Head, end, synthetic: true, sequence: sequence)
        : ManiaObject.Tap(Lane, Head, synthetic: true, sequence: sequence);
}

// The query adapter owns its evidence contract. The pool binds each assertion to the chart.
// Original donor references are chart-local; a transfer keeps its original donor and anchor.
internal sealed record Citation(string Contract, string ChartFingerprint, Relation Family, Support Support,
    string Anchor, string? Parent, ImmutableArray<string> Witnesses, bool ExplicitNoAddition = false,
    MembershipState Membership = MembershipState.NotEvaluated, int AlternativeCount = 0,
    R8Scope Scope = R8Scope.Unspecified,
    // R9: NONE multiplicity of the same exposure (-1 = the contract does not evaluate NONE) and the
    // number of donor observations behind this citation (0 = use the witness count).
    int NoneMultiplicity = -1, int Multiplicity = 0)
{
    internal int Observations => Multiplicity > 0 ? Multiplicity : Witnesses.IsDefault ? 0 : Witnesses.Length;
}
internal sealed record QueryCandidate(Shape Shape, Citation Citation);

internal sealed record Candidate(string ChartFingerprint, Shape Shape, Relation Family,
    bool FromAdjacentClock, ImmutableArray<Citation> Citations, decimal? NearestGapBeats,
    decimal? GapRankWithinChart, decimal DurationBeats, int OriginalHeadChordSize)
{
    internal bool HasJoint => Citations.Any(c => c.Support is Support.ContextualJoint or Support.StructuralJoint);
    internal bool HasContextualJoint => Citations.Any(c => c.Support == Support.ContextualJoint);
    internal bool HasExplicitNoAddition => Citations.Any(c => c.ExplicitNoAddition);
    internal bool HasContradiction => Citations.Any(c => c.Support == Support.Contradiction);
}

internal sealed class CandidatePool
{
    internal string Fingerprint { get; }
    internal ImmutableArray<Candidate> Candidates { get; }
    internal int GeometricRejections { get; }
    internal int OriginalZeroGapContacts { get; }
    internal bool RequiresPositiveReleaseGap { get; }
    internal ImmutableArray<(Shape Shape, Relation Family, ImmutableArray<Citation> Citations)> Rejected { get; }
    internal int KeyCount { get; }
    internal int OriginalCount => Originals.Length;
    internal ImmutableArray<TimedManiaObject> Originals { get; }
    internal CanonicalPlayableGeometry Playable { get; }
    internal decimal DurationBeats { get; }
    internal BeatTimeline Timeline { get; }
    internal OriginalChartAnalysis Analysis { get; }
    internal ManiaChart Chart { get; }
    internal int DurationMilliseconds { get; }
    private readonly LaneGeometryIndex originalGeometry;

    internal CandidatePool(ManiaChart chart, Func<string, IEnumerable<QueryCandidate>> query,
        bool requirePositiveReleaseGap = false)
    {
        RequiresPositiveReleaseGap = requirePositiveReleaseGap;
        if (chart.KeyCount is < 1 or > 18 || chart.AddedObjects.Count != 0 || chart.ArticulationReplacements.Count != 0
            || chart.TimingPoints.Count == 0 || chart.OriginalObjects.Count == 0
            || chart.OriginalObjects.Any(o => o.IsSynthetic || o.Origin != AddedObjectOrigin.None
                || o.Lane < 0 || o.Lane >= chart.KeyCount
                || (o.Type == ManiaObjectType.Tap ? o.EndTime.HasValue : o.EndTime is null || o.EndTime <= o.StartTime)))
            throw new InvalidDataException("An intact chart with canonical objects and timing is required.");

        Fingerprint = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
        KeyCount = chart.KeyCount;
        var timeline = new BeatTimeline(chart.TimingPoints);
        Playable = new(timeline);
        var analysis = new OriginalChartAnalysis(chart, timeline);
        Originals = analysis.Heads.ToImmutableArray();
        originalGeometry = new(KeyCount, Originals);

        // The neighbour-based geometry index assumes a valid, non-overlapping original lane.
        foreach (var lane in analysis.ByLane)
        {
            for (int i = 1; i < lane.Count; i++)
            {
                var previous = lane[i - 1];
                var next = lane[i];
                if (previous.StartBeat == next.StartBeat || previous.EndBeat > next.StartBeat
                    || (previous.EndBeat == next.StartBeat && previous.Object.Type == ManiaObjectType.LongNote
                        && next.Object.Type == ManiaObjectType.Tap))
                    throw new InvalidDataException("Original lane overlap or tap at an LN release.");
                // Original LN->LN contacts are kept untouched as evidence and reported.
                if (previous.EndBeat == next.StartBeat)
                    OriginalZeroGapContacts++;
            }
        }

        var originalGaps = analysis.ByLane.SelectMany(lane =>
            lane.Zip(lane.Skip(1), (previous, next) => next.StartBeat - previous.EndBeat)).Order().ToArray();
        var heads = chart.OriginalObjects.GroupBy(o => o.StartTime).ToDictionary(g => g.Key, g => g.Count());
        var clock = chart.OriginalObjects.Select(o => o.EndTime ?? o.StartTime).Union(heads.Keys).Order().ToArray();
        var clockSet = clock.ToHashSet();
        DurationMilliseconds = clock[^1] - clock[0];
        DurationBeats = Playable.Beat(clock[^1]) - Playable.Beat(clock[0]);

        // Geometric exploration is finite: taps at original heads, and LN between adjacent
        // original clock instants with an original head as start. Evidence can supply other
        // exact transfers; their heads must still be anchored on the original clock.
        var shapes = new Dictionary<Shape, List<Citation>>();
        var adjacentClock = new HashSet<Shape>();
        for (int i = 0; i < clock.Length; i++)
        {
            int time = clock[i];
            if (!heads.ContainsKey(time))
                continue;
            for (int lane = 0; lane < KeyCount; lane++)
            {
                var tap = new Shape(lane, time, null);
                adjacentClock.Add(tap);
                shapes.Add(tap, []);
                if (i + 1 < clock.Length)
                {
                    var ln = new Shape(lane, time, clock[i + 1]);
                    adjacentClock.Add(ln);
                    shapes.Add(ln, []);
                }
            }
        }
        foreach (var row in query(Fingerprint))
        {
            if (row.Citation.ChartFingerprint != Fingerprint || !clockSet.Contains(row.Shape.Head)
                || string.IsNullOrWhiteSpace(row.Citation.Contract) || string.IsNullOrWhiteSpace(row.Citation.Anchor)
                || ((row.Citation.Support is Support.ContextualJoint or Support.StructuralJoint)
                    && row.Citation.Witnesses.IsDefaultOrEmpty))
                throw new InvalidDataException("Unbound query evidence.");
            if (!shapes.TryGetValue(row.Shape, out var citations))
                shapes.Add(row.Shape, citations = []);
            citations.Add(row.Citation);
        }

        // Phase classification describes the intact target. It does not infer AG507 support.
        var phaseByHead = new Dictionary<int, bool>();
        var hasInteriorParent = new Dictionary<int, bool>();
        var lnStarts = chart.OriginalObjects.Where(o => o.EndTime.HasValue).ToLookup(o => o.StartTime);
        var tapHeads = chart.OriginalObjects.Where(o => !o.EndTime.HasValue).Select(o => o.StartTime).ToHashSet();
        var endpointSet = chart.OriginalObjects.Where(o => o.EndTime.HasValue)
            .SelectMany(o => new[] { o.StartTime, o.EndTime!.Value }).ToHashSet();
        var occupancyChanges = new Dictionary<int, int>();
        foreach (var ln in chart.OriginalObjects.Where(o => o.EndTime.HasValue))
        {
            occupancyChanges[ln.StartTime] = occupancyChanges.GetValueOrDefault(ln.StartTime) + 1;
            int end = ln.EndTime!.Value;
            occupancyChanges[end] = occupancyChanges.GetValueOrDefault(end) - 1;
        }
        int active = 0;
        foreach (int t in clock)
        {
            active += occupancyChanges.GetValueOrDefault(t);
            phaseByHead.Add(t, active > 0 || endpointSet.Contains(t));
            hasInteriorParent.Add(t, active > lnStarts[t].Count());
        }

        var legal = ImmutableArray.CreateBuilder<Candidate>();
        var rejected = ImmutableArray.CreateBuilder<(Shape, Relation, ImmutableArray<Citation>)>();
        foreach (var entry in shapes.OrderBy(x => x.Key.Head).ThenBy(x => x.Key.Lane).ThenBy(x => x.Key.Release))
        {
            var shape = entry.Key;
            var beat = Playable.Beat(shape.Head);
            var endBeat = Playable.Beat(shape.Release ?? shape.Head);
            var family = shape.Release.HasValue
                ? (hasInteriorParent[shape.Head] ? Relation.LnLn : Relation.UnscopedLn)
                : !tapHeads.Contains(shape.Head) ? Relation.LnClockOnly
                : phaseByHead[shape.Head] ? Relation.RiceLn : Relation.RiceRice;
            if (timeline.ToTimeMilliseconds(beat) != shape.Head
                || timeline.ToTimeMilliseconds(endBeat) != (shape.Release ?? shape.Head)
                || (shape.Release is int r && r <= shape.Head)
                || !IsLegal(originalGeometry, shape, beat, endBeat, RequiresPositiveReleaseGap))
            {
                GeometricRejections++;
                rejected.Add((shape, family, entry.Value.ToImmutableArray()));
                continue;
            }
            var before = originalGeometry.InspectTapLane(shape.Lane, beat).Previous;
            var after = originalGeometry.InspectTapLane(shape.Lane, endBeat).Next;
            decimal? left = before is null ? null : beat - before.EndBeat;
            decimal? right = after is null ? null : after.StartBeat - endBeat;
            decimal? nearest = left is null ? right : right is null ? left : Math.Min(left.Value, right.Value);
            decimal? rank = nearest is not null && originalGaps.Length != 0
                ? (decimal)UpperBound(originalGaps, nearest.Value) / originalGaps.Length : null;
            // R8: a head-group query owns its own LN contract and does not need an interior parent.
            if (entry.Value.Any(c => c.Family != family
                    && !(shape.Release.HasValue && c.Family == Relation.LnHeadGroup)))
                throw new InvalidDataException("Evidence attested for a different relation family.");
            legal.Add(new(Fingerprint, shape, family, adjacentClock.Contains(shape), entry.Value.ToImmutableArray(),
                nearest, rank, endBeat - beat, heads.GetValueOrDefault(shape.Head)));
        }
        Candidates = legal.ToImmutable();
        Rejected = rejected.ToImmutable();
        Timeline = timeline;
        Analysis = analysis;
        Chart = chart;
    }

    internal LaneGeometryIndex NewGeometry(IEnumerable<TimedManiaObject> additions) =>
        new(KeyCount, Originals.Concat(additions).ToArray());

    internal static bool IsLegal(LaneGeometryIndex geometry, Shape shape, decimal beat, decimal endBeat, bool requirePositiveReleaseGap)
    {
        // Tap legality already demands previous.End < beat (strictly after an LN release)
        // and no same-lane object at the same head.
        if (shape.Release is null)
            return geometry.InspectTapLane(shape.Lane, beat).IsLegal;
        if (!geometry.InspectLnLane(shape.Lane, beat, endBeat).IsLegal)
            return false;
        var next = geometry.InspectTapLane(shape.Lane, endBeat).Next;
        if (!requirePositiveReleaseGap)
            return next?.Object.Type != ManiaObjectType.Tap || next.StartBeat != endBeat;

        // R8: the core LN predicate permits touching. The new engine never generates a
        // same-lane transition after an LN without a strictly positive gap, in either
        // insertion order: no head at a preceding LN release, and no object of any type
        // at the new release. Beats are projected from integer milliseconds, so equality
        // here is equality of materialized times (MaterializedLanes re-checks in ms).
        var previous = geometry.InspectTapLane(shape.Lane, beat).Previous;
        if (previous is not null && previous.Object.Type == ManiaObjectType.LongNote && previous.EndBeat == beat)
            return false;
        return next is null || next.StartBeat != endBeat;
    }

    private static int UpperBound(decimal[] sorted, decimal value)
    {
        int left = 0, right = sorted.Length;
        while (left < right)
        {
            int middle = left + (right - left) / 2;
            if (sorted[middle] <= value)
                left = middle + 1;
            else
                right = middle;
        }
        return left;
    }

    internal static IEnumerable<QueryCandidate> ClearRice(ManiaChart chart, string fingerprint)
    {
        var observation = RiceBasedObservation.Observe(chart);
        foreach (var row in observation.Rows)
        {
            for (int i = 0; i < row.Evidence.Length; i++)
            {
                var proof = new Citation(RiceBasedObservation.Identity, fingerprint, Relation.RiceRice,
                    Support.StructuralJoint, $"clear:{row.Time}", null,
                    [$"original-clear-event:{row.LatestWitnessTimes[i]}"]);
                yield return new(new(row.Evidence[i], row.Time, null), proof);
            }
        }
    }
}
