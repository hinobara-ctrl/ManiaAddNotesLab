using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ManiaAddNotesLab.Core;

internal sealed record ExploratoryLocation(string PhysicalId, string RelativePath,
    string Sha256, string Family, int KeyCount, int OriginalObjects,
    ImmutableArray<string> HistoricalLocationCandidates);
internal sealed record ExploratoryPlan(string ManifestSha256, string DuplicateSha256,
    int UniqueOriginalObjects, ImmutableArray<ExploratoryLocation> Locations);
internal sealed record ExploratoryPhysicalEvidence(string PhysicalId, string RelativePath,
    string Sha256, long Bytes, string Family, int KeyCount, int OriginalObjects,
    ImmutableArray<string> HistoricalLocationCandidates, string DuplicateRoleProvenance);
internal sealed record ExploratoryAdmission(string CanonicalRoot,
    ImmutableArray<Lane0CorrectiveChartInput> Inputs,
    ImmutableArray<ExploratoryPhysicalEvidence> Evidence);
internal sealed record ExploratoryRun(ExploratoryAdmission Admission,
    Lane0CorrectiveEvaluationResult Science);

internal static class ExploratoryInputs
{
    // Literal paths from the read-only physical inventory, not basenames inferred from history.
    internal static readonly ImmutableArray<(string HistoricalId, string RelativePath)> Inventory =
    [
        ("LOCATION_00", "BUTAOTOME - Hakanaki Mono Ningen (YuEast 2018) [fake].osu"),
        ("LOCATION_01", "A-One - Side by Side (Kurisu Makise) [Lunatic].osu"),
        ("LOCATION_02", "-45 - Midorigo Queen Bee (ItzBenja616) [Sooth].osu"),
        ("LOCATION_03", "Kikuo - Kara Kara Kara no Kara (xNett) [Karanival!].osu"),
        ("LOCATION_04", "nmk&wathue - Celestial Axes (Wonki) [Insane].osu"),
        ("LOCATION_05", "Samfree ft. SF-A2 Miki - MikiMiki Romantic Night (Nananana) [Miki Dance].osu"),
        ("LOCATION_06", "Akatsuki Records - Mizuiro Raindrop ([GB]V1do) [Lunat1c (Cut ver.)].osu"),
        ("LOCATION_07", "orgT - DESTINY (Baio) [Insane].osu"),
        ("LOCATION_08", "ManiaAddNotesLab-64eca68cb6f6401a8fbd4034d5a921ea/orgT - DESTINY (Baio) [Insane].osu"),
        ("LOCATION_09", "nowisee - Ko Inu (ruka) [aphotic].osu"),
        ("LOCATION_10", "NJK Record feat. 3L - Spring of Dreams (ItzBenja616) [KNH - Lvl 81 (No SV)] CUSTOM.osu"),
        ("LOCATION_11", "moro - Holy Bitch (ItzBenja616) [Selfishness].osu")
    ];

    internal static ExploratoryPlan FromFrozenRepository(string repository)
    {
        var manifest = FrozenC11ManifestResearch.Load(Path.Combine(repository, "docs", "g1_gate_runtime_manifest.json"));
        var references = Lane0CorrectiveSuccessorReferenceValidator.Validate(manifest,
            Lane0CorrectiveSuccessorReferenceValidator.FrozenReferences, 11);
        Require(references.IsValid, string.Join(" ", references.Errors));
        // Only tracked expectations are read here; no official adapter/authority execution occurs.
        var historical = Lane0CorrectiveSuccessorFrozenC11Adapter.LoadFrozenPathAuthority(repository, manifest);
        var locations = Inventory.Select(item =>
        {
            var expected = historical.Single(x => x.LocationId == item.HistoricalId);
            var duplicate = expected.ChartId == Lane0CorrectiveSuccessorFrozenC11Adapter.DuplicateChartId;
            return new ExploratoryLocation(duplicate ? (item.HistoricalId == "LOCATION_07" ? "D1" : "D2")
                : item.HistoricalId, item.RelativePath, expected.ChartId, expected.Family,
                expected.KeyCount, expected.OriginalObjects,
                historical.Where(x => x.ChartId == expected.ChartId).Select(x => x.LocationId).ToImmutableArray());
        }).ToImmutableArray();
        return new(manifest.CanonicalSha256, Lane0CorrectiveSuccessorFrozenC11Adapter.DuplicateChartId,
            Lane0CorrectiveSuccessorFrozenC11Adapter.ExpectedUniqueOriginalObjects, locations);
    }

    internal static ExploratoryRun Evaluate(string corpusRoot, ExploratoryPlan plan,
        Func<IEnumerable<Lane0CorrectiveChartInput>, Lane0CorrectiveEvaluationResult> evaluate)
    {
        var admitted = Admit(corpusRoot, plan);
        // The CLI supplies only the unchanged corrected evaluator; the delegate permits synthetic spies.
        return new(admitted, evaluate(admitted.Inputs));
    }

