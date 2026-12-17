using System.Collections.Immutable;

namespace ManiaAddNotesLab.R7;

// G1.DESIGN membership states, recovered. Membership is not selection: an exact candidate
// observed among alternatives is a member. Selection and fidelity decide later.
internal enum MembershipState
{
    NotEvaluated, CandidateObservedUnique, CandidateObservedAmongAlternatives,
    CandidateNotObserved, NoObservedRelation, UnresolvableExactIdentity
}

// Causal and retrospective are separate contracts. Retrospective is chart-local, original-only
// and may use objects after the candidate; it is not causality.
internal enum R8Scope { Unspecified, Causal, RetrospectiveChartLocal }

// Properties exposed to P5/fidelity; none of them is turned into a weight here.
internal sealed record EvidenceProperties(
    MembershipState Membership, R8Scope Scope, string QueryIdentity, string ResultIdentity,
    int Multiplicity, int ParentDiversity, int Competition, int NoAdditionObservations,
    ImmutableArray<string> JointWitnessIds, bool SameParentOnly)
{
    internal bool IsMember => Membership is MembershipState.CandidateObservedUnique
        or MembershipState.CandidateObservedAmongAlternatives;
    internal int Contradictions => IsMember ? Competition - 1 : Competition;
}

internal static class MembershipOf
{
    internal static MembershipState Classify<T>(IReadOnlyCollection<T> observed, T candidate) where T : notnull =>
        observed.Count == 0 ? MembershipState.NoObservedRelation
        : !observed.Contains(candidate) ? MembershipState.CandidateNotObserved
        : observed.Count == 1 ? MembershipState.CandidateObservedUnique
        : MembershipState.CandidateObservedAmongAlternatives;
}

// Aggregate of a reconstruction (holdout) evaluation of one representation.
internal sealed record ReconstructionSummary(string Representation, R8Scope Scope, int Holdouts, int Comparable,
    int Unique, int AmongAlternatives, int NotObserved, int NoObservedRelation, int Unresolvable)
{
    internal int Members => Unique + AmongAlternatives;
    internal decimal? MemberRateOfComparable => Comparable == 0 ? null : (decimal)Members / Comparable;
    internal decimal CoverageOfHoldouts => Holdouts == 0 ? 0 : (decimal)Comparable / Holdouts;

    internal static ReconstructionSummary From(string representation, R8Scope scope, IEnumerable<MembershipState> states)
    {
        var s = states.ToArray();
        int Count(MembershipState x) => s.Count(y => y == x);
        return new(representation, scope, s.Length,
            s.Count(x => x is MembershipState.CandidateObservedUnique or MembershipState.CandidateObservedAmongAlternatives
                or MembershipState.CandidateNotObserved),
            Count(MembershipState.CandidateObservedUnique), Count(MembershipState.CandidateObservedAmongAlternatives),
            Count(MembershipState.CandidateNotObserved), Count(MembershipState.NoObservedRelation),
            Count(MembershipState.UnresolvableExactIdentity));
    }
}
