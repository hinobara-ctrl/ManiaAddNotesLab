using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// Fidelity levels of the R8 comparator. StrictUnique preserves the R7 strict query as comparator.
internal enum R8Fidelity { StrictUnique, Membership, PreferJoint, GeometryOnly }
internal enum UnitOrder { AdditionsFirst, PlansFirst }

internal sealed record R8Profile(string Name, decimal DensityPercent, R8Fidelity Fidelity,
    bool Articulation = false, int MaxCutsPerParent = int.MaxValue, UnitOrder Order = UnitOrder.AdditionsFirst,
    Aggressiveness Aggressiveness = Aggressiveness.WiderGapFirst);

internal enum ApplyOutcome
{
    Applied, InsufficientBudget, GeometryConflict, ParentAlreadyArticulated, ParentNotOriginal,
    MalformedPlan, IntroducedContact, ForeignCandidate
}

// Two states: the immutable original evidence and the mutable materialized output. A replaced
// parent stays in the evidence and leaves the output geometry; segments never teach style.
internal sealed class OutputState
{
    private MsLaneState output;
    private readonly Dictionary<string, MsObject> originals;
    private readonly HashSet<string> replaced = new(StringComparer.Ordinal);
    private readonly List<Candidate> additions = [];
    private readonly List<ParentArticulationPlan> plans = [];
    private int sequence;
    private readonly string fingerprint;

    internal OutputState(ManiaChart chart, int budget)
    {
        KeyCount = chart.KeyCount;
        Budget = budget;
        fingerprint = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
        var original = MaterializedAudit.Originals(chart).ToArray();
        originals = original.ToDictionary(o => o.Id, StringComparer.Ordinal);
        output = new MsLaneState(chart.KeyCount, original);
        OriginalContacts = MaterializedAudit.Audit(chart.KeyCount, original).Length;
    }

    internal int KeyCount { get; }
    internal int Budget { get; }
    internal int Used { get; private set; }
    internal int OriginalContacts { get; }
    internal IReadOnlyCollection<MsObject> Originals => originals.Values;
    internal IEnumerable<MsObject> Output => output.All;
    internal ImmutableArray<Candidate> Additions => additions.ToImmutableArray();
    internal ImmutableArray<ParentArticulationPlan> Plans => plans.ToImmutableArray();
    internal string Fingerprint => string.Join(";", output.All.OrderBy(o => o.Lane).ThenBy(o => o.Start)
        .Select(o => $"{o.Lane},{o.Start},{o.End}"));

    internal static MsObject Probe(Candidate c) => new(c.Shape.Lane, c.Shape.Head, c.Shape.Release, "probe", false);

    internal BlockerReport Explain(MsObject candidate) => Blockers.Explain(output, candidate);

    internal ApplyOutcome TryAdd(Candidate candidate)
    {
        if (candidate.ChartFingerprint != fingerprint)
            return ApplyOutcome.ForeignCandidate;
        if (Used >= Budget)
            return ApplyOutcome.InsufficientBudget;
        var item = new MsObject(candidate.Shape.Lane, candidate.Shape.Head, candidate.Shape.Release, $"a{sequence}", false);
        if (!output.CanPlace(item))
            return ApplyOutcome.GeometryConflict;
        output.Insert(item);
        sequence++;
        Used++;
        additions.Add(candidate);
        return ApplyOutcome.Applied;
    }

    // Atomic: either every segment replaces the parent or nothing changes.
    internal ApplyOutcome TryApply(ParentArticulationPlan plan)
    {
        if (plan.NetObjects > Budget - Used)
            return ApplyOutcome.InsufficientBudget;
        if (!originals.TryGetValue(plan.ParentId, out var parent) || !parent.Equals(plan.Parent) || !parent.IsLn)
            return ApplyOutcome.ParentNotOriginal;
        if (replaced.Contains(plan.ParentId))
            return ApplyOutcome.ParentAlreadyArticulated;
        if (!plan.IsWellFormed())
            return ApplyOutcome.MalformedPlan;
        var ignore = new HashSet<string>(StringComparer.Ordinal) { plan.ParentId };
        foreach (var segment in plan.SegmentObjects)
            if (!output.CanPlace(segment, ignore))
                return ApplyOutcome.GeometryConflict;
        // Applied in place and undone on failure: equivalent to staging a copy, without copying the output.
        output.Remove(plan.ParentId, parent.Lane);
        foreach (var segment in plan.SegmentObjects)
            output.Insert(segment);
        if (!MaterializedAudit.Introduced(KeyCount, output.Lane(parent.Lane)).IsEmpty)
        {
            foreach (var segment in plan.SegmentObjects)
                output.Remove(segment.Id, segment.Lane);
            output.Insert(parent);
            return ApplyOutcome.IntroducedContact;
        }
        replaced.Add(plan.ParentId);
        plans.Add(plan);
        Used += plan.NetObjects;
        return ApplyOutcome.Applied;
    }

