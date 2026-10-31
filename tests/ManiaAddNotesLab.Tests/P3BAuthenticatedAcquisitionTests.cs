using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.Tests;

public sealed class P3BAuthenticatedAcquisitionTests
{
    // Independent test-side digest computation: never obtain trusted digests from the producer.
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static string Digest<T>(T x) => Hash(JsonSerializer.SerializeToUtf8Bytes(x, Json));
    private static string ManifestDigest(P3BSourceManifest m) => Digest(m with
    { Sources = m.Sources.OrderBy(x => x.PhysicalId, StringComparer.Ordinal).ToImmutableArray() });
    private sealed record Fixture(P3BSourceManifest Manifest, P3BTrustedSyntheticContext Trust,
        ImmutableArray<P3BSyntheticSource> Sources);

    private static Fixture Create(bool duplicate = false, bool alternate = false)
    {
        var objects = new List<ManiaObject>();
        for (int i = 0; i < 4; i++)
        {
            var start = 5000 * i;
            objects.Add(ManiaObject.Ln(0, start, start + 4000));
            objects.Add(ManiaObject.Ln(1, start + 1001, start + (alternate && i == 1 ? 2501 : 2001)));
            objects.Add(ManiaObject.Ln(alternate && i == 2 ? 3 : 2, start + 1001, start + 2001));
        }
        var chart = new ManiaChart { KeyCount = 7, Lines = [],
            OriginalObjects = objects.Select((x, i) => x with { Sequence = i }).ToArray(),
            TimingPoints = [new TimingPoint(0, 500)] };
        var census = InteriorRelationFeasibilityResearch.Evaluate(chart);
        var bytes = Encoding.UTF8.GetBytes("SYNTHETIC IN-MEMORY FIXTURE; NOT AN OSU FILE" + (alternate ? "-ALT" : ""));
        var sha = Hash(bytes);
        var ids = Lane0FeasibilityRunner.BuildG1Occurrences(sha, census, false)
            .Select(x => x.OccurrenceId).Order(StringComparer.Ordinal).ToImmutableArray();
        var source = new P3BSyntheticSource("synthetic-physical-A", bytes.ToImmutableArray(), chart, census);
        var expected = new P3BSourceIdentity(source.PhysicalId, sha, sha,
            MapperEvidenceProfileBuilder.ComputeFingerprint(chart), chart.KeyCount, Digest(census), ids);
        var code = new P3BCodeIdentity(
            "2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9",
            "D5931A815701C0FAB854B878373A8ED03F3E29BDEA17C98A428C7AF6B0F7023B",
            "1F8063061ED8216F15553163743FFA10182BAEB51C053EC0209326B1A65A1A22",
            "2B72CDD5A44797F3363D5F84A4C4F576F35C944F0267DB1F8706A8F47F232606",
            Hash(File.ReadAllBytes(typeof(P3BAuthenticatedAcquisitionTests).Assembly.Location)));
        var runtime = new P3BRuntimeIdentity(Hash(File.ReadAllBytes(typeof(P3BAuthenticatedAcquisitionTests).Assembly.Location)),
            Hash(File.ReadAllBytes(typeof(ManiaChart).Assembly.Location)), Environment.Version.ToString());
        var inputs = duplicate ? ImmutableArray.Create(source, source with { PhysicalId = "synthetic-physical-B" }) : [source];
        var expectations = duplicate ? ImmutableArray.Create(expected, expected with { PhysicalId = "synthetic-physical-B" }) : [expected];
        var manifest = new P3BSourceManifest("p3b.synthetic-authenticated-acquisition.1",
            InteriorRelationFeasibilityResearch.SchemaVersion, "p3b.ln-alternative-acquisition.1",
            "independently-pinned-synthetic-fixture-v1", code, runtime, expectations);
        return new(manifest, new(manifest.SyntheticContextReference, ManifestDigest(manifest), code, runtime, expectations), inputs);
    }

    private static Fixture RepinManifest(Fixture f, P3BSourceManifest m) => f with
    { Manifest = m, Trust = f.Trust with { ManifestSha256 = ManifestDigest(m) } };

