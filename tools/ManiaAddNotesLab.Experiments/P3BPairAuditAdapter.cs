using System.Collections.Immutable;

// Visit identity is not donor uniqueness: repeated visits deliberately remain distinct.
internal sealed record P3BPairAuditDecision(int VisitOrdinal, Lane0Occurrence Target,
    Lane0Occurrence Donor, Lane0LeakageAudit SingletonAudit)
{
    public bool Accepted => SingletonAudit.Eligible.Length == 1;
}

internal readonly record struct P3BPairAuditTotals(
    long Target, long TargetGroup, long Parent, long ReleaseEndpoint,
    long TemporalExclusion, long FutureHeldIdentityExclusion, long BothTemporalAndIdentity,
    long SameEvent, long SyntheticTeaching, long CrossChart, long ArtificialComposition,
    long DuplicateObservationIdentity, long IncompleteOrMispairedIdentity,
    long DonorsConsidered, long UniqueExcluded, long Eligible)
{
    public long UniqueFutureHeldExcluded => checked(TemporalExclusion + FutureHeldIdentityExclusion
        - BothTemporalAndIdentity);
    public long IntegrityFailures => checked(SyntheticTeaching + CrossChart + ArtificialComposition
        + DuplicateObservationIdentity + IncompleteOrMispairedIdentity);
    public bool PartitionValid => checked(Eligible + UniqueExcluded) == DonorsConsidered;

    internal static P3BPairAuditTotals From(Lane0LeakageAudit a) => new(a.Target, a.TargetGroup,
        a.Parent, a.ReleaseEndpoint, a.TemporalExclusion, a.FutureHeldIdentityExclusion,
        a.BothTemporalAndIdentity, a.SameEvent, a.SyntheticTeaching, a.CrossChart,
        a.ArtificialComposition, a.DuplicateObservationIdentity, a.IncompleteOrMispairedIdentity,
        a.DonorsConsidered, a.UniqueExcluded, a.Eligible.Length);

    internal P3BPairAuditTotals Add(P3BPairAuditTotals b) => checked(new(
        Target + b.Target, TargetGroup + b.TargetGroup, Parent + b.Parent,
        ReleaseEndpoint + b.ReleaseEndpoint, TemporalExclusion + b.TemporalExclusion,
        FutureHeldIdentityExclusion + b.FutureHeldIdentityExclusion,
        BothTemporalAndIdentity + b.BothTemporalAndIdentity, SameEvent + b.SameEvent,
        SyntheticTeaching + b.SyntheticTeaching, CrossChart + b.CrossChart,
        ArtificialComposition + b.ArtificialComposition,
        DuplicateObservationIdentity + b.DuplicateObservationIdentity,
        IncompleteOrMispairedIdentity + b.IncompleteOrMispairedIdentity,
        DonorsConsidered + b.DonorsConsidered, UniqueExcluded + b.UniqueExcluded, Eligible + b.Eligible));
}

internal sealed record P3BPairAuditReconciliation(Lane0Holdout AuthoritativeHoldout,
    P3BPairAuditTotals Totals, int DecisionCount, bool RequireTemporalIntegrity)
{
    public bool ReferenceIntegrityFailed => AuthoritativeHoldout.State == Lane0HoldoutState.AmbiguousIntegrity
        || AuthoritativeHoldout.Leakage.IntegrityFailures != 0 || !AuthoritativeHoldout.Leakage.PartitionValid;
    public string Scope => "SYNTHETIC_SINGLETON_RECONCILIATION_ONLY";
    public bool ScientificAcceptanceCertified => false;
}

/// <summary>
/// Read-only composition of the original auditor, not another eligibility policy.
/// The caller supplies the frozen exact vocabulary and its original whole-vocabulary Holdout.
/// No paths, charts, RNG, alternatives, scientific state classification or authority operations.
/// </summary>
internal static class P3BPairAuditAdapter
{
    internal static P3BPairAuditReconciliation TraceAndReconcile(Lane0Occurrence target,
        ImmutableArray<Lane0Occurrence> exactVocabulary, Lane0Holdout authoritativeHoldout,
        bool referenceRequireTemporalIntegrity, Action<P3BPairAuditDecision> onDecision)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(authoritativeHoldout);
        ArgumentNullException.ThrowIfNull(onDecision);
        // Lane0Holdout does not store this setting. This is an explicit caller declaration,
        // not authentication of the previous invocation; Delivery 1 supports corrected mode only.
        Require(referenceRequireTemporalIntegrity, "Corrected reference temporal-integrity mode is required.");
        Require(!exactVocabulary.IsDefault, "The exact frozen vocabulary is missing.");
        Require(target.Family == Lane0Family.G1InteriorSpatial, "Target family is not G1InteriorSpatial.");
        Require(authoritativeHoldout.Family == target.Family
            && Same(authoritativeHoldout.ChartId, target.ChartId)
            && authoritativeHoldout.KeyCount == target.KeyCount
            && Same(authoritativeHoldout.OccurrenceId, target.OccurrenceId), "Reference target identity mismatch.");
        var reference = authoritativeHoldout.Leakage
            ?? throw new InvalidDataException("Reference audit evidence is missing.");
        Require(!reference.Eligible.IsDefault, "Reference eligible evidence is missing.");

