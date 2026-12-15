using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ManiaAddNotesLab.Core;

// The caller owns approval, provenance and panel separation. No file discovery or I/O.
internal static class TapPanelInput
{
    internal sealed record Expected(string Sha256, int Bytes, int Keys, int Objects, int Events);

    internal static ManiaChart Check(ReadOnlySpan<byte> bytes, Expected expected, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        if (bytes.IsEmpty || bytes.Length != expected.Bytes
            || Convert.ToHexString(SHA256.HashData(bytes)) != expected.Sha256)
            throw new InvalidDataException("Source bytes differ from manifest.");

        string text;
        try { text = new UTF8Encoding(false, true).GetString(bytes); }
        catch (DecoderFallbackException ex) { throw new InvalidDataException("Invalid UTF-8.", ex); }
        if (text.Contains('\0') || text.Contains('\uFFFD'))
            throw new InvalidDataException("Ambiguous text.");
        if (text.StartsWith('\uFEFF')) text = text[1..];
        CheckEnvelope(text, expected.Keys);
        ManiaChart chart;
        try { chart = OsuBeatmap.Parse(text); }
        catch (Exception ex) when (ex is FormatException or OverflowException or InvalidDataException)
        {
            throw new InvalidDataException("Source cannot be parsed unambiguously.");
        }
        if (expected.Objects <= 0 || chart.OriginalObjects.Count != expected.Objects
            || chart.KeyCount != expected.Keys
            || chart.OriginalObjects.Select(o => o.StartTime).Distinct().Count() != expected.Events)
            throw new InvalidDataException("Chart does not match manifest.");
        cancellation.ThrowIfCancellationRequested();
        return chart;
    }

    // Verify only fields whose normalization or omission changes the experiment.
    private static void CheckEnvelope(string text, int keys)
    {
        static InvalidDataException Invalid() => new("Ambiguous mode, keymode, timing or section.");
        static decimal Number(string value) =>
            decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : throw Invalid();
        var sections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var redlines = new Dictionary<decimal, decimal>();
        string section = "";
        bool mode = false, size = false;
        using var reader = new StringReader(text);
        while (reader.ReadLine() is { } raw)
        {
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal)) continue;
            if (line.StartsWith('[') && line.EndsWith(']'))
            {
                section = line[1..^1].Trim();
                if (new[] {"General","Difficulty","TimingPoints","HitObjects"}.Contains(section, StringComparer.OrdinalIgnoreCase)
                    && (!sections.Add(section) || line != $"[{section}]")) throw Invalid();
                continue;
            }
            if (section is "General" or "Difficulty")
            {
                var parts = line.Split(':', 2);
                var name = parts[0].Trim();
                if (name.Equals("Mode", StringComparison.OrdinalIgnoreCase))
                {
                    if (mode || section != "General" || parts.Length != 2 || Number(parts[1]) != 3) throw Invalid();
                    mode = true;
                }
                if (name.Equals("CircleSize", StringComparison.OrdinalIgnoreCase))
                {
                    if (size || section != "Difficulty" || parts.Length != 2 || Number(parts[1]) != keys) throw Invalid();
                    size = true;
                }
            }
            if (section != "TimingPoints") continue;
            var fields = line.Split(',');
            if (fields.Length < 2) throw Invalid();
            decimal time = Number(fields[0]), length = Number(fields[1]);
            if (length == 0) throw Invalid();
            if (fields.Length >= 7 && Number(fields[6]) != (length > 0 ? 1 : 0)) throw Invalid();
            if (length > 0)
            {
                if (redlines.TryGetValue(time, out var previous) && previous != length) throw Invalid();
                redlines[time] = length;
            }
        }
        if (!mode || !size || sections.Count != 4 || redlines.Count == 0) throw Invalid();
    }
}
