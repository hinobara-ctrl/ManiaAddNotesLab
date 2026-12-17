using System.Collections.Immutable;

namespace ManiaAddNotesLab.R7;

// Stage flags of one candidate identity. They are not a first-rejection chain: a shape can be
// jointly supported, in competition and geometrically invalid at the same time.
[Flags]
internal enum FlowStage
{
    None = 0,
    Anchor = 1 << 0,
    Offered = 1 << 1,
    SpatialAlternative = 1 << 2,
    Joint = 1 << 3,
    MarginalDemonstrated = 1 << 4,
    Competition = 1 << 5,
    RejectedBySupport = 1 << 6,
    GeometryInvalid = 1 << 7,
    LegalOriginal = 1 << 8,
    AdmittedByFidelity = 1 << 9,
    Selected = 1 << 10,
    BlockedByComposition = 1 << 11,
    Applied = 1 << 12
}

internal sealed record FlowRow(Shape Shape, Relation Family, FlowStage Stages, ImmutableArray<string> Contracts,
    ImmutableArray<BlockerCause> GeometryCauses, ImmutableArray<BlockerCause> CompositionCauses);

internal sealed record FlowSummary(string Group, int Anchors, int Offered, int SpatialAlternatives, int Joint,
    int MarginalDemonstrated, int Competition, int RejectedBySupport, int GeometryInvalid, int LegalOriginal,
    int AdmittedByFidelity, int Selected, int BlockedByComposition, int Applied,
    int JointButGeometryInvalid, int JointButRejectedBySupport, int CompetitionAmongJoint,
    ImmutableSortedDictionary<string, int> GeometryCauses, ImmutableSortedDictionary<string, int> CompositionCauses);

internal static class LnFlow
{
    // Geometry causes of the original-geometry rejections do not depend on the profile.
    internal static Dictionary<Shape, ImmutableArray<BlockerCause>> GeometryCauses(CandidatePool pool)
    {
        var original = new MsLaneState(pool.KeyCount, MaterializedAudit.Originals(pool.Chart));
        return pool.Rejected.ToDictionary(r => r.Shape,
            r => Blockers.Explain(original, new MsObject(r.Shape.Lane, r.Shape.Head, r.Shape.Release, "probe", false)).Causes);
    }

    internal static ImmutableArray<FlowRow> Ledger(CandidatePool pool, R8CompositionResult run,
        IReadOnlyDictionary<Shape, ImmutableArray<BlockerCause>>? geometryCauses = null)
    {
        geometryCauses ??= GeometryCauses(pool);
        var trace = run.AdditionTrace.GroupBy(t => t.Shape).ToDictionary(g => g.Key, g => g.Last());
        var legalLnByHead = pool.Candidates.Where(c => c.Shape.Release.HasValue).GroupBy(c => c.Shape.Head)
            .ToDictionary(g => g.Key, g => g.Select(c => c.Shape.Lane).Distinct().Count());
        var jointByAnchor = pool.Candidates.SelectMany(c => c.Citations.Where(IsJoint).Select(x => (x.Contract, x.Anchor, c.Shape)))
            .GroupBy(x => (x.Contract, x.Anchor)).ToDictionary(g => g.Key, g => g.Select(x => x.Shape).Distinct().Count());
        var rows = ImmutableArray.CreateBuilder<FlowRow>();

        FlowStage Evidence(IEnumerable<Citation> citations)
        {
            var s = FlowStage.None;
            foreach (var c in citations)
            {
                if (IsJoint(c)) s |= FlowStage.Joint;
                if (c.Support == Support.MarginalOnly) s |= FlowStage.MarginalDemonstrated;
                if (c.AlternativeCount > 1 || c.Membership == MembershipState.CandidateObservedAmongAlternatives
                    || (IsJoint(c) && jointByAnchor.GetValueOrDefault((c.Contract, c.Anchor)) > 1))
                    s |= FlowStage.Competition;
            }
            return s;
        }

        foreach (var c in pool.Candidates)
        {
            var s = FlowStage.Anchor | FlowStage.Offered | FlowStage.LegalOriginal | Evidence(c.Citations);
            if (c.Shape.Release.HasValue && legalLnByHead.GetValueOrDefault(c.Shape.Head) > 1)
                s |= FlowStage.SpatialAlternative;
            s |= R8Composition.Admits(c, run.Profile.Fidelity) ? FlowStage.AdmittedByFidelity : FlowStage.RejectedBySupport;
            ImmutableArray<BlockerCause> composition = [];
            if (trace.TryGetValue(c.Shape, out var t))
            {
                s |= FlowStage.Selected;
                if (t.Outcome == ApplyOutcome.Applied) s |= FlowStage.Applied;
                else if (t.Outcome == ApplyOutcome.GeometryConflict) { s |= FlowStage.BlockedByComposition; composition = t.Causes; }
            }
            rows.Add(new(c.Shape, c.Family, s, Contracts(c.Citations), [], composition));
        }
        foreach (var (shape, family, citations) in pool.Rejected)
        {
            var s = FlowStage.Anchor | FlowStage.Offered | FlowStage.GeometryInvalid | Evidence(citations);
            rows.Add(new(shape, family, s, Contracts(citations), geometryCauses[shape], []));
        }
        return rows.ToImmutable();
    }

