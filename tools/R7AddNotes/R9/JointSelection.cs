using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// Explicit discrete profiles. They are not calibrated percentages.
// Fidelity decides admission and whether evidence orders the selection:
//   Strict        additions: joint, unique membership, no NONE, no contradiction; cuts: same-lane LN->LN gap.
//   Supported     additions: joint membership (unique or among alternatives); cuts: LN->LN gap in any lane.
//   Exploratory   every legal unit is admissible; evidence tiers order the selection.
//   Unconstrained every legal unit is admissible; evidence is ignored for ordering (integrity still holds).
internal enum FidelityProfile { Strict, Supported, Exploratory, Unconstrained }
// Aggressiveness orders by structural properties evaluated on the mutable output, never as a weighted sum:
//   Restrained  fewer added interactions per net object first, then wider local same-lane gap.
//   Neutral     no structural preference.
//   Intense     more interactions per net object, then narrower local gap, then larger resulting chord.
internal enum AggressivenessProfile { Restrained, Neutral, Intense }
internal enum JointStrategy { EvidenceThenStructure, StructureThenEvidence, EvidenceOnly, StructureOnly, UnbiasedOrder }
internal enum UnitKind { Tap, Ln, Articulation, Conditional }
// How the plan of each size is built before selection (C5). R8SupportSum stays the default for comparability
// with the R9 corpus observation; FlanksFirst is opt-in and has not been evaluated on corpus.
internal enum PlanObjective { R8SupportSum, FlanksFirst }

internal sealed record R9Request(decimal DensityPercent, FidelityProfile Fidelity, AggressivenessProfile Aggressiveness,
    JointStrategy Strategy = JointStrategy.EvidenceThenStructure, bool Articulation = true, bool Conditional = true,
    bool ExclusiveOpportunities = false, PlanObjective Plan = PlanObjective.R8SupportSum)
{
    internal string Name => $"{Fidelity}-{Aggressiveness}-{DensityPercent:0.##}-{Strategy}{(Articulation ? "" : "-noOpen")}{(Conditional ? "" : "-noCond")}{(ExclusiveOpportunities ? "-exclusive" : "")}{(Plan == PlanObjective.FlanksFirst ? "-flanks" : "")}";
}

// A3: an evidence-cited shape that is illegal under the original geometry only because one original hold in
// its own lane covers it, and that a single cut of that hold can free: R < head and last < H. Its evidence is
// the original citation; the segments never teach. Cases with other blockers stay pending (counted).
internal sealed record ConditionalCandidate(Candidate Candidate, string ParentId, ImmutableArray<ArticulationCut> FreeingCuts);

internal sealed record ConditionalCensus(int CitedRejected, int CitedRejectedLn, int SingleOwnHold, int FreedByOneCut,
    int OtherBlockers, int MultipleHolds);

internal sealed class R9Output
{
    private readonly MsLaneState output;
    private readonly Dictionary<string, MsObject> originals;
    private readonly Dictionary<string, (ParentArticulationPlan Plan, ImmutableArray<MsObject> Segments)> plans = new(StringComparer.Ordinal);
    private readonly List<(Candidate Candidate, MsObject Item, string? Via)> additions = [];
    private readonly string fingerprint;
    private int sequence, version;

    internal R9Output(ManiaChart chart, string fingerprint, int budget)
    {
        KeyCount = chart.KeyCount;
        Budget = budget;
        this.fingerprint = fingerprint;
        var original = MaterializedAudit.Originals(chart).ToArray();
        originals = original.ToDictionary(o => o.Id, StringComparer.Ordinal);
        output = new MsLaneState(chart.KeyCount, original);
        OriginalContacts = MaterializedAudit.Audit(chart.KeyCount, original).Length;
    }

    internal int KeyCount { get; }
    internal int Budget { get; }
    internal int Used { get; private set; }
    internal int OriginalContacts { get; }
    internal IEnumerable<MsObject> Output => output.All;
    internal IReadOnlyCollection<MsObject> Originals => originals.Values;
    internal MsLaneState Lanes => output;
    internal IReadOnlyList<(Candidate Candidate, MsObject Item, string? Via)> Additions => additions;
    internal IEnumerable<ParentArticulationPlan> Plans => plans.Values.Select(p => p.Plan);
    internal int CurrentCuts(string parentId) => plans.TryGetValue(parentId, out var p) ? p.Plan.Cuts.Length : 0;
    internal ParentArticulationPlan? CurrentPlan(string parentId) => plans.TryGetValue(parentId, out var p) ? p.Plan : null;

    internal ApplyOutcome TryAdd(Candidate candidate, string? via = null)
    {
        if (candidate.ChartFingerprint != fingerprint)
            return ApplyOutcome.ForeignCandidate;
        if (Used + 1 > Budget)
            return ApplyOutcome.InsufficientBudget;
        var item = new MsObject(candidate.Shape.Lane, candidate.Shape.Head, candidate.Shape.Release, $"a{sequence}", false);
        if (!output.CanPlace(item))
            return ApplyOutcome.GeometryConflict;
        output.Insert(item);
        sequence++;
        Used++;
        additions.Add((candidate, item, via));
        return ApplyOutcome.Applied;
    }

