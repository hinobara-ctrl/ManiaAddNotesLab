using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ManiaAddNotesLab.Core;


namespace ManiaAddNotesLab.Tests;

public sealed class TapReferenceTests
{
    private static ManiaChart Chart(int k, params (int Time, int Lane)[] heads) => new()
    {
        KeyCount = k, Lines = [], TimingPoints = [new(0, 500)],
        OriginalObjects = heads.Select((h, i) => ManiaObject.Tap(h.Lane, h.Time, sequence: 300 - i)).ToArray()
    };

    // Independent encoding for the single constant timing point used in these fixtures.
    private static string Fingerprint(ManiaChart c)
    {
        var lines = $"mapper-evidence-chart-v1\nK={c.KeyCount}\nT|0|500\n" +
            string.Concat(c.OriginalObjects.Select((h,i) => FormattableString.Invariant($"O|{i}|{h.Sequence}|{h.Lane}|0|{h.StartTime}|-\n")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(lines))).ToLowerInvariant();
    }

    private sealed record Event(int Time, int[] Ids, int[] Lanes);

    private static TapHeadShadow.Observation[] Check(ManiaChart c)
    {
        string before = JsonSerializer.Serialize(c);
        var fingerprint = Fingerprint(c);
        var heads = c.OriginalObjects;
        var events = Enumerable.Range(0, heads.Count).GroupBy(i => heads[i].StartTime)
            .OrderBy(g => g.Key).Select(g => new Event(g.Key, g.ToArray(),
                g.Select(i => heads[i].Lane).Order().ToArray())).ToArray();

        var rows = TapHeadShadow.Inspect(c).ToArray();
        Assert.Equal(before, JsonSerializer.Serialize(c));
        Assert.Equal(events.Select(e => e.Time), rows.Select(r => r.Time));
        string Signature(Event e) => $"K:{c.KeyCount}|T:{string.Join(',', e.Lanes)}|L:";
        foreach (var (target, row) in events.Zip(rows))
        {
            Assert.Equal(fingerprint, row.Fingerprint);
            Assert.Equal(target.Ids, row.EventIds.Select(i => i.Value));

            // Try adding each absent lane to the intact target. Never reduce a donor.
            var matches = new SortedDictionary<string, (int Lane, Event[] Sources)>(StringComparer.Ordinal);
            foreach (var lane in Enumerable.Range(0, c.KeyCount).Except(target.Lanes))
            {
                var full = target.Lanes.Append(lane).Order().ToArray();
                var earlier = events.Where(e => e.Time < target.Time && e.Lanes.SequenceEqual(full)).ToArray();
                if (earlier.Length > 0) matches.Add($"{Signature(target)}|C:{lane}:TapHead", (lane, earlier));
            }

            Assert.Equal(matches.Keys, row.Alternatives.Select(a => a.Key.RelationSignature));
            foreach (var a in row.Alternatives)
            {
                var (lane, sources) = matches[a.Key.RelationSignature];
                Assert.Equal(c.KeyCount, a.Key.KeyCount);
                Assert.Equal(target.Lanes, a.Key.ReducedTapHeadLanes.ToArray());
                Assert.Empty(a.Key.ReducedLongNoteHeadLanes);
                Assert.Equal(lane, a.Key.CompletionLane);
                Assert.Equal(OriginalHeadMemberType.TapHead, a.Key.CompletionType);
                Assert.Equal(sources.Length, a.IndependentRelationWitnessCount);
                Assert.Equal(sources.Select(s => s.Time), a.Witnesses.Select(w => w.HeadTime));
                foreach (var (s,w) in sources.Zip(a.Witnesses))
                {
                    int added = s.Ids.Single(i => heads[i].Lane == lane);
                    var beat = s.Time / 500m;
                    var ids = string.Join('-', s.Ids.Select(i => $"O{i:D8}"));
                    Assert.Equal(FormattableString.Invariant($"{fingerprint}/H-{s.Time}-{beat}-{ids}"), w.SourceGroupId);
                    Assert.Equal(beat, w.HeadBeat);
                    Assert.Equal(s.Ids, w.FullOriginalMemberObservationIds.Select(i => i.Value));
                    Assert.Equal(s.Ids.Where(i => i != added), w.VisibleReducedMemberObservationIds.Select(i => i.Value));
                    Assert.Equal(added, w.CompletionObservationId.Value);
                    Assert.Equal(lane, w.CompletionLane);
                    Assert.Equal(OriginalHeadMemberType.TapHead, w.CompletionType);
                    Assert.Empty(w.HeldBeforeHeadLanes);
                    Assert.Equal(Signature(s), w.ObservedFullStateSignature);
                }
            }
        }
        return rows;
    }

    // Identity changes under permutations and appends. Compare all decisions by time.
    private static string Decisions(IEnumerable<TapHeadShadow.Observation> rows) =>
        JsonSerializer.Serialize(rows.Select(r => new { r.Time, Evidence = r.Alternatives.Select(a =>
            new { a.Key.RelationSignature, Sources = a.Witnesses.Select(w => w.HeadTime) }) }));

    [Fact]
    public void EmptySingletonAndNoPeers()
    {
        Assert.Empty(Check(Chart(1)));
        Assert.Empty(Assert.Single(Check(Chart(4, (0, 3)))).Alternatives);
        Check(Chart(4, (1, 1), (1, 2), (1, 3), (2, 1), (3, 0), (3, 2)));
    }

