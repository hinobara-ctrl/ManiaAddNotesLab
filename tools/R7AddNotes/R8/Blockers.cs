using System.Collections.Immutable;

namespace ManiaAddNotesLab.R7;

// Replaces "PlaceLongNote -> null" with an explanation. Several causes can hold at once.
internal enum BlockerCause
{
    NoShapeEvidence, NoGapEvidence,
    BlockedByOriginalHold, BlockedByOriginalHead, BlockedBySyntheticPlacement,
    BlockedBySpacing, ZeroGapRejected, InvalidMaterializedInterval
}

internal sealed record BlockerReport(MsObject Candidate, ImmutableArray<BlockerCause> Causes,
    ImmutableArray<string> BlockingIds, bool ExplainedByRemovingOriginalHolds)
{
    internal bool Legal => Causes.IsEmpty;
    internal bool Mixed => Causes.Length > 1;
}

internal static class Blockers
{
    // Geometry diagnosis on the current materialized state. The counterfactual conceptually
    // removes only the original holds that block, keeps every other constraint, and never
    // authorizes removing anything.
    internal static BlockerReport Explain(MsLaneState state, MsObject candidate, int stylisticMarginMs = 0)
    {
        var conflicts = state.Conflicts(candidate);
        var causes = new SortedSet<BlockerCause>();
        var ids = new SortedSet<string>(StringComparer.Ordinal);
        var holds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var c in conflicts)
        {
            if (c.Kind == ContactKind.InvalidInterval)
            {
                causes.Add(BlockerCause.InvalidMaterializedInterval);
                continue;
            }
            var other = c.First.Equals(candidate) ? c.Second : c.First;
            ids.Add(other.Id);
            if (c.Kind == ContactKind.ZeroGapAfterLnRelease)
                causes.Add(BlockerCause.ZeroGapRejected);
            else if (!other.Original)
                causes.Add(BlockerCause.BlockedBySyntheticPlacement);
            else if (other.IsLn && other.Start < candidate.Start)
            {
                causes.Add(BlockerCause.BlockedByOriginalHold);
                holds.Add(other.Id);
            }
            else
                causes.Add(BlockerCause.BlockedByOriginalHead);
        }
        if (causes.Count == 0 && stylisticMarginMs > 0
            && !state.CanPlace(candidate with { Start = candidate.Start - stylisticMarginMs,
                End = candidate.Last + stylisticMarginMs }))
            causes.Add(BlockerCause.BlockedBySpacing);
        bool explained = holds.Count > 0 && state.CanPlace(candidate, holds);
        return new(candidate, causes.ToImmutableArray(), ids.ToImmutableArray(), explained);
    }

    // A candidate set that failed for evidence reasons, not geometry.
    internal static BlockerReport Evidence(MsObject candidate, BlockerCause cause) =>
        new(candidate, [cause], [], false);
}
