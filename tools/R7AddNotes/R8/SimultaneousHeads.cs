using System.Collections.Immutable;
using System.Globalization;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

internal enum LaneRepresentation { Exact, Translated }

internal sealed record HeadGroupMember(string Id, int Lane, bool IsLn, decimal DurationBeats, int EndMs);

// C1.2 ExactHeadEndpointRelation, as a generative query. A target original head group G may be
// completed by one LN x when a donor original group G' equals G plus x (exact lanes, or the same
// shape translated across lanes when that generalization is declared). No parent is required.
// Temporal-only support (the duration occurs as an H->R relation somewhere) is reported apart and
// never counted as joint support.
internal sealed record HeadGroupProposal(int HeadMs, int Lane, int ReleaseMs, decimal DurationBeats,
    LaneRepresentation Representation, EvidenceProperties Evidence, ImmutableArray<string> GroupIds,
    ImmutableArray<int> DonorHeads, bool? ReleaseEqualsMemberRelease, bool TemporalOnlySupport)
{
    internal Shape Shape => new(Lane, HeadMs, ReleaseMs);
}

internal sealed class HeadGroupIndex
{
    private readonly int keyCount;
    private readonly BeatTimeline timeline;
    private readonly Dictionary<int, ImmutableArray<HeadGroupMember>> groups;
    private readonly ImmutableHashSet<decimal> observedLnDurations;

    internal HeadGroupIndex(ManiaChart chart)
    {
        keyCount = chart.KeyCount;
        timeline = new BeatTimeline(chart.TimingPoints);
        groups = MaterializedAudit.Originals(chart).GroupBy(o => o.Start).ToDictionary(g => g.Key, g => g
            .Select(o => new HeadGroupMember(o.Id, o.Lane, o.IsLn,
                o.IsLn ? timeline.ToBeatDecimal(o.End!.Value) - timeline.ToBeatDecimal(o.Start) : 0, o.Last))
            .OrderBy(m => m.Lane).ToImmutableArray());
        observedLnDurations = groups.Values.SelectMany(g => g).Where(m => m.IsLn).Select(m => m.DurationBeats).ToImmutableHashSet();
    }

    internal IEnumerable<int> Heads => groups.Keys.Order();
    internal ImmutableArray<HeadGroupMember> Group(int head) => groups[head];

    private static string Key(IEnumerable<HeadGroupMember> members, LaneRepresentation representation, R8Scope scope)
    {
        var list = members.ToArray();
        int shift = representation == LaneRepresentation.Translated && list.Length > 0 ? list.Min(m => m.Lane) : 0;
        return string.Join("|", list.OrderBy(m => m.Lane).Select(m =>
        {
            string head = $"{m.Lane - shift}:{(m.IsLn ? "L" : "T")}";
            return scope == R8Scope.Causal ? head : string.Create(CultureInfo.InvariantCulture, $"{head}:{m.DurationBeats:G29}");
        }));
    }

    private readonly Dictionary<(LaneRepresentation Representation, R8Scope Scope), Dictionary<string, List<(int Head, HeadGroupMember Added, int Shift)>>> completions = [];
    private readonly Dictionary<(LaneRepresentation Representation, R8Scope Scope), Dictionary<string, List<int>>> repeats = [];

    private void EnsureIndex(LaneRepresentation representation, R8Scope scope)
    {
        if (completions.ContainsKey((representation, scope)))
            return;
        var byKey = new Dictionary<string, List<(int, HeadGroupMember, int)>>(StringComparer.Ordinal);
        var same = new Dictionary<string, List<int>>(StringComparer.Ordinal);
        foreach (var (head, members) in groups)
        {
            var key = Key(members, representation, scope);
            if (!same.TryGetValue(key, out var r)) same[key] = r = [];
            r.Add(head);
            foreach (var added in members.Where(m => m.IsLn))
            {
                var rest = members.Where(m => m.Id != added.Id).ToArray();
                if (rest.Length == 0)
                    continue;
                int shift = representation == LaneRepresentation.Translated ? rest.Min(m => m.Lane) : 0;
                var restKey = Key(rest, representation, scope);
                if (!byKey.TryGetValue(restKey, out var list)) byKey[restKey] = list = [];
                list.Add((head, added, shift));
            }
        }
        completions[(representation, scope)] = byKey;
        repeats[(representation, scope)] = same;
    }