    // Sets the parent's plan to `plan` (first opening or replacement by another validated plan of the same
    // parent). Net cost = new cuts - current cuts. Atomic: on any failure the previous plan is restored.
    internal ApplyOutcome TrySetPlan(ParentArticulationPlan plan)
    {
        if (!originals.TryGetValue(plan.ParentId, out var parent) || !parent.Equals(plan.Parent) || !parent.IsLn)
            return ApplyOutcome.ParentNotOriginal;
        if (!plan.IsWellFormed())
            return ApplyOutcome.MalformedPlan;
        var current = plans.GetValueOrDefault(plan.ParentId);
        int delta = plan.Cuts.Length - (current.Plan?.Cuts.Length ?? 0);
        if (delta <= 0)
            return ApplyOutcome.ParentAlreadyArticulated;
        if (Used + delta > Budget)
            return ApplyOutcome.InsufficientBudget;
        var removed = current.Plan is null ? [parent] : current.Segments;
        foreach (var o in removed)
            output.Remove(o.Id, o.Lane);
        version++;
        var segments = plan.Segments.Select((s, i) => new MsObject(parent.Lane, s.Start, s.End, $"{parent.Id}#v{version}s{i}", false))
            .ToImmutableArray();
        bool ok = segments.All(s => output.CanPlace(s));
        if (ok)
        {
            foreach (var s in segments)
                output.Insert(s);
            ok = MaterializedAudit.Introduced(KeyCount, output.Lane(parent.Lane)).IsEmpty;
            if (!ok)
                foreach (var s in segments)
                    output.Remove(s.Id, s.Lane);
        }
        if (!ok)
        {
            foreach (var o in removed)
                output.Insert(o);
            return ApplyOutcome.GeometryConflict;
        }
        plans[plan.ParentId] = (plan, segments);
        Used += delta;
        return ApplyOutcome.Applied;
    }

    // Plan-conditioned addition: opening and addition are validated as one unit.
    internal ApplyOutcome TryCompound(ParentArticulationPlan plan, Candidate candidate)
    {
        if (CurrentCuts(plan.ParentId) != 0)
            return ApplyOutcome.ParentAlreadyArticulated;
        if (Used + plan.Cuts.Length + 1 > Budget)
            return ApplyOutcome.InsufficientBudget;
        var outcome = TrySetPlan(plan);
        if (outcome != ApplyOutcome.Applied)
            return outcome;
        var add = TryAdd(candidate, plan.ParentId);
        if (add == ApplyOutcome.Applied)
            return add;
        Revert(plan.ParentId);
        return add;
    }

    // Plan-conditioned addition on an already opened parent: the parent's plan is extended (its current cuts
    // are kept, `plan` must contain them) and the addition is validated with the extension as one unit. On any
    // failure the previous plan, its segment ids and the budget are restored exactly.
    internal ApplyOutcome TryExtendCompound(ParentArticulationPlan plan, Candidate candidate)
    {
        if (!plans.TryGetValue(plan.ParentId, out var previous))
            return TryCompound(plan, candidate);
        if (!previous.Plan.Cuts.All(c => plan.Cuts.Any(x => x.Key == c.Key)))
            return ApplyOutcome.MalformedPlan;
        if (Used + plan.Cuts.Length - previous.Plan.Cuts.Length + 1 > Budget)
            return ApplyOutcome.InsufficientBudget;
        var outcome = TrySetPlan(plan);
        if (outcome != ApplyOutcome.Applied)
            return outcome;
        var add = TryAdd(candidate, plan.ParentId);
        if (add == ApplyOutcome.Applied)
            return add;
        var (current, segments) = plans[plan.ParentId];
        foreach (var s in segments)
            output.Remove(s.Id, s.Lane);
        foreach (var s in previous.Segments)
            output.Insert(s);
        plans[plan.ParentId] = previous;
        Used -= current.Cuts.Length - previous.Plan.Cuts.Length;
        return add;
    }

    private void Revert(string parentId)
    {
        var (plan, segments) = plans[parentId];
        foreach (var s in segments)
            output.Remove(s.Id, s.Lane);
        output.Insert(originals[parentId]);
        plans.Remove(parentId);
        Used -= plan.Cuts.Length;
    }

    internal string Fingerprint => string.Join(";", output.All.OrderBy(o => o.Lane).ThenBy(o => o.Start)
        .Select(o => $"{o.Lane},{o.Start},{o.End}"));
}

internal sealed record SelectionTrace(string UnitId, UnitKind Kind, int Cost, EvidenceTier Tier, ApplyOutcome Outcome);

internal sealed record R9Result(R9Request Request, int Requested, R9Output State, ImmutableArray<SelectionTrace> Trace,
    int AdmissibleAdditions, int AdmissibleParents, int AdmissibleConditional, string DeficitCause, int CapacityBound);

