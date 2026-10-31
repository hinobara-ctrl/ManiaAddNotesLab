using System.Collections.Immutable;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManiaAddNotesLab.Core;

// Synthetic blobs only. This API does not parse files or authorize access to a real corpus.
internal sealed record P3BSyntheticSource(string PhysicalId, ImmutableArray<byte> Content,
    ManiaChart Chart, InteriorRelationFeasibilityResult Census);
internal sealed record P3BSourceIdentity(string PhysicalId, string SourceSha256,
    string ScientificChartSha256, string G1ChartFingerprint, int KeyCount, string CensusSha256,
    ImmutableArray<string> TargetIds);
internal sealed record P3BCodeIdentity(string HistoricalImplementation, string FrozenDependency,
    string Projector, string SingletonAdapter, string IntegrationBuild);
internal sealed record P3BRuntimeIdentity(string AcquisitionAssemblySha256, string CoreAssemblySha256,
    string RuntimeVersion);
internal sealed record P3BSourceManifest(string Schema, string CensusSchema, string TargetSchema,
    string SyntheticContextReference, P3BCodeIdentity Code, P3BRuntimeIdentity Runtime,
    ImmutableArray<P3BSourceIdentity> Sources);
// The caller must independently establish these expectations. No self-reported authority flag.
internal sealed record P3BTrustedSyntheticContext(string Reference, string ManifestSha256,
    P3BCodeIdentity ExpectedCode, P3BRuntimeIdentity ExpectedRuntime,
    ImmutableArray<P3BSourceIdentity> ExpectedSources);
internal sealed record P3BPayloadSeal(string Name, long Bytes, string Sha256);
internal sealed record P3BPackageCounts(int PhysicalSources, int ScientificCharts, long Structures,
    long Targets, long Pairs, long AcceptedPairs);
internal sealed record P3BCompletion(string Schema, string Mode, string Status,
    string TrustedManifestSha256, P3BPackageCounts Counts, ImmutableArray<P3BPayloadSeal> Payloads);
internal sealed record P3BPairRow(string Schema, string ChartId, int KeyCount, string QuerySignature,
    string TargetId, string DonorId, int VisitOrdinal, bool Accepted, P3BPairAuditTotals Singleton);

