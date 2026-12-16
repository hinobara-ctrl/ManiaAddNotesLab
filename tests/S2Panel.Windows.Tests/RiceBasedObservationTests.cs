using System.Text;
using System.Security.Cryptography;
using ManiaAddNotesLab.Core;
using Xunit;

public sealed class RiceBasedObservationTests
{
    private const string Mixed = """
        osu file format v14
        [General]
        Mode:3
        [Difficulty]
        CircleSize:4
        [TimingPoints]
        0,500
        250,333.333
        [HitObjects]
        64,192,0,1,0
        192,192,0,1,0
        320,192,100,128,0,300:0:0:0:0:
        64,192,100,1,0
        64,192,200,1,0
        448,192,200,1,0
        64,192,240,1,0
        64,192,300,1,0
        64,192,350,1,0
        320,192,450,128,0,600:0:0:0:0:
        """;

    [Theory]
    [InlineData(4)]
    [InlineData(7)]
    [InlineData(10)]
    public void MatchesTapOnlyD0AcrossDifferentOriginalChords(int keys)
    {
        var random = new Random(100 + keys);
        var lines = new List<string> { "[General]", "Mode:3", "[Difficulty]", $"CircleSize:{keys}",
            "[TimingPoints]", "0,500", "1900,333.333", "[HitObjects]" };
        for (int t = 0; t < 4800; t += 40)
        {
            var lanes = Enumerable.Range(0, keys).OrderBy(_ => random.Next())
                .Take(random.Next(1, keys + 1)).ToArray();
            foreach (int lane in lanes)
                lines.Add($"{(2 * lane + 1) * 256 / keys},192,{t},1,0");
        }
        var source = string.Join('\n',lines);
        var raw = Encoding.UTF8.GetBytes(source);
        var chart = OsuBeatmap.Parse(source);
        var pin = new TapPanelInput.Expected(Convert.ToHexString(SHA256.HashData(raw)),
            raw.Length, keys, chart.OriginalObjects.Count, 120);
        var tap = TapObservation.Measure(raw, pin, new());
        var rice = RiceBasedObservation.Observe(chart);
        Assert.Equal(tap.ChartFingerprint, rice.Fingerprint);
        Assert.Equal(new RicePopulation(120, 120, 0, 0, 0, 0), rice.Population);
        foreach (var pair in tap.Rows.Zip(rice.Rows))
        {
            var (old, row) = pair;
            var witness = old.Alternatives.OrderBy(a => a.CompletionLane).ToArray();
            Assert.Equal(old.TimeMs, row.Time);
            Assert.Equal(old.EventIds.Select(x => x.Value), row.OriginalIds);
            Assert.Equal<int>(old.OriginalTapLanes, row.Lanes);
            Assert.Equal(witness.Select(x => x.CompletionLane), row.Evidence);
            Assert.Equal(witness.Select(x => x.WitnessCount), row.WitnessCounts);
            Assert.Equal<int>(old.LegalLanes, row.Legal);
            Assert.Equal(old.StrictLaneU, row.U);
            Assert.Equal(old.AbstentionCause, row.Cause);
        }
    }

    [Fact]
    public void KeepsAllOriginalsButQueriesAndLearnsOnlyAtClearEvents()
    {
        var chart = OsuBeatmap.Parse(Mixed);
        var objects = chart.OriginalObjects.ToArray();
        var observation = RiceBasedObservation.Observe(chart);
        Assert.Equal(new RicePopulation(6, 2, 2, 2, 2, 2), observation.Population);
        Assert.Equal(new[] { 0, 350 }, observation.Rows.Select(r => r.Time));
        var row = observation.Rows[1];
        Assert.Equal(new[] { 8 }, row.OriginalIds);
        Assert.Equal(new[] { 1 }, row.Evidence);
        Assert.Equal(new[] { 1 }, row.WitnessCounts);
        Assert.Equal(new[] { 0 }, row.LatestWitnessTimes);
        Assert.Equal<int>(objects.Select(x => x.Lane), chart.OriginalObjects.Select(x => x.Lane));
        Assert.Equal(objects, chart.OriginalObjects.ToArray());
        var geometry = new LaneGeometryIndex(chart.KeyCount, new OriginalChartAnalysis(chart, new(chart.TimingPoints)).Heads);
        var clock = new BeatTimeline(chart.TimingPoints);
        Assert.DoesNotContain(2, geometry.FindLegalTapLanes(clock.ToBeatDecimal(200), new()));
        Assert.DoesNotContain(2, geometry.FindLegalTapLanes(clock.ToBeatDecimal(300), new()));
        Assert.Contains(2, row.Legal);
    }

