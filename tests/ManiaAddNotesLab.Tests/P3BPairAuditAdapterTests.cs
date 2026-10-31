using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Xunit.Abstractions;

namespace ManiaAddNotesLab.Tests;

public sealed class P3BPairAuditAdapterTests
{
    private const string T = "R:Contained|D:1|O:-3";
    private const string S = "WL:2|DP:1|SL:False";
    private const string OtherT = "R:Contained|D:3|O:-1";
    private const string OtherS = "WL:3|DP:2|SL:False";
    private readonly ITestOutputHelper? output;
    public P3BPairAuditAdapterTests(ITestOutputHelper? output = null) => this.output = output;

    [Fact]
    public void E01_ExactJointKeepsOriginalObjectsAndWholeHoldout()
    {
        var target = Target(); var donor = O("D", 3);
        var x = Run(target, donor);
        Assert.Same(x.Holdout, x.Result.AuthoritativeHoldout);
        Assert.Same(donor, Assert.Single(x.Decisions, d => d.Accepted).Donor);
        Assert.Same(donor, x.Decisions[1].SingletonAudit.Eligible[0]);
        Assert.Equal(Lane0HoldoutState.JointUnique, x.Holdout.State);
        Assert.Equal(2, x.Result.DecisionCount);
        Assert.Equal(1, x.Result.Totals.Eligible);
        Assert.False(x.Result.ReferenceIntegrityFailed);
        Assert.False(x.Result.ScientificAcceptanceCertified);
    }

    [Fact]
    public void E02_NoContextPreservesRealRejectionsAndEmptyVocabulary()
    {
        var target = Target(); var x = Run(target);
        Assert.Equal(Lane0HoldoutState.NoContext, x.Holdout.State);
        Assert.False(x.Decisions[0].Accepted);
        Assert.Equal(1, x.Result.Totals.UniqueExcluded);
        Assert.Equal(1, x.Result.Totals.Target);
        var empty = Trace(target, [], Lane0SpatialResearch.Evaluate(target, []));
        Assert.Empty(empty.Decisions);
        Assert.True(empty.Result.Totals.PartitionValid);
    }

    [Fact]
    public void E03_ContradictionIsNotReplacedBySingletonStates()
    {
        var x = Run(Target(), O("other", 3, OtherT, OtherS));
        Assert.Equal(Lane0HoldoutState.Contradiction, x.Holdout.State);
        Assert.Equal(1, x.Result.Totals.Eligible);
        Assert.Equal(0, x.Holdout.MatchingJointDonors);
        Assert.Same(x.Holdout, x.Result.AuthoritativeHoldout);
    }

    [Fact]
    public void E04_AlternativesAndRepeatedJointSupportRemainAuthoritative()
    {
        var x = Run(Target(), O("exact-a", 3), O("exact-b", 5), O("other", 7, OtherT, OtherS));
        Assert.Equal(Lane0HoldoutState.JointAmongAlternatives, x.Holdout.State);
        Assert.Equal(3, x.Holdout.ComparableDonors);
        Assert.Equal(2, x.Holdout.MatchingJointDonors);
        Assert.Equal(2, x.Holdout.DistinctAlternatives);
        Assert.Equal(x.Holdout.Leakage.Eligible, x.Decisions.SelectMany(d => d.SingletonAudit.Eligible));
    }

    [Fact]
    public void E05_MarginalTrapNeverCreatesJointEvidence()
    {
        var x = Run(Target(), O("temporal", 3, T, OtherS), O("spatial", 5, OtherT, S));
        Assert.True(x.Holdout.TemporalMarginalSupported);
        Assert.True(x.Holdout.SpatialMarginalSupported);
        Assert.False(x.Holdout.JointSupported);
        Assert.False(x.Holdout.IndependentSupported);
        Assert.Equal(Lane0HoldoutState.Contradiction, x.Result.AuthoritativeHoldout.State);
    }

    [Theory]
    [InlineData(200)]
    [InlineData(201)]
    public void E06_EqualAndFutureAnchorsRemainExcluded(int time)
    {
        var x = Run(Target(), O("D", 3) with { AnchorTime = time });
        Assert.False(x.Decisions[1].Accepted);
        Assert.Equal(1, x.Decisions[1].SingletonAudit.TemporalExclusion);
        Assert.Equal(0, x.Decisions[1].SingletonAudit.FutureHeldIdentityExclusion);
    }