    // Batch of interventions applied all-or-nothing on a staged copy.
    internal bool TryBatch(IReadOnlyList<object> units)
    {
        if (units.Any(unit => unit is not (Candidate or ParentArticulationPlan)))
            throw new ArgumentException("Unknown unit.", nameof(units));

        var snapshot = (output.Clone(), Used, sequence, additions.Count, plans.Count, replaced.ToArray());
        foreach (var unit in units)
        {
            var outcome = unit switch
            {
                Candidate c => TryAdd(c),
                ParentArticulationPlan p => TryApply(p),
                _ => throw new ArgumentException("Unknown unit.", nameof(units))
            };
            if (outcome != ApplyOutcome.Applied)
            {
                (output, Used, sequence) = (snapshot.Item1, snapshot.Used, snapshot.sequence);
                additions.RemoveRange(snapshot.Item4, additions.Count - snapshot.Item4);
                plans.RemoveRange(snapshot.Item5, plans.Count - snapshot.Item5);
                replaced.Clear();
                replaced.UnionWith(snapshot.Item6);
                return false;
            }
        }
        return true;
    }
}

internal sealed record InteractionMetrics(int Requested, int NetObjects, int Deficit, int AddedTaps, int AddedLongNotes,
    int AddedHeads, int AddedReleases, int AddedInteractions, int AddedRetriggers, int ArticulatedParents,
    int ArticulationCount, long HeldMsDelta, decimal HeldBeatDelta, long OutputHeldMs, int IntroducedContacts,
    int OriginalContacts)
{
    internal static InteractionMetrics Of(OutputState state, BeatTimeline timeline)
    {
        int taps = state.Additions.Count(c => c.Shape.Release is null);
        int lns = state.Additions.Length - taps;
        int cuts = state.Plans.Sum(p => p.Cuts.Length);
        decimal Held(IEnumerable<MsObject> xs) => xs.Where(o => o.IsLn)
            .Sum(o => timeline.ToBeatDecimal(o.End!.Value) - timeline.ToBeatDecimal(o.Start));
        long HeldMs(IEnumerable<MsObject> xs) => xs.Where(o => o.IsLn).Sum(o => (long)(o.End!.Value - o.Start));
        var originalPairs = Retriggers(state.Originals).ToHashSet();
        int retriggers = Retriggers(state.Output).Count(p => !originalPairs.Contains(p));
        return new(state.Budget, state.Used, state.Budget - state.Used, taps, lns, taps + lns + cuts, lns + cuts,
            taps + lns + cuts + lns + cuts, retriggers, state.Plans.Length, cuts,
            HeldMs(state.Output) - HeldMs(state.Originals), Held(state.Output) - Held(state.Originals),
            HeldMs(state.Output), MaterializedAudit.Introduced(state.KeyCount, state.Output).Length, state.OriginalContacts);
    }

    // Same-lane transitions after an LN with a positive gap, keyed by materialized endpoints.
    private static IEnumerable<(int Lane, int Release, int Head)> Retriggers(IEnumerable<MsObject> objects) =>
        objects.GroupBy(o => o.Lane).SelectMany(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1)).Where(p => p.First.IsLn && p.Second.Start > p.First.End)
                .Select(p => (g.Key, p.First.End!.Value, p.Second.Start));
        });
}

internal sealed record R8CompositionResult(R8Profile Profile, InteractionMetrics Metrics,
    ImmutableArray<(Shape Shape, ApplyOutcome Outcome, ImmutableArray<BlockerCause> Causes)> AdditionTrace,
    ImmutableArray<(string ParentId, int Cuts, ApplyOutcome Outcome)> PlanTrace,
    int AdmissibleAdditions, int AdmissiblePlans, string OutputFingerprint)
{
    internal IEnumerable<Shape> Applied => AdditionTrace.Where(x => x.Outcome == ApplyOutcome.Applied).Select(x => x.Shape);
}

internal static class R8Composition
{
    internal static bool Admits(Candidate c, R8Fidelity fidelity) => fidelity switch
    {
        R8Fidelity.StrictUnique => c.HasJoint && !c.HasExplicitNoAddition && !c.HasContradiction
            && c.Citations.Where(x => x.Support is Support.ContextualJoint or Support.StructuralJoint)
                .All(x => x.Membership is MembershipState.NotEvaluated or MembershipState.CandidateObservedUnique),
        R8Fidelity.Membership => c.Citations.Any(x => x.Support is Support.ContextualJoint or Support.StructuralJoint
            && x.Membership is MembershipState.NotEvaluated or MembershipState.CandidateObservedUnique
                or MembershipState.CandidateObservedAmongAlternatives) && !c.HasContradiction,
        _ => true
    };

    internal static bool Admits(ParentArticulationPlan p, R8Fidelity fidelity) => fidelity switch
    {
        R8Fidelity.StrictUnique => p.Cuts.All(c => c.HasSameLaneLnToLnGap),
        R8Fidelity.Membership => p.Cuts.All(c => c.HasLnToLnGap),
        _ => true
    };

