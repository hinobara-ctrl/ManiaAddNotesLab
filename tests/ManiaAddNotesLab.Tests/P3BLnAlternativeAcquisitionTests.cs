using System.Collections.Immutable;
using System.Text;
using System.Text.Json;

namespace ManiaAddNotesLab.Tests;

public sealed class P3BLnAlternativeAcquisitionTests
{
    private const string T = "R:Contained|D:1|O:-1";
    private const string S = "WL:2|DP:1|SL:False";
    private const string OtherT = "R:Crossing|D:3|O:1";
    private const string OtherS = "WL:3|DP:2|SL:False";
    private static readonly P3BChartIdentityBridge Bridge = new("fabricated-chart",
        new string('A', 64), new string('B', 64), 7, new string('C', 64));

    [Fact]
    public void S01_ExactJointSupportPreservesDonorAndSeparateChartBridge()
    {
        var target = Target(); var donor = O("D", 2);
        var record = Project(target, donor);
        Assert.Equal(Lane0HoldoutState.JointUnique, record.Holdout.State);
        Assert.True(record.Holdout.JointSupported);
        var exported = Assert.Single(record.EligibleDonors);
        Assert.Equal(donor.OccurrenceId, exported.OccurrenceId);
        Assert.Equal(donor.ChartId, exported.ChartId);
        Assert.Equal(donor.QuerySignature, exported.QuerySignature);
        Assert.Equal(donor.JointResultSignature, exported.JointResultSignature);
        Assert.Equal(Bridge.ScientificChartSha256, record.CallerSuppliedChartBridge.ScientificChartSha256);
        Assert.NotEqual(exported.ChartId, record.CallerSuppliedChartBridge.ScientificChartSha256);
        Assert.Equal(donor.OccurrenceId, Assert.Single(Assert.Single(record.Alternatives).SupportingDonorOccurrenceIds));
    }

    [Theory]
    [InlineData("spatial")]
    [InlineData("temporal")]
    [InlineData("both")]
    public void S02_S04_AlternativesPreservePairedComponents(string difference)
    {
        var target = Target();
        var donor = O("alternative", 3, difference == "spatial" ? T : OtherT,
            difference == "temporal" ? S : OtherS);
        var record = Project(target, O("exact", 2), donor);
        Assert.Equal(Lane0HoldoutState.JointAmongAlternatives, record.Holdout.State);
        var evidence = record.EligibleDonors.Single(x => x.OccurrenceId == donor.OccurrenceId);
        Assert.Equal(donor.TemporalResultSignature, evidence.TemporalResultSignature);
        Assert.Equal(donor.SpatialResultSignature, evidence.SpatialResultSignature);
        Assert.Equal(donor.JointResultSignature, evidence.JointResultSignature);
        Assert.Equal(2, record.Alternatives.Length);
        Assert.Equal(donor.OccurrenceId, Assert.Single(record.Alternatives.Single(x =>
            x.JointResultSignature == donor.JointResultSignature).SupportingDonorOccurrenceIds));
    }

    [Fact]
    public void S05_MarginalTrapRemainsContradictionWithoutInventedJoint()
    {
        var record = Project(Target(), O("temporal", 2, T, OtherS), O("spatial", 3, OtherT, S));
        Assert.True(record.Holdout.TemporalMarginalSupported);
        Assert.True(record.Holdout.SpatialMarginalSupported);
        Assert.False(record.Holdout.JointSupported);
        Assert.False(record.Holdout.IndependentSupported);
        Assert.Equal(Lane0HoldoutState.Contradiction, record.Holdout.State);
        Assert.DoesNotContain(record.Alternatives, x => x.JointResultSignature == Target().JointResultSignature);
    }

