using System.Collections.Immutable;
using System.Globalization;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

internal enum InteriorClass { Contained, EqualEnd, Crossing }
internal enum AnchorKind { None, Head, Release, HeadAndRelease }

// Representations compared in the comparability ablation. Each keeps the whole occurrence as one
// identity; none composes a joint witness from independent pieces.
internal enum InteriorRepresentation
{
    // Q = (parent duration, anchor offset, anchor kind); R = (duration, offset from parent end, lane delta).
    RetrospectiveExactJoint,
    // Same, without anchor kind in Q (declared generalization).
    RetrospectiveNoAnchorKind,
    // R without lane delta: temporal-only, marginal. Never joint.
    RetrospectiveTemporalOnly,
    // Q = (anchor offset, anchor kind); R = (duration, lane delta). No parent duration (future at the
    // anchor); donors must be complete: max(W'.end, P'.end) <= anchor.
    CausalCompleted
}

internal sealed record InteriorOccurrence(MsObject Parent, MsObject Witness, int AnchorMs, decimal ParentBeats,
    decimal OffsetBeats, decimal DurationBeats, decimal EndOffsetBeats, int LaneDelta)
{
    internal InteriorClass Class => EndOffsetBeats < 0 ? InteriorClass.Contained
        : EndOffsetBeats == 0 ? InteriorClass.EqualEnd : InteriorClass.Crossing;
    internal int CompletedMs => Math.Max(Parent.End!.Value, Witness.End!.Value);
}

internal sealed record InteriorProposal(MsObject Parent, int AnchorMs, AnchorKind AnchorKind, int Lane, int ReleaseMs,
    decimal DurationBeats, InteriorClass? Class, InteriorRepresentation Representation, EvidenceProperties Evidence)
{
    internal Shape Shape => new(Lane, AnchorMs, ReleaseMs);
}

internal sealed class InteriorRelationIndex
{
    private readonly ManiaChart chart;
    private readonly BeatTimeline timeline;
    private readonly MsObject[] objects;
    private readonly ImmutableArray<InteriorOccurrence> occurrences;
    private readonly Dictionary<int, List<MsObject>> startsAt;
    private readonly Dictionary<int, List<MsObject>> endsAt;
    private readonly Dictionary<string, MsObject> byId;

    internal ImmutableArray<InteriorOccurrence> Occurrences => occurrences;

    internal InteriorRelationIndex(ManiaChart chart)
    {
        this.chart = chart;
        timeline = new BeatTimeline(chart.TimingPoints);
        objects = MaterializedAudit.Originals(chart).ToArray();
        byId = objects.ToDictionary(o => o.Id, StringComparer.Ordinal);
        startsAt = objects.GroupBy(o => o.Start).ToDictionary(g => g.Key, g => g.ToList());
        endsAt = objects.Where(o => o.IsLn).GroupBy(o => o.End!.Value).ToDictionary(g => g.Key, g => g.ToList());
        var lns = objects.Where(o => o.IsLn).OrderBy(o => o.Start).ToArray();
        var builder = ImmutableArray.CreateBuilder<InteriorOccurrence>();
        foreach (var parent in lns)
        {
            int lo = LowerBound(lns, parent.Start + 1);
            for (int i = lo; i < lns.Length && lns[i].Start < parent.End; i++)
            {
                var w = lns[i];
                if (w.Lane == parent.Lane)
                    continue;
                builder.Add(Occurrence(parent, w.Start, w.End!.Value, w.Lane, w));
            }
        }
        occurrences = builder.ToImmutable();
    }

    private InteriorOccurrence Occurrence(MsObject parent, int anchor, int release, int lane, MsObject witness)
    {
        var ps = timeline.ToBeatDecimal(parent.Start);
        var pe = timeline.ToBeatDecimal(parent.End!.Value);
        var a = timeline.ToBeatDecimal(anchor);
        var r = timeline.ToBeatDecimal(release);
        return new(parent, witness, anchor, pe - ps, a - ps, r - a, r - pe, lane - parent.Lane);
    }

    // Kind of the anchor as observable without the witness (and without hidden ids).
    internal AnchorKind KindAt(int anchor, MsObject parent, ISet<string>? excluded)
    {
        bool head = startsAt.TryGetValue(anchor, out var s) && s.Any(o => o.Id != parent.Id && excluded?.Contains(o.Id) != true);
        bool release = endsAt.TryGetValue(anchor, out var e) && e.Any(o => o.Id != parent.Id && excluded?.Contains(o.Id) != true);
        return (head, release) switch
        {
            (true, true) => AnchorKind.HeadAndRelease,
            (true, false) => AnchorKind.Head,
            (false, true) => AnchorKind.Release,
            _ => AnchorKind.None
        };
    }

    private static string Q(InteriorRepresentation rep, decimal parentBeats, decimal offset, AnchorKind kind) => rep switch
    {
        InteriorRepresentation.RetrospectiveNoAnchorKind => Inv($"{parentBeats:G29}/{offset:G29}"),
        InteriorRepresentation.CausalCompleted => Inv($"{offset:G29}/{kind}"),
        _ => Inv($"{parentBeats:G29}/{offset:G29}/{kind}")
    };

