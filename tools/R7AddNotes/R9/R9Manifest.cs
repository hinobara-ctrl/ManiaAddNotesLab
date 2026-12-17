using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// Guarded R9 worker. Runs one pinned chart per process under the local R9 supervisor. It requires the
// supervisor's manifest path and SHA-256 (the R9 general authorization recorded in the manifest), the
// handshake byte, opaque labels and matching pins. It never writes files.
internal static class R9Manifest
{
    internal const string Schema = "r9-local-observation.v1";
    private const int MaxBytes = 1 << 20;

    internal static int Run(string manifestPath, Action<object> emit)
    {
        if (Environment.GetEnvironmentVariable("R9_EXPERIMENT_MANIFEST") is not string approved
            || Path.GetFullPath(manifestPath) != Path.GetFullPath(approved))
            throw new InvalidDataException("R9 manifest must be issued by the local R9 supervisor.");
        if (Console.OpenStandardInput().ReadByte() != 1)
            throw new InvalidDataException("Worker did not receive supervisor handshake.");
        using var input = File.OpenRead(approved);
        if (input.Length is < 1 or > MaxBytes)
            throw new InvalidDataException("Invalid manifest size.");
        var digest = Environment.GetEnvironmentVariable("R9_APPROVED_MANIFEST_SHA256");
        if (digest is null || !string.Equals(Convert.ToHexString(SHA256.HashData(input)), digest, StringComparison.Ordinal))
            throw new InvalidDataException("R9 manifest differs from the registered SHA-256.");
        input.Position = 0;
        using var manifest = JsonDocument.Parse(input);
        var root = manifest.RootElement;
        if (root.GetProperty("Schema").GetString() != Schema || root.GetProperty("Contract").GetString() != R9Run.Identity)
            throw new InvalidDataException("Manifest does not match the R9 contract.");
        var charts = root.GetProperty("Charts");
        if (!int.TryParse(Environment.GetEnvironmentVariable("R9_CHART_INDEX"), NumberStyles.None, CultureInfo.InvariantCulture, out int index)
            || index < 0 || index >= charts.GetArrayLength())
            throw new InvalidDataException("R9 supervisor selected an invalid chart.");
        var pin = charts[index];
        string id = pin.GetProperty("Id").GetString()!, role = pin.GetProperty("Role").GetString()!;
        if (!Opaque(id) || !Opaque(role))
            throw new InvalidDataException("R9 labels must be opaque.");
        var file = pin.GetProperty("File");
        string path = file.GetProperty("Path").GetString()!;
        var expected = new TapPanelInput.Expected(file.GetProperty("Sha256").GetString()!, file.GetProperty("Bytes").GetInt32(),
            pin.GetProperty("Keys").GetInt32(), pin.GetProperty("Objects").GetInt32(), pin.GetProperty("HeadEvents").GetInt32());
        if (expected.Bytes is < 1 or > MaxBytes || !Path.IsPathFullyQualified(path))
            throw new InvalidDataException("Invalid chart reference.");
        using var stream = File.OpenRead(path);
        if (stream.Length != expected.Bytes)
            throw new InvalidDataException("Chart differs from manifest length.");
        var body = new byte[expected.Bytes];
        stream.ReadExactly(body);
        var chart = TapPanelInput.Check(body, expected, default);
        if (chart.OriginalObjects.Count(o => o.EndTime.HasValue) != pin.GetProperty("LongNotes").GetInt32())
            throw new InvalidDataException("Unexpected LN count.");
        emit(new { identity = R9Run.Identity, charts = new[] { R9Run.Observe(id, role, chart) } });
        return 0;
    }

    private static bool Opaque(string label) => label is { Length: > 0 and <= 80 }
        && label.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
}

// Synthetic fixtures. Charts are produced as .osu text and parsed, so raw lines exist for export tests.
internal static class R9Fixtures
{
    internal static ManiaChart FromObjects(int keys, IEnumerable<ManiaObject> objects, string timing = "0,500,4,1,0,100,1,0",
        string version = "fixture")
    {
        var sb = new StringBuilder();
        sb.Append("osu file format v14\r\n\r\n[General]\r\nMode: 3\r\n\r\n[Metadata]\r\nTitle:R9 synthetic\r\nVersion:")
          .Append(version).Append("\r\nBeatmapID:123\r\nBeatmapSetID:-1\r\n\r\n[Difficulty]\r\nCircleSize:")
          .Append(keys.ToString(CultureInfo.InvariantCulture)).Append("\r\n\r\n[TimingPoints]\r\n").Append(timing).Append("\r\n\r\n[HitObjects]\r\n");
        foreach (var o in objects.OrderBy(o => o.StartTime).ThenBy(o => o.Lane))
        {
            int x = (int)Math.Floor((o.Lane + 0.5) * 512d / keys);
            sb.Append(o.EndTime is int e
                ? string.Create(CultureInfo.InvariantCulture, $"{x},192,{o.StartTime},128,2,{e}:1:2:0:0:\r\n")
                : string.Create(CultureInfo.InvariantCulture, $"{x},192,{o.StartTime},1,0,0:0:0:0:\r\n"));
        }
        return OsuBeatmap.Parse(sb.ToString());
    }

    // Mixed Rice/LN 4K fixture: repeated parent holds with interior taps and LNs, same-lane LN->LN
    // retriggers (articulation witnesses) and head groups with and without an LN completion.
    internal static ManiaChart Mixed()
    {
        var objects = new List<ManiaObject>();
        for (int part = 0; part < 20; part++)
        {
            int o = 2000 * part;
            objects.Add(ManiaObject.Ln(0, o, o + 1500));
            objects.Add(ManiaObject.Tap(1, o + 250));
            objects.Add(ManiaObject.Tap(1, o + 750));
            objects.Add(ManiaObject.Tap(2, o + 500));
            objects.Add(ManiaObject.Ln(3, o, o + 500));
            objects.Add(ManiaObject.Ln(3, o + 750, o + 1250));
            if (part % 2 == 0) objects.Add(ManiaObject.Ln(2, o + 1000, o + 1400));
            if (part % 3 == 0) objects.Add(ManiaObject.Tap(1, o + 1000));
            if (part % 4 == 1) objects.Add(ManiaObject.Tap(2, o + 1750));
        }
        return FromObjects(4, objects);
    }

    internal static IEnumerable<(string Id, ManiaChart Chart)> All()
    {
        yield return ("r9-fixture-mixed-4k", Mixed());
        yield return ("r9-fixture-ln-7k", FromObjects(7, R8Run.Fixture().OriginalObjects));
    }
}