    [Fact]
    public void E07_PriorDonorWithFutureHeldIdentityIsRejected()
    {
        var x = Run(Target(), O("prior", 90));
        var pair = x.Decisions[1].SingletonAudit;
        Assert.Equal(0, pair.TemporalExclusion);
        Assert.Equal(1, pair.FutureHeldIdentityExclusion);
        Assert.Equal(0, pair.BothTemporalAndIdentity);
        Assert.Empty(pair.Eligible);
    }

    [Fact]
    public void E08_OverlappingReasonsStillExcludeOneVisit()
    {
        var target = Target();
        var donor = O("D", 90) with { ParentId = target.ParentId, GroupId = target.GroupId,
            EventId = target.EventId, ReleaseEndpointObservationIds = [2], AnchorTime = 200 };
        var x = Run(target, donor);
        var a = x.Decisions[1].SingletonAudit;
        Assert.Equal(1, a.Parent); Assert.Equal(1, a.TargetGroup); Assert.Equal(1, a.SameEvent);
        Assert.Equal(1, a.ReleaseEndpoint); Assert.Equal(1, a.TemporalExclusion);
        Assert.Equal(1, a.FutureHeldIdentityExclusion); Assert.Equal(1, a.BothTemporalAndIdentity);
        Assert.Equal(1, a.UniqueFutureHeldExcluded); Assert.Equal(1, a.UniqueExcluded);
    }

    [Theory]
    [InlineData("parent")]
    [InlineData("self")]
    [InlineData("group")]
    [InlineData("event")]
    [InlineData("release")]
    [InlineData("observation")]
    public void E09_IdentityHygieneUsesOriginalCounters(string reason)
    {
        var t = Target(); var d = O("D", 3);
        d = reason switch
        {
            "parent" => d with { ParentId = t.ParentId },
            "self" => t,
            "group" => d with { GroupId = t.GroupId },
            "event" => d with { EventId = t.EventId },
            "release" => d with { ReleaseEndpointObservationIds = [2] },
            "observation" => d with { ObservationIds = [1] },
            _ => throw new InvalidOperationException()
        };
        var x = Run(t, d); var a = x.Decisions[1].SingletonAudit;
        Assert.False(x.Decisions[1].Accepted);
        Assert.Equal(1, a.UniqueExcluded);
        Assert.Equal(1, reason switch
        {
            "parent" => a.Parent, "group" => a.TargetGroup, "event" => a.SameEvent,
            "release" => a.ReleaseEndpoint, _ => a.Target
        });
        if (reason == "self") Assert.Equal(1, a.Target); // not self + overlap counted twice
    }

    [Theory]
    [InlineData("synthetic")]
    [InlineData("composition")]
    [InlineData("incomplete")]
    [InlineData("duplicate-observation")]
    public void E10_IntegrityFailuresCanReconcileOnlyAsDiagnostics(string corruption)
    {
        var d = O("D", 3);
        d = corruption switch
        {
            "synthetic" => d with { IsSynthetic = true },
            "composition" => d with { ComponentOccurrenceIds = ["one", "two"] },
            "incomplete" => d with { CompleteIdentity = false },
            "duplicate-observation" => d with { ObservationIds = [3, 3] },
            _ => throw new InvalidOperationException()
        };
        var x = Run(Target(), d);
        Assert.Equal(Lane0HoldoutState.AmbiguousIntegrity, x.Holdout.State);
        Assert.True(x.Result.ReferenceIntegrityFailed);
        Assert.True(x.Result.Totals.IntegrityFailures > 0);
        Assert.False(x.Result.ScientificAcceptanceCertified);
    }