    internal static ExploratoryAdmission Admit(string corpusRoot, ExploratoryPlan plan)
    {
        ValidatePlan(plan);
        Require(Path.IsPathFullyQualified(corpusRoot), "CorpusRoot must be absolute.");
        var root = Path.GetFullPath(corpusRoot);
        var validated = new List<(string Sha256, ManiaChart Chart)>();
        var evidence = ImmutableArray.CreateBuilder<ExploratoryPhysicalEvidence>();
        foreach (var location in plan.Locations)
        {
            var bytes = ReadExact(root, location.RelativePath);
            var sha256 = Convert.ToHexString(SHA256.HashData(bytes));
            Require(sha256 == location.Sha256, $"{location.PhysicalId}: SHA-256 mismatch.");
            var chart = OsuBeatmap.Parse(Encoding.UTF8.GetString(bytes));
            var family = Family(chart);
            Require(chart.KeyCount == location.KeyCount
                && chart.OriginalObjects.Count == location.OriginalObjects && family == location.Family,
                $"{location.PhysicalId}: metadata mismatch.");
            validated.Add((sha256, chart));
            evidence.Add(new(location.PhysicalId, location.RelativePath, sha256, bytes.LongLength,
                family, chart.KeyCount, chart.OriginalObjects.Count, location.HistoricalLocationCandidates,
                sha256 == plan.DuplicateSha256 ? "NOT_INDEPENDENTLY_ESTABLISHED" : "UNIQUE_CONTENT"));
        }
        // Only after all twelve validations succeed do the two physical copies become one input.
        var charts = validated.GroupBy(x => x.Sha256, StringComparer.Ordinal)
            .ToDictionary(x => x.Key, x => x.First().Chart, StringComparer.Ordinal);
        Require(charts.Count == 11 && charts.Values.Sum(x => x.OriginalObjects.Count) == plan.UniqueOriginalObjects,
            "Unique scientific input inventory mismatch.");
        return new(root, charts.OrderBy(x => x.Key, StringComparer.Ordinal)
            .Select(x => new Lane0CorrectiveChartInput(x.Key, x.Value)).ToImmutableArray(), evidence.ToImmutable());
    }

    private static void ValidatePlan(ExploratoryPlan plan)
    {
        Require(plan.Locations.Length == 12, "Exactly twelve physical locations are required.");
        Require(plan.Locations.Select(x => x.PhysicalId).Distinct(StringComparer.Ordinal).Count() == 12
            && plan.Locations.Select(x => x.RelativePath).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 12,
            "Physical IDs and relative paths must be unique.");
        var groups = plan.Locations.GroupBy(x => x.Sha256, StringComparer.Ordinal).ToArray();
        Require(groups.Length == 11 && groups.Count(x => x.Key == plan.DuplicateSha256) == 1
            && groups.All(x => x.Count() == (x.Key == plan.DuplicateSha256 ? 2 : 1)),
            "Exact duplicate multiplicity mismatch.");
        Require(groups.All(x => x.Select(y => (y.Family, y.KeyCount, y.OriginalObjects)).Distinct().Count() == 1)
            && groups.Sum(x => x.First().OriginalObjects) == plan.UniqueOriginalObjects,
            "Expected unique metadata inventory mismatch.");
        foreach (var location in plan.Locations)
            Require(!Path.IsPathRooted(location.RelativePath) && !location.RelativePath.Contains('\\')
                && !location.RelativePath.Contains(':') && location.RelativePath.EndsWith(".osu", StringComparison.Ordinal)
                && location.RelativePath.Split('/').All(x => x.Length > 0 && x is not ("." or "..")),
                "Only unambiguous bounded relative paths are allowed.");
    }

    private static byte[] ReadExact(string root, string relative)
    {
        var path = root;
        CheckAttributes(path);
        foreach (var segment in relative.Split('/'))
        {
            path = Path.Combine(path, segment);
            CheckAttributes(path);
        }
        return File.ReadAllBytes(path);
    }

    private static void CheckAttributes(string path)
    {
        var attributes = File.GetAttributes(path);
        Require((attributes & FileAttributes.ReparsePoint) == 0, "Reparse points are not followed.");
        Require(((int)attributes & (0x1000 | 0x40000 | 0x400000)) == 0,
            "Offline/recall content is not hydrated automatically.");
    }

    // Same metadata interpretation as C11CorpusDiscovery.Metadata/Family; no discovery is invoked.
    private static string Family(ManiaChart chart) => string.Join(" | ", new[] { "Artist", "Title", "Creator" }
        .Select(key => chart.Lines.FirstOrDefault(x => x.TrimStart().StartsWith(key + ":",
            StringComparison.OrdinalIgnoreCase)))
        .Select(line => line is null ? "" : line[(line.IndexOf(':') + 1)..].Trim())
        .Select(value => Regex.Replace(value, @"\s+", " ").ToUpperInvariant()));

    private static void Require(bool condition, string reason)
    {
        if (!condition) throw new InvalidDataException(reason);
    }
}