    // Query the completions of the target group observed at `head`, with `hidden` ids removed from
    // it (reconstruction). Donor groups at the same instant never count. Causal queries use only
    // lanes and kinds at the target head, and obtain durations only from completed donor groups.
    internal ImmutableArray<HeadGroupProposal> Query(int head, LaneRepresentation representation, R8Scope scope,
        ISet<string>? hidden = null)
    {
        EnsureIndex(representation, scope);
        var target = groups[head].Where(m => hidden?.Contains(m.Id) != true).ToArray();
        if (target.Length == 0)
            return [];
        int shift = representation == LaneRepresentation.Translated ? target.Min(m => m.Lane) : 0;
        var key = Key(target, representation, scope);
        var occupied = target.Select(m => m.Lane).ToHashSet();
        var donors = completions[(representation, scope)].GetValueOrDefault(key) ?? [];
        var admissible = donors.Where(d => d.Head != head && (scope != R8Scope.Causal
            || (d.Head < head && groups[d.Head].All(m => m.EndMs <= head)))).ToArray();
        int none = (repeats[(representation, scope)].GetValueOrDefault(key) ?? []).Count(h => h != head
            && (scope != R8Scope.Causal || (h < head && groups[h].All(m => m.EndMs <= head))));
        var byResult = admissible
            .Select(d => (Lane: d.Added.Lane - d.Shift + shift, d.Added.DurationBeats, Donor: d))
            .Where(x => x.Lane >= 0 && x.Lane < keyCount && !occupied.Contains(x.Lane))
            .GroupBy(x => (x.Lane, x.DurationBeats))
            .ToArray();
        var observed = byResult.Select(g => g.Key).ToHashSet();
        var headBeat = timeline.ToBeatDecimal(head);
        var result = ImmutableArray.CreateBuilder<HeadGroupProposal>();
        foreach (var g in byResult.OrderBy(g => g.Key.Lane).ThenBy(g => g.Key.DurationBeats))
        {
            int release = timeline.ToTimeMilliseconds(headBeat + g.Key.DurationBeats);
            var membership = timeline.ToBeatDecimal(release) - headBeat != g.Key.DurationBeats || release <= head
                ? MembershipState.UnresolvableExactIdentity
                : MembershipOf.Classify(observed, g.Key);
            var evidence = new EvidenceProperties(membership, scope, key,
                string.Create(CultureInfo.InvariantCulture, $"+{g.Key.Lane - shift}:L:{g.Key.DurationBeats}"),
                g.Count(), g.Select(x => x.Donor.Head).Distinct().Count(), observed.Count, none,
                g.Select(x => x.Donor.Added.Id).Distinct().Order(StringComparer.Ordinal).ToImmutableArray(), false);
            result.Add(new(head, g.Key.Lane, release, g.Key.DurationBeats, representation, evidence,
                target.Select(m => m.Id).ToImmutableArray(), g.Select(x => x.Donor.Head).Distinct().Order().ToImmutableArray(),
                scope == R8Scope.Causal ? null : target.Any(m => m.IsLn && m.EndMs == release),
                scope == R8Scope.Causal || observedLnDurations.Contains(g.Key.DurationBeats)));
        }
        return result.ToImmutable();
    }

    // Holdout reconstruction: hide each original LN that shares its head with at least one other
    // object, and ask whether its exact completion is observed elsewhere in the chart.
    internal ReconstructionSummary Reconstruct(LaneRepresentation representation, R8Scope scope)
    {
        var states = new List<MembershipState>();
        foreach (var (head, members) in groups)
        {
            if (members.Length < 2)
                continue;
            foreach (var x in members.Where(m => m.IsLn))
            {
                var proposals = Query(head, representation, scope, new HashSet<string> { x.Id });
                var observed = proposals.Select(p => (p.Lane, p.DurationBeats)).ToHashSet();
                states.Add(MembershipOf.Classify(observed, (x.Lane, x.DurationBeats)));
            }
        }
        return ReconstructionSummary.From($"head-group/{representation}", scope, states);
    }

    internal IEnumerable<QueryCandidate> Candidates(string fingerprint, LaneRepresentation representation, R8Scope scope)
    {
        foreach (int head in Heads)
            foreach (var p in Query(head, representation, scope))
                if (p.Evidence.Membership != MembershipState.UnresolvableExactIdentity)
                    yield return new(p.Shape, new($"r8.head-group.{representation}.{scope}".ToLowerInvariant(), fingerprint,
                        Relation.LnHeadGroup, Support.StructuralJoint, $"head:{head}", null, p.Evidence.JointWitnessIds,
                        ExplicitNoAddition: p.Evidence.NoAdditionObservations > 0, p.Evidence.Membership, p.Evidence.Competition, scope,
                        NoneMultiplicity: p.Evidence.NoAdditionObservations, Multiplicity: p.Evidence.Multiplicity));
    }
}