// One chart's invariant context: pool, cuts, plans per fidelity, supports. Built once and reused by every
// request; each request gets a fresh mutable output state.
internal sealed class R9Context
{
    internal ManiaChart Chart { get; }
    internal CandidatePool Pool { get; }
    internal ImmutableArray<ArticulationCut> Cuts { get; }
    internal ArticulationEvidence ArticulationEvidence { get; }
    internal RetriggerVocabulary Vocabulary { get; }
    internal ImmutableArray<ConditionalCandidate> Conditional { get; }
    internal ConditionalCensus ConditionalCensus { get; }
    internal Ag507Census Ag507 { get; }
    internal IReadOnlySet<int> ObservedDurationsMs { get; }
    internal IReadOnlySet<string> ContactParents { get; }
    internal ImmutableArray<ArticulationCut> OpenableCuts { get; }
    private readonly Dictionary<string, MsObject> parents;
    private readonly Dictionary<(FidelityProfile, PlanObjective), Dictionary<string, ParentArticulationPlan?[]>> planCache = [];
    private readonly Dictionary<ParentArticulationPlan, PlanSupport> supportCache = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Candidate, SupportProfile> candidateSupport = new(ReferenceEqualityComparer.Instance);

    internal R9Context(ManiaChart chart, bool ag507 = true)
    {
        Chart = chart;
        var timeline = new BeatTimeline(chart.TimingPoints);
        var heads = new HeadGroupIndex(chart);
        var interiors = new InteriorRelationIndex(chart);
        var exposures = new InteriorExposureIndex(chart);
        Vocabulary = new RetriggerVocabulary(chart, timeline);
        Ag507Census census = new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        Pool = new CandidatePool(chart, fp =>
        {
            IEnumerable<QueryCandidate> rows = CandidatePool.ClearRice(chart, fp)
                .Concat(heads.Candidates(fp, LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal))
                .Concat(InteriorSource.Candidates(interiors, exposures, fp));
            if (ag507)
            {
                var (ag, c) = Ag507Source.Query(chart, fp);
                census = c;
                rows = rows.Concat(ag);
            }
            return rows;
        }, requirePositiveReleaseGap: true);
        Ag507 = census;
        Cuts = Articulation.EnumerateCuts(chart, Vocabulary, new());
        ArticulationEvidence = new ArticulationEvidence(chart, Vocabulary);
        ObservedDurationsMs = Articulation.ObservedDurations(chart);
        parents = MaterializedAudit.Originals(chart).Where(o => o.IsLn).ToDictionary(o => o.Id, StringComparer.Ordinal);
        // A parent in an original zero-gap contact cannot be opened: its first or last segment would carry the
        // contact as a non-original object, which the atomic validation (R8 contract) refuses. Kept apart.
        ContactParents = MaterializedAudit.Audit(chart.KeyCount, MaterializedAudit.Originals(chart))
            .Where(c => c.Kind == ContactKind.ZeroGapAfterLnRelease).SelectMany(c => new[] { c.First.Id, c.Second.Id })
            .Where(parents.ContainsKey).ToHashSet(StringComparer.Ordinal);
        OpenableCuts = Cuts.Where(c => !ContactParents.Contains(c.ParentId)).ToImmutableArray();
        (Conditional, ConditionalCensus) = BuildConditional();
    }

    // B6: an opportunity is one query exposure (contract, anchor, parent). Alternatives of one opportunity are
    // ranked by their own donor count (dense rank, 0 = most observed); counts are never compared across
    // opportunities or families. A candidate reached by several routes keeps its best rank.
    private Dictionary<Candidate, (int Rank, string[] Opportunities)>? opportunity;

    internal (int Rank, string[] Opportunities) Opportunity(Candidate c)
    {
        if (opportunity is null)
        {
            opportunity = new(ReferenceEqualityComparer.Instance);
            var rows = Pool.Candidates.Concat(Conditional.Select(x => x.Candidate))
                .SelectMany(cand => cand.Citations.Select(x => (Cand: cand, Key: $"{x.Contract}|{x.Anchor}|{x.Parent}", x.Observations)));
            foreach (var g in rows.GroupBy(r => r.Key))
            {
                var levels = g.Select(r => r.Observations).Distinct().OrderDescending().ToArray();
                foreach (var r in g)
                {
                    int rank = Array.IndexOf(levels, r.Observations);
                    var cur = opportunity.GetValueOrDefault(r.Cand, (int.MaxValue, []));
                    opportunity[r.Cand] = (Math.Min(cur.Item1, rank), [.. cur.Item2, g.Key]);
                }
            }
        }
        return opportunity.GetValueOrDefault(c, (0, []));
    }

    internal Dictionary<(Candidate, FidelityProfile), ParentArticulationPlan?> CompoundCache { get; } = [];
    private readonly Dictionary<string, ulong> hashes = new(StringComparer.Ordinal);
    internal ulong Hash(string unitId) => hashes.TryGetValue(unitId, out var h) ? h
        : hashes[unitId] = JointSelection.StableHash(Pool.Fingerprint, unitId);

    internal SupportProfile Support(Candidate c) =>
        candidateSupport.TryGetValue(c, out var s) ? s : candidateSupport[c] = SupportProfile.Of(c);

    internal PlanSupport Support(ParentArticulationPlan p) =>
        supportCache.TryGetValue(p, out var s) ? s : supportCache[p] = ArticulationEvidence.Describe(p);

    internal MsObject Parent(string id) => parents[id];

    // Cut admission uses transition witnesses. The priority tier can still be partial when the
    // whole articulation lacks joint support. Strict admits different evidence by intervention family.
    internal static bool AdmitsCut(ArticulationCut c, FidelityProfile f) => f switch
    {
        FidelityProfile.Strict => c.HasSameLaneLnToLnGap,
        FidelityProfile.Supported => c.HasLnToLnGap,
        _ => true
    };