    [Theory]
    [InlineData("parent")]
    [InlineData("target")]
    [InlineData("group")]
    [InlineData("event")]
    [InlineData("release")]
    [InlineData("equal-time")]
    [InlineData("later-time")]
    [InlineData("future-held")]
    public void S06_S10_ExistingAuditorOwnsExclusionMembership(string reason)
    {
        var target = Target(); var candidate = O("excluded", 3);
        candidate = reason switch
        {
            "parent" => candidate with { ParentId = target.ParentId },
            "target" => target,
            "group" => candidate with { GroupId = target.GroupId },
            "event" => candidate with { EventId = target.EventId },
            "release" => candidate with { ObservationIds = [3, 70], ReleaseEndpointObservationIds = [70] },
            "equal-time" => candidate with { AnchorTime = target.AnchorTime },
            "later-time" => candidate with { AnchorTime = target.AnchorTime + 1 },
            "future-held" => candidate with { ObservationIds = [90] },
            _ => throw new InvalidOperationException()
        };
        var eligible = O("eligible", 99);
        var holdout = Lane0SpatialResearch.Evaluate(target, [candidate, eligible]);
        var record = P3BLnAlternativeAcquisition.Project(target, holdout, Bridge);
        Assert.Equal(eligible.OccurrenceId, Assert.Single(record.EligibleDonors).OccurrenceId);
        Assert.Equal(1, record.Holdout.Audit.UniqueExcluded);
        var count = reason switch
        {
            "parent" => record.Holdout.Audit.Parent,
            "target" => record.Holdout.Audit.Target,
            "group" => record.Holdout.Audit.TargetGroup,
            "event" => record.Holdout.Audit.SameEvent,
            "release" => record.Holdout.Audit.ReleaseEndpoint,
            "future-held" => record.Holdout.Audit.FutureHeldIdentityExclusion,
            _ => record.Holdout.Audit.TemporalExclusion
        };
        Assert.Equal(1, count);
        if (reason == "future-held") Assert.Equal(0, record.Holdout.Audit.TemporalExclusion);
        Assert.Equal(holdout.Leakage.Eligible.Select(x => x.OccurrenceId),
            record.EligibleDonors.Select(x => x.OccurrenceId));
        Assert.Equal("UNAVAILABLE_AGGREGATE_COUNTERS_ONLY", record.PairLevelExclusionEvidence);
    }

