using System.Text.Json;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.Tests;

public sealed class TapHeadShadowTests
{
    private static ManiaChart Chart(params (int Time, int Lane)[] heads) => new()
    {
        KeyCount = 4, Lines = [], TimingPoints = [new TimingPoint(0, 500)],
        OriginalObjects = heads.Select((h,i) => ManiaObject.Tap(h.Lane,h.Time,sequence:i)).ToArray()
    };

    [Fact]
    public void IntactEventHasOnlyEarlierJointWitnesses()
    {
        var chart = Chart((0,0),(100,0),(100,2),(200,0),(300,0),(300,2),
            (400,0),(400,3),(500,0));
        var rows = TapHeadShadow.Inspect(chart);
        Assert.Empty(rows[0].Alternatives);
        var unique = Assert.Single(rows.Single(x => x.Time == 200).Alternatives);
        Assert.Equal(2, unique.Key.CompletionLane);
        Assert.Equal(100, Assert.Single(unique.Witnesses).HeadTime);
        var last = rows.Last();
        Assert.Equal(new[] {2,3}, last.Alternatives.Select(r => r.Key.CompletionLane));
        Assert.Equal(new[] {100,300},last.Alternatives[0].Witnesses.Select(w => w.HeadTime));
        Assert.All(rows, row => Assert.All(row.Alternatives, r =>
        {
            Assert.Equal(OriginalHeadMemberType.TapHead,r.Key.CompletionType);
            Assert.All(r.Witnesses, w =>
            {
                Assert.True(w.HeadTime < row.Time);
                Assert.Empty(w.FullOriginalMemberObservationIds.Intersect(row.EventIds));
                Assert.Equal(r.Key.CompletionLane,chart.OriginalObjects[w.CompletionObservationId.Value].Lane);
            });
        }));
        Assert.Equal(JsonSerializer.Serialize(rows),JsonSerializer.Serialize(TapHeadShadow.Inspect(chart)));
    }

    [Fact]
    public void FutureEditCannotChangePrefixDecisionAndAnotherChartCannotTeach()
    {
        var a = Chart((10,1),(10,0),(20,0),(30,2),(30,0));
        var b = Chart((10,1),(10,0),(20,0),(30,3),(30,0));
        var x = TapHeadShadow.Inspect(a)[1];
        var y = TapHeadShadow.Inspect(b)[1];
        Assert.NotEqual(x.Fingerprint,y.Fingerprint);
        Assert.Equal(Assert.Single(x.Alternatives).Key.RelationSignature,
                     Assert.Single(y.Alternatives).Key.RelationSignature);
        Assert.Empty(Assert.Single(TapHeadShadow.Inspect(Chart((20,0)))).Alternatives);
    }

    [Fact]
    public void RejectsContaminationDuplicatesAndLongNotes()
    {
        foreach (var head in new[] { ManiaObject.Tap(0,0,true), ManiaObject.Ln(1,0,200),
                     ManiaObject.Tap(2,0) with { Origin = AddedObjectOrigin.HeadOpportunity } })
            Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(new ManiaChart {
                KeyCount=4, Lines=[], TimingPoints=[new TimingPoint(0,500)], OriginalObjects=[head] }));
        Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(Chart((0,1),(0,1))));
    }

    [Fact]
    public void LegacyBytesAndDrawsAreUnchanged()
    {
        var chart = Chart((0,0),(0,1),(500,0),(1000,0),(1000,2),(1500,0));
        var options = new AddNotesOptions { Chance = .73 };
        var first = new Trace();
        var second = new Trace();
        string Run(Trace random) => OsuBeatmap.Write(
            new AddNotesEngine().Apply(chart,options,random).ModifiedChart,options.Chance);
        var before = Run(first);
        var safety = new TapSafety(chart);
        foreach (var row in TapHeadShadow.Inspect(chart)) _ = safety.Review(row);
        _ = TapPilotFixture.Draw(chart, 1, 10, 20, 30);
        Assert.Equal(before,Run(second));
        Assert.NotEmpty(first.Calls);
        Assert.Equal(first.Calls,second.Calls);
        Assert.Equal("legacy-experimental.1",MapperEvidenceProfileBuilder.BehaviorPolicyVersion);
    }

    [Fact]
    public void IsolatedSingleTapRoundTripAndCollisionControl()
    {
        const string text = """
            osu file format v14
            [General]
            Mode:3
            [Difficulty]
            CircleSize:4
            [TimingPoints]
            0,500,4,2,0,100,1,0
            [HitObjects]
            64,192,100,1,0,0:0:0:0:
            320,192,100,1,0,0:0:0:0:
            64,192,1100,1,0,0:0:0:0:
            """;
        var source = OsuBeatmap.Parse(text);
        var row = TapHeadShadow.Inspect(source).Last();
        var evidence = Assert.Single(row.Alternatives);
        var added = ManiaObject.Tap(evidence.Key.CompletionLane,row.Time,true,3)
            with { Origin = AddedObjectOrigin.HeadOpportunity };
        var trial = new ManiaChart { KeyCount=source.KeyCount, Lines=source.Lines,
            OriginalObjects=source.OriginalObjects, TimingPoints=source.TimingPoints, AddedObjects=[added] };
        GeometrySnapshotAudit Audit(IEnumerable<ManiaObject> values) =>
            GeometrySafetyAttributionResearch.AuditSnapshot(row.Fingerprint,source.KeyCount,
                values.Select((o,i) => GeometrySafetyAttributionResearch.Object(row.Fingerprint,
                    GeometrySnapshotRole.Treatment,o,o.StartTime/500m,o.StartTime/500m,i)));
        Assert.Empty(Audit(trial.AllObjects).HardViolations);
        Assert.Contains(Audit(trial.AllObjects.Append(added with { Lane=0 })).HardViolations,
            x => x.Violation == GeometryHardViolationKind.DuplicateHead);
        var parsed = OsuBeatmap.Parse(OsuBeatmap.Write(trial,1));
        Assert.Equal(source.KeyCount,parsed.KeyCount);
        Assert.Equal(source.TimingPoints.ToArray(),parsed.TimingPoints.ToArray());
        Assert.Empty(Audit(parsed.OriginalObjects).HardViolations);
        Assert.Equal(new[] {(100,0),(100,2),(1100,0),(1100,2)},
            parsed.OriginalObjects.Select(o => (o.StartTime,o.Lane)).Order());
        Assert.All(parsed.OriginalObjects,o => Assert.Equal(ManiaObjectType.Tap,o.Type));
        Assert.Empty(source.AddedObjects);
    }

    private sealed class Trace : IRandomSource
    {
        private readonly SeededRandom random = new(44);
        public List<(int? Bound,long Bits)> Calls { get; } = [];
        public int Next(int maxExclusive)
        {
            var value = random.Next(maxExclusive);
            Calls.Add((maxExclusive,value));
            return value;
        }
        public double NextDouble()
        {
            var value = random.NextDouble();
            Calls.Add((null,BitConverter.DoubleToInt64Bits(value)));
            return value;
        }
    }
}