    internal bool Admits(Candidate c, FidelityProfile f) => f switch
    {
        FidelityProfile.Strict => R8Composition.Admits(c, R8Fidelity.StrictUnique),
        FidelityProfile.Supported => R8Composition.Admits(c, R8Fidelity.Membership),
        _ => true
    };

    // Best plan per size on admitted cuts; index 0 unused. R8SupportSum: R8 exact DP on the aggregate support
    // (default; it mixes transition classes, see C1). FlanksFirst: exact DP maximizing supported flanks (C2),
    // opt-in; parents above FlankDpMaxCuts cuts keep the R8 plans (declared compute bound, counted).
    internal const int FlankDpMaxCuts = 300;
    internal int FlankDpFallbackParents { get; private set; }

    internal Dictionary<string, ParentArticulationPlan?[]> Plans(FidelityProfile f, PlanObjective objective = PlanObjective.R8SupportSum)
    {
        if (planCache.TryGetValue((f, objective), out var hit))
            return hit;
        var result = new Dictionary<string, ParentArticulationPlan?[]>(StringComparer.Ordinal);
        foreach (var (parentId, usable) in AdmittedCuts(f))
        {
            int max = Articulation.MaxChain(usable);
            ParentArticulationPlan?[] all;
            if (objective == PlanObjective.FlanksFirst && usable.Length <= FlankDpMaxCuts)
                all = ArticulationEvidence.PlanByFlanks(parents[parentId], usable, max, ObservedDurationsMs)
                    .Select(p => p is not null && p.IsWellFormed() ? p : null).ToArray();
            else
            {
                if (objective == PlanObjective.FlanksFirst) FlankDpFallbackParents++;
                all = Articulation.PlanAll(parents[parentId], usable, max, new(max), ObservedDurationsMs);
            }
            if (all.Skip(1).Any(p => p is not null))
                result[parentId] = all;
        }
        return planCache[(f, objective)] = result;
    }

    private readonly Dictionary<FidelityProfile, Dictionary<string, ArticulationCut[]>> admittedCuts = [];

    internal Dictionary<string, ArticulationCut[]> AdmittedCuts(FidelityProfile f) =>
        admittedCuts.TryGetValue(f, out var hit) ? hit
            : admittedCuts[f] = OpenableCuts.Where(c => AdmitsCut(c, f)).GroupBy(c => c.ParentId)
                .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);

    // Best one-cut extension of the current plan among `extra` (current cuts kept): articulation evidence tier,
    // then marginal rank, then the earliest added cut. Validation stays with R9Output.
    internal ParentArticulationPlan? Extension(ParentArticulationPlan current, IEnumerable<ArticulationCut> extra) =>
        extra.Where(c => !current.Cuts.Any(x => x.Key == c.Key))
            .Select(c => (Cut: c, Plan: ParentArticulationPlan.Build(current.Parent, current.Cuts.Append(c), ObservedDurationsMs)))
            .Where(x => x.Plan.IsWellFormed())
            .Select(x => (x.Cut, x.Plan, S: ArticulationEvidence.Describe(x.Plan)))   // not cached: plans are transient
            .OrderBy(x => (int)x.S.Tier).ThenBy(x => x.S.MarginalRank).ThenBy(x => x.Cut.Key)
            .Select(x => x.Plan).FirstOrDefault();

    private (ImmutableArray<ConditionalCandidate>, ConditionalCensus) BuildConditional()
    {
        var originals = new MsLaneState(Chart.KeyCount, MaterializedAudit.Originals(Chart));
        var byParent = OpenableCuts.GroupBy(c => c.ParentId).ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
        var result = ImmutableArray.CreateBuilder<ConditionalCandidate>();
        int cited = 0, citedLn = 0, single = 0, freed = 0, other = 0, multiple = 0;
        foreach (var (shape, family, citations) in Pool.Rejected)
        {
            if (citations.IsDefaultOrEmpty)
                continue;
            cited++;
            if (shape.Release.HasValue) citedLn++;
            var probe = new MsObject(shape.Lane, shape.Head, shape.Release, "probe", false);
            var report = Blockers.Explain(originals, probe);
            if (report.Causes.Length != 1 || report.Causes[0] != BlockerCause.BlockedByOriginalHold)
            {
                other++;
                continue;
            }
            if (report.BlockingIds.Length != 1) { multiple++; continue; }
            single++;
            string parentId = report.BlockingIds[0];
            var parent = parents[parentId];
            if (parent.Lane != shape.Lane || !byParent.TryGetValue(parentId, out var cuts))
                continue;
            int last = shape.Release ?? shape.Head;
            var freeing = cuts.Where(c => c.ReleaseMs < shape.Head && last < c.HeadMs).ToImmutableArray();
            if (freeing.IsEmpty)
                continue;
            freed++;
            // The candidate keeps exactly its original citations; family as classified by the pool.
            var candidate = new Candidate(Pool.Fingerprint, shape, family, false, citations, null, null, 0,
                Chart.OriginalObjects.Count(o => o.StartTime == shape.Head));
            result.Add(new(candidate, parentId, freeing));
        }
        return (result.ToImmutable(), new(cited, citedLn, single, freed, other, multiple));
    }
}