    [Fact]
    public void E10_MispairedSignatureIsNotInventedAsAnAuditorPredicate()
    {
        var t = Target(); var donor = O("D", 3) with { JointResultSignature = "mispaired" };
        var x = Run(t, donor);
        Assert.Equal(0, x.Result.Totals.IncompleteOrMispairedIdentity);
        Assert.Equal("mispaired", x.Decisions[1].Donor.JointResultSignature);
        var bridge = new P3BChartIdentityBridge(t.ChartId, new string('A', 64), new string('B', 64), 7, new string('C', 64));
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(t, x.Holdout, bridge));
        Assert.False(x.Result.ScientificAcceptanceCertified);
    }

    [Theory]
    [InlineData("family")]
    [InlineData("chart")]
    [InlineData("keymode")]
    [InlineData("query")]
    public void E11_OtherBucketsAreNotInventedAsRejectedVisits(string field)
    {
        var t = Target(); var donor = O("D", 3); var h = Lane0SpatialResearch.Evaluate(t, [t, donor]);
        var foreign = field switch
        {
            "family" => donor with { Family = Lane0Family.RiceHeadCompletion },
            "chart" => donor with { ChartId = "OTHER" },
            "keymode" => donor with { KeyCount = 4 },
            "query" => donor with { QuerySignature = "other-query" },
            _ => throw new InvalidOperationException()
        };
        var calls = 0;
        Assert.Throws<InvalidDataException>(() => P3BPairAuditAdapter.TraceAndReconcile(t, [t, foreign], h,
            true, _ => calls++));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void E11_RepeatedVisitsAreNotDeduplicatedOrReordered()
    {
        var t = Target(); var d = O("z", 3); var other = O("a", 5);
        var x = Run(t, d, other, d);
        Assert.Equal(new[] { "target", "z", "a", "z" }, x.Decisions.Select(x => x.Donor.OccurrenceId));
        Assert.Equal(new[] { 0, 1, 2, 3 }, x.Decisions.Select(x => x.VisitOrdinal));
        Assert.Equal(3, x.Result.Totals.Eligible);
        Assert.Same(d, x.Decisions[1].Donor); Assert.Same(d, x.Decisions[3].Donor);
        var bridge = new P3BChartIdentityBridge(t.ChartId, new string('A', 64), new string('B', 64), 7, new string('C', 64));
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(t, x.Holdout, bridge));
    }

    [Theory]
    [InlineData("Target")]
    [InlineData("TargetGroup")]
    [InlineData("Parent")]
    [InlineData("ReleaseEndpoint")]
    [InlineData("TemporalExclusion")]
    [InlineData("FutureHeldIdentityExclusion")]
    [InlineData("BothTemporalAndIdentity")]
    [InlineData("SameEvent")]
    [InlineData("SyntheticTeaching")]
    [InlineData("CrossChart")]
    [InlineData("ArtificialComposition")]
    [InlineData("DuplicateObservationIdentity")]
    [InlineData("IncompleteOrMispairedIdentity")]
    [InlineData("DonorsConsidered")]
    [InlineData("UniqueExcluded")]
    public void E12_EveryCorruptedAuthoritativeCounterIsRejected(string counter)
    {
        var t = Target(); var d = O("D", 3); var h = Lane0SpatialResearch.Evaluate(t, [t, d]);
        // Mutate the reference record only; the oracle's code remains untouched.
        var a = h.Leakage;
        typeof(Lane0LeakageAudit).GetProperty(counter)!.SetValue(a,
            (int)typeof(Lane0LeakageAudit).GetProperty(counter)!.GetValue(a)! + 1);
        Assert.Throws<InvalidDataException>(() => Trace(t, [t, d], h));
    }

    [Theory]
    [InlineData("Family")]
    [InlineData("ChartId")]
    [InlineData("KeyCount")]
    [InlineData("OccurrenceId")]
    [InlineData("GroupId")]
    [InlineData("EventId")]
    [InlineData("ParentId")]
    [InlineData("QuerySignature")]
    [InlineData("JointResultSignature")]
    [InlineData("TemporalResultSignature")]
    [InlineData("SpatialResultSignature")]
    [InlineData("ObservationIds")]
    [InlineData("ReleaseEndpointObservationIds")]
    [InlineData("FutureHeldObservationIds")]
    [InlineData("IsSynthetic")]
    [InlineData("CompleteIdentity")]
    [InlineData("ComponentOccurrenceIds")]
    [InlineData("AnchorTime")]
    public void E12_CompleteAcceptedOccurrenceFieldsAreCompared(string field)
    {
        var t = Target(); var d = O("D", 3); var h = Lane0SpatialResearch.Evaluate(t, [t, d]);
        var changed = d with { };
        var property = typeof(Lane0Occurrence).GetProperty(field)!;
        object value = property.GetValue(changed)!;
        value = field switch
        {
            "Family" => Lane0Family.RiceHeadCompletion,
            "KeyCount" => 4,
            "AnchorTime" => 99,
            "ObservationIds" or "ReleaseEndpointObservationIds" or "FutureHeldObservationIds" => ImmutableArray.Create(999),
            "ComponentOccurrenceIds" => ImmutableArray<string>.Empty, // default != empty
            "IsSynthetic" => true,
            "CompleteIdentity" => false,
            _ => (string)value + "-corrupted"
        };
        property.SetValue(changed, value);
        var forged = h with { Leakage = h.Leakage with { Eligible = [changed] } };
        Assert.Throws<InvalidDataException>(() => Trace(t, [t, d], forged));
    }

    [Fact]
    public void E12_PrefixExceptionsAndSinkFailuresNeverReturnSuccess()
    {
        var t = Target(); var d = O("D", 3); var h = Lane0SpatialResearch.Evaluate(t, [t, d]);
        var bad = d with { ObservationIds = default };
        var originalFailure = Record.Exception(() => Lane0SpatialResearch.Audit(t, [bad], true));
        Assert.NotNull(originalFailure);
        var calls = 0;
        var failure = Record.Exception(() => P3BPairAuditAdapter.TraceAndReconcile(t, [t, bad], h, true, _ => calls++));
        Assert.Equal(originalFailure.GetType(), failure!.GetType()); Assert.Equal(1, calls);
        var sinkError = new IOException("synthetic sink interruption");
        Assert.Same(sinkError, Assert.Throws<IOException>(() => P3BPairAuditAdapter.TraceAndReconcile(
            t, [t, d], h, true, _ => throw sinkError)));
    }

    [Fact]
    public void E12_MissingEvidenceModeAndReferenceIdentityAreRejected()
    {
        var t = Target(); var d = O("D", 3); var h = Lane0SpatialResearch.Evaluate(t, [t, d]);
        Assert.Throws<InvalidDataException>(() => Trace(t, default, h));
        Assert.Throws<InvalidDataException>(() => Trace(t, [t, d], h with { OccurrenceId = "other" }));
        Assert.Throws<InvalidDataException>(() => Trace(t, [t, d], h with { Leakage = null! }));
        Assert.Throws<InvalidDataException>(() => Trace(t, [t, d], h with { Leakage = h.Leakage with { Eligible = default } }));
        Assert.Throws<InvalidDataException>(() => P3BPairAuditAdapter.TraceAndReconcile(t, [t, d], h, false, _ => { }));
        Assert.Throws<InvalidDataException>(() => Trace(t, [t], h)); // missing visit
        Assert.Throws<InvalidDataException>(() => Trace(t, [t, d, d], h)); // unexpected visit
    }

    [Fact]
    public void E12_OrderingAndInputsRemainExactlyUnchanged()
    {
        var t = Target(); var a = O("a", 3); var z = O("z", 5, OtherT, OtherS);
        ImmutableArray<Lane0Occurrence> vocabulary = [t, z, a];
        var h = Lane0SpatialResearch.Evaluate(t, vocabulary);
        var before = Snapshot(t) + Snapshot(a) + Snapshot(z);
        var first = Trace(t, vocabulary, h); var second = Trace(t, vocabulary, h);
        Assert.Equal(before, Snapshot(t) + Snapshot(a) + Snapshot(z));
        Assert.Same(h, first.Result.AuthoritativeHoldout);
        Assert.Equal(first.Result, second.Result);
        Assert.Equal(first.Decisions.Select(x => x.Donor), second.Decisions.Select(x => x.Donor));
        Assert.Equal(vocabulary, first.Decisions.Select(x => x.Donor));
    }

    [Fact]
    public void E12_BoundedMultiBucketCompositionMatchesEvaluateAll()
    {
        var values = Enumerable.Range(0, 12).Select(i => O("v" + i, 10 + i * 2) with
        { AnchorTime = i * 10, QuerySignature = "bucket-" + i % 3 }).ToImmutableArray();
        var reference = Lane0SpatialResearch.EvaluateAll(values, true);
        foreach (var target in values)
        {
            var vocabulary = values.Where(x => x.Family == target.Family && x.ChartId == target.ChartId
                && x.KeyCount == target.KeyCount && x.QuerySignature == target.QuerySignature)
                .OrderBy(x => x.OccurrenceId, StringComparer.Ordinal).ToImmutableArray();
            var h = reference.Single(x => x.OccurrenceId == target.OccurrenceId);
            Assert.False(Trace(target, vocabulary, h).Result.ReferenceIntegrityFailed);
        }
    }

    [Fact]
    public void E12_WidenedCountersUseCheckedArithmetic()
    {
        var a = new P3BPairAuditTotals(Target: int.MaxValue, TargetGroup: 0, Parent: 0, ReleaseEndpoint: 0,
            TemporalExclusion: 0, FutureHeldIdentityExclusion: 0, BothTemporalAndIdentity: 0, SameEvent: 0,
            SyntheticTeaching: 0, CrossChart: 0, ArtificialComposition: 0, DuplicateObservationIdentity: 0,
            IncompleteOrMispairedIdentity: 0, DonorsConsidered: int.MaxValue, UniqueExcluded: int.MaxValue, Eligible: 0);
        Assert.Equal(2L * int.MaxValue, a.Add(a).DonorsConsidered);
        Assert.Throws<OverflowException>(() => (a with { Target = long.MaxValue }).Add(a));
    }

    [Theory]
    [InlineData(8)]
    [InlineData(32)]
    [InlineData(128)]
    [InlineData(256)]
    public void SyntheticResourceMeasurementIsBoundedAndReconcilesAllVisits(int population)
    {
        var json = MeasureSyntheticBucket(population);
        output?.WriteLine(json);
        using var record = JsonDocument.Parse(json);
        Assert.Equal((long)population * population, record.RootElement.GetProperty("evidenceRecords").GetInt64());
    }

    // Test-only diagnostic, no CLI/runner/files. Also callable separately when VSTest IPC is unavailable;
    // that execution's host/runtime must be reported separately, never as formal VSTest evidence.
    public static string MeasureSyntheticBucket(int population)
    {
        if (population is not (8 or 32 or 128 or 256)) throw new ArgumentOutOfRangeException(nameof(population));
        var values = Enumerable.Range(0, population).Select(i => O("v" + i.ToString("D3"), 1000 + i * 2,
            i % 2 == 0 ? T : OtherT, i % 3 == 0 ? S : OtherS) with
        {
            AnchorTime = i * 100,
            FutureHeldObservationIds = Enumerable.Range(i, population - i)
                .SelectMany(j => new[] { 1000 + j * 2, 1001 + j * 2 }).ToImmutableArray()
        }).ToImmutableArray();
        using var process = Process.GetCurrentProcess();
        process.Refresh(); var peakBefore = process.PeakWorkingSet64;
        var referenceMetrics = new Metric(); var setupMetrics = new Metric(); var singletonMetrics = new Metric();
        long referenceVisits = 0, evidenceRecords = 0;
        var deadline = Stopwatch.StartNew();
        foreach (var target in values)
        {
            SafetyCheck(process, deadline);
            var start = Sample.Now();
            var a = Lane0SpatialResearch.Audit(target, values, true);
            referenceMetrics.Add(start, Sample.Now()); referenceVisits += a.DonorsConsidered;
        }
        foreach (var target in values)
        {
            SafetyCheck(process, deadline);
            var start = Sample.Now();
            var h = Lane0SpatialResearch.Evaluate(target, values, true);
            setupMetrics.Add(start, Sample.Now());
            start = Sample.Now();
            var result = P3BPairAuditAdapter.TraceAndReconcile(target, values, h, true, _ => evidenceRecords++);
            singletonMetrics.Add(start, Sample.Now());
            if (result.ReferenceIntegrityFailed) throw new InvalidDataException("Synthetic benchmark integrity failure.");
        }
        SafetyCheck(process, deadline); process.Refresh();
        if (referenceVisits != (long)population * population || evidenceRecords != referenceVisits)
            throw new InvalidDataException("Synthetic resource visit count mismatch.");
        return JsonSerializer.Serialize(new
        {
            schema = "p3b.singleton-synthetic-resources.1", runtime = RuntimeInformation.FrameworkDescription,
            framework = AppContext.TargetFrameworkName, population, referenceVisits,
            holdoutSetupVisits = referenceVisits, singletonVisits = referenceVisits, evidenceRecords,
            totalDiagnosticComparisons = 3 * referenceVisits,
            reference = referenceMetrics, holdoutSetup = setupMetrics, singleton = singletonMetrics,
            peakWorkingSetBefore = peakBefore, peakWorkingSetAfter = process.PeakWorkingSet64,
            workingSetAfter = process.WorkingSet64, privateBytesAfter = process.PrivateMemorySize64,
            diagnosticElapsedMs = deadline.Elapsed.TotalMilliseconds,
            limitations = "Sequential synthetic diagnostic; process lifetime peak, no pair graph retained; not C11 readiness."
        });
    }

    private static void SafetyCheck(Process process, Stopwatch elapsed)
    {
        process.Refresh();
        // Conservative safety budget, not a performance acceptance criterion or a measured C11 bound.
        const long stopBytes = 12L * 1024 * 1024 * 1024;
        if (process.WorkingSet64 >= stopBytes || process.PrivateMemorySize64 >= stopBytes
            || GC.GetGCMemoryInfo().TotalCommittedBytes >= stopBytes || elapsed.Elapsed > TimeSpan.FromSeconds(45))
            throw new InvalidOperationException("Bounded synthetic diagnostic safety stop; do not increase limits automatically.");
    }

    private readonly record struct Sample(long Timestamp, long ThreadBytes, long ProcessBytes, int G0, int G1, int G2)
    {
        internal static Sample Now() => new(Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread(),
            GC.GetTotalAllocatedBytes(true), GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
    }

    private sealed class Metric
    {
        public double elapsedMs { get; private set; }
        public long threadAllocatedBytes { get; private set; }
        public long processManagedAllocatedBytes { get; private set; }
        public int gen0 { get; private set; }
        public int gen1 { get; private set; }
        public int gen2 { get; private set; }
        internal void Add(Sample a, Sample b)
        {
            elapsedMs += Stopwatch.GetElapsedTime(a.Timestamp, b.Timestamp).TotalMilliseconds;
            threadAllocatedBytes += b.ThreadBytes - a.ThreadBytes;
            processManagedAllocatedBytes += b.ProcessBytes - a.ProcessBytes;
            gen0 += b.G0 - a.G0; gen1 += b.G1 - a.G1; gen2 += b.G2 - a.G2;
        }
    }

    private static Lane0Occurrence Target() => O("target", 1) with
    { AnchorTime = 200, ReleaseEndpointObservationIds = [2], FutureHeldObservationIds = [1, 2, 90] };
    private static Lane0Occurrence O(string id, int observation, string temporal = T, string spatial = S) =>
        new(Lane0Family.G1InteriorSpatial, "FABRICATED", 7, id, "G-" + id, "E-" + id, "P-" + id,
            "K:7|PD:8|AO:4|AK:0|PL:1", temporal + "|" + spatial, temporal, spatial,
            [observation, observation + 1], [], [observation, observation + 1], AnchorTime: 100);
    private static (Lane0Holdout Holdout, P3BPairAuditReconciliation Result, List<P3BPairAuditDecision> Decisions)
        Run(Lane0Occurrence target, params Lane0Occurrence[] donors)
    {
        ImmutableArray<Lane0Occurrence> vocabulary = [target, .. donors];
        return Trace(target, vocabulary, Lane0SpatialResearch.Evaluate(target, vocabulary, true));
    }
    private static (Lane0Holdout Holdout, P3BPairAuditReconciliation Result, List<P3BPairAuditDecision> Decisions)
        Trace(Lane0Occurrence target, ImmutableArray<Lane0Occurrence> vocabulary, Lane0Holdout holdout)
    {
        var decisions = new List<P3BPairAuditDecision>();
        var result = P3BPairAuditAdapter.TraceAndReconcile(target, vocabulary, holdout, true, decisions.Add);
        Assert.Equal(P3BPairAuditTotals.From(holdout.Leakage), result.Totals);
        return (holdout, result, decisions);
    }
    private static string Snapshot(Lane0Occurrence x) => JsonSerializer.Serialize(new
    { source = x with { ComponentOccurrenceIds = x.ComponentOccurrenceIds.IsDefault ? [] : x.ComponentOccurrenceIds },
        componentWasDefault = x.ComponentOccurrenceIds.IsDefault });
}
