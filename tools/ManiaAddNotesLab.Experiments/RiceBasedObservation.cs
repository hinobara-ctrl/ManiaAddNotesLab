using System.Globalization;
using ManiaAddNotesLab.Core;

internal sealed record RicePopulation(int RiceEvents, int Domain, int Interior, int Endpoint, int LnOnly, int LongNotes);
internal sealed record RiceEvent(int Time, int[] OriginalIds, int[] Lanes, int[] Evidence, int[] WitnessCounts,
    int[] LatestWitnessTimes, int[] Legal, int[] Intersection, int? U, TapAbstentionCause Cause, int EarlierIdentical);
internal sealed record RiceObservation(string Fingerprint, RicePopulation Population, RiceEvent[] Rows);

internal static class RiceBasedObservation
{
    internal const string Identity = "mapper-derived.rice-intact-clear.1";
    internal const string Schema = "rice-observation.1";

    private static bool RawObjectMatches(ManiaObject obj, int keys)
    {
        if (obj.RawLine is null) return true; // Constructed research fixtures.
        var f = obj.RawLine.Split(',', 6);
        static bool Read(string s, out int n) =>
            int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
        if (f.Length < 5 || !Read(f[0], out var x) || x is < 0 or >= 512
            || x * keys / 512 != obj.Lane || !Read(f[2], out var time) || time != obj.StartTime
            || !Read(f[3], out var flags)) return false;
        int type = flags & ~(4 | 16 | 32 | 64);
        return obj.Type == ManiaObjectType.Tap ? type == 1
            : type == 128 && f.Length == 6 && Read(f[5].Split(':', 2)[0], out var end) && end == obj.EndTime;
    }

    internal static RiceObservation Observe(ManiaChart chart, CancellationToken stop = default) =>
        TapHeadShadow.Invariant(() => ObserveOriginals(chart, stop));