internal static class JointSelection
{
    private sealed class Unit
    {
        internal required int Index { get; init; }
        internal required string Id { get; init; }
        internal required UnitKind Kind { get; init; }
        internal Candidate? Candidate { get; init; }
        internal string? ParentId { get; init; }
        internal ParentArticulationPlan?[]? PlansBySize { get; init; }
        internal ArticulationCut[]? FreeingCuts { get; init; }
        internal ulong Hash { get; init; }
        internal bool Dead { get; set; }
        internal (ParentArticulationPlan Previous, ParentArticulationPlan Extension)? Retry { get; set; }
    }

    // Lexicographic key: declared components in order, then a stable hash (order neutral to time, lane
    // and enumeration), then the index only to make the order total.
    private readonly record struct Key(decimal K1, decimal K2, decimal K3, decimal K4, decimal K5, ulong Hash, int Index) : IComparable<Key>
    {
        public int CompareTo(Key o)
        {
            int c = K1.CompareTo(o.K1); if (c != 0) return c;
            c = K2.CompareTo(o.K2); if (c != 0) return c;
            c = K3.CompareTo(o.K3); if (c != 0) return c;
            c = K4.CompareTo(o.K4); if (c != 0) return c;
            c = K5.CompareTo(o.K5); if (c != 0) return c;
            c = Hash.CompareTo(o.Hash); if (c != 0) return c;
            return Index.CompareTo(o.Index);
        }
    }

