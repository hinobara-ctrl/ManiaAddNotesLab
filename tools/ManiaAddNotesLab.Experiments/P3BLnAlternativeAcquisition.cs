using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

// Supplied by a future authorized caller after verifying the bridge externally.
// Hex syntax and record consistency do not authenticate the mapping or the evaluator run.
internal sealed record P3BChartIdentityBridge(string ChartId, string ScientificChartSha256,
    string G1ChartFingerprint, int KeyCount, string MappingEvidenceSha256);

internal sealed record P3BOccurrenceEvidence(
    Lane0Family Family, string ChartId, int KeyCount, string OccurrenceId, string GroupId,
    string EventId, string? ParentId, string QuerySignature, string TemporalResultSignature,
    string SpatialResultSignature, string JointResultSignature, ImmutableArray<int> ObservationIds,
    ImmutableArray<int> ReleaseEndpointObservationIds, int? AnchorTime,
    ImmutableArray<int> FutureHeldObservationIds, bool IsSynthetic, bool CompleteIdentity,
    ImmutableArray<string>? ComponentOccurrenceIds);

internal sealed record P3BAuditCounters(int Target, int TargetGroup, int Parent, int ReleaseEndpoint,
    int TemporalExclusion, int FutureHeldIdentityExclusion, int BothTemporalAndIdentity,
    int UniqueFutureHeldExcluded, int SameEvent, int SyntheticTeaching, int CrossChart,
    int ArtificialComposition, int DuplicateObservationIdentity, int IncompleteOrMispairedIdentity,
    int DonorsConsidered, int UniqueExcluded, int IntegrityFailures);

internal sealed record P3BHoldoutEvidence(Lane0HoldoutState State, int ComparableDonors,
    int MatchingJointDonors, int DistinctAlternatives, bool TemporalMarginalSupported,
    bool SpatialMarginalSupported, bool JointSupported, bool IndependentSupported, P3BAuditCounters Audit);

internal sealed record P3BJointAlternative(string JointResultSignature,
    ImmutableArray<string> SupportingDonorOccurrenceIds);

internal sealed record P3BTargetAcquisitionRecord(P3BChartIdentityBridge CallerSuppliedChartBridge,
    P3BOccurrenceEvidence Target, P3BHoldoutEvidence Holdout,
    ImmutableArray<P3BOccurrenceEvidence> EligibleDonors, ImmutableArray<P3BJointAlternative> Alternatives)
{
    public string SchemaVersion => "p3b.ln-alternative-acquisition.1";
    public string Mode => "RESEARCH_ONLY_NON_OFFICIAL";
    public string Family => "G1_INTERIOR_SPATIAL";
    public string ProvenanceStatus => "CONSISTENCY_CHECKED_PROJECTION_ONLY";
    public bool CorrectedAcquisitionCertified => false;
    public string PairLevelExclusionEvidence => "UNAVAILABLE_AGGREGATE_COUNTERS_ONLY";
}