    private static string R(InteriorRepresentation rep, decimal duration, decimal endOffset, int laneDelta) => rep switch
    {
        InteriorRepresentation.RetrospectiveTemporalOnly => Inv($"{duration:G29}/{endOffset:G29}"),
        InteriorRepresentation.CausalCompleted => Inv($"{duration:G29}/{laneDelta}"),
        _ => Inv($"{duration:G29}/{endOffset:G29}/{laneDelta}")
    };

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    private readonly Dictionary<InteriorRepresentation, Dictionary<string, List<(InteriorOccurrence Occurrence, string Result)>>> index = [];

    private Dictionary<string, List<(InteriorOccurrence, string)>> Index(InteriorRepresentation rep)
    {
        if (index.TryGetValue(rep, out var built))
            return built;
        built = new(StringComparer.Ordinal);
        foreach (var o in occurrences)
        {
            var kind = KindAt(o.AnchorMs, o.Parent, new HashSet<string> { o.Witness.Id });
            var q = Q(rep, o.ParentBeats, o.OffsetBeats, kind);
            if (!built.TryGetValue(q, out var list)) built[q] = list = [];
            list.Add((o, R(rep, o.DurationBeats, o.EndOffsetBeats, o.LaneDelta)));
        }
        return index[rep] = built;
    }

    // Identities that depend on a hidden witness: itself, objects starting or releasing at its
    // release in other lanes (release chord), and its next object in its own lane.
    private Dictionary<string, string>? nextInLane;