    internal static ulong StableHash(string fingerprint, string id) =>
        BitConverter.ToUInt64(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint + "|" + id)), 0);

    internal static R9Result Run(R9Context ctx, R9Request request)
    {
        if (request.DensityPercent < 0 || request.DensityPercent > 100)
            throw new ArgumentOutOfRangeException(nameof(request));
        var pool = ctx.Pool;
        int requested = (int)decimal.Floor(pool.OriginalCount * request.DensityPercent / 100m);
        var state = new R9Output(ctx.Chart, pool.Fingerprint, requested);
        var trace = ImmutableArray.CreateBuilder<SelectionTrace>();
        var fid = request.Fidelity;
        var units = new List<Unit>();
        foreach (var c in pool.Candidates.Where(c => ctx.Admits(c, fid)))
            units.Add(new()
            {
                Index = units.Count, Id = $"add:{c.Shape.Lane}:{c.Shape.Head}:{c.Shape.Release}",
                Kind = c.Shape.Release is null ? UnitKind.Tap : UnitKind.Ln, Candidate = c
            });
        int additions = units.Count;
        var plans = request.Articulation ? ctx.Plans(fid, request.Plan) : [];
        foreach (var (parentId, bySize) in plans.OrderBy(p => p.Key, StringComparer.Ordinal))
            units.Add(new() { Index = units.Count, Id = $"open:{parentId}", Kind = UnitKind.Articulation, ParentId = parentId, PlansBySize = bySize });
        int conditional = 0;
        if (request.Articulation && request.Conditional)
            foreach (var cc in ctx.Conditional.Where(cc => ctx.Admits(cc.Candidate, fid)))
            {
                var freeing = cc.FreeingCuts.Where(c => R9Context.AdmitsCut(c, fid)).ToArray();
                if (freeing.Length == 0)
                    continue;
                conditional++;
                var s = cc.Candidate.Shape;
                units.Add(new()
                {
                    Index = units.Count, Id = $"cond:{s.Lane}:{s.Head}:{s.Release}", Kind = UnitKind.Conditional,
                    Candidate = cc.Candidate, ParentId = cc.ParentId, FreeingCuts = freeing
                });
            }
        units = units.Select(u => new Unit
        {
            Index = u.Index, Id = u.Id, Kind = u.Kind, Candidate = u.Candidate, ParentId = u.ParentId,
            PlansBySize = u.PlansBySize, FreeingCuts = u.FreeingCuts, Hash = ctx.Hash(u.Id)
        }).ToList();

        var timeline = pool.Timeline;
        // Units indexed by lane (additions and conditionals) and by head time, for exact key invalidation.
        var byLane = units.Where(u => u.Candidate is not null).GroupBy(u => u.Candidate!.Shape.Lane)
            .ToDictionary(g => g.Key, g => g.OrderBy(u => u.Candidate!.Shape.Head).ToArray());
        bool dynamic = request.Aggressiveness != AggressivenessProfile.Neutral
            && request.Strategy is not (JointStrategy.EvidenceOnly or JointStrategy.UnbiasedOrder);
        var byHead = new Dictionary<int, List<Unit>>();
        if (dynamic && request.Aggressiveness == AggressivenessProfile.Intense)
        {
            var admitted = ctx.AdmittedCuts(fid);
            foreach (var u in units)
            {
                IEnumerable<int> times = u.Candidate is { } candidate ? [candidate.Shape.Head]
                    : admitted[u.ParentId!].Select(cut => cut.HeadMs).Distinct();
                foreach (int time in times)
                {
                    if (!byHead.TryGetValue(time, out var indexed)) byHead[time] = indexed = [];
                    indexed.Add(u);
                }
            }
        }
        var byOpportunity = new Dictionary<string, List<Unit>>(StringComparer.Ordinal);
        if (request.ExclusiveOpportunities)
            foreach (var u in units.Where(u => u.Candidate is not null))
                foreach (var k in ctx.Opportunity(u.Candidate!).Opportunities)
                {
                    if (!byOpportunity.TryGetValue(k, out var list)) byOpportunity[k] = list = [];
                    list.Add(u);
                }
        var byParent = units.Where(u => u.ParentId is not null).GroupBy(u => u.ParentId!)
            .ToDictionary(g => g.Key, g => g.ToArray(), StringComparer.Ordinal);
        var heads = ctx.Chart.OriginalObjects.GroupBy(o => o.StartTime).ToDictionary(g => g.Key, g => g.Count());
        var addedAtHead = new Dictionary<int, int>();

        ParentArticulationPlan? NextPlan(Unit u)
        {
            var current = state.CurrentPlan(u.ParentId!);
            if (u.Retry is { } retry && ReferenceEquals(retry.Previous, current))
                return retry.Extension;
            u.Retry = null;
            for (int k = (current?.Cuts.Length ?? 0) + 1; k < u.PlansBySize!.Length; k++)
                if (u.PlansBySize[k] is { } p)
                    return p;
            return null;
        }

        // Compound plans depend only on the candidate and the fidelity: cached in the context across runs.
        ParentArticulationPlan? CompoundPlan(Unit u)
        {
            if (ctx.CompoundCache.TryGetValue((u.Candidate!, fid), out var cached))
                return cached;
            // Best single admitted freeing cut by articulation evidence, then the earliest key.
            var parent = ctx.Parent(u.ParentId!);
            return ctx.CompoundCache[(u.Candidate!, fid)] = u.FreeingCuts!.Select(c => ParentArticulationPlan.Build(parent, [c], ctx.ObservedDurationsMs))
                .Where(p => p.IsWellFormed())
                .OrderBy(p => (int)ctx.Support(p).Tier).ThenBy(p => ctx.Support(p).MarginalRank)
                .ThenBy(p => p.Cuts[0].Key).FirstOrDefault();
        }

        bool Placeable(Shape s) => state.Lanes.CanPlace(new MsObject(s.Lane, s.Head, s.Release, "probe", false));

        // One-cut extension of the parent's current plan by one of this unit's freeing cuts.
        ParentArticulationPlan? ExtensionFor(Unit u) =>
            state.CurrentPlan(u.ParentId!) is { } current ? ctx.Extension(current, u.FreeingCuts!) : null;

        ArticulationCut AddedCut(string parentId, ParentArticulationPlan p)
        {
            var current = state.CurrentPlan(parentId);
            return p.Cuts.First(c => current is null || !current.Cuts.Any(x => x.Key == c.Key));
        }

        decimal NearestGap(int lane, int start, int last)
        {
            var list = state.Lanes.Lane(lane);
            int lo = 0, hi = list.Count;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (list[mid].Start < start) lo = mid + 1; else hi = mid; }
            decimal best = decimal.MaxValue;
            decimal sb = timeline.ToBeatDecimal(start), lb = timeline.ToBeatDecimal(last);
            if (lo > 0) best = Math.Min(best, sb - timeline.ToBeatDecimal(list[lo - 1].Last));
            if (lo < list.Count) best = Math.Min(best, timeline.ToBeatDecimal(list[lo].Start) - lb);
            return best;
        }

        Key? KeyOf(Unit u, bool ignoreBudget = false)
        {
            EvidenceTier tier;
            int inner;
            decimal interactions, gap, chord;
            int cost;
            switch (u.Kind)
            {
                case UnitKind.Articulation:
                {
                    var p = NextPlan(u);
                    if (p is null) return null;
                    var s = ctx.Support(p);
                    tier = s.Tier; inner = s.MarginalRank;
                    cost = p.Cuts.Length - state.CurrentCuts(u.ParentId!);
                    interactions = 2m;
                    gap = p.Cuts.Min(c => timeline.ToBeatDecimal(c.HeadMs) - timeline.ToBeatDecimal(c.ReleaseMs));
                    chord = p.Cuts.Max(c => heads.GetValueOrDefault(c.HeadMs) + addedAtHead.GetValueOrDefault(c.HeadMs));
                    break;
                }
                default:
                {
                    var c = u.Candidate!;
                    var s = ctx.Support(c);
                    tier = s.Tier;
                    inner = ctx.Opportunity(c).Rank;
                    var shape = c.Shape;
                    bool ln = shape.Release.HasValue;
                    if (u.Kind == UnitKind.Conditional && state.CurrentCuts(u.ParentId!) == 0)
                    {
                        var p = CompoundPlan(u);
                        if (p is null) return null;
                        var ps = ctx.Support(p);
                        tier = (EvidenceTier)Math.Max((int)tier, (int)ps.Tier);
                        cost = p.Cuts.Length + 1;
                        interactions = (2m * p.Cuts.Length + (ln ? 2 : 1)) / cost;
                        gap = Math.Min(timeline.ToBeatDecimal(shape.Head) - timeline.ToBeatDecimal(p.Cuts[0].ReleaseMs),
                            timeline.ToBeatDecimal(p.Cuts[0].HeadMs) - timeline.ToBeatDecimal(shape.Release ?? shape.Head));
                    }
                    else if (u.Kind == UnitKind.Conditional && !Placeable(shape))
                    {
                        // The parent is open but its current plan does not free this shape: extend the plan.
                        var p = ExtensionFor(u);
                        if (p is null) return null;
                        var added = AddedCut(u.ParentId!, p);
                        tier = (EvidenceTier)Math.Max((int)tier, (int)ctx.ArticulationEvidence.Describe(p).Tier);
                        cost = 2;
                        interactions = (2m + (ln ? 2 : 1)) / cost;
                        gap = Math.Min(timeline.ToBeatDecimal(shape.Head) - timeline.ToBeatDecimal(added.ReleaseMs),
                            timeline.ToBeatDecimal(added.HeadMs) - timeline.ToBeatDecimal(shape.Release ?? shape.Head));
                    }
                    else
                    {
                        cost = 1;
                        interactions = ln ? 2 : 1;
                        gap = NearestGap(shape.Lane, shape.Head, shape.Release ?? shape.Head);
                    }
                    chord = heads.GetValueOrDefault(shape.Head) + addedAtHead.GetValueOrDefault(shape.Head) + 1;
                    break;
                }
            }
            if (!ignoreBudget && cost > state.Budget - state.Used)
                return null;
            bool evidence = fid != FidelityProfile.Unconstrained;
            int ev = evidence ? (int)tier : 0, evInner = evidence ? inner : 0;
            (decimal, decimal, decimal) st = request.Aggressiveness switch
            {
                AggressivenessProfile.Intense => (-interactions, gap, -chord),
                AggressivenessProfile.Restrained => (interactions, -gap, 0m),
                _ => (0m, 0m, 0m)
            };
            return request.Strategy switch
            {
                JointStrategy.EvidenceThenStructure => new(ev, evInner, st.Item1, st.Item2, st.Item3, u.Hash, u.Index),
                JointStrategy.StructureThenEvidence => new(st.Item1, st.Item2, st.Item3, ev, evInner, u.Hash, u.Index),
                JointStrategy.EvidenceOnly => new(ev, evInner, 0, 0, 0, u.Hash, u.Index),
                JointStrategy.StructureOnly => new(0, 0, st.Item1, st.Item2, st.Item3, u.Hash, u.Index),
                _ => new(0, 0, 0, 0, 0, u.Hash, u.Index)
            };
        }

        var queue = new SortedSet<Key>();
        var keys = new Key?[units.Count];
        void Refresh(Unit u)
        {
            if (keys[u.Index] is { } old) queue.Remove(old);
            keys[u.Index] = u.Dead ? null : KeyOf(u);
            if (keys[u.Index] is { } k) queue.Add(k);
        }
        foreach (var u in units) Refresh(u);

        // After inserting an object in a lane, only units between its two neighbours can see a new nearest gap.
        void Touched(int lane, int start)
        {
            if (!byLane.TryGetValue(lane, out var list))
                return;
            var objects = state.Lanes.Lane(lane);
            int i = 0;
            while (i < objects.Count && objects[i].Start < start) i++;
            int from = i > 0 ? objects[i - 1].Last : int.MinValue;
            int to = i + 1 < objects.Count ? objects[i + 1].Start : int.MaxValue;
            int lo = 0, hi = list.Length;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (list[mid].Candidate!.Shape.Head <= from) lo = mid + 1; else hi = mid; }
            for (int j = lo; j < list.Length && list[j].Candidate!.Shape.Head < to; j++)
                if (!list[j].Dead) Refresh(list[j]);
        }

        void ChangeHead(int head, int delta)
        {
            addedAtHead[head] = addedAtHead.GetValueOrDefault(head) + delta;
            if (byHead.TryGetValue(head, out var indexed))
                foreach (var w in indexed)
                    if (!w.Dead) Refresh(w);
        }

        while (state.Used < state.Budget && queue.Count > 0)
        {
            var key = queue.Min;
            queue.Remove(key);
            var u = units[key.Index];
            keys[u.Index] = null;
            // The remaining budget decreases after any successful selection.
            if (KeyOf(u) is not { } currentKey)
                continue;
            if (currentKey != key)
            {
                keys[u.Index] = currentKey;
                queue.Add(currentKey);
                continue;
            }
            ApplyOutcome outcome;
            int before = state.Used;
            EvidenceTier tier;
            switch (u.Kind)
            {
                case UnitKind.Articulation:
                {
                    var p = NextPlan(u)!;
                    tier = ctx.Support(p).Tier;
                    var previousPlan = state.CurrentPlan(u.ParentId!);
                    outcome = state.TrySetPlan(p);
                    // The best plan of the next size may drop a cut that a conditional addition relies on: fall back
                    // to the best one-cut extension of the current plan instead of retiring the parent.
                    if (outcome == ApplyOutcome.GeometryConflict && u.Retry is null && previousPlan is { } current
                        && ctx.AdmittedCuts(fid).TryGetValue(u.ParentId!, out var admitted)
                        && ctx.Extension(current, admitted) is { } extension)
                    {
                        // The extension competes under its own evidence and structural key.
                        u.Retry = (current, extension);
                        Refresh(u);
                        trace.Add(new(u.Id, u.Kind, 0, tier, outcome));
                        continue;
                    }
                    if (outcome == ApplyOutcome.Applied)
                    {
                        // Heads of cuts kept from the previous plan were already counted; a replaced plan's dropped
                        // heads are released.
                        foreach (var c in previousPlan?.Cuts ?? [])
                            if (!p.Cuts.Any(x => x.HeadMs == c.HeadMs)) ChangeHead(c.HeadMs, -1);
                        foreach (var c in p.Cuts)
                            if (previousPlan is null || !previousPlan.Cuts.Any(x => x.HeadMs == c.HeadMs))
                                ChangeHead(c.HeadMs, 1);
                        Refresh(u);
                        // Conditional units of this parent may now be plain additions or invalid compounds.
                        foreach (var w in byParent[u.ParentId!].Where(w => w.Kind == UnitKind.Conditional && !w.Dead))
                            Refresh(w);
                    }
                    else
                        u.Dead = true;
                    break;
                }
                default:
                {
                    var c = u.Candidate!;
                    tier = ctx.Support(c).Tier;
                    if (u.Kind == UnitKind.Conditional && state.CurrentCuts(u.ParentId!) == 0)
                    {
                        var p = CompoundPlan(u)!;
                        outcome = state.TryCompound(p, c);
                        if (outcome == ApplyOutcome.Applied)
                        {
                            ChangeHead(p.Cuts[0].HeadMs, 1);
                            foreach (var w in byParent[u.ParentId!].Where(w => !w.Dead && w != u))
                                Refresh(w);
                        }
                    }
                    else if (u.Kind == UnitKind.Conditional && !Placeable(c.Shape) && ExtensionFor(u) is { } ext)
                    {
                        var added = AddedCut(u.ParentId!, ext);
                        outcome = state.TryExtendCompound(ext, c);
                        if (outcome == ApplyOutcome.Applied)
                        {
                            ChangeHead(added.HeadMs, 1);
                            foreach (var w in byParent[u.ParentId!].Where(w => !w.Dead && w != u))
                                Refresh(w);
                        }
                    }
                    else
                        outcome = state.TryAdd(c, u.Kind == UnitKind.Conditional ? u.ParentId : null);
                    u.Dead = true;
                    Refresh(u);
                    if (outcome == ApplyOutcome.Applied)
                    {
                        ChangeHead(c.Shape.Head, 1);
                        // One addition per opportunity: the other alternatives of the same exposures leave the queue.
                        foreach (var k in request.ExclusiveOpportunities ? ctx.Opportunity(c).Opportunities : [])
                            foreach (var w in byOpportunity[k].Where(w => !w.Dead && w != u))
                            {
                                w.Dead = true;
                                if (keys[w.Index] is { } dead) { queue.Remove(dead); keys[w.Index] = null; }
                            }
                        if (dynamic)
                            Touched(c.Shape.Lane, c.Shape.Head);
                    }
                    break;
                }
            }
            trace.Add(new(u.Id, u.Kind, state.Used - before, tier, outcome));
        }
        // Capacity is exact for unconditional units without opportunity exclusivity. In an extended
        // or restricted universe the numeric reference alone does not establish exhaustion.
        int capacity = Capacity.Additions(units.Take(additions).Select(u => u.Candidate!))
            + (request.Articulation ? Capacity.Plans(ctx.AdmittedCuts(fid).Values.SelectMany(c => c)) : 0);
        bool extended = conditional > 0;
        string cause = state.Used == requested ? "none"
            : state.Used >= capacity ? (extended || request.ExclusiveOpportunities
                ? "atOrAboveUnconditionalCapacity" : "capacityReached")
            : units.Any(u => !u.Dead && KeyOf(u, ignoreBudget: true) is not null
                && KeyOf(u) is null) ? "budgetRestrictedUnitsRemain"
            : request.ExclusiveOpportunities ? "exclusiveOrSelectorBelowCapacity" : "selectorBelowCapacity";
        return new(request, requested, state, trace.ToImmutable(), additions, plans.Count, conditional, cause, capacity);
    }
}

// D4: capacity references. Within one lane, additions conflict only pairwise (b.Start > a.Last is the
// whole rule once each is legal against the originals), so the maximum compatible set is an interval
// scheduling problem solved exactly by earliest-Last greedy. Lanes are independent. Plans never conflict
// with pool-legal additions (segments stay inside the parent interval, outer endpoints fixed), so the
// unconditional capacity is additions + Σ_parents MaxChain. Conditional additions inside opened gaps
// interact with plans; with them the figure is reported as a lower bound of the extended universe.
internal static class Capacity
{
    internal static int Additions(IEnumerable<Candidate> candidates) => candidates
        .GroupBy(c => c.Shape.Lane)
        .Sum(g =>
        {
            int count = 0, last = int.MinValue;
            foreach (var c in g.OrderBy(c => c.Shape.Release ?? c.Shape.Head).ThenBy(c => c.Shape.Head))
                if (c.Shape.Head > last) { count++; last = c.Shape.Release ?? c.Shape.Head; }
            return count;
        });

    internal static int Plans(IEnumerable<ArticulationCut> cuts) =>
        cuts.GroupBy(c => c.ParentId).Sum(g => Articulation.MaxChain(g));
}