    [Fact]
    public void EveryKAndShuffledOriginalIndices()
    {
        var random = new Random(27013);
        for (int k = 1; k <= 18; k++)
        for (int n = 0; n < 8; n++)
        {
            var lanes = Enumerable.Range(0, k).ToArray();
            random.Shuffle(lanes);
            var target = lanes.Take(random.Next(1, k + 1)).ToArray();
            var heads = new List<(int,int)>();
            int time = 0;
            void Add(IEnumerable<int> group)
            {
                heads.AddRange(group.Select(l => (time, l)));
                time += 17;
            }
            Add(target);
            foreach (int lane in lanes.Except(target).Take(3))
            {
                Add(target.Append(lane));
                Add(target);
                Add(target.Append(lane));
            }
            for (int i = 0; i < 4; i++)
            {
                random.Shuffle(lanes);
                Add(lanes.Take(random.Next(1, k + 1)));
            }
            Add(target);
            var ordered = heads.ToArray();
            var a = Check(Chart(k, ordered));
            random.Shuffle(ordered);
            var b = Check(Chart(k, ordered));
            Assert.Equal(Decisions(a), Decisions(b));
        }
    }

    [Fact]
    public void ExtremeTimesOrdinalOrderAndFuture()
    {
        (int,int)[] prefix = [(int.MinValue, 2), (int.MinValue, 0), (int.MinValue+1, 0),
            (-1, 10), (-1, 0), (0, 0), (0, 1), (1, 0)];
        var a = Check(Chart(18, prefix));
        var b = Check(Chart(18, [..prefix, (2,0), (2,2), (3,3), (3,0), (int.MaxValue,0)]));
        Assert.NotEqual(a[0].Fingerprint, b[0].Fingerprint);
        Assert.Equal(Decisions(a), Decisions(b.Take(a.Length)));
        Assert.Equal(new[] {10,1,2}, a[^1].Alternatives.Select(r => r.Key.CompletionLane));
    }

    [Fact]
    public void CultureDoesNotChangeEvidence()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            var c = Chart(11, (-1,0), (-1,10), (2,0), (2,1), (3,0));
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var baseline = Decisions(Check(c));
            foreach (string name in new[] {"es-CL", "tr-TR", "sv-SE", "ar-SA"})
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
                Assert.Equal(baseline, Decisions(Check(c)));
            }
        }
        finally { CultureInfo.CurrentCulture = saved; }
    }

    [Fact]
    public void RejectMalformedInputs()
    {
        Assert.Throws<ArgumentNullException>(() => TapHeadShadow.Inspect(null!));
        Assert.ThrowsAny<ArgumentException>(() => TapHeadShadow.Inspect(Chart(0)));
        Assert.ThrowsAny<ArgumentException>(() => TapHeadShadow.Inspect(Chart(19,(0,0))));
        Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(Chart(2,(0,0),(1,0),(0,0))));
        foreach (var h in new[] { ManiaObject.Tap(-1,1), ManiaObject.Tap(2,1), ManiaObject.Ln(0,1,3),
            ManiaObject.Tap(0,1,true), ManiaObject.Tap(0,1) with { EndTime = 1 },
            ManiaObject.Tap(0,1) with { Type = (ManiaObjectType)42 },
            ManiaObject.Tap(0,1) with { Origin = AddedObjectOrigin.ArticulationReplacement } })
            Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(new ManiaChart
            { KeyCount=2, Lines=[], TimingPoints=[new(0,500)], OriginalObjects=[ManiaObject.Tap(0,0),h] }));
    }

    // Regression cases first observed on the isolated R1 snapshot.
    [Fact]
    [Trait("Category", "Audit")]
    public void AuditNegativeTimeIdentity()
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            var c = Chart(1, (-1,0));
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string a = Assert.Single(Check(c)).Fingerprint;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
            string b = Assert.Single(Check(c)).Fingerprint;
            Assert.Equal(a, b);
        }
        finally { CultureInfo.CurrentCulture = saved; }
    }

    [Fact]
    [Trait("Category", "Audit")]
    public void AuditPriorEditsAndParserBoundary()
    {
        var clean = Chart(1, (0,0));
        var tap = ManiaObject.Tap(0,1,true) with { Origin=AddedObjectOrigin.HeadOpportunity };
        var split = new ArticulationReplacement(ManiaObject.Ln(0,1,4), ManiaObject.Ln(0,1,2),
            ManiaObject.Ln(0,3,4), 2, 3);
        foreach (bool added in new[] {true,false})
        {
            var c = new ManiaChart { KeyCount=1, Lines=[], TimingPoints=clean.TimingPoints,
                OriginalObjects=clean.OriginalObjects, AddedObjects=added ? [tap] : [],
                ArticulationReplacements=added ? [] : [split] };
            Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(c));
        }

        const string header = "[General]\nMode:3\n[Difficulty]\nCircleSize:1\n[TimingPoints]\n0,500\n[HitObjects]\n";
        Assert.Throws<InvalidDataException>(() => OsuBeatmap.Parse(header.Replace("Mode:3","Mode:0")));
        foreach (string line in new[] { "-1,192,0,1,0", "256,192,0,0,0" })
        {
            var c = OsuBeatmap.Parse(header + line);
            Assert.Throws<ArgumentException>(() => TapHeadShadow.Inspect(c));
        }
    }
}