    [Fact]
    public void A01_IndependentTrustedSyntheticSourceAndLiveRuntimePass()
    {
        var f = Create(); P3BAuthenticatedAcquisition.Validate(f.Manifest, f.Trust, f.Sources);
        Assert.Equal(f.Manifest.Runtime, P3BAuthenticatedAcquisition.ObserveRuntime());
        Assert.NotEqual(f.Manifest.Sources[0].ScientificChartSha256, f.Manifest.Sources[0].G1ChartFingerprint);
    }

    [Theory]
    [InlineData("bytes")]
    [InlineData("scientific-sha")]
    [InlineData("fingerprint")]
    [InlineData("keymode")]
    [InlineData("census")]
    [InlineData("missing-hash")]
    [InlineData("source-substitution")]
    [InlineData("duplicate-id")]
    [InlineData("synthetic-object")]
    public void A02_SourceAndIndependentInventoryCorruptionsFail(string mutation)
    {
        var f = Create(); var e = f.Manifest.Sources[0]; var s = f.Sources[0];
        switch (mutation)
        {
            case "bytes": s = s with { Content = Encoding.UTF8.GetBytes("forged").ToImmutableArray() }; break;
            case "scientific-sha": e = e with { ScientificChartSha256 = new string('A', 64) }; break;
            case "fingerprint": e = e with { G1ChartFingerprint = new string('b', 64) }; break;
            case "keymode": e = e with { KeyCount = 4 }; break;
            case "census": e = e with { CensusSha256 = new string('C', 64) }; break;
            case "missing-hash": e = e with { SourceSha256 = "" }; break;
            case "source-substitution": s = s with { PhysicalId = "other" }; break;
            case "duplicate-id": f = f with { Sources = [s, s] }; break;
            case "synthetic-object":
                s = s with { Chart = new ManiaChart { KeyCount = 7, Lines = [], TimingPoints = s.Chart.TimingPoints,
                    OriginalObjects = s.Chart.OriginalObjects.Select((x,i) => i == 0 ? x with { IsSynthetic = true } : x).ToArray() } }; break;
        }
        if (mutation != "duplicate-id") f = f with { Sources = [s] };
        // Even re-pinning a producer declaration cannot replace the independent expected inventory.
        f = RepinManifest(f, f.Manifest with { Sources = [e] });
        f = f with { Trust = f.Trust with { ExpectedSources = [e] } };
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Validate(f.Manifest, f.Trust, f.Sources));
    }

    [Theory]
    [InlineData("schema")]
    [InlineData("census-schema")]
    [InlineData("target-schema")]
    [InlineData("implementation")]
    [InlineData("dependency")]
    [InlineData("projector")]
    [InlineData("singleton")]
    [InlineData("build")]
    [InlineData("runtime")]
    [InlineData("context")]
    [InlineData("manifest-hash")]
    [InlineData("missing-expectations")]
    public void A03_SelfConsistentClaimsCannotOverrideTrustedCodeAndContext(string mutation)
    {
        var f = Create(); var m = f.Manifest; var bad = new string('F', 64);
        m = mutation switch
        {
            "schema" => m with { Schema = "future" },
            "census-schema" => m with { CensusSchema = "future" },
            "target-schema" => m with { TargetSchema = "future" },
            "implementation" => m with { Code = m.Code with { HistoricalImplementation = bad } },
            "dependency" => m with { Code = m.Code with { FrozenDependency = bad } },
            "projector" => m with { Code = m.Code with { Projector = bad } },
            "singleton" => m with { Code = m.Code with { SingletonAdapter = bad } },
            "build" => m with { Code = m.Code with { IntegrationBuild = bad } },
            "runtime" => m with { Runtime = m.Runtime with { AcquisitionAssemblySha256 = bad } },
            "context" => m with { SyntheticContextReference = "self-asserted" }, _ => m
        };
        f = RepinManifest(f, m);
        // Pinning a false claim in both records still cannot override live runtime or fixed code references.
        f = f with { Trust = f.Trust with { ExpectedCode = m.Code, ExpectedRuntime = m.Runtime } };
        if (mutation == "manifest-hash") f = f with { Trust = f.Trust with { ManifestSha256 = "" } };
        if (mutation == "missing-expectations") f = f with { Trust = f.Trust with { ExpectedSources = [] } };
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Validate(f.Manifest, f.Trust, f.Sources));
    }

    [Fact]
    public void A04_FabricatedManifestWithoutExternalAnchorIsRejected()
    {
        var f = Create();
        Assert.Throws<ArgumentNullException>(() => P3BAuthenticatedAcquisition.Validate(f.Manifest, null!, f.Sources));
        var forged = f.Manifest with { SyntheticContextReference = "my-own-approval" };
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Validate(forged, f.Trust, f.Sources));
    }

    [Fact]
    public void A05_TwoPhysicalCopiesValidatedIndependentlyDeduplicateOnlyScientificWork()
    {
        var f = Create(duplicate: true); using var w = new P3BSyntheticWorkspace();
        var result = P3BAuthenticatedAcquisition.Produce(w, f.Manifest, f.Trust, f.Sources);
        Assert.Equal(2, result.Counts.PhysicalSources); Assert.Equal(1, result.Counts.ScientificCharts);
        Assert.Equal(f.Manifest.Sources[0].TargetIds.Length, result.Counts.Targets);
        var bad = f.Sources.SetItem(1, f.Sources[1] with { Content = [0,1] });
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Validate(f.Manifest, f.Trust, bad));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("extra")]
    [InlineData("conflicting-duplicate")]
    public void A06_IndependentTargetInventoryAndDuplicateMappingsAreEnforced(string mutation)
    {
        var f = Create(duplicate:true); var e = f.Manifest.Sources[0];
        e = mutation switch
        {
            "missing" => e with { TargetIds = e.TargetIds.RemoveAt(0) },
            "duplicate" => e with { TargetIds = e.TargetIds.Add(e.TargetIds[0]) },
            "extra" => e with { TargetIds = e.TargetIds.Add("unknown-target") },
            _ => e with { G1ChartFingerprint = new string('c',64) }
        };
        var m = f.Manifest with { Sources = f.Manifest.Sources.SetItem(0,e) };
        f = RepinManifest(f,m); f = f with { Trust = f.Trust with { ExpectedSources = m.Sources } };
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Validate(f.Manifest,f.Trust,f.Sources));
    }

    [Fact]
    public void B01_ExactOriginalJoinsPreserveMultipleWitnessesAndDecimalBeats()
    {
        var f = Create(); var s = f.Sources[0]; var sha = f.Manifest.Sources[0].ScientificChartSha256;
        var targets = Lane0FeasibilityRunner.BuildG1Occurrences(sha, s.Census, false);
        var rows = P3BStructuralBridge.Join(sha, s.Chart, s.Census, targets);
        Assert.Equal(s.Census.CompleteRelations.Length, rows.Length);
        Assert.Contains(rows.GroupBy(x => x.Anchor.AnchorId), x => x.Count() > 1);
        Assert.Contains(rows.GroupBy(x => x.Relation.ParentLongNoteId), x => x.Count() > 1);
        Assert.Contains(rows, x => x.Relation.AnchorBeat != decimal.Truncate(x.Relation.AnchorBeat));
        foreach (var row in rows)
        {
            Assert.Equal(s.Chart.OriginalObjects[row.Relation.WitnessLongNoteId.Value], row.Witness);
            Assert.Equal(row.Relation.AnchorBeat, row.Anchor.AnchorBeat);
            Assert.Equal(row.Relation.AnchorTime, row.Anchor.AnchorTime);
            Assert.Contains(row.Relation.OccurrenceId, row.Anchor.CompleteRelationOccurrenceIds);
            Assert.Equal(row.TemporalSignature + "|" + row.SpatialSignature, row.JointSignature);
        }
    }

    [Theory]
    [InlineData("parent")]
    [InlineData("witness")]
    [InlineData("anchor")]
    [InlineData("ambiguous-anchor")]
    [InlineData("duplicate-occurrence")]
    [InlineData("missing-relation")]
    [InlineData("orphan-relation")]
    [InlineData("cross-chart")]
    [InlineData("keymode")]
    [InlineData("endpoint")]
    [InlineData("beats")]
    [InlineData("signature")]
    [InlineData("gate")]
    public void B02_CensusCorruptionsFailOriginalStructuralReplay(string mutation)
    {
        var f = Create(); var s = f.Sources[0]; var c = s.Census; var r = c.CompleteRelations[0];
        c = mutation switch
        {
            "parent" => c with { CompleteRelations = c.CompleteRelations.SetItem(0, r with { ParentLongNoteId = new OriginalObservationId(999) }) },
            "witness" => c with { CompleteRelations = c.CompleteRelations.SetItem(0, r with { WitnessLongNoteId = new OriginalObservationId(999) }) },
            "anchor" => c with { StructuralAnchors = c.StructuralAnchors.RemoveAt(0) },
            "ambiguous-anchor" => c with { StructuralAnchors = c.StructuralAnchors.Add(c.StructuralAnchors[0]) },
            "duplicate-occurrence" => c with { CompleteRelations = c.CompleteRelations.Add(r) },
            "missing-relation" => c with { CompleteRelations = c.CompleteRelations.RemoveAt(0) },
            "orphan-relation" => c with { CompleteRelations = c.CompleteRelations.Add(r with { OccurrenceId = "orphan" }) },
            "cross-chart" => c with { CompleteRelations = c.CompleteRelations.SetItem(0, r with { ChartFingerprint = new string('e',64) }) },
            "keymode" => c with { KeyCount = 4 },
            "endpoint" => c with { CompleteRelations = c.CompleteRelations.SetItem(0, r with { WitnessEndTime = r.WitnessEndTime + 1 }) },
            "beats" => c with { CompleteRelations = c.CompleteRelations.SetItem(0, r with { AnchorBeat = r.AnchorBeat + 0.0001m }) },
            "signature" => c with { CompleteRelations = c.CompleteRelations.SetItem(0, r with { RelationSignature = "fabricated" }) },
            "gate" => c with { CurrentGateAudit = c.CurrentGateAudit.SetItem(0, c.CurrentGateAudit[0] with { SourceLengthPassed = !c.CurrentGateAudit[0].SourceLengthPassed }) },
            _ => throw new InvalidOperationException()
        };
        var targets = Lane0FeasibilityRunner.BuildG1Occurrences(f.Manifest.Sources[0].ScientificChartSha256, s.Census, false);
        Assert.Throws<InvalidDataException>(() => P3BStructuralBridge.Join(f.Manifest.Sources[0].ScientificChartSha256, s.Chart, c, targets));
    }

    [Theory]
    [InlineData("target-id")]
    [InlineData("target-count")]
    [InlineData("target-chart")]
    [InlineData("target-time")]
    public void B03_CorrectedTargetCounterpartsMustMatchExactly(string mutation)
    {
        var f = Create(); var s = f.Sources[0]; var sha = f.Manifest.Sources[0].ScientificChartSha256;
        var t = Lane0FeasibilityRunner.BuildG1Occurrences(sha, s.Census, false);
        t = mutation switch
        {
            "target-id" => t.SetItem(0, t[0] with { OccurrenceId = "forged" }),
            "target-count" => t.RemoveAt(0),
            "target-chart" => t.SetItem(0, t[0] with { ChartId = new string('C',64) }),
            _ => t.SetItem(0, t[0] with { AnchorTime = 0 })
        };
        Assert.Throws<InvalidDataException>(() => P3BStructuralBridge.Join(sha, s.Chart, s.Census, t));
    }

    [Fact]
    public void B04_RehashedCensusStillMustMatchOriginalObjects()
    {
        var f = Create(); var s = f.Sources[0]; var c = s.Census;
        c = c with { CompleteRelations = c.CompleteRelations.SetItem(0,
            c.CompleteRelations[0] with { WitnessEndTime = c.CompleteRelations[0].WitnessEndTime + 1 }) };
        var e = f.Manifest.Sources[0] with { CensusSha256 = Digest(c) };
        f = RepinManifest(f, f.Manifest with { Sources = [e] });
        f = f with { Trust = f.Trust with { ExpectedSources = [e] }, Sources = [s with { Census = c }] };
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Validate(f.Manifest, f.Trust, f.Sources));
    }

    [Fact]
    public void C01_PackageReproducesCorrectedReferenceProjectorAndSingletonMembership()
    {
        var f = Create(alternate: true); using var w = new P3BSyntheticWorkspace();
        var result = P3BAuthenticatedAcquisition.Produce(w, f.Manifest, f.Trust, f.Sources);
        Assert.Equal(result, P3BAuthenticatedAcquisition.Verify(w, f.Manifest, f.Trust, f.Sources) with { Payloads = result.Payloads });
        var s = f.Sources[0]; var e = f.Manifest.Sources[0];
        var all = Lane0FeasibilityRunner.BuildG1Occurrences(e.ScientificChartSha256, s.Census, false);
        var records = ReadLines<P3BTargetAcquisitionRecord>(w, "targets.jsonl");
        var pairRows = ReadLines<P3BPairRow>(w, "pairs.jsonl");
        Assert.Equal(result.Counts.Targets, records.Length); Assert.Equal(result.Counts.Pairs, pairRows.Length);
        foreach (var record in records)
        {
            var t = all.Single(x => x.OccurrenceId == record.Target.OccurrenceId);
            var v = all.Where(x => x.QuerySignature == t.QuerySignature).OrderBy(x => x.OccurrenceId, StringComparer.Ordinal).ToImmutableArray();
            var h = Lane0SpatialResearch.Evaluate(t, v, true);
            Assert.Equal(Digest(P3BLnAlternativeAcquisition.Project(t,h,record.CallerSuppliedChartBridge)), Digest(record));
            Assert.False(record.CorrectedAcquisitionCertified);
            Assert.Equal("UNAVAILABLE_AGGREGATE_COUNTERS_ONLY", record.PairLevelExclusionEvidence);
            var visits = pairRows.Where(x => x.TargetId == t.OccurrenceId).ToArray();
            Assert.Equal(Enumerable.Range(0,v.Length), visits.Select(x => x.VisitOrdinal));
            Assert.Equal(record.EligibleDonors.Select(x => x.OccurrenceId), visits.Where(x => x.Accepted).Select(x => x.DonorId));
        }
        Assert.Contains(records, x => x.Holdout.State == Lane0HoldoutState.NoContext);
        Assert.Contains(records, x => x.Holdout.State == Lane0HoldoutState.Contradiction);
        Assert.Contains(records, x => x.Alternatives.Any(a => a.SupportingDonorOccurrenceIds.Length > 1));
        Assert.True(result.Counts.AcceptedPairs > 0);
    }

    [Theory]
    [InlineData("counter")]
    [InlineData("missing-pair")]
    [InlineData("duplicate-pair")]
    [InlineData("target-state")]
    [InlineData("alternative")]
    [InlineData("structure-beat")]
    [InlineData("source-manifest")]
    [InlineData("partial-json")]
    [InlineData("raw-bytes")]
    [InlineData("pair-schema")]
    [InlineData("pair-donor")]
    [InlineData("pair-ordinal")]
    [InlineData("pair-accepted")]
    [InlineData("pair-chart")]
    [InlineData("pair-query")]
    [InlineData("target-schema")]
    [InlineData("target-identity")]
    public void C02_RehashedSemanticCorruptionCannotBeAccepted(string mutation)
    {
        var f = Create(alternate: true); using var w = new P3BSyntheticWorkspace();
        P3BAuthenticatedAcquisition.Produce(w,f.Manifest,f.Trust,f.Sources);
        string name = "pairs.jsonl";
        if (mutation is "target-state" or "alternative" or "target-schema" or "target-identity") name = "targets.jsonl";
        if (mutation == "structure-beat") name = "structure.jsonl";
        if (mutation == "source-manifest") name = "source_manifest.json";
        var path = Path.Combine(w.Package,name); var lines = File.ReadAllLines(path).ToList();
        if (mutation == "missing-pair") lines.RemoveAt(0);
        else if (mutation == "duplicate-pair") lines.Add(lines[0]);
        else if (mutation == "partial-json") lines[^1] = "{\"schema\":";
        else if (mutation == "raw-bytes") lines[0] += " ";
        else
        {
            var node = JsonNode.Parse(lines[0])!;
            switch(mutation)
            {
                case "counter": node["singleton"]!["target"] = 42; break;
                case "target-state": node["holdout"]!["state"] = "JointUnique"; break;
                case "alternative": node["alternatives"] = new JsonArray(); node["correctedAcquisitionCertified"] = true; break;
                case "structure-beat": node["relation"]!["anchorBeat"] = 2.00001m; break;
                case "source-manifest": node["syntheticContextReference"] = "self-certified"; break;
                case "pair-schema": node["schema"] = "future"; break;
                case "pair-donor": node["donorId"] = "substituted"; break;
                case "pair-ordinal": node["visitOrdinal"] = 999; break;
                case "pair-accepted": node["accepted"] = !node["accepted"]!.GetValue<bool>(); break;
                case "pair-chart": node["chartId"] = new string('A',64); break;
                case "pair-query": node["querySignature"] = "other-bucket"; break;
                case "target-schema": node["schemaVersion"] = "future"; break;
                case "target-identity": node["target"]!["occurrenceId"] = "substituted"; break;
            }
            lines[0] = node.ToJsonString();
        }
        File.WriteAllText(path, string.Join('\n',lines) + "\n", new UTF8Encoding(false));
        ResealProducerClaims(w);
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Verify(w,f.Manifest,f.Trust,f.Sources));
    }

    [Theory]
    [InlineData("missing-completion")]
    [InlineData("forged-counts")]
    [InlineData("forged-status")]
    [InlineData("extra-file")]
    [InlineData("missing-payload")]
    [InlineData("extra-directory")]
    public void C03_IncompleteInventoryAndForgedCompletionFail(string mutation)
    {
        var f = Create(); using var w = new P3BSyntheticWorkspace();
        P3BAuthenticatedAcquisition.Produce(w,f.Manifest,f.Trust,f.Sources);
        var path = Path.Combine(w.Package,"completion.json");
        if (mutation == "missing-completion") File.Delete(path);
        else if (mutation == "extra-file") File.WriteAllText(Path.Combine(w.Package,"undeclared.txt"), "synthetic");
        else if (mutation == "extra-directory") Directory.CreateDirectory(Path.Combine(w.Package,"undeclared"));
        else if (mutation == "missing-payload") File.Delete(Path.Combine(w.Package,"pairs.jsonl"));
        else
        {
            var node = JsonNode.Parse(File.ReadAllText(path))!;
            if (mutation == "forged-counts") node["counts"]!["pairs"] = 0; else node["status"] = "COMPLETE";
            File.WriteAllText(path,node.ToJsonString() + "\n");
        }
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Verify(w,f.Manifest,f.Trust,f.Sources));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void C04_ProvisionalCallbackFailureLeavesNoAcceptedPackageAndCannotRetry(bool lastVisit)
    {
        var f = Create(); using var w = new P3BSyntheticWorkspace(); int visits = 0;
        var all = Lane0FeasibilityRunner.BuildG1Occurrences(f.Manifest.Sources[0].ScientificChartSha256, f.Sources[0].Census, false);
        var stopAt = lastVisit ? all.GroupBy(x => x.QuerySignature).Sum(x => x.Count() * x.Count()) : 2;
        Assert.Throws<IOException>(() => P3BAuthenticatedAcquisition.Produce(w,f.Manifest,f.Trust,f.Sources,
            provisionalObserver: _ => { if (++visits == stopAt) throw new IOException("synthetic callback failure"); }));
        Assert.Equal(stopAt, visits);
        Assert.True(File.Exists(Path.Combine(w.Package,"pairs.jsonl")));
        Assert.False(File.Exists(Path.Combine(w.Package,"completion.json")));
        Assert.True(Directory.Exists(w.Package));
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Verify(w,f.Manifest,f.Trust,f.Sources));
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Produce(w,f.Manifest,f.Trust,f.Sources));
    }

    [Fact]
    public void C05_OrderPermutationAndRepeatedGenerationAreByteIdentical()
    {
        var f = Create(duplicate:true); using var a = new P3BSyntheticWorkspace(); using var b = new P3BSyntheticWorkspace();
        P3BAuthenticatedAcquisition.Produce(a,f.Manifest,f.Trust,f.Sources);
        P3BAuthenticatedAcquisition.Produce(b,f.Manifest with { Sources = f.Manifest.Sources.Reverse().ToImmutableArray() },
            f.Trust,f.Sources.Reverse().ToImmutableArray());
        foreach(var name in P3BAuthenticatedAcquisition.PayloadNames.Append("completion.json"))
        {
            var x = File.ReadAllBytes(Path.Combine(a.Package,name));
            Assert.Equal(x,File.ReadAllBytes(Path.Combine(b.Package,name)));
            Assert.False(x.Take(3).SequenceEqual(new byte[] {239,187,191})); Assert.DoesNotContain((byte)13,x);
        }
        Assert.Throws<InvalidDataException>(() => P3BAuthenticatedAcquisition.Produce(a,f.Manifest,f.Trust,f.Sources));
    }

    [Fact]
    public void C06_CancellationDoesNotCreateCompletion()
    {
        var f = Create(); using var w = new P3BSyntheticWorkspace(); using var c = new CancellationTokenSource(); c.Cancel();
        Assert.Throws<OperationCanceledException>(() => P3BAuthenticatedAcquisition.Produce(w,f.Manifest,f.Trust,f.Sources,c.Token));
        Assert.False(Directory.Exists(w.Package));
    }

    [Fact]
    public void C07_OverlappingLocalOccurrenceIdsNeverPoolAcrossCharts()
    {
        var a = Create(); var b = Create(alternate: true);
        var source = b.Sources[0] with { PhysicalId = "synthetic-other-chart" };
        var expected = b.Manifest.Sources[0] with { PhysicalId = source.PhysicalId };
        var m = a.Manifest with { Sources = a.Manifest.Sources.Add(expected) };
        var trust = a.Trust with { ExpectedSources = m.Sources, ManifestSha256 = ManifestDigest(m) };
        using var w = new P3BSyntheticWorkspace();
        var result = P3BAuthenticatedAcquisition.Produce(w,m,trust,a.Sources.Add(source));
        Assert.Equal(2,result.Counts.ScientificCharts);
        var rows = ReadLines<P3BPairRow>(w,"pairs.jsonl");
        foreach(var row in rows)
        {
            var chartSource = row.ChartId == expected.ScientificChartSha256 ? source : a.Sources[0];
            var vocab = Lane0FeasibilityRunner.BuildG1Occurrences(row.ChartId,chartSource.Census,false)
                .Where(x => x.QuerySignature == row.QuerySignature).OrderBy(x => x.OccurrenceId,StringComparer.Ordinal).ToArray();
            Assert.Equal(vocab[row.VisitOrdinal].OccurrenceId,row.DonorId);
        }
    }

    private static T[] ReadLines<T>(P3BSyntheticWorkspace w,string name) => File.ReadLines(Path.Combine(w.Package,name))
        .Select(x => JsonSerializer.Deserialize<T>(x,Json)!).ToArray();
    private static void ResealProducerClaims(P3BSyntheticWorkspace w)
    {
        var path = Path.Combine(w.Package,"completion.json");
        var node = JsonNode.Parse(File.ReadAllText(path))!;
        foreach(var seal in node["payloads"]!.AsArray())
        {
            var bytes = File.ReadAllBytes(Path.Combine(w.Package,seal!["name"]!.GetValue<string>()));
            seal["bytes"] = bytes.LongLength; seal["sha256"] = Hash(bytes);
        }
        File.WriteAllText(path,node.ToJsonString() + "\n",new UTF8Encoding(false));
    }
}
