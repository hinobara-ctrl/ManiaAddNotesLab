using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using ManiaAddNotesLab.Core;

internal sealed record Entry(string Id, string FileName, TapPanelInput.Expected Pin);

internal sealed record Panel(string Root, string Output, Entry[] Entries, string? Design)
{
    internal const string R4Balanced = "s2-tap-keymode-balanced.2";
    internal const string R4Pilot = "s2-tap-corpus-pilot.2";

    static void Require(bool condition)
    {
        if (!condition) throw new InvalidDataException("Manifest mismatch.");
    }

    static void UniqueProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in element.EnumerateObject())
            {
                Require(names.Add(p.Name));
                UniqueProperties(p.Value);
            }
        }
        if (element.ValueKind == JsonValueKind.Array)
            foreach (var x in element.EnumerateArray()) UniqueProperties(x);
    }

    internal static byte[] Read(string path, int size)
    {
        Require(size is > 0 and <= 1048576 && !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint));
        using var file = File.OpenRead(path);
        Require(file.Length == size);
        var bytes = new byte[size];
        file.ReadExactly(bytes);
        return bytes;
    }

    // The digest must be pinned by the reviewer, independently of this program.
    internal static Panel Load(string path, string digest)
    {
        var bytes = Read(path, checked((int)new FileInfo(path).Length));
        Require(Convert.ToHexString(SHA256.HashData(bytes)) == digest);
        using var doc = JsonDocument.Parse(bytes);
        var m = doc.RootElement;
        UniqueProperties(m);
        string Text(JsonElement obj, string field) =>
            obj.GetProperty(field).GetString()?.Trim() is {Length: > 0} value ? value : throw new InvalidDataException();
        string Get(string key) => Text(m, key);
        string Hash(string file) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)));
        Require(Get("status") is "SYNTHETIC" or "APPROVED_S2"
            && Get("identity") == TapObservation.ExperimentIdentity && Get("schema") == TapObservation.InstrumentSchemaVersion
            && Regex.IsMatch(Get("commit"), "^[0-9a-f]{40}$")
            && Get("assemblySha256") == Hash(typeof(Panel).Assembly.Location)
            && Get("coreSha256") == Hash(typeof(ManiaChart).Assembly.Location)
            && Get("runtime") == Environment.Version.ToString()
            && Get("approvalReference").Length > 0
            && Regex.IsMatch(Get("designExclusionManifestSha256"), "^[A-F0-9]{64}$"));
        string? design = m.TryGetProperty("panelDesign", out _) ? Get("panelDesign") : null;
        int[] quotas;
        int eventCap, objectCap;
        if (design is null)
        {
            var cells = m.GetProperty("cells");
            Require(Get("selection") == "consecutive independent submissions per cell, no replacement after lock"
                && cells.GetProperty("keys").Deserialize<int[]>()!.SequenceEqual(new[]{4,7,10})
                && JsonSerializer.Serialize(cells.GetProperty("events")) == "[[100,299],[300,600]]"
                && cells.GetProperty("perCell").GetInt32() == 2
                && cells.GetProperty("distinctAuthors").GetInt32() == 12
                && cells.GetProperty("distinctSets").GetInt32() == 12);
            quotas = [4, 4, 4];
            eventCap = 600;
            objectCap = 1500;
        }
        else
        {
            quotas = design switch
            {
                R4Balanced => [4, 4, 4],
                R4Pilot => [1, 2, 2],
                _ => throw new InvalidDataException("Unknown S2 panel design.")
            };
            eventCap = 3000;
            objectCap = 6000;
            var cells = m.GetProperty("cells");
            Require(cells.GetProperty("keys").Deserialize<int[]>()!.SequenceEqual(new[] { 4, 7, 10 })
                && cells.GetProperty("perKey").Deserialize<int[]>()!.SequenceEqual(quotas)
                && cells.GetProperty("distinctAuthors").GetInt32() == quotas.Sum()
                && cells.GetProperty("distinctSets").GetInt32() == quotas.Sum()
                && !cells.TryGetProperty("events", out _)
                && !cells.TryGetProperty("perCell", out _)
                && Get("selection") == "one chart per set, descending objects per second, max chord, object count, ordinal SHA; no replacement after lock");
            string host = Environment.ProcessPath ?? throw new InvalidDataException("Missing apphost.");
            Require(Get("apphostSha256") == Hash(host)
                && Get("depsSha256") == Hash(Path.ChangeExtension(host, ".deps.json"))
                && Get("runtimeConfigSha256") == Hash(Path.ChangeExtension(host, ".runtimeconfig.json")));
        }
        var scope = m.GetProperty("scope");
        Require(scope.GetProperty("wholeChart").GetBoolean() && scope.GetProperty("offline").GetBoolean()
            && !scope.GetProperty("writeMaps").GetBoolean() && scope.GetProperty("draws").GetInt32() == 0
            && scope.GetProperty("editRangeClosedMs").EnumerateArray().Select(x => x.ValueKind)
                .SequenceEqual(new[] { JsonValueKind.Null, JsonValueKind.Null })
            && Text(scope,"strict") == "|E| == 1 && E subset G before legal filtering"
            && Text(scope,"control") == "all legal lanes at same U event");
        int Limit(string key) => m.GetProperty("resources").GetProperty(key).GetInt32();
        Require(Limit("workers") == 1 && Limit("maxBytesPerFile") == 1048576 && Limit("maxObjects") == objectCap
            && Limit("wallSecondsPerChart") == 120 && Limit("processTreeMiB") == 2048 && Limit("outputMiB") == 128);
        if (design is not null) Require(Limit("maxEvents") == eventCap);

        var rows = m.GetProperty("entries").EnumerateArray().ToArray();
        Require(rows.Length == quotas.Sum());
        foreach (string field in new[]{"chartId","sourceRef","chartSetId","mapperPseudonym","sha256UpperHex"})
            Require(rows.Select(r => Text(r,field)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == rows.Length);

        // The private registry uses the same pseudonym namespace as the panel.
        Require(Get("designExclusionFile") == "design-exclusions.json" && Get("submissionOrderRef").Length > 0);
        string registry = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, Get("designExclusionFile"));
        var excludedBytes = Read(registry, checked((int)new FileInfo(registry).Length));
        Require(Convert.ToHexString(SHA256.HashData(excludedBytes)) == Get("designExclusionManifestSha256"));
        using var excluded = JsonDocument.Parse(excludedBytes);
        UniqueProperties(excluded.RootElement);
        foreach (string field in new[]{"chartId","chartSetId","mapperPseudonym","sha256UpperHex"})
        {
            var deny = excluded.RootElement.GetProperty(field).EnumerateArray()
                .Select(x => x.GetString()?.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            Require(deny.Count > 0 && deny.All(x => !string.IsNullOrEmpty(x)));
            Require(!rows.Any(r => deny.Contains(Text(r,field))));
            if (field == "mapperPseudonym")
                Require(!rows.Any(r => deny.Contains(Text(r,"setHostPseudonym"))));
        }
        var entries = rows.Select(r =>
        {
            var name = Text(r,"sourceRef");
            Require(Regex.IsMatch(name, @"^S2-[0-9]{2}\.osu$") && r.GetProperty("disjointAttestation").GetBoolean());
            foreach (string field in new[]{"styleDeclared","exportVersion","consentOrLicenseRef"}) _ = Text(r,field);
            int N(string field) => r.GetProperty(field).GetInt32();
            var pin = new TapPanelInput.Expected(Text(r,"sha256UpperHex"), N("bytes"),N("keys"),N("objects"),N("events"));
            Require(Regex.IsMatch(pin.Sha256,"^[0-9A-F]{64}$") && pin.Keys is 4 or 7 or 10
                && pin.Bytes is > 0 and <= 1048576 && pin.Events >= 100 && pin.Events <= eventCap
                && pin.Objects >= pin.Events && pin.Objects <= objectCap);
            return new Entry(Text(r,"chartId"), name, pin);
        }).ToArray();
        Require(new[] { 4, 7, 10 }.Select(k => entries.Count(e => e.Pin.Keys == k)).SequenceEqual(quotas));
        if (design is null)
            Require(entries.GroupBy(e => (e.Pin.Keys, e.Pin.Events < 300)).All(g => g.Count() == 2));
        string Local(string field)
        {
            string raw = Get(field);
            Require(Path.IsPathFullyQualified(raw) && char.IsAsciiLetter(raw[0]) && raw[1] == ':');
            string absolute = Path.GetFullPath(raw);
            Require(new DriveInfo(absolute[..3]).DriveType == DriveType.Fixed);
            return Path.TrimEndingDirectorySeparator(absolute);
        }
        var root = Local("sourceRootRef");
        var output = Local("localOutputRef");
        Require(Directory.Exists(root) && Directory.Exists(Path.GetDirectoryName(output))
            && root.Length > 3 && output.Length > 3 && Path.GetExtension(output).Equals(".json", StringComparison.OrdinalIgnoreCase)
            && !output[2..].Contains(':') && !root[2..].Contains(':')
            && !Path.Exists(output) && !output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
        foreach (var dir in new[] {root, Path.GetDirectoryName(output)!})
            for (var current = new DirectoryInfo(dir); current != null; current = current.Parent)
                Require(!current.Attributes.HasFlag(FileAttributes.ReparsePoint));
        return new(root, output, entries, design);
    }
}
