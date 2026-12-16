using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManiaAddNotesLab.Core;
using ManiaAddNotesLab.R7;

internal static class Program
{
    private const string Identity = "r7.additive-surface.1";
    private const int MaxMapBytes = 1 << 20;
    private static readonly JsonSerializerOptions Output = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            if (args.Length == 1 && args[0] == "--fixture")
            {
                Emit(Observe("public-fixture", "synthetic", Fixture()));
                return 0;
            }

            // Local experiment admission is the prospectively frozen R7 supervisor.
            // This process independently verifies the bounded bytes it parses.
            if (args.Length != 2 || args[0] != "--manifest"
                || Environment.GetEnvironmentVariable("R7_EXPERIMENT_MANIFEST") is not string approved
                || Path.GetFullPath(args[1]) != Path.GetFullPath(approved))
                throw new InvalidDataException("Use --fixture, or a manifest issued by the local experiment supervisor.");
            if (Console.OpenStandardInput().ReadByte() != 1)
                throw new InvalidDataException("Worker did not receive supervisor handshake.");
            using var input = File.OpenRead(approved);
            if (input.Length is < 1 or > MaxMapBytes)
                throw new InvalidDataException("Invalid manifest size.");
            using var manifest = JsonDocument.Parse(input);
            var rows = new List<object>();
            foreach (var pin in manifest.RootElement.GetProperty("Charts").EnumerateArray())
            {
                string id = pin.GetProperty("Id").GetString()!;
                string role = pin.GetProperty("Role").GetString()!;
                var filePin = pin.GetProperty("File");
                string path = filePin.GetProperty("Path").GetString()!;
                var expected = new TapPanelInput.Expected(filePin.GetProperty("Sha256").GetString()!,
                    filePin.GetProperty("Bytes").GetInt32(), pin.GetProperty("Keys").GetInt32(),
                    pin.GetProperty("Objects").GetInt32(), pin.GetProperty("HeadEvents").GetInt32());
                if (expected.Bytes is < 1 or > MaxMapBytes || !Path.IsPathFullyQualified(path))
                    throw new InvalidDataException("Invalid chart reference.");
                using var file = File.OpenRead(path);
                if (file.Length != expected.Bytes)
                    throw new InvalidDataException("Chart differs from manifest length.");
                byte[] body = new byte[expected.Bytes];
                file.ReadExactly(body);
                var chart = TapPanelInput.Check(body, expected, default);
                rows.Add(Observe(id, role, chart));
            }
            if (rows.Count != 12)
                throw new InvalidDataException("Expected twelve prospectively pinned charts.");
            Emit(new { identity = Identity, charts = rows });
            return 0;
        }
        catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException
            or InvalidOperationException or KeyNotFoundException or JsonException)
        {
            Console.Error.WriteLine($"R7 additive observation stopped ({e.GetType().Name}): {e.Message}");
            return 2;
        }
    }

    private static ManiaChart Fixture()
    {
        ManiaObject[] pattern =
        [
            ManiaObject.Tap(0, 0), ManiaObject.Tap(2, 0),
            ManiaObject.Tap(0, 250), ManiaObject.Ln(3, 375, 950),
            ManiaObject.Tap(0, 500), ManiaObject.Tap(0, 750),
            ManiaObject.Tap(1, 900), ManiaObject.Tap(1, 1000)
        ];
        var originals = Enumerable.Range(0, 16).SelectMany(part =>
            pattern.Select((note, i) => note with
            {
                StartTime = note.StartTime + 1250 * part,
                EndTime = note.EndTime + 1250 * part,
                Sequence = part * pattern.Length + i
            })).ToArray();
        return new() { KeyCount = 4, Lines = [], TimingPoints = [new(0, 500)], OriginalObjects = originals };
    }

    internal static object Observe(string id, string role, ManiaChart chart,
        Func<string, IEnumerable<QueryCandidate>>? extraQuery = null)
    {
        var watch = Stopwatch.StartNew();
        var pool = new CandidatePool(chart, fingerprint =>
            CandidatePool.ClearRice(chart, fingerprint).Concat(extraQuery?.Invoke(fingerprint) ?? []));
        var results = new List<object>();
        foreach (var profile in Profiles())
        {
            var run = Composition.Run(pool, profile);
            if (MapperEvidenceProfileBuilder.ComputeFingerprint(chart) != pool.Fingerprint
                || chart.AddedObjects.Count != 0 || chart.ArticulationReplacements.Count != 0)
                throw new InvalidDataException("Intact chart changed during composition.");
            var additions = run.Added;
            var finalNotes = chart.OriginalObjects.Concat(additions.Select(c => c.Shape.ToObject(0))).ToArray();
            var finalLaneGaps = finalNotes.GroupBy(note => note.Lane).SelectMany(lane =>
            {
                var notes = lane.OrderBy(note => note.StartTime).ToArray();
                return notes.Zip(notes.Skip(1), (a, b) => new
                {
                    Gap = pool.Playable.Beat(b.StartTime) - pool.Playable.Beat(a.EndTime ?? a.StartTime),
                    InvolvesAddition = a.IsSynthetic || b.IsSynthetic,
                    IsLnRetrigger = a.EndTime.HasValue && b.EndTime.HasValue
                });
            }).Where(pair => pair.InvolvesAddition).ToArray();
            int concurrentLns = 0, peakLnColumns = 0;
            foreach (var instant in finalNotes.Where(o => o.EndTime.HasValue)
                         .SelectMany(o => new[] { (Time: o.StartTime, Delta: 1), (Time: o.EndTime!.Value, Delta: -1) })
                         .GroupBy(x => x.Time).OrderBy(g => g.Key))
            {
                concurrentLns += instant.Sum(item => item.Delta);
                peakLnColumns = Math.Max(peakLnColumns, concurrentLns);
            }
            var minimum = additions.Where(c => c.NearestGapBeats.HasValue)
                .Select(c => c.NearestGapBeats!.Value).Order().ToArray();
            var rank = additions.Where(c => c.GapRankWithinChart.HasValue)
                .Select(c => c.GapRankWithinChart!.Value).ToArray();
            results.Add(new
            {
                profile,
                run.Requested,
                run.EligibleCandidates,
                run.Deficit,
                run.BlockedByMutableGeometry,
                selected = additions.Length,
                attainedDensity = 100m * additions.Length / pool.OriginalCount,
                addedObjectsPerOriginalSecond = pool.DurationMilliseconds == 0 ? (decimal?)null
                    : 1000m * additions.Length / pool.DurationMilliseconds,
                addedHeadsPerOriginalBeat = pool.DurationBeats == 0 ? (decimal?)null : additions.Length / pool.DurationBeats,
                originalPlusAddedPeakHeadChord = chart.OriginalObjects.Select(o => o.StartTime)
                    .Concat(additions.Select(c => c.Shape.Head)).GroupBy(t => t).Max(g => g.Count()),
                newHeadCountsByEvent = additions.GroupBy(c => c.Shape.Head).GroupBy(g => g.Count())
                    .OrderBy(g => g.Key).Select(g => new { heads = g.Key, events = g.Count() }),
                longNotes = additions.Count(c => c.Shape.Release.HasValue),
                addedReleasesPerOriginalBeat = pool.DurationBeats == 0 ? (decimal?)null
                    : additions.Count(c => c.Shape.Release.HasValue) / pool.DurationBeats,
                peakLnColumnsAfterComposition = peakLnColumns,
                zeroGapLnRetriggersInvolvingAddition = finalLaneGaps.Count(x => x.IsLnRetrigger && x.Gap == 0),
                minimumFinalLaneGapInvolvingAddition = finalLaneGaps.Length == 0 ? (decimal?)null
                    : finalLaneGaps.Min(x => x.Gap),
                addedLaneTimeBeats = additions.Sum(c => c.DurationBeats),
                minimumGapBeats = minimum.Length == 0 ? (decimal?)null : minimum[0],
                medianNearestOriginalGapBeats = Median(minimum),
                meanGapRankWithinChart = rank.Length == 0 ? (decimal?)null : rank.Average(),
                selectedHavingJointWitness = additions.Count(c => c.HasJoint),
                selectedHavingContextualJoint = additions.Count(c => c.HasContextualJoint),
                selectedWithExplicitNoAddition = additions.Count(c => c.HasExplicitNoAddition),
                run.CompositionWitnessStatus,
                run.TrajectoryFingerprint,
                run.PlacementSetFingerprint,
                selectedByFamily = additions.GroupBy(c => c.Family).OrderBy(g => g.Key)
                    .Select(g => new { family = g.Key, count = g.Count() }),
                placements = additions.Select(c => new
                {
                    c.Shape, c.Family, c.HasJoint, c.HasContextualJoint, c.HasExplicitNoAddition,
                    c.FromAdjacentClock, c.NearestGapBeats, c.GapRankWithinChart, c.Citations
                })
            });
        }
        return new
        {
            id, role, keymode = chart.KeyCount, pool.OriginalCount,
            pool.GeometricRejections, pool.Fingerprint,
            census = pool.Candidates.GroupBy(c => c.Family).OrderBy(g => g.Key).Select(g => new
            {
                family = g.Key, legal = g.Count(), joint = g.Count(c => c.HasJoint),
                contextual = g.Count(c => c.HasContextualJoint), explicitNoAddition = g.Count(c => c.HasExplicitNoAddition),
                geometryProposals = g.Count(c => c.FromAdjacentClock)
            }),
            wallMs = watch.ElapsedMilliseconds,
            results
        };
    }

    private static decimal? Median(decimal[] sorted) => sorted.Length == 0 ? null
        : (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2m;

    private static IEnumerable<Profile> Profiles()
    {
        // Prespecified levels for isolation and interactions; no production defaults.
        yield return new("zero", 0m, Aggressiveness.WiderGapFirst, Fidelity.PreferJoint);
        yield return new("density-low", 1m, Aggressiveness.WiderGapFirst, Fidelity.PreferJoint);
        yield return new("density-high", 3m, Aggressiveness.WiderGapFirst, Fidelity.PreferJoint);
        yield return new("aggression-narrower", 3m, Aggressiveness.NarrowerGapFirst, Fidelity.PreferJoint);
        yield return new("fidelity-require", 3m, Aggressiveness.WiderGapFirst, Fidelity.RequireJoint);
        yield return new("fidelity-geometry", 3m, Aggressiveness.WiderGapFirst, Fidelity.GeometryOnly);
        yield return new("training-narrower", 3m, Aggressiveness.NarrowerGapFirst, Fidelity.GeometryOnly);
        yield return new("temporal-earliest", 3m, Aggressiveness.WiderGapFirst, Fidelity.PreferJoint, EventOrder.Earliest);
    }

    private static void Emit(object result) => Console.WriteLine(JsonSerializer.Serialize(result, Output));
}