    [Theory]
    [InlineData("synthetic")]
    [InlineData("composition")]
    [InlineData("incomplete")]
    [InlineData("duplicate-observation")]
    [InlineData("mispaired")]
    [InlineData("cross-chart")]
    public void S11_S12_ContaminatedOrMispairedEvidenceFailsClosed(string corruption)
    {
        var target = Target(); var donor = O("D", 2);
        donor = corruption switch
        {
            "synthetic" => donor with { IsSynthetic = true },
            "composition" => donor with { ComponentOccurrenceIds = ["one", "two"] },
            "incomplete" => donor with { CompleteIdentity = false },
            "duplicate-observation" => donor with { ObservationIds = [2, 2] },
            "mispaired" => donor with { JointResultSignature = "unrelated-joint" },
            "cross-chart" => donor with { ChartId = "another-chart" },
            _ => throw new InvalidOperationException()
        };
        var holdout = Lane0SpatialResearch.Evaluate(target, [donor]);
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(target, holdout, Bridge));
    }

    [Theory]
    [InlineData("family")]
    [InlineData("keymode")]
    [InlineData("query")]
    public void S12_BucketMismatchIsExcludedByExistingAuditorAndCannotBeForgedIntoProjection(string field)
    {
        var target = Target(); var donor = O("D", 2);
        var foreign = field switch
        {
            "family" => donor with { Family = Lane0Family.RiceHeadCompletion },
            "keymode" => donor with { KeyCount = 4 },
            "query" => donor with { QuerySignature = "other-query" },
            _ => throw new InvalidOperationException()
        };
        var honest = Lane0SpatialResearch.Evaluate(target, [foreign]);
        Assert.Empty(honest.Leakage.Eligible);
        Assert.Equal(Lane0HoldoutState.NoContext, P3BLnAlternativeAcquisition.Project(target, honest, Bridge).Holdout.State);
        var forged = H(target, donor);
        forged = forged with { Leakage = forged.Leakage with { Eligible = [foreign] } };
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(target, forged, Bridge));
    }

    [Fact]
    public void S13_DuplicateDonorOccurrenceCannotBeDoubleCounted()
    {
        var target = Target(); var donor = O("D", 2);
        var holdout = H(target, donor, donor);
        Assert.Equal(2, holdout.Leakage.Eligible.Length);
        var error = Assert.Throws<InvalidDataException>(() =>
            P3BLnAlternativeAcquisition.Project(target, holdout, Bridge));
        Assert.Contains("Duplicate eligible donor", error.Message);
    }

    [Fact]
    public void S14_NoContextAndContradictionRemainDistinct()
    {
        var noContext = Project(Target());
        var contradiction = Project(Target(), O("other", 2, OtherT, OtherS));
        Assert.Equal(Lane0HoldoutState.NoContext, noContext.Holdout.State);
        Assert.Empty(noContext.Alternatives);
        Assert.Equal(Lane0HoldoutState.Contradiction, contradiction.Holdout.State);
        Assert.Single(contradiction.Alternatives);
    }

    [Fact]
    public void S15_PermutingOccurrencesAndEligibleDonorsPreservesJsonlBytes()
    {
        Lane0Occurrence[] values = [Target(), O("z", 2), O("a", 3, OtherT, OtherS)];
        var expected = SerializePopulation(values);
        Assert.Equal(expected, SerializePopulation(values.Reverse().ToArray()));
        var target = Target(); var holdout = H(target, values[1], values[2]);
        Assert.Equal(Serialize(target, holdout), Serialize(target, holdout with
        {
            Leakage = holdout.Leakage with { Eligible = holdout.Leakage.Eligible.Reverse().ToImmutableArray() }
        }));
        using var json = JsonDocument.Parse(Encoding.UTF8.GetString(Serialize(target, holdout)));
        Assert.Equal("p3b.ln-alternative-acquisition.1", json.RootElement.GetProperty("schemaVersion").GetString());
        Assert.Equal("G1_INTERIOR_SPATIAL", json.RootElement.GetProperty("family").GetString());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("target").GetProperty("componentOccurrenceIds").ValueKind);
    }

    [Fact]
    public void S16_ProjectionDoesNotAlterAnySourceValueOrSignature()
    {
        var target = Target();
        var donor = O("D", 2) with { ComponentOccurrenceIds = ["one"] };
        var holdout = H(target, donor);
        var before = Snapshot(target) + Snapshot(donor) + SnapshotHoldout(holdout);
        _ = P3BLnAlternativeAcquisition.Project(target, holdout, Bridge);
        _ = Serialize(target, holdout);
        Assert.Equal(before, Snapshot(target) + Snapshot(donor) + SnapshotHoldout(holdout));
        var evidence = Project(target, donor).EligibleDonors[0];
        Assert.Equal(donor.ObservationIds, evidence.ObservationIds);
        Assert.Equal(donor.ReleaseEndpointObservationIds, evidence.ReleaseEndpointObservationIds);
        Assert.Equal(donor.FutureHeldObservationIds, evidence.FutureHeldObservationIds);
        Assert.Equal(donor.AnchorTime, evidence.AnchorTime);
        Assert.Equal(donor.ComponentOccurrenceIds, evidence.ComponentOccurrenceIds!.Value);
    }

    [Fact]
    public void S17_ConsistencyNeverCertifiesCorrectedOriginAndMissingProvenanceFails()
    {
        var target = Target(); var donor = O("D", 2); var holdout = H(target, donor);
        var record = P3BLnAlternativeAcquisition.Project(target, holdout, Bridge);
        Assert.False(record.CorrectedAcquisitionCertified);
        Assert.Equal("CONSISTENCY_CHECKED_PROJECTION_ONLY", record.ProvenanceStatus);
        Assert.Throws<ArgumentNullException>(() => P3BLnAlternativeAcquisition.Project(target, holdout, null!));
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(target, holdout,
            Bridge with { G1ChartFingerprint = "" }));
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(target, holdout,
            Bridge with { MappingEvidenceSha256 = "" }));
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(
            target with { AnchorTime = null }, holdout, Bridge));
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(
            target with { FutureHeldObservationIds = default }, holdout, Bridge));
        var forged = holdout with { Leakage = holdout.Leakage with { Eligible = [donor with { AnchorTime = null }] } };
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.Project(target, forged, Bridge));
        // Empty future-held data can be fabricated with valid types; schema consistency is not provenance.
        var unknownOrigin = target with { FutureHeldObservationIds = [] };
        Assert.False(Project(unknownOrigin, donor).CorrectedAcquisitionCertified);
    }

    [Theory]
    [InlineData("holdout-occurrence")]
    [InlineData("holdout-chart")]
    [InlineData("holdout-keymode")]
    [InlineData("holdout-family")]
    [InlineData("comparable")]
    [InlineData("matching")]
    [InlineData("alternatives")]
    [InlineData("temporal-support")]
    [InlineData("spatial-support")]
    [InlineData("joint-support")]
    [InlineData("independent-support")]
    [InlineData("state")]
    [InlineData("unknown-state")]
    [InlineData("integrity-state")]
    [InlineData("considered")]
    [InlineData("excluded")]
    [InlineData("negative-counter")]
    [InlineData("counter-beyond-excluded")]
    [InlineData("overlap")]
    [InlineData("integrity-counter")]
    [InlineData("missing-eligible")]
    [InlineData("self-membership")]
    [InlineData("bridge-chart")]
    [InlineData("bridge-keymode")]
    [InlineData("bridge-sha")]
    public void CorruptedIdentityCountsFlagsAndCountersCannotBeExported(string field)
    {
        var target = Target(); var donor = O("D", 2); var h = H(target, donor); var bridge = Bridge;
        h = field switch
        {
            "holdout-occurrence" => h with { OccurrenceId = "wrong" },
            "holdout-chart" => h with { ChartId = "wrong" },
            "holdout-keymode" => h with { KeyCount = 4 },
            "holdout-family" => h with { Family = Lane0Family.RiceHeadCompletion },
            "comparable" => h with { ComparableDonors = 9 },
            "matching" => h with { MatchingJointDonors = 9 },
            "alternatives" => h with { DistinctAlternatives = 9 },
            "temporal-support" => h with { TemporalMarginalSupported = false },
            "spatial-support" => h with { SpatialMarginalSupported = false },
            "joint-support" => h with { JointSupported = false },
            "independent-support" => h with { IndependentSupported = false },
            "state" => h with { State = Lane0HoldoutState.Contradiction },
            "unknown-state" => h with { State = (Lane0HoldoutState)999 },
            "integrity-state" => h with { State = Lane0HoldoutState.AmbiguousIntegrity },
            "considered" => h with { Leakage = h.Leakage with { DonorsConsidered = 9 } },
            "excluded" => h with { Leakage = h.Leakage with { UniqueExcluded = 9 } },
            "negative-counter" => h with { Leakage = h.Leakage with { Parent = -1 } },
            "counter-beyond-excluded" => h with { Leakage = h.Leakage with { Parent = 2 } },
            "overlap" => h with { Leakage = h.Leakage with { TemporalExclusion = 0, BothTemporalAndIdentity = 1 } },
            "integrity-counter" => h with { Leakage = h.Leakage with { SyntheticTeaching = 1 } },
            "missing-eligible" => h with { Leakage = h.Leakage with { Eligible = default } },
            "self-membership" => h with { Leakage = h.Leakage with { Eligible = [target] } },
            _ => h
        };
        bridge = field switch
        {
            "bridge-chart" => bridge with { ChartId = "wrong" },
            "bridge-keymode" => bridge with { KeyCount = 4 },
            "bridge-sha" => bridge with { ScientificChartSha256 = new string('Z', 64) },
            _ => bridge
        };
        using var output = new MemoryStream();
        Assert.Throws<InvalidDataException>(() => P3BLnAlternativeAcquisition.WriteJsonLine(output, target, h, bridge));
        Assert.Equal(0, output.Length);
    }

    [Fact]
    public void AlternativeReferencesExactlyPartitionEligibleDonorsWithoutLosingRepeatedSupport()
    {
        var record = Project(Target(), O("same-b", 2), O("same-a", 3), O("different", 4, OtherT, OtherS));
        Assert.Equal(3, record.Holdout.ComparableDonors);
        Assert.Equal(2, record.Holdout.MatchingJointDonors);
        Assert.Equal(2, record.Holdout.DistinctAlternatives);
        Assert.Equal(new[] { "same-a", "same-b" }, record.Alternatives.Single(x =>
            x.JointResultSignature == Target().JointResultSignature).SupportingDonorOccurrenceIds);
        Assert.Equal(record.EligibleDonors.Select(x => x.OccurrenceId).Order(StringComparer.Ordinal),
            record.Alternatives.SelectMany(x => x.SupportingDonorOccurrenceIds).Order(StringComparer.Ordinal));
    }

    private static Lane0Occurrence Target() => O("target", 1) with
    {
        AnchorTime = 200, ObservationIds = [1, 70], ReleaseEndpointObservationIds = [70],
        FutureHeldObservationIds = [1, 70, 90]
    };

    private static Lane0Occurrence O(string id, int observation, string temporal = T, string spatial = S) =>
        new(Lane0Family.G1InteriorSpatial, Bridge.ChartId, 7, id, "group-" + id, "event-" + id,
            "parent-" + id, "K:7|PD:8|AO:4|AK:0|PL:1", temporal + "|" + spatial,
            temporal, spatial, [observation], [], [observation], AnchorTime: 100);

    private static Lane0Holdout H(Lane0Occurrence target, params Lane0Occurrence[] donors) =>
        Lane0SpatialResearch.Evaluate(target, [target, .. donors]);

    private static P3BTargetAcquisitionRecord Project(Lane0Occurrence target, params Lane0Occurrence[] donors) =>
        P3BLnAlternativeAcquisition.Project(target, H(target, donors), Bridge);

    private static byte[] Serialize(Lane0Occurrence target, Lane0Holdout holdout)
    {
        using var output = new MemoryStream();
        P3BLnAlternativeAcquisition.WriteJsonLine(output, target, holdout, Bridge);
        return output.ToArray();
    }

    private static byte[] SerializePopulation(Lane0Occurrence[] values)
    {
        using var output = new MemoryStream();
        var byId = values.ToDictionary(x => x.OccurrenceId, StringComparer.Ordinal);
        foreach (var holdout in Lane0SpatialResearch.EvaluateAll(values.ToImmutableArray()))
            P3BLnAlternativeAcquisition.WriteJsonLine(output, byId[holdout.OccurrenceId], holdout, Bridge);
        return output.ToArray();
    }

    private static string Snapshot(Lane0Occurrence x) => JsonSerializer.Serialize(new
    {
        Source = x with { ComponentOccurrenceIds = x.ComponentOccurrenceIds.IsDefault ? [] : x.ComponentOccurrenceIds },
        ComponentWasDefault = x.ComponentOccurrenceIds.IsDefault
    });

    private static string SnapshotHoldout(Lane0Holdout h) => JsonSerializer.Serialize(new
    {
        ScalarsAndAudit = h with { Leakage = h.Leakage with { Eligible = [] } },
        Eligible = h.Leakage.Eligible.Select(Snapshot).ToArray()
    });
}
