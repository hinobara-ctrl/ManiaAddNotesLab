using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

internal sealed record P3BStructuralRow(string ScientificChartSha256, string G1ChartFingerprint,
    int KeyCount, InteriorRelationOccurrence Relation, InteriorStructuralAnchor Anchor,
    ManiaObject Parent, ManiaObject Witness, InteriorCurrentGateAudit? LegacyGate,
    string CorrectedOccurrenceId, string QuerySignature, string TemporalSignature,
    string SpatialSignature, string JointSignature);

internal static class P3BStructuralBridge
{
    // Reuse the original census, including its exact decimal beats and classification. This is
    // a consistency replay, not another relation extractor or use of historical holdout support.
    internal static ImmutableArray<P3BStructuralRow> Join(string scientificSha, ManiaChart chart,
        InteriorRelationFeasibilityResult census, ImmutableArray<Lane0Occurrence> targets)
    {
        var original = InteriorRelationFeasibilityResearch.Evaluate(chart);
        P3BAuthenticatedAcquisition.Require(census.SchemaVersion == original.SchemaVersion
            && census.ChartFingerprint == original.ChartFingerprint && census.KeyCount == chart.KeyCount
            && census.OriginalObjectCount == chart.OriginalObjects.Count
            && census.OriginalLongNoteCount == original.OriginalLongNoteCount
            && census.IgnoredSyntheticObjectCount == 0 && census.ResearchRngCalls == 0,
            "Structural census/chart identity mismatch.");
        SameSet(census.CompleteRelations, original.CompleteRelations, x => x.OccurrenceId);
        SameSet(census.StructuralAnchors, original.StructuralAnchors, x => x.AnchorId);
        SameSet(census.CurrentGateAudit, original.CurrentGateAudit, x => x.AnchorId);
        var corrected = Lane0FeasibilityRunner.BuildG1Occurrences(scientificSha, census,
            reproduceHistoricalDefect: false);
        SameSet(targets, corrected, x => x.OccurrenceId, x => new
        {
            x.Family, x.ChartId, x.KeyCount, x.OccurrenceId, x.GroupId, x.EventId, x.ParentId,
            x.QuerySignature, x.TemporalResultSignature, x.SpatialResultSignature, x.JointResultSignature,
            x.ObservationIds, x.ReleaseEndpointObservationIds, x.FutureHeldObservationIds,
            x.AnchorTime, x.IsSynthetic, x.CompleteIdentity,
            Components = x.ComponentOccurrenceIds.IsDefault ? (ImmutableArray<string>?)null : x.ComponentOccurrenceIds
        });
        var byId = targets.ToDictionary(x => x.OccurrenceId, StringComparer.Ordinal);
        var rows = ImmutableArray.CreateBuilder<P3BStructuralRow>();
        foreach (var relation in census.CompleteRelations.OrderBy(x => x.OccurrenceId, StringComparer.Ordinal))
        {
            var anchors = census.StructuralAnchors.Where(x => x.ParentLongNoteId == relation.ParentLongNoteId
                && x.AnchorTime == relation.AnchorTime
                && x.CompleteRelationOccurrenceIds.Contains(relation.OccurrenceId)).ToArray();
            P3BAuthenticatedAcquisition.Require(anchors.Length == 1, "Missing or ambiguous structural anchor.");
            var anchor = anchors[0];
            // Explicit observation IDs index originals by the existing profile's identity rule.
            // Never use the position of a witness in a target's ObservationIds array.
            var parent = chart.OriginalObjects[relation.ParentLongNoteId.Value];
            var witness = chart.OriginalObjects[relation.WitnessLongNoteId.Value];
            var target = byId[relation.OccurrenceId];
            var gates = census.CurrentGateAudit.Where(x => x.AnchorId == anchor.AnchorId).ToArray();
            P3BAuthenticatedAcquisition.Require(gates.Length <= 1 && target.GroupId == anchor.AnchorId
                && target.ChartId == scientificSha && target.KeyCount == chart.KeyCount,
                "Structural target association mismatch.");
            rows.Add(new(scientificSha, census.ChartFingerprint, chart.KeyCount, relation, anchor,
                parent, witness, gates.SingleOrDefault(), target.OccurrenceId, target.QuerySignature,
                target.TemporalResultSignature, target.SpatialResultSignature, target.JointResultSignature));
        }
        return rows.ToImmutable();
    }

    private static void SameSet<T>(IEnumerable<T> supplied, IEnumerable<T> expected,
        Func<T, string> id, Func<T, object>? project = null)
    {
        var a = supplied.ToArray(); var b = expected.ToArray();
        P3BAuthenticatedAcquisition.Require(a.Select(id).Distinct(StringComparer.Ordinal).Count() == a.Length
            && b.Select(id).Distinct(StringComparer.Ordinal).Count() == b.Length && a.Length == b.Length,
            "Duplicate or missing structural/target identities.");
        var map = b.ToDictionary(id, StringComparer.Ordinal);
        foreach (var item in a)
            P3BAuthenticatedAcquisition.Require(map.TryGetValue(id(item), out var match)
                && P3BAuthenticatedAcquisition.JsonIdentity(project is null ? item : project(item))
                == P3BAuthenticatedAcquisition.JsonIdentity(project is null ? match : project(match!)),
                "Structural/target fields differ from original corrected builder.");
    }
}