    private static bool IsJoint(Citation c) => c.Support is Support.ContextualJoint or Support.StructuralJoint;

    private static ImmutableArray<string> Contracts(IEnumerable<Citation> citations) =>
        citations.Select(c => c.Contract).Distinct().Order(StringComparer.Ordinal).ToImmutableArray();

    internal static FlowSummary Summarize(string group, IEnumerable<FlowRow> rows)
    {
        var r = rows.ToArray();
        int Count(FlowStage s) => r.Count(x => (x.Stages & s) == s);
        int Both(FlowStage a, FlowStage b) => r.Count(x => (x.Stages & a) == a && (x.Stages & b) == b);
        ImmutableSortedDictionary<string, int> Causes(Func<FlowRow, ImmutableArray<BlockerCause>> f) =>
            r.SelectMany(x => (IEnumerable<BlockerCause>)f(x)).GroupBy(x => x.ToString()).ToImmutableSortedDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);
        return new(group, r.Select(x => x.Shape.Head).Distinct().Count(), r.Length, Count(FlowStage.SpatialAlternative),
            Count(FlowStage.Joint), Count(FlowStage.MarginalDemonstrated), Count(FlowStage.Competition),
            Count(FlowStage.RejectedBySupport), Count(FlowStage.GeometryInvalid), Count(FlowStage.LegalOriginal),
            Count(FlowStage.AdmittedByFidelity), Count(FlowStage.Selected), Count(FlowStage.BlockedByComposition),
            Count(FlowStage.Applied), Both(FlowStage.Joint, FlowStage.GeometryInvalid),
            Both(FlowStage.Joint, FlowStage.RejectedBySupport), Both(FlowStage.Joint, FlowStage.Competition),
            Causes(x => x.GeometryCauses), Causes(x => x.CompositionCauses));
    }

    // Groups: taps vs LNs by geometric family, plus one row per evidence contract (a shape can appear
    // under several contracts; contract rows are not a partition).
    internal static ImmutableArray<FlowSummary> Report(ImmutableArray<FlowRow> rows)
    {
        var result = ImmutableArray.CreateBuilder<FlowSummary>();
        result.Add(Summarize("all-ln", rows.Where(x => x.Shape.Release.HasValue)));
        result.Add(Summarize("all-tap", rows.Where(x => x.Shape.Release is null)));
        foreach (var g in rows.GroupBy(x => (x.Shape.Release.HasValue, x.Family)).OrderBy(g => g.Key.HasValue).ThenBy(g => g.Key.Family))
            result.Add(Summarize($"{(g.Key.HasValue ? "ln" : "tap")}/{g.Key.Family}", g));
        foreach (var g in rows.SelectMany(x => x.Contracts.Select(c => (Contract: c, Row: x))).GroupBy(x => x.Contract).OrderBy(g => g.Key, StringComparer.Ordinal))
            result.Add(Summarize($"contract/{g.Key}", g.Select(x => x.Row)));
        return result.ToImmutable();
    }
}