    internal ISet<string> DependentIdentities(MsObject witness)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal) { witness.Id };
        foreach (var o in startsAt.GetValueOrDefault(witness.End!.Value) ?? []) ids.Add(o.Id);
        foreach (var o in endsAt.GetValueOrDefault(witness.End!.Value) ?? []) ids.Add(o.Id);
        nextInLane ??= objects.GroupBy(o => o.Lane).SelectMany(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1), (a, b) => (a.Id, b.Id));
        }).ToDictionary(x => x.Item1, x => x.Item2, StringComparer.Ordinal);
        if (nextInLane.TryGetValue(witness.Id, out var next)) ids.Add(next);
        return ids;
    }

    // Observed results for target parent/anchor under a representation, after exclusions.
    private (Dictionary<string, List<InteriorOccurrence>> Results, int SameParent) Observed(InteriorRepresentation rep,
        MsObject parent, int anchor, AnchorKind kind, ISet<string> excluded, bool allowSameParent)
    {
        var ps = timeline.ToBeatDecimal(parent.Start);
        var parentBeats = rep == InteriorRepresentation.CausalCompleted ? 0m : timeline.ToBeatDecimal(parent.End!.Value) - ps;
        var q = Q(rep, parentBeats, timeline.ToBeatDecimal(anchor) - ps, kind);
        var results = new Dictionary<string, List<InteriorOccurrence>>(StringComparer.Ordinal);
        int sameParent = 0;
        foreach (var (o, r) in Index(rep).GetValueOrDefault(q) ?? [])
        {
            if (excluded.Contains(o.Witness.Id) || excluded.Contains(o.Parent.Id))
                continue;
            if (o.Parent.Id == parent.Id)
            {
                sameParent++;
                if (!allowSameParent) continue;
            }
            if (rep == InteriorRepresentation.CausalCompleted && o.CompletedMs > anchor)
                continue;
            if (!results.TryGetValue(r, out var list)) results[r] = list = [];
            list.Add(o);
        }
        return (results, sameParent);
    }

    // Generative enumeration without legacy caps: every original parent, every original clock instant
    // strictly inside it with an observable anchor, every observed result. No minimum duration,
    // no per-parent cap, no context minimum.
    internal ImmutableArray<InteriorProposal> Propose(InteriorRepresentation rep, bool allowSameParent = false)
    {
        if (rep == InteriorRepresentation.RetrospectiveTemporalOnly)
            throw new ArgumentException("Temporal-only evidence has no lane and proposes no shape.", nameof(rep));
        var clock = startsAt.Keys.Union(endsAt.Keys).Order().ToArray();
        var result = ImmutableArray.CreateBuilder<InteriorProposal>();
        foreach (var parent in objects.Where(o => o.IsLn))
        {
            for (int i = LowerBound(clock, parent.Start + 1); i < clock.Length && clock[i] < parent.End; i++)
            {
                int anchor = clock[i];
                var kind = KindAt(anchor, parent, null);
                var excluded = new HashSet<string>(StringComparer.Ordinal);
                var (observed, sameParent) = Observed(rep, parent, anchor, kind, excluded, allowSameParent);
                if (observed.Count == 0)
                    continue;
                var anchorBeat = timeline.ToBeatDecimal(anchor);
                foreach (var (r, donors) in observed.OrderBy(x => x.Key, StringComparer.Ordinal))
                {
                    var sample = donors[0];
                    int lane = parent.Lane + sample.LaneDelta;
                    if (lane < 0 || lane >= chart.KeyCount)
                        continue;
                    int release = timeline.ToTimeMilliseconds(anchorBeat + sample.DurationBeats);
                    bool exact = timeline.ToBeatDecimal(release) - anchorBeat == sample.DurationBeats && release > anchor;
                    InteriorClass? cls = rep == InteriorRepresentation.CausalCompleted ? null
                        : release < parent.End ? InteriorClass.Contained
                        : release == parent.End ? InteriorClass.EqualEnd : InteriorClass.Crossing;
                    var evidence = new EvidenceProperties(
                        exact ? MembershipOf.Classify(observed.Keys, r) : MembershipState.UnresolvableExactIdentity,
                        rep == InteriorRepresentation.CausalCompleted ? R8Scope.Causal : R8Scope.RetrospectiveChartLocal,
                        Q(rep, sample.ParentBeats, sample.OffsetBeats, kind), r, donors.Count,
                        donors.Select(d => d.Parent.Id).Distinct().Count(), observed.Count, 0,
                        donors.Select(d => d.Witness.Id).Distinct().Order(StringComparer.Ordinal).ToImmutableArray(),
                        donors.All(d => d.Parent.Id == parent.Id));
                    result.Add(new(parent, anchor, kind, lane, release, sample.DurationBeats, cls, rep, evidence));
                }
                _ = sameParent;
            }
        }
        return result.ToImmutable();
    }

    // Reconstruction: hide each original witness and every identity that depends on it.
    internal ReconstructionSummary Reconstruct(InteriorRepresentation rep, InteriorClass? only = null, bool allowSameParent = false)
    {
        var states = new List<MembershipState>();
        foreach (var o in occurrences)
        {
            if (only is InteriorClass c && o.Class != c)
                continue;
            var hidden = DependentIdentities(o.Witness);
            if (rep != InteriorRepresentation.CausalCompleted)
            {
                // Every retrospective query observes the parent release. Exclude its
                // dependent identities regardless of the hidden witness family.
                hidden.UnionWith(DependentIdentities(o.Parent).Where(id => id != o.Parent.Id));
            }
            var kind = KindAt(o.AnchorMs, o.Parent, hidden);
            if (kind == AnchorKind.None)
            {
                // The anchor exists only through the hidden witness: not on the remaining clock.
                states.Add(MembershipState.UnresolvableExactIdentity);
                continue;
            }
            var (observed, _) = Observed(rep, o.Parent, o.AnchorMs, kind, hidden, allowSameParent);
            states.Add(MembershipOf.Classify(observed.Keys, R(rep, o.DurationBeats, o.EndOffsetBeats, o.LaneDelta)));
        }
        return ReconstructionSummary.From($"interior/{rep}{(only is null ? "" : "/" + only)}",
            rep == InteriorRepresentation.CausalCompleted ? R8Scope.Causal : R8Scope.RetrospectiveChartLocal, states);
    }

    // R9 selection study: the same hidden set and observation as Reconstruct, exposing the donors per result.
    internal (ISet<string> Hidden, AnchorKind Kind, Dictionary<string, List<InteriorOccurrence>> Results, string Answer) Holdout(
        InteriorOccurrence o, InteriorRepresentation rep)
    {
        // The causal R9 holdout cannot infer an identity mask from the hidden LN's future release.
        var hidden = rep == InteriorRepresentation.CausalCompleted
            ? new HashSet<string>(StringComparer.Ordinal) { o.Witness.Id }
            : DependentIdentities(o.Witness);
        if (rep != InteriorRepresentation.CausalCompleted)
            hidden.UnionWith(DependentIdentities(o.Parent).Where(id => id != o.Parent.Id));
        var kind = KindAt(o.AnchorMs, o.Parent, hidden);
        var results = kind == AnchorKind.None ? new Dictionary<string, List<InteriorOccurrence>>(StringComparer.Ordinal)
            : Observed(rep, o.Parent, o.AnchorMs, kind, hidden, false).Results;
        return (hidden, kind, results, R(rep, o.DurationBeats, o.EndOffsetBeats, o.LaneDelta));
    }

    internal IEnumerable<QueryCandidate> Candidates(string fingerprint, InteriorRepresentation rep, bool allowSameParent = false)
    {
        foreach (var p in Propose(rep, allowSameParent))
            if (p.Evidence.Membership != MembershipState.UnresolvableExactIdentity)
                yield return new(p.Shape, new($"r8.interior.{rep}".ToLowerInvariant(), fingerprint, Relation.LnLn,
                    Support.ContextualJoint, $"anchor:{p.AnchorMs}", p.Parent.Id, p.Evidence.JointWitnessIds,
                    false, p.Evidence.Membership, p.Evidence.Competition, p.Evidence.Scope, Multiplicity: p.Evidence.Multiplicity));
    }

    private static int LowerBound(MsObject[] sorted, int start)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid].Start < start) lo = mid + 1; else hi = mid; }
        return lo;
    }

    private static int LowerBound(int[] sorted, int value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid] < value) lo = mid + 1; else hi = mid; }
        return lo;
    }
}
