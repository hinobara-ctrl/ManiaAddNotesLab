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
        var chart = OsuBeatmap.Parse(text);
        var lines = chart.Lines.Select(l => l.Trim()).ToArray();
        foreach (var section in new[] { "[General]", "[Difficulty]", "[TimingPoints]", "[HitObjects]" })
            if (lines.Count(l => l == section) != 1)
                throw new InvalidDataException("Ambiguous section.");
        if (expected.Objects <= 0 || chart.OriginalObjects.Count != expected.Objects
            || chart.KeyCount != expected.Keys
            || chart.OriginalObjects.Select(o => o.StartTime).Distinct().Count() != expected.Events
            || lines.Count(l => l.StartsWith("Mode:", StringComparison.OrdinalIgnoreCase)) != 1
            || lines.Count(l => l.StartsWith("CircleSize:", StringComparison.OrdinalIgnoreCase)) != 1)
            throw new InvalidDataException("Chart does not match manifest.");
        cancellation.ThrowIfCancellationRequested();
        // Leave domain exclusions (e.g. LN) distinct from byte/parse failures.
        return chart;
    }
}
