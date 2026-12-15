using ManiaAddNotesLab.Core;
using static ManiaAddNotesLab.Core.GeometrySafetyAttributionResearch;

namespace ManiaAddNotesLab.Tests;

// Test assembly only. An in-memory proof is the only result. No chart or path escapes.
internal static class TapPilotFixture
{
    internal sealed record Pair(int[] Events, int? EventIndex, double? AdmissionDraw, bool Admitted,
        int[] Evidence, int[] Legal, int? U, int? ControlIndex)
    {
        public int? Time => EventIndex is int i ? Events[i] : null;
        public int? C => ControlIndex is int i ? Legal[i] : null;
    }

    internal static Pair Draw(ManiaChart chart, double q, int eventSeed, int admissionSeed, int controlSeed,
        int first = int.MinValue, int last = int.MaxValue)
    {
        if (!double.IsFinite(q) || q is < 0 or > 1 || first > last)
            throw new ArgumentOutOfRangeException();
        var safety = new TapSafety(chart);
        var domain = TapHeadShadow.Inspect(chart).Where(row => row.Time >= first && row.Time <= last)
            .Select(row => (Row: row, Geometry: safety.Review(row)))
            .Where(x => x.Geometry.StrictLane.HasValue).ToArray();
        var times = domain.Select(x => x.Row.Time).ToArray();
        if (domain.Length == 0) return new([], null, null, false, [], [], null, null);
        int index = new SeededRandom(eventSeed).Next(times.Length);
        var (row, geometry) = domain[index];
        double? draw = q is 0 or 1 ? null : new SeededRandom(admissionSeed).NextDouble();
        bool admit = q == 1 || draw < q;
        return new(times, index, draw, admit, row.Alternatives.Select(x => x.Key.CompletionLane).ToArray(),
            geometry.Legal, admit ? geometry.StrictLane : null,
            admit ? new SeededRandom(controlSeed).Next(geometry.Legal.Length) : null);
    }

    internal sealed record Proof(string Source, int Time, int Lane, int AddedIndex, int[] OriginalToOutput);

    internal static Proof Verify(string fixture, int time, int lane,
        Func<string, string>? transport = null, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var source = OsuBeatmap.Parse(fixture);
        var safety = new TapSafety(source);
        var row = TapHeadShadow.Inspect(source).SingleOrDefault(r => r.Time == time);
        if (row is null || !safety.Review(row).Legal.Contains(lane))
            throw new InvalidDataException("Expected an existing event and a free lane.");
        var original = source.OriginalObjects;
        var timeline = new BeatTimeline(source.TimingPoints);
        var addition = ManiaObject.Tap(lane, time, true, original.Count)
            with { Origin = AddedObjectOrigin.HeadOpportunity };
        var trial = new ManiaChart { KeyCount = source.KeyCount, Lines = source.Lines.ToArray(),
            TimingPoints = source.TimingPoints.ToArray(), OriginalObjects = original.ToArray(),
            AddedObjects = [addition] };

        GeometrySafetyObject Snapshot(ManiaObject o, int i, GeometrySnapshotRole role)
        {
            var beat = timeline.ToBeatDecimal(o.StartTime);
            return Object(row.Fingerprint, role, o, beat, beat, i);
        }

        GeometrySafetyObject[] Check(IEnumerable<ManiaObject> objects, GeometrySnapshotRole role)
        {
            var state = objects.Select((o, i) => Snapshot(o, i, role)).ToArray();
            if (!AuditSnapshot(row.Fingerprint, source.KeyCount, state).HardViolations.IsEmpty)
                throw new InvalidDataException("Invalid snapshot.");
            return state;
        }

        var parents = Check(original, GeometrySnapshotRole.Source);
        var mutation = new GeometryMutation(Snapshot(addition, original.Count, GeometrySnapshotRole.Treatment),
            0m, new(FormattableString.Invariant($"{row.Fingerprint}/{time}/{lane}"), GeometryMutationCause.TreatmentDirect,
                "mapper-derived.tap-intact.1", "synthetic", row.Time.ToString(System.Globalization.CultureInfo.InvariantCulture), null));
        if (EvaluateMutation(row.Fingerprint, source.KeyCount, parents, mutation).Violation != GeometryHardViolationKind.None)
            throw new InvalidDataException("Invalid mutation.");
        Check(trial.AllObjects, GeometrySnapshotRole.Treatment);
        token.ThrowIfCancellationRequested();

        // The legacy writer owns Version/BeatmapID normalization. Compare against
        // its no-addition output, including all non-object lines and the final newline.
        var expected = OsuBeatmap.Write(trial, 1);
        var received = transport is null ? expected : transport(expected);
        token.ThrowIfCancellationRequested();
        if (received != expected) throw new InvalidDataException("Incomplete or altered output.");
        var parsed = OsuBeatmap.Parse(received);
        TapHeadShadow.RequireOriginal(parsed);
        if (parsed.KeyCount != source.KeyCount || !parsed.TimingPoints.SequenceEqual(source.TimingPoints)
            || parsed.OriginalObjects.Count != original.Count + 1)
            throw new InvalidDataException("Roundtrip drift.");
        Check(parsed.OriginalObjects, GeometrySnapshotRole.Treatment);

        var sorted = trial.AllObjects.OrderBy(o => o.StartTime).ThenBy(o => o.IsSynthetic)
            .ThenBy(o => o.Sequence).ToArray();
        int addedIndex = Array.IndexOf(sorted, addition);
        var lineage = new int[original.Count];
        for (int i = 0; i < sorted.Length; i++)
        {
            var a = sorted[i];
            var b = parsed.OriginalObjects[i];
            if (a.StartTime != b.StartTime || a.Lane != b.Lane || a.Type != b.Type
                || a.EndTime != b.EndTime || (!a.IsSynthetic && a.RawLine != b.RawLine))
                throw new InvalidDataException("Object mismatch.");
            if (!a.IsSynthetic) lineage[a.Sequence] = i;
        }
        var lines = parsed.Lines.ToList();
        int start = lines.FindIndex(l => l.Trim() == "[HitObjects]");
        lines.RemoveAt(start + 1 + addedIndex);
        if (string.Join(Environment.NewLine, lines) != OsuBeatmap.Write(source, 1))
            throw new InvalidDataException("Unexpected side effect.");
        token.ThrowIfCancellationRequested();
        return new(row.Fingerprint, time, lane, addedIndex, lineage);
    }
}
