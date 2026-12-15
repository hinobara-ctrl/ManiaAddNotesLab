using System.Text.Json;
using ManiaAddNotesLab.Core;
using static ManiaAddNotesLab.Tests.TapPilotFixture;

namespace ManiaAddNotesLab.Tests;

public sealed class TapSafetyTests
{
    private const string Fixture = """
        osu file format v14
        [General]
        Mode:3
        [Metadata]
        Version:Fixture
        BeatmapID:123
        [Difficulty]
        CircleSize:4
        [TimingPoints]
        -500,500,4,2,0,100,1,0
        100,333.33,4,2,0,100,1,0
        [HitObjects]
        64,192,-20,1,4,0:0:0:0:
        320,192,-20,1,0,0:0:0:0:
        320,192,99,1,0,0:0:0:0:
        64,192,100,1,0,0:0:0:0:
        320,192,101,1,0,0:0:0:0:
        64,192,300,1,0,0:0:0:0:
        """;

    [Fact]
    public void TapUsesBothNeighborsWithoutLnGapAndPreservesLineage()
    {
        var chart = OsuBeatmap.Parse(Fixture);
        var timeline = new BeatTimeline(chart.TimingPoints);
        var index = new LaneGeometryIndex(4, new OriginalChartAnalysis(chart, timeline).Heads);
        var inspection = index.InspectTapLane(2, timeline.ToBeatDecimal(100));
        Assert.Equal(99, inspection.Previous!.Object.StartTime);
        Assert.Equal(101, inspection.Next!.Object.StartTime);
        Assert.True(inspection.IsLegal);
        var proof = Verify(Fixture, 100, 2);
        Assert.Equal(4, proof.AddedIndex);
        Assert.Equal(new[] {0,1,2,3,5,6}, proof.OriginalToOutput);
        Assert.Equal(MapperEvidenceProfileBuilder.ComputeFingerprint(chart), proof.Source);
        Assert.Equal(1, Verify(Fixture, 100, 1).Lane); // legal unbacked control
        Assert.Equal(2, Verify(Fixture, -20, 3).AddedIndex);
        Assert.Equal(6, Verify(Fixture, 300, 2).AddedIndex);
    }

    [Theory]
    [InlineData(100, -1)]
    [InlineData(100, 4)]
    [InlineData(99, 2)]
    [InlineData(100, 0)]
    [InlineData(101, 2)]
    [InlineData(102, 1)]
    public void InvalidInterventionNeverReachesWriter(int time, int lane)
    {
        Assert.Throws<InvalidDataException>(() => Verify(Fixture, time, lane, _ => throw new IOException()));
    }

    [Fact]
    public void NoPartialOutputCancellationOrReroll()
    {
        int writes = 0;
        Assert.Throws<IOException>(() => Verify(Fixture, 100, 2, _ => { writes++; throw new IOException(); }));
        Assert.Equal(1, writes);
        Assert.Throws<InvalidDataException>(() => Verify(Fixture, 100, 2, s => s[..^1]));
        Assert.Throws<InvalidDataException>(() => Verify(Fixture, 100, 2, s => s.Replace("333.33", "333.34")));
        Assert.Throws<InvalidDataException>(() => Verify(Fixture, 100, 2, s => s.Replace("CircleSize:4","CircleSize:3")));
        Assert.Throws<InvalidDataException>(() => Verify(Fixture, 100, 2, s => s.Replace("192,101", "192,100")));
        using var stop = new CancellationTokenSource();
        Assert.Throws<OperationCanceledException>(() => Verify(Fixture, 100, 2, s =>
            { stop.Cancel(); return s; }, stop.Token));
        Assert.Throws<OperationCanceledException>(() => Verify(Fixture, 100, 2,
            _ => throw new IOException(), stop.Token));
    }

