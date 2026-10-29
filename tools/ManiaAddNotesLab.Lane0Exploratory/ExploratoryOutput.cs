using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ManiaAddNotesLab.Core;

internal static class ExploratoryOutput
{
    internal static void ValidateDestination(string corpusRoot, string output)
    {
        if (!Path.IsPathFullyQualified(output) || !Path.IsPathFullyQualified(corpusRoot))
            throw new InvalidDataException("Corpus and output paths must be absolute.");
        var corpus = Path.TrimEndingDirectorySeparator(Path.GetFullPath(corpusRoot));
        var destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(output));
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (string.Equals(corpus, destination, comparison)
            || destination.StartsWith(corpus + Path.DirectorySeparatorChar, comparison)
            || corpus.StartsWith(destination + Path.DirectorySeparatorChar, comparison))
            throw new InvalidDataException("Output and corpus roots must be disjoint and nonnested.");
        if (File.Exists(destination) || Directory.Exists(destination))
            throw new InvalidDataException("Output must be a fresh nonexistent directory; no overwrites.");
        for (var parent = Directory.GetParent(destination); parent is not null; parent = parent.Parent)
            if (parent.Exists && (parent.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Output ancestors must not be reparse points.");
    }

    internal static void Write(string output, ExploratoryPlan plan, ExploratoryRun run)
    {
        ValidateDestination(run.Admission.CanonicalRoot, output);
        var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["EXPLORATORY_README.txt"] = Encoding.UTF8.GetBytes(
                "EXPLORATORY / NON-OFFICIAL — NO OFFICIAL RECERTIFICATION\n" +
                "One scientific pass. No binding, receipt, official authority or two-pass certification.\n" +
                "D1/D2 identify observed files; historical PRIMARY/SECONDARY provenance is not established.\n"),
            ["exploratory_result.json"] = JsonSerializer.SerializeToUtf8Bytes(new
            {
                mode = "EXPLORATORY_NON_OFFICIAL", officialRecertification = false, scientificPasses = 1,
                plan.ManifestSha256, toolAssemblySha256 = Convert.ToHexString(SHA256.HashData(
                    File.ReadAllBytes(typeof(ExploratoryOutput).Assembly.Location))),
                references = Lane0CorrectiveSuccessorReferenceValidator.FrozenReferences,
                root = run.Admission.CanonicalRoot, physicalFiles = run.Admission.Evidence,
                uniqueScientificInputs = run.Admission.Inputs.Length, science = run.Science
            }, new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase })
        };
        foreach (var artifact in Lane0CorrectiveEvaluationRunner.SerializeArtifacts(run.Science)
            .Where(x => x.Key.EndsWith(".csv", StringComparison.Ordinal)))
            files.Add("exploratory_" + artifact.Key, artifact.Value);
        var checksums = string.Join('\n', files.Select(x =>
            $"{Convert.ToHexString(SHA256.HashData(x.Value))}  {x.Key}")) + "\n";
        files.Add("exploratory_checksums.sha256", Encoding.UTF8.GetBytes(checksums));
        Directory.CreateDirectory(output);
        foreach (var file in files)
        {
            using var stream = new FileStream(Path.Combine(output, file.Key), FileMode.CreateNew,
                FileAccess.Write, FileShare.None);
            stream.Write(file.Value);
        }
    }
}