    private static int Preference(Candidate c, R8Fidelity fidelity) => fidelity != R8Fidelity.PreferJoint ? 0
        : c.HasContradiction ? 3 : !c.HasJoint ? 2 : c.HasExplicitNoAddition ? 1 : 0;

    // Plans depend on the chart, the cuts and the fidelity of the cut contract, never on the budget
    // order or the other units, so they are computed once and reused across profiles.
    internal sealed class PlanCache(ManiaChart chart, IReadOnlyList<ArticulationCut> cuts)
    {
        private readonly Dictionary<R8Fidelity, (int Cap, ParentArticulationPlan[][] Units)> cache = [];

        internal ParentArticulationPlan[][] Units(R8Fidelity fidelity, int cap)
        {
            if (cache.TryGetValue(fidelity, out var hit) && hit.Cap >= cap)
                return hit.Units.Select(u => u.Where(p => p.NetObjects <= cap).ToArray()).Where(u => u.Length > 0).ToArray();
            var observed = Articulation.ObservedDurations(chart);
            var parents = MaterializedAudit.Originals(chart).Where(o => o.IsLn).ToDictionary(o => o.Id, StringComparer.Ordinal);
            var units = cuts.GroupBy(c => c.ParentId).OrderBy(g => parents[g.Key].Start).ThenBy(g => parents[g.Key].Lane)
                .Select(g =>
                {
                    // Admissibility is checked on cuts before planning so that a strict profile plans
                    // only with cuts it accepts; every size is then an independently validated unit.
                    var usable = g.Where(c => Admits(ParentArticulationPlan.Build(parents[g.Key], [c], observed), fidelity)).ToArray();
                    int max = Math.Min(cap, Articulation.MaxChain(usable));
                    return Articulation.PlanAll(parents[g.Key], usable, max, new(max), observed)
                        .OfType<ParentArticulationPlan>().Where(p => Admits(p, fidelity)).ToArray();
                })
                .Where(u => u.Length > 0).ToArray();
            cache[fidelity] = (cap, units);
            return units;
        }
    }

    internal static R8CompositionResult Run(CandidatePool pool, IReadOnlyList<ArticulationCut> cuts, R8Profile profile,
        PlanCache? plans = null)
    {
        int requested = (int)decimal.Floor(pool.OriginalCount * profile.DensityPercent / 100m);
        var state = new OutputState(pool.Chart, requested);
        var admissible = pool.Candidates.Where(c => Admits(c, profile.Fidelity))
            .OrderBy(c => Preference(c, profile.Fidelity))
            .ThenBy(c => profile.Aggressiveness == Aggressiveness.NarrowerGapFirst
                ? c.NearestGapBeats ?? decimal.MaxValue : -(c.NearestGapBeats ?? decimal.MaxValue))
            .ThenBy(c => c.Shape.Head).ThenBy(c => c.Shape.Lane).ThenBy(c => c.Shape.Release).ToArray();
        // Per parent, every plan size is its own validated unit; units are mutually exclusive.
        var planUnits = !profile.Articulation || requested == 0 ? []
            : (plans ?? new PlanCache(pool.Chart, cuts)).Units(profile.Fidelity, Math.Min(requested, profile.MaxCutsPerParent))
                .Select(u => u.Where(p => p.NetObjects <= requested).ToArray()).Where(u => u.Length > 0).ToArray();

        var additionTrace = ImmutableArray.CreateBuilder<(Shape, ApplyOutcome, ImmutableArray<BlockerCause>)>();
        var planTrace = ImmutableArray.CreateBuilder<(string, int, ApplyOutcome)>();
        void Additions()
        {
            foreach (var c in admissible)
            {
                if (state.Used == state.Budget) break;
                var outcome = state.TryAdd(c);
                additionTrace.Add((c.Shape, outcome, outcome == ApplyOutcome.GeometryConflict
                    ? state.Explain(OutputState.Probe(c)).Causes : []));
            }
        }
        void Plans()
        {
            foreach (var units in planUnits)
            {
                if (state.Used == state.Budget) break;
                // Largest validated plan that fits the remaining budget; never a prefix of a larger plan.
                var fitting = units.Where(p => p.NetObjects <= state.Budget - state.Used).MaxBy(p => p.NetObjects);
                if (fitting is null)
                {
                    planTrace.Add((units[0].ParentId, units.Min(p => p.NetObjects), ApplyOutcome.InsufficientBudget));
                    continue;
                }
                planTrace.Add((fitting.ParentId, fitting.NetObjects, state.TryApply(fitting)));
            }
        }
        if (profile.Order == UnitOrder.PlansFirst) { Plans(); Additions(); }
        else { Additions(); Plans(); }
        return new(profile, InteractionMetrics.Of(state, pool.Timeline), additionTrace.ToImmutable(), planTrace.ToImmutable(),
            admissible.Length, planUnits.Length, state.Fingerprint);
    }
}