    [Fact]
    public void DamagedLineageOrContaminationIsNotAbstention()
    {
        var chart = OsuBeatmap.Parse(Fixture);
        var safety = new TapSafety(chart);
        var row = TapHeadShadow.Inspect(chart).Single(x => x.Time == 100);
        var r = Assert.Single(row.Alternatives);
        var w = Assert.Single(r.Witnesses);
        Assert.Throws<InvalidDataException>(() => safety.Review(row with { Fingerprint = "other" }));
        Assert.Throws<InvalidDataException>(() => safety.Review(row with { EventIds = [] }));
        Assert.Throws<InvalidDataException>(() => safety.Review(row with { Alternatives = [r, r] }));
        foreach (var damaged in new[] { w with { HeadTime = 100 }, w with { CompletionObservationId = new(0) },
                     w with { FullOriginalMemberObservationIds = [] }, w with { VisibleReducedMemberObservationIds = [] } })
            Assert.Throws<InvalidDataException>(() => safety.Review(row with
                { Alternatives = [r with { Witnesses = [damaged] }] }));
        var tap = ManiaObject.Tap(1, 100, true);
        foreach (var replacement in new[] { true, false })
        {
            var dirty = new ManiaChart { Lines = chart.Lines, KeyCount = 4, TimingPoints = chart.TimingPoints,
                OriginalObjects = chart.OriginalObjects, AddedObjects = replacement ? [] : [tap],
                ArticulationReplacements = replacement ? [new(tap, tap, tap, 0, 1)] : [] };
            Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(dirty));
            Assert.Throws<ArgumentException>(() => new TapSafety(dirty));
        }
        Assert.Throws<ArgumentException>(() => Verify(Fixture.Replace("1,4,0:0:0:0:", "128,4,20:0:0:0:"),100,2));
    }

    [Fact]
    public void StrictUniquenessPrecedesLegality()
    {
        Assert.Null(TapSafety.Strict(new HashSet<int> {1, 2}, [2]));
        Assert.Null(TapSafety.Strict(new HashSet<int> {1}, [2]));
        Assert.Equal(2, TapSafety.Strict(new HashSet<int> {2}, [1,2,3]));
        Assert.Null(TapSafety.Strict(new HashSet<int>(), [1,2]));
        var chart = OsuBeatmap.Parse(Fixture);
        var row = TapHeadShadow.Inspect(chart).Single(x => x.Time == 100);
        var (legal, u) = new TapSafety(chart).Review(row);
        Assert.Equal(new[] {1,2,3}, legal);
        Assert.Equal(2, u);
        Assert.Single(row.Alternatives);
    }

    [Fact]
    public void PairedDomainsSeedsEndpointsAndNoDrawsWithoutEvents()
    {
        var chart = OsuBeatmap.Parse(Fixture);
        Pair Run(double q) => Draw(chart, q, 77, 11, 23);
        Assert.Throws<ArgumentOutOfRangeException>(() => Run(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => Run(1.1));
        var empty = Draw(chart, 1, 77, 11, 23, -20, -20);
        Assert.Empty(empty.Events);
        Assert.Null(empty.EventIndex);
        Assert.Null(empty.AdmissionDraw);
        Assert.Null(empty.ControlIndex);
        var zero = Run(0);
        Assert.False(zero.Admitted);
        Assert.Null(zero.AdmissionDraw);
        Assert.Null(zero.ControlIndex);
        Assert.Null(zero.U);
        var one = Run(1);
        Assert.True(one.Admitted);
        Assert.Null(one.AdmissionDraw);
        Assert.Equal(new[] {99,100,101,300}, one.Events);
        Assert.Equal(new SeededRandom(77).Next(4), one.EventIndex);
        Assert.Equal(new SeededRandom(23).Next(3), one.ControlIndex);
        Assert.Equal(one.Time, zero.Time);
        Assert.Equal(one.Evidence.Single(), one.U);
        Assert.Contains(one.C!.Value, one.Legal);
        Assert.Equal(one.Time, Verify(Fixture, one.Time!.Value, one.C.Value).Time);
        Assert.Equal(one.Time, Verify(Fixture, one.Time.Value, one.U!.Value).Time);
        var mid = Run(.6);
        Assert.Equal(new SeededRandom(11).NextDouble(), mid.AdmissionDraw);
        Assert.Equal(mid.AdmissionDraw < .6, mid.Admitted);
        Assert.Equal(JsonSerializer.Serialize(mid), JsonSerializer.Serialize(Run(.6)));
        Assert.Equal(one.Time, mid.Time);
        Assert.Equal(100, Draw(chart, 1, 77, 11, 23, 100, 100).Time);
        Assert.Equal(.30, new AddNotesOptions().Chance);
    }
}