/// <summary>
/// Pure projection of an existing corrected holdout. Never calls a builder, auditor or evaluator.
/// Consistency checks do not establish execution provenance or reconstruct rejected donor reasons.
/// </summary>
internal static class P3BLnAlternativeAcquisition
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    internal static P3BTargetAcquisitionRecord Project(Lane0Occurrence target,
        Lane0Holdout holdout, P3BChartIdentityBridge bridge)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(holdout);
        ArgumentNullException.ThrowIfNull(bridge);
        Require(IsSha256(bridge.ScientificChartSha256) && IsSha256(bridge.G1ChartFingerprint)
            && IsSha256(bridge.MappingEvidenceSha256), "Missing or malformed chart bridge provenance.");
        Require(bridge.KeyCount > 0 && Same(bridge.ChartId, target.ChartId)
            && bridge.KeyCount == target.KeyCount, "Chart bridge does not match target.");
        ValidateOccurrence(target);
        Require(holdout.Family == target.Family && Same(holdout.ChartId, target.ChartId)
            && holdout.KeyCount == target.KeyCount && Same(holdout.OccurrenceId, target.OccurrenceId),
            "Target and holdout identities differ.");
        var audit = holdout.Leakage;
        Require(audit is not null, "Missing leakage audit.");
        Require(!audit!.Eligible.IsDefault, "Missing eligible donor collection.");
        Require(holdout.State != Lane0HoldoutState.AmbiguousIntegrity,
            "Integrity failure cannot be exported as accepted evidence.");
        ValidateCounters(audit);

        // Membership is taken verbatim from Eligible. We neither run eligibility nor repair it.
        var donors = audit.Eligible.OrderBy(x => x.OccurrenceId, StringComparer.Ordinal).ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var donor in donors)
        {
            ValidateOccurrence(donor);
            Require(ids.Add(donor.OccurrenceId), "Duplicate eligible donor occurrence identity.");
            Require(!Same(donor.OccurrenceId, target.OccurrenceId), "Target self-membership in eligible set.");
            Require(Same(donor.ChartId, target.ChartId) && donor.KeyCount == target.KeyCount
                && Same(donor.QuerySignature, target.QuerySignature), "Eligible donor bucket mismatch.");
        }

        var alternatives = donors.GroupBy(x => x.JointResultSignature, StringComparer.Ordinal)
            .OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new P3BJointAlternative(x.Key,
                x.Select(d => d.OccurrenceId).Order(StringComparer.Ordinal).ToImmutableArray()))
            .ToImmutableArray();
        var matching = donors.Count(x => Same(x.JointResultSignature, target.JointResultSignature));
        Require(holdout.ComparableDonors == donors.Length
            && holdout.MatchingJointDonors == matching
            && holdout.DistinctAlternatives == alternatives.Length,
            "Holdout counts differ from preserved eligible evidence.");
        Require(holdout.TemporalMarginalSupported == donors.Any(x =>
                Same(x.TemporalResultSignature, target.TemporalResultSignature))
            && holdout.SpatialMarginalSupported == donors.Any(x =>
                Same(x.SpatialResultSignature, target.SpatialResultSignature))
            && holdout.JointSupported == (matching > 0)
            && holdout.IndependentSupported == (matching > 0), "Holdout support flags are inconsistent.");
        // These are schema consistency assertions, not a second donor-eligibility policy.
        Require(holdout.State switch
        {
            Lane0HoldoutState.NoContext => donors.Length == 0,
            Lane0HoldoutState.Contradiction => donors.Length > 0 && matching == 0,
            Lane0HoldoutState.JointUnique => matching > 0 && alternatives.Length == 1,
            Lane0HoldoutState.JointAmongAlternatives => matching > 0 && alternatives.Length > 1,
            _ => false
        }, "Holdout state is inconsistent with preserved eligible evidence.");

        var counters = new P3BAuditCounters(audit.Target, audit.TargetGroup, audit.Parent,
            audit.ReleaseEndpoint, audit.TemporalExclusion, audit.FutureHeldIdentityExclusion,
            audit.BothTemporalAndIdentity, audit.UniqueFutureHeldExcluded, audit.SameEvent,
            audit.SyntheticTeaching, audit.CrossChart, audit.ArtificialComposition,
            audit.DuplicateObservationIdentity, audit.IncompleteOrMispairedIdentity,
            audit.DonorsConsidered, audit.UniqueExcluded, audit.IntegrityFailures);
        return new(bridge, Copy(target), new(holdout.State, holdout.ComparableDonors,
            holdout.MatchingJointDonors, holdout.DistinctAlternatives, holdout.TemporalMarginalSupported,
            holdout.SpatialMarginalSupported, holdout.JointSupported, holdout.IndependentSupported, counters),
            donors.Select(Copy).ToImmutableArray(), alternatives);
    }

    // One validated target per JSONL record. The caller owns stream lifetime and target order.
    // No corpus-wide graph or string buffer is retained; no filesystem path is accepted.
    internal static void WriteJsonLine(Stream output, Lane0Occurrence target,
        Lane0Holdout holdout, P3BChartIdentityBridge bridge)
    {
        var record = Project(target, holdout, bridge);
        JsonSerializer.Serialize(output, record, JsonOptions);
        output.WriteByte((byte)'\n');
    }

    private static void ValidateOccurrence(Lane0Occurrence x)
    {
        Require(x is not null, "Missing occurrence.");
        Require(x!.Family == Lane0Family.G1InteriorSpatial, "Occurrence family is not G1InteriorSpatial.");
        Require(x.CompleteIdentity && !x.IsSynthetic && x.KeyCount > 0
            && new[] { x.ChartId, x.OccurrenceId, x.GroupId, x.EventId, x.ParentId,
                x.QuerySignature, x.TemporalResultSignature, x.SpatialResultSignature, x.JointResultSignature }
                .All(s => !string.IsNullOrWhiteSpace(s)), "Incomplete or synthetic occurrence identity.");
        Require(x.AnchorTime is not null && !x.FutureHeldObservationIds.IsDefault,
            "Missing required corrected time/future-held provenance.");
        Require(!x.ObservationIds.IsDefaultOrEmpty && !x.ReleaseEndpointObservationIds.IsDefault
            && x.ObservationIds.Distinct().Count() == x.ObservationIds.Length,
            "Missing or duplicate observation identity.");
        Require(x.ComponentOccurrenceIds.IsDefaultOrEmpty
            || x.ComponentOccurrenceIds.Distinct(StringComparer.Ordinal).Count() == 1,
            "Artificial composition cannot be projected as one original occurrence.");
        // Check pairing, but retain the supplied raw J; never create J from different donors.
        Require(Same(x.JointResultSignature, x.TemporalResultSignature + "|" + x.SpatialResultSignature),
            "Mispaired temporal/spatial/joint identity.");
    }

    private static void ValidateCounters(Lane0LeakageAudit a)
    {
        Require(a.DonorsConsidered >= 0 && a.UniqueExcluded >= 0
            && (long)a.Eligible.Length + a.UniqueExcluded == a.DonorsConsidered,
            "Considered/eligible/excluded partition is inconsistent.");
        int[] reasons = [a.Target, a.TargetGroup, a.Parent, a.ReleaseEndpoint, a.TemporalExclusion,
            a.FutureHeldIdentityExclusion, a.BothTemporalAndIdentity, a.SameEvent, a.SyntheticTeaching,
            a.CrossChart, a.ArtificialComposition, a.DuplicateObservationIdentity,
            a.IncompleteOrMispairedIdentity];
        Require(reasons.All(x => x >= 0 && x <= a.UniqueExcluded), "Invalid aggregate exclusion counters.");
        Require(a.SyntheticTeaching == 0 && a.CrossChart == 0 && a.ArtificialComposition == 0
            && a.DuplicateObservationIdentity == 0 && a.IncompleteOrMispairedIdentity == 0,
            "Integrity failure cannot be exported as accepted evidence.");
        var union = (long)a.TemporalExclusion + a.FutureHeldIdentityExclusion - a.BothTemporalAndIdentity;
        Require(a.BothTemporalAndIdentity <= Math.Min(a.TemporalExclusion, a.FutureHeldIdentityExclusion)
            && union >= 0 && union <= a.UniqueExcluded, "Invalid temporal/identity exclusion overlap.");
    }

    private static P3BOccurrenceEvidence Copy(Lane0Occurrence x) => new(x.Family, x.ChartId,
        x.KeyCount, x.OccurrenceId, x.GroupId, x.EventId, x.ParentId, x.QuerySignature,
        x.TemporalResultSignature, x.SpatialResultSignature, x.JointResultSignature,
        x.ObservationIds, x.ReleaseEndpointObservationIds, x.AnchorTime, x.FutureHeldObservationIds,
        x.IsSynthetic, x.CompleteIdentity,
        x.ComponentOccurrenceIds.IsDefault ? null : x.ComponentOccurrenceIds);

    private static bool IsSha256(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
    private static bool Same(string? a, string? b) => string.Equals(a, b, StringComparison.Ordinal);
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }
}
