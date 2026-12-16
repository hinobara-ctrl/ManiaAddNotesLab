using System.Diagnostics;
using System.Text.Json;

internal static class Program
{
    const int Budget = 128 * 1024 * 1024;

    static int Main(string[] args)
    {
        try
        {
            if (args.Length is not (2 or 3) || !OperatingSystem.IsWindows())
                throw new ArgumentException("Expected manifest and approved SHA on Windows.");
            if (args.Length == 3 && Console.OpenStandardInput().ReadByte() != 1)
                throw new InvalidOperationException("Worker must be supervised.");
            var panel = Panel.Load(args[0], args[1]);
            if (args.Length == 3)
            {
                // Child process. No files are created here.
                var entry = panel.Entries[int.Parse(args[2])];
                var bytes = Panel.Read(Path.Combine(panel.Root, entry.FileName), entry.Pin.Bytes);
                var chart = TapObservation.Measure(bytes, entry.Pin, new());
                var summary = TapObservation.Aggregate("single", [chart]);
                if (summary.Denominators.OfferedCharts != 1 || chart.Status == TapChartStatus.IntegrityFailure)
                    throw new InvalidDataException();
                JsonSerializer.Serialize(Console.OpenStandardOutput(), Result.Project(chart));
                return 0;
            }

            using var stop = new CancellationTokenSource();
            Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
            var output = panel.Output;
            var temp = output + "." + Guid.NewGuid().ToString("N") + ".part";
            var results = new List<Result>();
            var self = Environment.ProcessPath!;
            if (!Path.GetFileName(self).Equals("S2Panel.exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use the apphost.");
            int remaining = Budget;
            for (int i = 0; i < panel.Entries.Length; i++)
            {
                stop.Token.ThrowIfCancellationRequested();
                var watch = Stopwatch.StartNew();
                var payload = S2Guard.Run(self, [Path.GetFullPath(args[0]), args[1], i.ToString()],
                    remaining, 120, 2L << 30, stop.Token, out ulong peak);
                if ((remaining -= payload.Length) <= 0) throw new InvalidDataException();
                var result = JsonSerializer.Deserialize<Result>(payload) ?? throw new InvalidDataException();
                var entry = panel.Entries[i];
                result.Validate(entry);
                if (results.Any(r => r.Fingerprint == result.Fingerprint)) throw new InvalidDataException();
                results.Add(result with { Id = entry.Id, WallMs = watch.ElapsedMilliseconds, PeakJobBytes = peak });
            }
            var valid = results.Where(c => c.InScope).ToArray();
            var groups = valid.GroupBy(c => (c.Keys, Small:c.Events < 300));
            string verdict = valid.Length != panel.Entries.Length ? "indeterminate" :
                valid.All(c => c.Metrics.U == 0) ? "insufficient-coverage" :
                valid.All(c => c.Metrics.Different == 0) ? "no-contrast" : "technical-feasibility";
            var shared = new {
                Manifest = args[1], Verdict = verdict, Offered = results.Count, Valid = valid.Length,
                Excluded = results.Count - valid.Length, Charts = results, Overall = Summary(valid)
            };
            var report = panel.Design is null
                ? JsonSerializer.SerializeToUtf8Bytes(new {
                    shared.Manifest, shared.Verdict, shared.Offered, shared.Valid, shared.Excluded, shared.Charts, shared.Overall,
                    Keymodes = valid.GroupBy(c => c.Keys).Select(g => new { Keys = g.Key, Stats = Summary(g) }),
                    Cells = groups.Select(g => new { g.Key.Keys, Band = g.Key.Small ? "100-299" : "300-600", Stats = Summary(g) })
                })
                : JsonSerializer.SerializeToUtf8Bytes(new {
                    shared.Manifest, PanelDesign = panel.Design, shared.Verdict, shared.Offered, shared.Valid,
                    shared.Excluded, shared.Charts, shared.Overall,
                    Assignment = Assignment(results),
                    Keymodes = results.GroupBy(c => c.Keys).OrderBy(g => g.Key).Select(g => new {
                        Keys = g.Key, Assignment = Assignment(g.ToArray()), Stats = Summary(g.Where(c => c.InScope))
                    })
                });
            if (report.Length > Budget) throw new InvalidDataException();
            stop.Token.ThrowIfCancellationRequested();
            using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(report);
                file.Flush(true);
            }
            if (!File.ReadAllBytes(temp).AsSpan().SequenceEqual(report)) throw new InvalidDataException();
            stop.Token.ThrowIfCancellationRequested();
            File.Move(temp, output);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"No panel published. {ex.GetType().Name}");
            return 1;
        }
    }

    static object Assignment(IReadOnlyList<Result> charts)
    {
        var valid = charts.Where(c => c.InScope).Select(c => c.Metrics).ToArray();
        return new {
            Offered = charts.Count,
            Excluded = charts.Count - valid.Length,
            WithoutIntervention = valid.Count(m => m.U == 0),
            ExpectedDifferencePerAssignment = valid.Length == charts.Count
                ? valid.Average(m => m.ExpectedDifference ?? 0)
                : (double?)null
        };
    }

    static object Summary(IEnumerable<Result> charts)
    {
        var rows = charts.ToArray();
        return new {
            Charts = rows.Length, WithU = rows.Count(c => c.Metrics.U > 0),
            WithContrast = rows.Count(c => c.Metrics.Different > 0),
            Abstentions = rows.SelectMany(c => c.Rows).Where(r => r.U == null)
                .GroupBy(r => r.Cause).ToDictionary(g => g.Key, g => g.Count()),
            EventWeighted = Stats.From(rows.SelectMany(c => c.Rows).ToArray()),
            EqualChartCE = rows.Average(c => c.Metrics.CE),
            EqualChartCU = rows.Average(c => c.Metrics.CU),
            EqualEligibleChartCD = rows.Average(c => c.Metrics.CD),
            EqualEligibleChartDifference = rows.Average(c => c.Metrics.ExpectedDifference)
        };
    }
}

