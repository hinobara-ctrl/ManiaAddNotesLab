using System.Collections.Immutable;
using System.Globalization;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// NONE is a property of an exposure contract. NotEvaluated means the contract defines no comparable
// exposure; it never means "no NONE was observed" and never authorizes an addition by itself.
internal enum NoneState { NotEvaluated, NotObserved, ObservedWithoutCompetitors, Competing }

// Ordinal evidence classes shared by every family. They compare the *kind* of support, never witness
// counts across families with different exposures. Lower is stronger. GeometryOnly has no evidence.
internal enum EvidenceTier { JointMemberClean = 0, JointMemberWithNone = 1, MarginalOrPartial = 2, GeometryOnly = 3 }

// Support of one intervention, kept as separate properties (A2). Witness counts are per route; the
// union is deduplicated, so a shape reached by two mechanisms with the same witnesses does not count
// twice, and SharedWitnessAcrossRoutes flags that the routes are not independent observations.
internal sealed record SupportProfile(
    bool Joint, bool Contextual, bool Contradiction, MembershipState Membership,
    ImmutableArray<string> Contracts, int Routes, int DistinctWitnesses, int WitnessReferences,
    bool SharedWitnessAcrossRoutes, int MaxObservationsInOneRoute, int MaxCompetition,
    NoneState None, int NoneMultiplicity, bool HasCausalRoute, bool HasRetrospectiveRoute)
{
    internal static readonly SupportProfile Empty = new(false, false, false, MembershipState.NotEvaluated, [], 0, 0, 0,
        false, 0, 0, NoneState.NotEvaluated, -1, false, false);

    internal bool IsMember => Membership is MembershipState.CandidateObservedUnique
        or MembershipState.CandidateObservedAmongAlternatives;

    internal EvidenceTier Tier => !Joint || Contradiction ? (Routes > 0 ? EvidenceTier.MarginalOrPartial : EvidenceTier.GeometryOnly)
        : !(IsMember || Membership == MembershipState.NotEvaluated) ? EvidenceTier.MarginalOrPartial
        : None is NoneState.Competing ? EvidenceTier.JointMemberWithNone
        : EvidenceTier.JointMemberClean;

    internal static SupportProfile Of(Candidate candidate)
    {
        var citations = candidate.Citations;
        if (citations.IsDefaultOrEmpty)
            return Empty;
        var joint = citations.Where(c => c.Support is Support.ContextualJoint or Support.StructuralJoint).ToArray();
        var all = citations.SelectMany(c => c.Witnesses.IsDefault ? [] : c.Witnesses.AsEnumerable()).ToArray();
        int distinct = all.Distinct(StringComparer.Ordinal).Count();
        // Best membership among joint routes: Unique > AmongAlternatives > NotEvaluated > others.
        static int Rank(MembershipState m) => m switch
        {
            MembershipState.CandidateObservedUnique => 0,
            MembershipState.CandidateObservedAmongAlternatives => 1,
            MembershipState.NotEvaluated => 2,
            _ => 3
        };
        var membership = joint.Length == 0 ? MembershipState.NotEvaluated
            : joint.Select(c => c.Membership).MinBy(Rank);
        var evaluatedNone = citations.Where(c => c.NoneMultiplicity >= 0).ToArray();
        int noneMultiplicity = evaluatedNone.Length == 0 ? -1 : evaluatedNone.Max(c => c.NoneMultiplicity);
        var none = evaluatedNone.Length == 0 ? NoneState.NotEvaluated
            : noneMultiplicity == 0 ? NoneState.NotObserved
            : evaluatedNone.Any(c => c.NoneMultiplicity > 0 && c.Observations > 0) ? NoneState.Competing
            : NoneState.ObservedWithoutCompetitors;
        return new(joint.Length > 0, citations.Any(c => c.Support == Support.ContextualJoint), candidate.HasContradiction,
            membership, citations.Select(c => c.Contract).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToImmutableArray(),
            citations.Length, distinct, all.Length, citations.Length > 1 && distinct < all.Length,
            citations.Max(c => c.Observations), citations.Max(c => c.AlternativeCount), none, noneMultiplicity,
            citations.Any(c => c.Scope == R8Scope.Causal),
            citations.Any(c => c.Scope == R8Scope.RetrospectiveChartLocal));
    }
}