    [Fact]
    public void AJointEarlierDonorCanBeAddedWithoutChangingAnyOriginalHold()
    {
        var chart = OsuBeatmap.Parse(Mixed);
        var query = RiceBasedObservation.Observe(chart).Rows.Single(r => r.Time == 350);
        Assert.Equal(1, query.U);
        var variant = new ManiaChart { KeyCount = chart.KeyCount, Lines = chart.Lines,
            OriginalObjects = chart.OriginalObjects, TimingPoints = chart.TimingPoints,
            AddedObjects = [ManiaObject.Tap(query.U!.Value, query.Time, synthetic:true)] };
        var reloaded = OsuBeatmap.Parse(OsuBeatmap.Write(variant, 1));
        static (int Lane,int Time,ManiaObjectType Type,int? End) Shape(ManiaObject o) =>
            (o.Lane,o.StartTime,o.Type,o.EndTime);
        Assert.Equal(chart.KeyCount, reloaded.KeyCount);
        Assert.Equal(chart.TimingPoints, reloaded.TimingPoints);
        Assert.Equal(chart.OriginalObjects.Count + 1, reloaded.OriginalObjects.Count);
        var addition = Assert.Single(reloaded.OriginalObjects, o => o.StartTime == query.Time && o.Lane == query.U);
        Assert.Equal(ManiaObjectType.Tap, addition.Type);
        Assert.Equal(chart.OriginalObjects.Select(Shape).Order(),
            reloaded.OriginalObjects.Where(o => o != addition).Select(Shape).Order());
        Assert.Equal(chart.OriginalObjects.Where(o => o.Type == ManiaObjectType.LongNote).Select(o => o.RawLine),
            reloaded.OriginalObjects.Where(o => o.Type == ManiaObjectType.LongNote).Select(o => o.RawLine));
    }

    [Fact]
    public void ExtendingFuturePrefixCannotChooseOrAddAnEarlierWitness()
    {
        var old = RiceBasedObservation.Observe(OsuBeatmap.Parse(Mixed));
        var extended = RiceBasedObservation.Observe(OsuBeatmap.Parse(Mixed
            + "\n64,192,650,1,0\n448,192,650,1,0"));
        Assert.NotEqual(old.Fingerprint, extended.Fingerprint);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(old.Rows),
            System.Text.Json.JsonSerializer.Serialize(extended.Rows.Where(r => r.Time <= 600)));
    }

    [Fact]
    public void SimultaneousReleaseAndNewHeadStillExcludeTheTapEvent()
    {
        var chart = OsuBeatmap.Parse(Mixed + "\n448,192,300,128,0,310:0:0:0:0:\n64,192,305,1,0");
        var result = RiceBasedObservation.Observe(chart);
        Assert.Equal(new RicePopulation(7, 2, 3, 2, 3, 3), result.Population);
        Assert.Equal(new[] { 0, 350 }, result.Rows.Select(r => r.Time));
    }

    [Fact]
    public void ChartsWithoutAnyRiceHaveNoQueryDenominator()
    {
        var chart = OsuBeatmap.Parse(Mixed[..Mixed.IndexOf("[HitObjects]", StringComparison.Ordinal)]
            + "[HitObjects]\n320,192,100,128,0,300:0:0:0:0:");
        var result = RiceBasedObservation.Observe(chart);
        Assert.Equal(new RicePopulation(0, 0, 0, 0, 2, 1), result.Population);
        Assert.Empty(result.Rows);
    }

    [Theory]
    [InlineData("320,192,300,1,0")]
    [InlineData("64,192,350,1,0")]
    [InlineData("512,192,500,1,0")]
    [InlineData("448,192,700,2,0")]
    public void RejectsAmbiguousOrConflictingOriginals(string extra) =>
        Assert.Throws<InvalidDataException>(() => RiceBasedObservation.Observe(OsuBeatmap.Parse(Mixed + "\n" + extra)));

    [Fact]
    public void RejectsSyntheticOriginalAdvertisedAsObserved()
    {
        var c = OsuBeatmap.Parse(Mixed);
        var dirty = new ManiaChart { KeyCount = c.KeyCount, Lines = c.Lines, TimingPoints = c.TimingPoints,
            OriginalObjects = [..c.OriginalObjects, ManiaObject.Tap(1, 730, synthetic:true)] };
        Assert.Throws<InvalidDataException>(() => RiceBasedObservation.Observe(dirty));
    }
}