internal static class P3BAuthenticatedAcquisition
{
    internal const string Schema = "p3b.synthetic-authenticated-acquisition.1";
    internal const string Mode = "SYNTHETIC_RESEARCH_ONLY_NON_OFFICIAL";
    internal const string HistoricalImplementation = "2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9";
    internal const string FrozenDependency = "D5931A815701C0FAB854B878373A8ED03F3E29BDEA17C98A428C7AF6B0F7023B";
    internal const string ProjectorSource = "1F8063061ED8216F15553163743FFA10182BAEB51C053EC0209326B1A65A1A22";
    internal const string SingletonSource = "2B72CDD5A44797F3363D5F84A4C4F576F35C944F0267DB1F8706A8F47F232606";
    internal static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };
    internal static readonly string[] PayloadNames = ["source_manifest.json", "structure.jsonl", "targets.jsonl", "pairs.jsonl"];

    internal static P3BRuntimeIdentity ObserveRuntime() => new(
        FileHash(typeof(P3BAuthenticatedAcquisition).Assembly.Location),
        FileHash(typeof(ManiaChart).Assembly.Location), Environment.Version.ToString());

    internal static string JsonIdentity<T>(T value)
    {
        using var stream = new DigestStream();
        JsonSerializer.Serialize(stream, value, Json);
        return stream.Seal("json").Sha256;
    }

    // One exclusive, owned temporary workspace; not a corpus/output-path entrypoint.
    internal static P3BCompletion Produce(P3BSyntheticWorkspace workspace, P3BSourceManifest manifest,
        P3BTrustedSyntheticContext trust, IReadOnlyList<P3BSyntheticSource> sources,
        CancellationToken cancellation = default, Action<P3BPairAuditDecision>? provisionalObserver = null)
    {
        workspace.AssertOwned();
        Require(!Directory.Exists(workspace.Package), "Output already exists; no overwrite/retry.");
        sources = sources.ToImmutableArray();
        Validate(manifest, trust, sources, cancellation);
        Directory.CreateDirectory(workspace.Package);
        var streams = new List<Stream>();
        P3BPackageCounts counts;
        try
        {
            foreach (var name in PayloadNames) streams.Add(new FileStream(Path.Combine(workspace.Package, name),
                FileMode.CreateNew, FileAccess.Write, FileShare.None));
            counts = Render(manifest, trust, sources, streams.ToArray(), cancellation, provisionalObserver);
            foreach (var s in streams) ((FileStream)s).Flush(flushToDisk: true);
        }
        finally { foreach (var s in streams) s.Dispose(); }
        // Provisional callbacks cannot seal a target or package. Recompute expected payloads
        // through the original APIs and read back actual bytes before writing completion last.
        var completion = Expected(manifest, trust, sources, cancellation);
        Require(counts == completion.Counts, "Producer/replay count mismatch.");
        CheckPayloads(workspace.Package, completion, includeCompletion: false);
        using (var s = new FileStream(Path.Combine(workspace.Package, "completion.json"), FileMode.CreateNew))
        {
            WriteLine(s, completion); s.Flush(flushToDisk: true);
        }
        CheckPayloads(workspace.Package, completion, includeCompletion: true);
        return completion;
    }

    internal static P3BCompletion Verify(P3BSyntheticWorkspace workspace, P3BSourceManifest manifest,
        P3BTrustedSyntheticContext trust, IReadOnlyList<P3BSyntheticSource> sources,
        CancellationToken cancellation = default)
    {
        workspace.AssertOwned();
        sources = sources.ToImmutableArray();
        Validate(manifest, trust, sources, cancellation);
        var expected = Expected(manifest, trust, sources, cancellation);
        CheckPayloads(workspace.Package, expected, includeCompletion: true);
        return expected;
    }

    internal static void Validate(P3BSourceManifest manifest, P3BTrustedSyntheticContext trust,
        IReadOnlyList<P3BSyntheticSource> sources, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(trust);
        Require(!string.IsNullOrWhiteSpace(trust.Reference) && IsHash(trust.ManifestSha256)
            && manifest.SyntheticContextReference == trust.Reference
            && JsonIdentity(manifest with { Sources = manifest.Sources.OrderBy(x => x.PhysicalId, StringComparer.Ordinal).ToImmutableArray() })
                == trust.ManifestSha256, "Missing/untrusted synthetic manifest identity.");
        Require(manifest.Schema == Schema && manifest.CensusSchema == InteriorRelationFeasibilityResearch.SchemaVersion
            && manifest.TargetSchema == "p3b.ln-alternative-acquisition.1", "Unsupported schema.");
        Require(manifest.Code == trust.ExpectedCode && manifest.Runtime == trust.ExpectedRuntime
            && manifest.Runtime == ObserveRuntime() && manifest.Code.HistoricalImplementation == HistoricalImplementation
            && manifest.Code.FrozenDependency == FrozenDependency
            && manifest.Code.Projector == ProjectorSource && manifest.Code.SingletonAdapter == SingletonSource
            && manifest.Code.IntegrationBuild == manifest.Runtime.AcquisitionAssemblySha256,
            "Code/build/runtime identity mismatch.");
        Require(!manifest.Sources.IsDefaultOrEmpty && !trust.ExpectedSources.IsDefaultOrEmpty,
            "Missing independent source inventory.");
        Require(JsonIdentity(manifest.Sources.OrderBy(x => x.PhysicalId, StringComparer.Ordinal))
            == JsonIdentity(trust.ExpectedSources.OrderBy(x => x.PhysicalId, StringComparer.Ordinal)),
            "Manifest differs from independent source expectations.");
        Require(sources.Count == manifest.Sources.Length
            && sources.Select(x => x.PhysicalId).Distinct(StringComparer.Ordinal).Count() == sources.Count
            && manifest.Sources.Select(x => x.PhysicalId).Distinct(StringComparer.Ordinal).Count() == sources.Count,
            "Missing or duplicate physical source identity.");
        foreach (var input in sources)
        {
            CheckResources(cancellation);
            var source = Snapshot(input);
            var expected = manifest.Sources.SingleOrDefault(x => x.PhysicalId == source.PhysicalId);
            Require(expected is not null && !source.Content.IsDefaultOrEmpty, "Unexpected/missing synthetic source.");
            Require(IsHash(expected!.SourceSha256) && IsHash(expected.ScientificChartSha256)
                && IsHash(expected.CensusSha256) && IsHash(expected.G1ChartFingerprint)
                && expected.SourceSha256 == expected.ScientificChartSha256
                && Convert.ToHexString(SHA256.HashData(source.Content.AsSpan())) == expected.SourceSha256,
                "Exact source/scientific SHA mismatch.");
            var chart = source.Chart;
            Require(chart.KeyCount == expected.KeyCount && chart.KeyCount > 0
                && chart.AddedObjects.Count == 0 && chart.ArticulationReplacements.Count == 0
                && chart.OriginalObjects.All(x => !x.IsSynthetic && x.Origin == AddedObjectOrigin.None)
                && MapperEvidenceProfileBuilder.ComputeFingerprint(chart) == expected.G1ChartFingerprint
                && source.Census.ChartFingerprint == expected.G1ChartFingerprint
                && JsonIdentity(source.Census) == expected.CensusSha256,
                "Original chart/fingerprint/census binding mismatch.");
            var targets = Lane0FeasibilityRunner.BuildG1Occurrences(expected.ScientificChartSha256,
                source.Census, reproduceHistoricalDefect: false);
            Require(!expected.TargetIds.IsDefault && expected.TargetIds.Distinct(StringComparer.Ordinal).Count() == expected.TargetIds.Length
                && targets.Select(x => x.OccurrenceId).Order(StringComparer.Ordinal)
                    .SequenceEqual(expected.TargetIds.Order(StringComparer.Ordinal)), "Independent target inventory mismatch.");
            P3BStructuralBridge.Join(expected.ScientificChartSha256, chart, source.Census, targets);
        }
        foreach (var duplicate in manifest.Sources.GroupBy(x => x.ScientificChartSha256, StringComparer.Ordinal))
            Require(duplicate.Select(x => JsonIdentity(x with { PhysicalId = "" })).Distinct().Count() == 1,
                "Conflicting identities for duplicated scientific content.");
    }

    private static P3BPackageCounts Render(P3BSourceManifest manifest, P3BTrustedSyntheticContext trust,
        IReadOnlyList<P3BSyntheticSource> sources, Stream[] streams, CancellationToken cancellation,
        Action<P3BPairAuditDecision>? observer = null)
    {
        WriteLine(streams[0], manifest with { Sources = manifest.Sources.OrderBy(x => x.PhysicalId, StringComparer.Ordinal).ToImmutableArray() });
        long structures = 0, targetsCount = 0, pairs = 0, accepted = 0; int charts = 0;
        foreach (var group in manifest.Sources.GroupBy(x => x.ScientificChartSha256, StringComparer.Ordinal)
                     .OrderBy(x => x.Key, StringComparer.Ordinal))
        {
            CheckResources(cancellation);
            var identity = group.OrderBy(x => x.PhysicalId, StringComparer.Ordinal).First();
            var source = Snapshot(sources.Single(x => x.PhysicalId == identity.PhysicalId));
            var targets = Lane0FeasibilityRunner.BuildG1Occurrences(identity.ScientificChartSha256,
                source.Census, reproduceHistoricalDefect: false);
            var rows = P3BStructuralBridge.Join(identity.ScientificChartSha256, source.Chart, source.Census, targets)
                .ToDictionary(x => x.CorrectedOccurrenceId, StringComparer.Ordinal);
            var bridge = new P3BChartIdentityBridge(identity.ScientificChartSha256,
                identity.ScientificChartSha256, identity.G1ChartFingerprint, identity.KeyCount, trust.ManifestSha256);
            charts++;
            foreach (var bucket in targets.GroupBy(x => (x.Family, x.ChartId, x.KeyCount, x.QuerySignature))
                         .OrderBy(x => x.Key.Family).ThenBy(x => x.Key.QuerySignature, StringComparer.Ordinal))
            {
                // Freeze before Evaluate; the adapter sees the exact same sequence, never a re-sort.
                var vocabulary = bucket.OrderBy(x => x.OccurrenceId, StringComparer.Ordinal).ToImmutableArray();
                foreach (var target in vocabulary)
                {
                    CheckResources(cancellation);
                    var holdout = Lane0SpatialResearch.Evaluate(target, vocabulary, requireTemporalIntegrity: true);
                    var reconciliation = P3BPairAuditAdapter.TraceAndReconcile(target, vocabulary, holdout, true, decision =>
                    {
                        CheckResources(cancellation);
                        observer?.Invoke(decision);
                        WriteLine(streams[3], new P3BPairRow(Schema, target.ChartId, target.KeyCount,
                            target.QuerySignature, target.OccurrenceId, decision.Donor.OccurrenceId,
                            decision.VisitOrdinal, decision.Accepted, P3BPairAuditTotals.From(decision.SingletonAudit)));
                        pairs = checked(pairs + 1);
                        if (decision.Accepted) accepted = checked(accepted + 1);
                    });
                    Require(!reconciliation.ReferenceIntegrityFailed, "Corrected reference integrity failure.");
                    WriteLine(streams[1], rows[target.OccurrenceId]); structures = checked(structures + 1);
                    P3BLnAlternativeAcquisition.WriteJsonLine(streams[2], target, holdout, bridge);
                    targetsCount = checked(targetsCount + 1);
                }
            }
        }
        return new(sources.Count, charts, structures, targetsCount, pairs, accepted);
    }

    private static P3BCompletion Expected(P3BSourceManifest manifest, P3BTrustedSyntheticContext trust,
        IReadOnlyList<P3BSyntheticSource> sources, CancellationToken cancellation)
    {
        // Semantic verification by trusted-input replay of existing scientific APIs. No policy
        // is inferred from producer counts, completion fields, filenames or self-declared hashes.
        var digests = PayloadNames.Select(_ => new DigestStream()).ToArray();
        try
        {
            var counts = Render(manifest, trust, sources, digests.Cast<Stream>().ToArray(), cancellation);
            return new(Schema, Mode, "SYNTHETIC_PACKAGE_VERIFIED", trust.ManifestSha256, counts,
                digests.Select((d, i) => d.Seal(PayloadNames[i])).ToImmutableArray());
        }
        finally { foreach (var d in digests) d.Dispose(); }
    }

    private static void CheckPayloads(string directory, P3BCompletion expected, bool includeCompletion)
    {
        Require(Directory.Exists(directory) && !IsReparse(directory), "Missing/unsafe package directory.");
        var names = PayloadNames.Concat(includeCompletion ? new[] { "completion.json" } : []).Order(StringComparer.Ordinal);
        var entries = Directory.GetFileSystemEntries(directory);
        Require(entries.All(x => !IsReparse(x) && !Directory.Exists(x))
            && entries.Select(Path.GetFileName).Order(StringComparer.Ordinal).SequenceEqual(names),
            "Package inventory incomplete or contains undeclared entries.");
        foreach (var seal in expected.Payloads)
        {
            using var stream = File.OpenRead(Path.Combine(directory, seal.Name));
            Require(stream.Length == seal.Bytes && Convert.ToHexString(SHA256.HashData(stream)) == seal.Sha256,
                "Payload differs from trusted semantic replay: " + seal.Name);
        }
        if (includeCompletion)
        {
            using var expectedBytes = new DigestStream(); WriteLine(expectedBytes, expected);
            using var actual = File.OpenRead(Path.Combine(directory, "completion.json"));
            var seal = expectedBytes.Seal("completion.json");
            Require(actual.Length == seal.Bytes && Convert.ToHexString(SHA256.HashData(actual)) == seal.Sha256,
                "Completion differs from independently recomputed inventory/counts/hashes.");
        }
    }

    private static void WriteLine<T>(Stream stream, T value)
    {
        JsonSerializer.Serialize(stream, value, Json); stream.WriteByte((byte)'\n');
    }
    private static P3BSyntheticSource Snapshot(P3BSyntheticSource s) =>
        s with { Chart = new ManiaChart
        {
            KeyCount = s.Chart.KeyCount, Lines = s.Chart.Lines.ToImmutableArray(),
            OriginalObjects = s.Chart.OriginalObjects.ToImmutableArray(), TimingPoints = s.Chart.TimingPoints.ToImmutableArray(),
            AddedObjects = s.Chart.AddedObjects.ToImmutableArray(),
            ArticulationReplacements = s.Chart.ArticulationReplacements.ToImmutableArray()
        } };
    private static string FileHash(string path) { using var s = File.OpenRead(path); return Convert.ToHexString(SHA256.HashData(s)); }
    private static bool IsHash(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
    internal static bool IsReparse(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
    internal static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
    private static void CheckResources(CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        using var process = Process.GetCurrentProcess();
        Require(process.PrivateMemorySize64 < 16L * 1024 * 1024 * 1024, "16 GiB process memory budget exceeded.");
    }

    // Hashing is streamed, not a serialized corpus/pair buffer. JsonSerializer's streaming
    // buffers are bounded by individual values; original builders still retain one chart.
    private sealed class DigestStream : Stream
    {
        private readonly IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private long count;
        internal P3BPayloadSeal Seal(string name) => new(name, count, Convert.ToHexString(hash.GetCurrentHash()));
        public override void Write(byte[] buffer, int offset, int length) => Write(buffer.AsSpan(offset, length));
        public override void Write(ReadOnlySpan<byte> buffer) { hash.AppendData(buffer); count = checked(count + buffer.Length); }
        public override void WriteByte(byte value) { Span<byte> b = stackalloc byte[1]; b[0] = value; Write(b); }
        public override bool CanRead => false; public override bool CanSeek => false; public override bool CanWrite => true;
        public override long Length => count; public override long Position { get => count; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] b, int o, int c) => throw new NotSupportedException();
        public override long Seek(long o, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        protected override void Dispose(bool disposing) { if (disposing) hash.Dispose(); base.Dispose(disposing); }
    }
}

internal sealed class P3BSyntheticWorkspace : IDisposable
{
    private static int serial;
    private readonly string root;
    private readonly FileStream lease;
    internal string Package => Path.Combine(root, "package");
    internal P3BSyntheticWorkspace()
    {
        root = Path.GetFullPath(Path.Combine(Path.GetTempPath(),
            $"mania-p3b-synthetic-{Environment.ProcessId}-{Interlocked.Increment(ref serial)}"));
        P3BAuthenticatedAcquisition.Require(!Directory.Exists(root) && !File.Exists(root), "Synthetic workspace already exists.");
        Directory.CreateDirectory(root);
        lease = new FileStream(Path.Combine(root, ".owned"), FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
    }
    internal void AssertOwned()
    {
        P3BAuthenticatedAcquisition.Require(lease.CanWrite && Directory.Exists(root)
            && !P3BAuthenticatedAcquisition.IsReparse(root), "Synthetic workspace lease unavailable.");
    }
    public void Dispose()
    {
        AssertOwned();
        // Delete only this exact, newly owned temp root. Refuse links instead of following them.
        var temp = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        P3BAuthenticatedAcquisition.Require(root.StartsWith(temp, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(root).StartsWith("mania-p3b-synthetic-", StringComparison.Ordinal), "Unsafe cleanup path.");
        CheckTree(root); lease.Dispose(); Directory.Delete(root, recursive: true);
    }
    private static void CheckTree(string directory)
    {
        foreach (var path in Directory.GetFileSystemEntries(directory))
        {
            P3BAuthenticatedAcquisition.Require(!P3BAuthenticatedAcquisition.IsReparse(path), "Refuse cleanup through reparse point.");
            if (Directory.Exists(path)) CheckTree(path);
        }
    }
}