        // Scope validation mirrors EvaluateAll's bucket key; it is not an exclusion predicate.
        // Validate all entries before reporting any as considered/rejected by this adapter.
        foreach (var donor in exactVocabulary)
            Require(donor is not null && donor.Family == target.Family
                && Same(donor.ChartId, target.ChartId) && donor.KeyCount == target.KeyCount
                && Same(donor.QuerySignature, target.QuerySignature), "Vocabulary contains a missing or outside-bucket donor.");

        var totals = new P3BPairAuditTotals();
        var acceptedIndex = 0;
        for (var visit = 0; visit < exactVocabulary.Length; visit++)
        {
            var donor = exactVocabulary[visit];
            // All policy predicates and their overlapping counters belong to this one implementation.
            // Exceptions propagate; emitted prefix diagnostics never imply successful reconciliation.
            var singleton = Lane0SpatialResearch.Audit(target, [donor], referenceRequireTemporalIntegrity);
            Require(singleton.DonorsConsidered == 1 && singleton.Eligible.Length <= 1
                && singleton.PartitionValid, "Malformed singleton audit result.");
            foreach (var accepted in singleton.Eligible)
            {
                Require(acceptedIndex < reference!.Eligible.Length
                    && SameOccurrence(accepted, reference.Eligible[acceptedIndex]),
                    "Ordered eligible membership or complete occurrence fields differ from reference.");
                acceptedIndex++;
            }
            totals = totals.Add(P3BPairAuditTotals.From(singleton));
            onDecision(new(visit, target, donor, singleton));
        }

        var expected = P3BPairAuditTotals.From(reference!);
        Require(totals == expected && acceptedIndex == reference!.Eligible.Length,
            "Singleton counters or accepted multiplicity differ from reference.");
        Require(totals.UniqueFutureHeldExcluded == reference.UniqueFutureHeldExcluded
            && totals.IntegrityFailures == reference.IntegrityFailures
            && totals.PartitionValid == reference.PartitionValid && totals.PartitionValid,
            "Derived audit totals or reference partition are inconsistent.");
        return new(authoritativeHoldout, totals, exactVocabulary.Length, referenceRequireTemporalIntegrity);
    }

    // Comparison, not selection. Include all Lane0Occurrence fields and array default/empty identity.
    private static bool SameOccurrence(Lane0Occurrence? a, Lane0Occurrence? b) => a is not null && b is not null
        && a.Family == b.Family && Same(a.ChartId, b.ChartId) && a.KeyCount == b.KeyCount
        && Same(a.OccurrenceId, b.OccurrenceId) && Same(a.GroupId, b.GroupId)
        && Same(a.EventId, b.EventId) && Same(a.ParentId, b.ParentId)
        && Same(a.QuerySignature, b.QuerySignature) && Same(a.JointResultSignature, b.JointResultSignature)
        && Same(a.TemporalResultSignature, b.TemporalResultSignature)
        && Same(a.SpatialResultSignature, b.SpatialResultSignature)
        && SameArray(a.ObservationIds, b.ObservationIds)
        && SameArray(a.ReleaseEndpointObservationIds, b.ReleaseEndpointObservationIds)
        && SameArray(a.FutureHeldObservationIds, b.FutureHeldObservationIds)
        && a.IsSynthetic == b.IsSynthetic && a.CompleteIdentity == b.CompleteIdentity
        && SameArray(a.ComponentOccurrenceIds, b.ComponentOccurrenceIds) && a.AnchorTime == b.AnchorTime;

    private static bool SameArray<T>(ImmutableArray<T> a, ImmutableArray<T> b) =>
        a.IsDefault == b.IsDefault && (a.IsDefault || a.SequenceEqual(b));
    private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.Ordinal);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