// A1: AG507 (R6 MixedEngine, MixedIntactOnly) as a causal Rice-LN source for the R8 pool. Interiors with
// Rice and LN endpoints with Rice stay separate populations; LN-only instants are not queried here and
// are reported as not evaluated (a different contract). U strict is a property, not an admission gate.
internal sealed record Ag507Census(int Offered, int InScope, int Saturated, int Eligible, int WithDonor, int NoneOnly,
    int NoneCompeting, int StrictU, int SingletonDeltas, int EndpointEvents, int InteriorEvents, int LnOnlyNotEvaluated,
    int ClearRiceOutOfScope, int PhaseDisagreements);

internal static class Ag507Source
{
    internal const string Contract = "r9.ag507.mixed-intact.causal";

    internal static (ImmutableArray<QueryCandidate> Rows, Ag507Census Census) Query(ManiaChart chart, string fingerprint)
    {
        var report = RiceLnGenerativeQuery.EvaluateIntactChart(chart, RiceLnGenerativeScope.MixedIntactOnly,
            RiceLnWitnessDetailMode.FullWitnessArrays);
        if (report.ChartFingerprint != fingerprint)
            throw new InvalidDataException("AG507 fingerprint differs from the pool.");
        // The pool classifies a tap head as Rice-LN when an LN is active or has an endpoint at it.
        var phase = PhaseInstants(chart);
        var rows = ImmutableArray.CreateBuilder<QueryCandidate>();
        int offered = 0, inScope = 0, saturated = 0, eligible = 0, withDonor = 0, noneOnly = 0, noneCompeting = 0,
            strict = 0, deltas = 0, endpoint = 0, interior = 0, lnOnly = 0, clear = 0, disagreements = 0;
        foreach (var row in report.Events)
        {
            offered++;
            switch (row.PopulationKind)
            {
                case RiceLnIntactPopulationKind.AnchoredLnOnlyIntactEmptyTap: lnOnly++; continue;
                case RiceLnIntactPopulationKind.LnFreeIntactRice: clear++; continue;
            }
            if (!row.InExecutedQueryScope)
                continue;
            inScope++;
            if (row.PopulationKind == RiceLnIntactPopulationKind.AnchoredMixedRiceLn) endpoint++; else interior++;
            if (row.GeometricallyLegalNewTapLanes.IsEmpty) { saturated++; continue; }
            eligible++;
            if (row.TotalComparableJointDonors > 0) withDonor++;
            if (row.ContextState == RiceLnGenerativeContextState.ExplicitEmptyAdditionOnly) noneOnly++;
            if (row.ContextState == RiceLnGenerativeContextState.EmptyCompetesWithNonEmptyAdditions) noneCompeting++;
            if (row.ConservativeStrictSingleTapLane.HasValue) strict++;
            if (!phase.Contains(row.TimeMs))
            {
                disagreements++;
                continue;
            }
            var none = row.JointAlternatives.SingleOrDefault(a => a.IsExplicitEmptyDelta);
            foreach (var alt in row.JointAlternatives.Where(a => a.DeltaCardinality == 1 && a.IsGeometricallyLegalOnFullOriginalChart))
            {
                if (alt.LastWitnessTimeMs >= row.TimeMs)
                    throw new InvalidDataException("AG507 donor is not causal.");
                deltas++;
                int lane = alt.AddedTapLanes.Single();
                var witnesses = alt.FullWitnessTimesMs is { } times
                    ? times.Select(t => string.Create(CultureInfo.InvariantCulture, $"ag507-donor:{t}")).ToImmutableArray()
                    : [$"ag507-trace:{alt.WitnessTraceDigestSha256}"];
                var membership = row.JointAlternatives.Length == 1 ? MembershipState.CandidateObservedUnique
                    : MembershipState.CandidateObservedAmongAlternatives;
                var population = row.PopulationKind == RiceLnIntactPopulationKind.AnchoredMixedRiceLn ? "endpoint" : "interior";
                rows.Add(new(new(lane, row.TimeMs, null), new(Contract, fingerprint, Relation.RiceLn, Support.ContextualJoint,
                    string.Create(CultureInfo.InvariantCulture, $"{population}:{row.TimeMs}"), null, witnesses,
                    ExplicitNoAddition: none is not null, membership, row.JointAlternatives.Length, R8Scope.Causal,
                    NoneMultiplicity: row.ExplicitEmptyDeltaDonorMultiplicity, Multiplicity: alt.DonorMultiplicity)));
            }
        }
        return (rows.ToImmutable(), new(offered, inScope, saturated, eligible, withDonor, noneOnly, noneCompeting, strict,
            deltas, endpoint, interior, lnOnly, clear, disagreements));
    }

