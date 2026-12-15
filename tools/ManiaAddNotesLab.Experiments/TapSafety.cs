using ManiaAddNotesLab.Core;

// Read-only instrument, scoped to one frozen parsed chart. No placement or draws.
internal sealed class TapSafety
{
    private readonly int keys;
    private readonly string fingerprint;
    private readonly ManiaObject[] originals;
    private readonly Dictionary<int, OriginalObservationId[]> events;
    private readonly LaneGeometryIndex geometry;
    private readonly CanonicalPlayableGeometry playable;

    internal TapSafety(ManiaChart chart)
    {
        TapHeadShadow.RequireOriginal(chart);
        keys = chart.KeyCount;
        fingerprint = TapHeadShadow.Invariant(() => MapperEvidenceProfileBuilder.ComputeFingerprint(chart));
        originals = chart.OriginalObjects.ToArray();
        events = originals.Select((o, i) => (o.StartTime, Id: new OriginalObservationId(i)))
            .GroupBy(x => x.StartTime).ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToArray());
        var timeline = new BeatTimeline(chart.TimingPoints);
        playable = new CanonicalPlayableGeometry(timeline);
        var heads = new OriginalChartAnalysis(chart, timeline).Heads;
        geometry = new LaneGeometryIndex(keys, heads);
        // Do not let decimal projection collapse distinct observed events.
        decimal? last = null;
        foreach (var time in events.Keys.Order())
        {
            var beat = playable.Beat(time);
            if (beat <= last || timeline.ToTimeMilliseconds(beat) != time)
                throw new InvalidDataException("Ambiguous canonical time.");
            last = beat;
        }
    }

    internal (int[] Legal, int? StrictLane) Review(TapHeadShadow.Observation row)
    {
        if (row.Fingerprint != fingerprint || !events.TryGetValue(row.Time, out var ids)
            || !row.EventIds.SequenceEqual(ids))
            throw new InvalidDataException("Foreign or damaged event.");

        var lanes = ids.Select(id => originals[id.Value].Lane).Order().ToArray();
        var evidence = new HashSet<int>();
        foreach (var relation in row.Alternatives)
        {
            var key = relation.Key;
            if (key.KeyCount != keys || key.CompletionType != OriginalHeadMemberType.TapHead
                || !key.ReducedLongNoteHeadLanes.IsEmpty || !key.ReducedTapHeadLanes.SequenceEqual(lanes)
                || !evidence.Add(key.CompletionLane) || relation.Witnesses.IsDefaultOrEmpty)
                throw new InvalidDataException("Invalid or repeated completion.");

            int? last = null;
            foreach (var w in relation.Witnesses)
            {
                if (w.HeadTime >= row.Time || w.HeadTime <= last
                    || !events.TryGetValue(w.HeadTime, out var full)
                    || w.HeadBeat != playable.Beat(w.HeadTime)
                    || w.SourceGroupId != FormattableString.Invariant(
                        $"{fingerprint}/H-{w.HeadTime}-{w.HeadBeat}-{string.Join('-', full)}")
                    || !w.HeldBeforeHeadLanes.IsEmpty
                    || w.ObservedFullStateSignature != new OriginalHeadState(keys,
                        [.. lanes.Append(key.CompletionLane).Order()], [], [], [.. full]).StructuralSignature
                    || !full.SequenceEqual(w.FullOriginalMemberObservationIds)
                    || !full.Contains(w.CompletionObservationId)
                    || w.CompletionType != key.CompletionType || w.CompletionLane != key.CompletionLane
                    || originals[w.CompletionObservationId.Value].Lane != key.CompletionLane
                    || !full.Where(i => i != w.CompletionObservationId).SequenceEqual(w.VisibleReducedMemberObservationIds)
                    || !w.VisibleReducedMemberObservationIds.Select(i => originals[i.Value].Lane).Order().SequenceEqual(lanes))
                    throw new InvalidDataException("Inconsistent earlier joint witness.");
                last = w.HeadTime;
            }
        }

        // Tap hard validity only. RequiredGapBeats is specific to LN mutations.
        var legal = geometry.FindLegalTapLanes(playable.Beat(row.Time), new AddNotesStatistics()).ToArray();
        return (legal, Strict(evidence, legal));
    }

    internal static int? Strict(IReadOnlySet<int> evidence, int[] legal) =>
        evidence.Count == 1 && legal.Contains(evidence.Single()) ? evidence.Single() : null;
}