internal record Event(int Time, int[] Lanes, int[] Evidence, int[] WitnessCounts, int[] Legal,
    int[] Intersection, int? U, string Cause, int EarlierIdentical);

internal record Stats(int Queries, int Evidence, int U, int Different, int Forced, int Witnesses,
    double? CE, double? CU, double? CD, double? ExpectedDifference)
{
    public static Stats From(Event[] rows)
    {
        var n = rows.Length;
        var e = rows.Count(r => r.Evidence.Length != 0);
        var eligible = rows.Where(r => r.U != null).ToArray();
        int u = eligible.Length, d = eligible.Count(r => r.Legal.Length > 1);
        return new(n,e,u,d,u-d,rows.Sum(r => r.WitnessCounts.Sum()),
            n == 0 ? null : (double)e/n, n == 0 ? null : (double)u/n, u == 0 ? null : (double)d/u,
            u == 0 ? null : eligible.Average(r => 1d - 1d/r.Legal.Length));
    }
}

internal record Result(string Id, string Sha, string Fingerprint, int Keys, int Objects, int Events,
    bool InScope, string[] Exclusions, Event[] Rows, long WallMs, ulong PeakJobBytes = 0)
{
    public Stats Metrics => Stats.From(Rows);

    public static Result Project(TapChartObservationReport chart)
    {
        var previous = new Dictionary<string,int>();
        var rows = chart.Rows.Select(r =>
        {
            var state = string.Join(',', r.OriginalTapLanes);
            int earlier = previous.GetValueOrDefault(state);
            previous[state] = earlier + 1;
            return new Event(r.TimeMs, [..r.OriginalTapLanes], [..r.EvidenceLanes],
                r.Alternatives.Select(a => a.WitnessCount).ToArray(), [..r.LegalLanes],
                [..r.EvidenceLegalIntersectionLanes], r.StrictLaneU, r.AbstentionCause.ToString(), earlier);
        }).ToArray();
        var s = Stats.From(rows);
        if (s.Queries != chart.ExecutedQueries || s.Evidence != chart.EventsWithAlternatives
            || s.U != chart.UEligibleEvents || s.Different != chart.UAndCCanDifferEvents
            || s.Forced != chart.UAndCIdenticalForcedEvents || s.Witnesses != chart.TotalWitnessReferences
            || s.Queries - s.U != chart.Abstentions.TotalAbstentions)
            throw new InvalidDataException();
        return new("", chart.ByteSha256!, chart.ChartFingerprint!, chart.Keymode, chart.OriginalObjectCount,
            chart.OriginalEventCount, chart.IsValidObservationalRun,
            chart.OutOfScopeCauses.Select(c => c.ToString()).ToArray(), rows, 0);
    }

    public void Validate(Entry entry)
    {
        if (Sha != entry.Pin.Sha256 || Keys != entry.Pin.Keys || Objects != entry.Pin.Objects
            || Events != entry.Pin.Events || Rows.Length != (InScope ? Events : 0)
            || string.IsNullOrEmpty(Fingerprint) || InScope != (Exclusions.Length == 0)
            || (InScope && Rows.Sum(r => r.Lanes.Length) != Objects)
            || !Rows.Select(r => r.Time).SequenceEqual(Rows.Select(r => r.Time).Distinct().Order()))
            throw new InvalidDataException();
        foreach (var r in Rows)
            if (!r.Evidence.Order().SequenceEqual(r.Intersection)
                || !r.Legal.SequenceEqual(Enumerable.Range(0, Keys).Except(r.Lanes))
                || r.WitnessCounts.Length != r.Evidence.Length || r.WitnessCounts.Any(n => n <= 0)
                || r.U != TapSafety.Strict(r.Evidence.ToHashSet(), r.Legal))
                throw new InvalidDataException();
    }
}