    private static HashSet<int> PhaseInstants(ManiaChart chart)
    {
        var result = new HashSet<int>();
        var lns = chart.OriginalObjects.Where(o => o.EndTime.HasValue).ToArray();
        var endpoints = lns.SelectMany(o => new[] { o.StartTime, o.EndTime!.Value }).ToHashSet();
        var taps = chart.OriginalObjects.Where(o => !o.EndTime.HasValue).Select(o => o.StartTime).Distinct().Order().ToArray();
        var starts = lns.Select(o => o.StartTime).Order().ToArray();
        var ends = lns.Select(o => o.EndTime!.Value).Order().ToArray();
        foreach (int t in taps)
        {
            // Active over [start, end): same convention as the pool's occupancy sweep.
            int active = Upper(starts, t) - Upper(ends, t);
            if (active > 0 || endpoints.Contains(t))
                result.Add(t);
        }
        return result;
    }

    private static int Upper(int[] sorted, int value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid] <= value) lo = mid + 1; else hi = mid; }
        return lo;
    }
}

// C4: exposure contract for interior LN opportunities. The exposure event is (parent, original clock
// instant strictly inside it with an observable anchor), defined without looking at the answer. Its
// key is the retrospective exact query Q (parent beats, offset beats, anchor kind), where the anchor
// kind excludes every LN that starts at that instant inside the parent in another lane (the possible
// answers). A positive exposure has at least one such LN; an empty one records NONE. Exposures whose
// anchor exists only through the answers (kind None) are not exposures. Same-parent donors are
// excluded, as in the R8 interior query.
internal sealed class InteriorExposureIndex
{
    private readonly Dictionary<string, int> total = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> empty = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Q, string Parent), (int Total, int Empty)> byParent = [];

    private readonly List<(string Q, string Parent, string[] Answers)> exposures = [];
    private readonly Dictionary<string, List<int>> byWitness = new(StringComparer.Ordinal);

    internal int Exposures { get; }
    internal int EmptyExposures { get; }
    internal int ExcludedAnswerOnlyAnchors { get; }

    internal InteriorExposureIndex(ManiaChart chart)
    {
        var timeline = new BeatTimeline(chart.TimingPoints);
        var objects = MaterializedAudit.Originals(chart).ToArray();
        var startsAt = objects.GroupBy(o => o.Start).ToDictionary(g => g.Key, g => g.ToArray());
        var endsAt = objects.Where(o => o.IsLn).GroupBy(o => o.End!.Value).ToDictionary(g => g.Key, g => g.ToArray());
        var clock = startsAt.Keys.Union(endsAt.Keys).Order().ToArray();
        foreach (var parent in objects.Where(o => o.IsLn))
        {
            var ps = timeline.ToBeatDecimal(parent.Start);
            var parentBeats = timeline.ToBeatDecimal(parent.End!.Value) - ps;
            for (int i = Lower(clock, parent.Start + 1); i < clock.Length && clock[i] < parent.End; i++)
            {
                int a = clock[i];
                var answers = (startsAt.GetValueOrDefault(a) ?? []).Where(o => o.IsLn && o.Lane != parent.Lane).ToArray();
                bool head = (startsAt.GetValueOrDefault(a) ?? []).Any(o => o.Id != parent.Id && !answers.Contains(o));
                bool release = (endsAt.GetValueOrDefault(a) ?? []).Any(o => o.Id != parent.Id);
                var kind = (head, release) switch
                {
                    (true, true) => AnchorKind.HeadAndRelease, (true, false) => AnchorKind.Head,
                    (false, true) => AnchorKind.Release, _ => AnchorKind.None
                };
                if (kind == AnchorKind.None)
                {
                    ExcludedAnswerOnlyAnchors++;
                    continue;
                }
                string q = Key(parentBeats, timeline.ToBeatDecimal(a) - ps, kind);
                bool isEmpty = answers.Length == 0;
                foreach (var w in answers)
                {
                    if (!byWitness.TryGetValue(w.Id, out var list)) byWitness[w.Id] = list = [];
                    list.Add(exposures.Count);
                }
                exposures.Add((q, parent.Id, answers.Select(w => w.Id).ToArray()));
                Exposures++;
                total[q] = total.GetValueOrDefault(q) + 1;
                var p = byParent.GetValueOrDefault((q, parent.Id));
                byParent[(q, parent.Id)] = (p.Total + 1, p.Empty + (isEmpty ? 1 : 0));
                if (isEmpty)
                {
                    EmptyExposures++;
                    empty[q] = empty.GetValueOrDefault(q) + 1;
                }
            }
        }
    }

    internal static string Key(decimal parentBeats, decimal offsetBeats, AnchorKind kind) =>
        string.Create(CultureInfo.InvariantCulture, $"{parentBeats:G29}/{offsetBeats:G29}/{kind}");

    // Comparable exposures and NONE observations for a target parent, excluding the parent's own exposures.
    internal (int Exposures, int None) Lookup(string q, string parentId)
    {
        var own = byParent.GetValueOrDefault((q, parentId));
        return (total.GetValueOrDefault(q) - own.Total, empty.GetValueOrDefault(q) - own.Empty);
    }

    // C4 admission reconstruction: for every exposure, hide its own parent's exposures and every other
    // exposure that shares one of its answer LNs (they would reveal the answer), then compare the remaining
    // positive and empty exposures of the same Q. Removed exposures are not re-counted as NONE (conservative).
    // Majority rule with ties scored 0.5; the always-add and always-NONE controls use the same population.
    internal object AdmissionStudy()
    {
        int comparable = 0, positives = 0;
        double majority = 0, alwaysAdd = 0, alwaysNone = 0;
        int noneDominantAmongPositives = 0;
        for (int i = 0; i < exposures.Count; i++)
        {
            var (q, parent, answers) = exposures[i];
            var own = byParent[(q, parent)];
            int tot = total[q] - own.Total, emp = empty.GetValueOrDefault(q) - own.Empty;
            var shared = answers.SelectMany(w => byWitness[w]).Distinct()
                .Where(j => exposures[j].Q == q && exposures[j].Parent != parent).Count();
            tot -= shared;
            int pos = tot - emp;
            if (tot <= 0)
                continue;
            comparable++;
            bool truthAdd = answers.Length > 0;
            if (truthAdd) positives++;
            double predictAdd = pos > emp ? 1 : pos == emp ? 0.5 : 0;
            majority += truthAdd ? predictAdd : 1 - predictAdd;
            alwaysAdd += truthAdd ? 1 : 0;
            alwaysNone += truthAdd ? 0 : 1;
            if (truthAdd && emp > pos) noneDominantAmongPositives++;
        }
        return new
        {
            exposures = Exposures, emptyExposures = EmptyExposures, excludedAnswerOnlyAnchors = ExcludedAnswerOnlyAnchors,
            comparable, comparablePositives = positives, majority = Math.Round(majority, 2),
            alwaysAdd, alwaysNone, noneDominantAmongPositives
        };
    }

    private static int Lower(int[] sorted, int value)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (sorted[mid] < value) lo = mid + 1; else hi = mid; }
        return lo;
    }
}