    private static RiceObservation ObserveOriginals(ManiaChart chart, CancellationToken stop)
    {
        ArgumentNullException.ThrowIfNull(chart);
        stop.ThrowIfCancellationRequested();
        if (chart.KeyCount is < 1 or > 18 || chart.AddedObjects.Count != 0 || chart.ArticulationReplacements.Count != 0
            || chart.TimingPoints.Count == 0 || chart.TimingPoints.Any(p => p is null || p.BeatLength <= 0)
            || chart.OriginalObjects.Any(o => o is null || o.IsSynthetic || o.Origin != AddedObjectOrigin.None
                || o.Lane < 0 || o.Lane >= chart.KeyCount || !RawObjectMatches(o, chart.KeyCount)
                || (o.Type switch
                {
                    ManiaObjectType.Tap => o.EndTime.HasValue,
                    ManiaObjectType.LongNote => !o.EndTime.HasValue || o.EndTime <= o.StartTime,
                    _ => true
                })))
            throw new InvalidDataException("Invalid original objects.");

        int keys = chart.KeyCount;
        var timeline = new BeatTimeline(chart.TimingPoints);
        var playable = new CanonicalPlayableGeometry(timeline);
        var analysis = new OriginalChartAnalysis(chart, timeline);
        var geometry = new LaneGeometryIndex(keys, analysis.Heads);
        foreach (var lane in analysis.ByLane)
            for (var i = 1; i < lane.Count; i++)
            {
                var before = lane[i - 1];
                var after = lane[i];
                if (before.StartBeat == after.StartBeat || before.EndBeat > after.StartBeat
                    || (before.EndBeat == after.StartBeat && before.Object.Type == ManiaObjectType.LongNote
                        && after.Object.Type == ManiaObjectType.Tap))
                    throw new InvalidDataException("Duplicate or overlapping original lane occupancy.");
            }

        var taps = chart.OriginalObjects.Select((o, id) => (o, id))
            .Where(x => x.o.Type == ManiaObjectType.Tap).ToLookup(x => x.o.StartTime);
        var starts = analysis.LongNotes.ToLookup(x => x.Object.StartTime);
        var ends = analysis.LongNotes.ToLookup(x => x.Object.EndTime!.Value);
        var times = taps.Select(g => g.Key).Union(starts.Select(g => g.Key)).Union(ends.Select(g => g.Key)).Order();
        var prefix = new Dictionary<(int Reduced, int Extra), (int Count, int Latest)>();
        var repeats = new Dictionary<int, int>();
        var rows = new List<RiceEvent>();
        int active = 0, interior = 0, endpoint = 0, lnOnly = 0, chordDonors = 0;
        decimal? previousBeat = null;
        foreach (int time in times)
        {
            stop.ThrowIfCancellationRequested();
            decimal beat = playable.Beat(time);
            if (beat <= previousBeat || timeline.ToTimeMilliseconds(beat) != time)
                throw new InvalidDataException("Ambiguous canonical time.");
            previousBeat = beat;
            int startCount = starts[time].Count(), endCount = ends[time].Count();
            bool hasEndpoint = startCount != 0 || endCount != 0;
            active -= endCount;
            if (active < 0) throw new InvalidDataException("Unmatched release.");
            if (!taps.Contains(time)) lnOnly++;
            else if (hasEndpoint) endpoint++;
            else if (active != 0) interior++;
            else
            {
                var members = taps[time].ToArray();
                int[] lanes = members.Select(m => m.o.Lane).Order().ToArray();
                int mask = lanes.Aggregate(0, (value, lane) => value | (1 << lane));
                int[] legal = geometry.FindLegalTapLanes(beat, new AddNotesStatistics()).ToArray();
                if (!legal.SequenceEqual(Enumerable.Range(0, keys).Except(lanes)))
                    throw new InvalidDataException("Clear-event geometry contradicts native occupancy.");
                var evidence = new List<int>();
                var counts = new List<int>();
                var latest = new List<int>();
                for (int lane = 0; lane < keys; lane++)
                    if (prefix.TryGetValue((mask, lane), out var witness))
                    {
                        evidence.Add(lane);
                        counts.Add(witness.Count);
                        latest.Add(witness.Latest);
                    }
                var intersection = evidence.Intersect(legal).ToArray();
                if (!intersection.SequenceEqual(evidence))
                    throw new InvalidDataException("Clear-event completion is outside geometry.");
                int? u = TapSafety.Strict(evidence.ToHashSet(), legal);
                int recurrence = repeats.GetValueOrDefault(mask);
                var cause = u.HasValue ? TapAbstentionCause.NoneEligibleForU
                    : lanes.Length == keys ? TapAbstentionCause.SaturatedEvent
                    : chordDonors == 0 ? TapAbstentionCause.NoEarlierChordDonors
                    : evidence.Count == 0 ? TapAbstentionCause.EmptyAlternativesDespiteDonors
                    : TapAbstentionCause.CompetingAlternativesMultipleLegal;
                rows.Add(new(time, members.Select(m => m.id).ToArray(), lanes, evidence.ToArray(), counts.ToArray(),
                    latest.ToArray(), legal, intersection, u, cause, recurrence));
                repeats[mask] = recurrence + 1;
                // Index only after observing this target. Removing one lane preserves an exact
                // jointly observed donor state. No IDs are taken from a projected chart.
                if (lanes.Length >= 2)
                {
                    chordDonors++;
                    foreach (int lane in lanes)
                    {
                        var key = (mask ^ (1 << lane), lane);
                        prefix[key] = (prefix.GetValueOrDefault(key).Count + 1, time);
                    }
                }
            }
            active += startCount;
        }
        if (active != 0 || taps.Count != rows.Count + interior + endpoint)
            throw new InvalidDataException("Population did not reconcile.");
        return new(MapperEvidenceProfileBuilder.ComputeFingerprint(chart),
            new(taps.Count, rows.Count, interior, endpoint, lnOnly, analysis.LongNotes.Count), rows.ToArray());
    }
}