internal static class InteriorSource
{
    internal const string Contract = "r9.interior.retrospective-exact-joint.exposure";

    // R8 interior proposals (retrospective exact joint), plus the C4 NONE exposure. The NONE lookup uses
    // the same Q as the proposal; the proposal's anchor kind is computed on the intact target, where no
    // answer LN starts at the anchor inside the parent unless one already exists.
    internal static IEnumerable<QueryCandidate> Candidates(InteriorRelationIndex index, InteriorExposureIndex exposures,
        string fingerprint)
    {
        foreach (var p in index.Propose(InteriorRepresentation.RetrospectiveExactJoint))
        {
            if (p.Evidence.Membership == MembershipState.UnresolvableExactIdentity)
                continue;
            var (_, none) = exposures.Lookup(p.Evidence.QueryIdentity, p.Parent.Id);
            yield return new(p.Shape, new(Contract, fingerprint, Relation.LnLn, Support.ContextualJoint,
                string.Create(CultureInfo.InvariantCulture, $"anchor:{p.AnchorMs}"), p.Parent.Id, p.Evidence.JointWitnessIds,
                ExplicitNoAddition: none > 0, p.Evidence.Membership, p.Evidence.Competition, p.Evidence.Scope,
                NoneMultiplicity: none, Multiplicity: p.Evidence.Multiplicity));
        }
    }
}
