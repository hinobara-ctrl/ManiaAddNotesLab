using System.Globalization;
using System.Text;
using System.Text.Json;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// G1: experimental writer, separate from the productive OsuBeatmap.Write. It never writes to the source
// path (the caller chooses an output path; Write refuses an existing file). Explicit decisions:
//   Metadata    every non-HitObjects line is copied verbatim, except Version (suffix " [R9 <tag>]") and
//               BeatmapID (set to 0 so the derivative cannot claim the original's online id).
//   Timing      [TimingPoints] copied verbatim; no object time is created outside the materialized ms.
//   Originals   not replaced originals keep their raw line byte for byte.
//   Additions   default samples ("0:0:0:0:"), hitsound 0, x at the lane centre.
//   Segments    x, y and type bits of the parent; samples follow SegmentSamplePolicy, which is an open
//               decision: no musical policy for new segment samples is claimed. Default keeps no sample.
internal enum SegmentSamplePolicy { DefaultSamples, FirstSegmentInheritsParent, AllSegmentsInheritParent }

internal sealed record LineageEntry(string Kind, int Lane, int Start, int? End, int? ParentSequence, int? SegmentIndex,
    string? Source, string? Tier, string? Via);

internal sealed record RoundTripReport(bool Parsed, bool ObjectsReconciled, bool NoIntroducedContacts, bool OriginalsRawPreserved,
    bool ParentsCovered, bool MaterializedGapsMatchCuts, bool LineageComplete, bool VersionTagged, bool BeatmapIdCleared,
    int OutputObjects, int ParsedObjects, string? Failure)
{
    internal bool AllPassed => Parsed && ObjectsReconciled && NoIntroducedContacts && OriginalsRawPreserved && ParentsCovered
        && MaterializedGapsMatchCuts && LineageComplete && VersionTagged && BeatmapIdCleared;
}

internal static class R9Export
{
    private static bool TryValue(string line, string key, out string value)
    {
        var prefix = key + ":";
        if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { value = line[prefix.Length..].Trim(); return true; }
        value = "";
        return false;
    }

    private static string X(int lane, int keys) => Math.Clamp((int)Math.Floor((lane + 0.5) * 512d / keys), 0, 511).ToString(CultureInfo.InvariantCulture);

    internal static (string Osu, List<LineageEntry> Lineage) Build(R9Context ctx, R9Output state, string tag,
        SegmentSamplePolicy policy)
    {
        var chart = ctx.Chart;
        if (!Enum.IsDefined(policy))
            throw new ArgumentOutOfRangeException(nameof(policy));
        if (string.IsNullOrEmpty(tag) || tag.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new ArgumentException("Tag must be ASCII letters, digits or '-'.", nameof(tag));
        var originals = chart.OriginalObjects.Select((o, i) => (Object: o, Id: $"o{i}")).ToDictionary(x => x.Id, x => x.Object, StringComparer.Ordinal);
        var replaced = state.Plans.ToDictionary(p => p.ParentId, StringComparer.Ordinal);
        var rows = new List<(int Time, int Lane, string Line, LineageEntry Lineage)>();
        foreach (var (id, o) in originals)
        {
            if (replaced.ContainsKey(id)) continue;
            rows.Add((o.StartTime, o.Lane, o.RawLine ?? throw new InvalidDataException("Original without raw line."),
                new("original", o.Lane, o.StartTime, o.EndTime, o.Sequence, null, null, null, null)));
        }
        foreach (var plan in replaced.Values)
        {
            var parent = originals[plan.ParentId];
            var f = parent.RawLine!.Split(',');
            string[] sample = f[5].Split(':');
            string parentSample = string.Join(":", sample.Skip(1));
            var tier = ctx.Support(plan).Tier.ToString();
            for (int i = 0; i < plan.Segments.Length; i++)
            {
                var s = plan.Segments[i];
                bool inherit = policy == SegmentSamplePolicy.AllSegmentsInheritParent
                    || (policy == SegmentSamplePolicy.FirstSegmentInheritsParent && i == 0);
                string hitsound = inherit ? f[4] : "0";
                string extras = inherit ? parentSample : "0:0:0:0:";
                rows.Add((s.Start, parent.Lane, $"{f[0]},{f[1]},{s.Start},{f[3]},{hitsound},{s.End}:{extras}",
                    new("segment", parent.Lane, s.Start, s.End, parent.Sequence, i, "articulation", tier, null)));
            }
        }
        foreach (var (candidate, item, via) in state.Additions)
        {
            string x = X(item.Lane, chart.KeyCount);
            string line = item.End is int e ? $"{x},192,{item.Start},128,0,{e}:0:0:0:0:" : $"{x},192,{item.Start},1,0,0:0:0:0:";
            rows.Add((item.Start, item.Lane, line, new("addition", item.Lane, item.Start, item.End, null, null,
                R9Metrics.Source(candidate), ctx.Support(candidate).Tier.ToString(), via)));
        }
        rows.Sort((a, b) => a.Time != b.Time ? a.Time.CompareTo(b.Time) : a.Lane.CompareTo(b.Lane));

        var output = new List<string>();
        bool inObjects = false, wrote = false;
        void Objects()
        {
            if (wrote) return;
            output.AddRange(rows.Select(r => r.Line));
            wrote = true;
        }
        foreach (var raw in chart.Lines)
        {
            var trimmed = raw.Trim();
            if (trimmed == "[HitObjects]") { output.Add(raw); inObjects = true; continue; }
            if (inObjects && trimmed.StartsWith('[') && trimmed.EndsWith(']')) { Objects(); inObjects = false; }
            if (inObjects) continue;
            if (TryValue(trimmed, "BeatmapID", out _)) output.Add("BeatmapID:0");
            else if (TryValue(trimmed, "Version", out var version)) output.Add($"Version:{version} [R9 {tag}]");
            else output.Add(raw);
        }
        if (inObjects) Objects();
        return (string.Join("\r\n", output).TrimEnd() + "\r\n", rows.Select(r => r.Lineage).ToList());
    }

    // Refuses to overwrite anything, including the source.
    internal static void Write(string path, string osu, IReadOnlyList<LineageEntry> lineage)
    {
        string sidecarPath = path + ".lineage.json";
        bool createdMap = false, createdSidecar = false;
        try
        {
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
            createdMap = true;
            using var side = new FileStream(sidecarPath, FileMode.CreateNew, FileAccess.Write);
            createdSidecar = true;
            JsonSerializer.Serialize(side, lineage);
            stream.Write(new UTF8Encoding(false).GetBytes(osu));
        }
        catch
        {
            if (createdSidecar) File.Delete(sidecarPath);
            if (createdMap) File.Delete(path);
            throw;
        }
    }

    // G2: independent re-read and reconciliation (structurally valid + exported + re-imported only).
    internal static RoundTripReport Verify(R9Context ctx, R9Output state, string osu, IReadOnlyList<LineageEntry> lineage, string tag)
    {
        ManiaChart parsed;
        try { parsed = OsuBeatmap.Parse(osu); }
        catch (Exception e) when (e is InvalidDataException or FormatException)
        {
            return new(false, false, false, false, false, false, false, false, false, state.Output.Count(), 0, e.Message);
        }
        var expected = state.Output.Select(o => (o.Lane, o.Start, o.End)).Order().ToArray();
        var got = parsed.OriginalObjects.Select(o => (o.Lane, o.StartTime, o.EndTime)).Order().ToArray();
        bool reconciled = parsed.KeyCount == ctx.Chart.KeyCount && expected.SequenceEqual(got);
        var parsedMs = parsed.OriginalObjects.Select((o, i) => MsObject.From(o, $"p{i}", false)).ToArray();
        var originalContacts = MaterializedAudit.Audit(ctx.Chart.KeyCount, MaterializedAudit.Originals(ctx.Chart))
            .Select(c => (c.First.Lane, c.First.Start, c.Second.Start)).ToHashSet();
        bool noContacts = MaterializedAudit.Audit(parsed.KeyCount, parsedMs)
            .All(c => originalContacts.Contains((c.First.Lane, c.First.Start, c.Second.Start)));
        var replacedIds = state.Plans.Select(p => p.ParentId).ToHashSet(StringComparer.Ordinal);
        var keptRaw = ctx.Chart.OriginalObjects.Where((o, i) => !replacedIds.Contains($"o{i}")).Select(o => o.RawLine!.Trim()).Order(StringComparer.Ordinal).ToArray();
        var parsedRaw = parsed.OriginalObjects.Select(o => o.RawLine!.Trim()).ToHashSet(StringComparer.Ordinal);
        bool raw = keptRaw.All(parsedRaw.Contains);
        bool covered = true, gaps = true;
        var lanes = parsed.OriginalObjects.GroupBy(o => o.Lane).ToDictionary(g => g.Key, g => g.OrderBy(o => o.StartTime).ToArray());
        foreach (var plan in state.Plans)
        {
            var lane = lanes.GetValueOrDefault(plan.Parent.Lane) ?? [];
            var segs = lane.Where(o => o.EndTime.HasValue && plan.Segments.Any(s => s.Start == o.StartTime && s.End == o.EndTime)).ToArray();
            covered &= segs.Length == plan.Segments.Length && segs[0].StartTime == plan.Parent.Start
                && segs[^1].EndTime == plan.Parent.End && segs.All(s => s.EndTime > s.StartTime);
            for (int i = 0; covered && i + 1 < segs.Length; i++)
                gaps &= segs[i].EndTime == plan.Cuts[i].ReleaseMs && segs[i + 1].StartTime == plan.Cuts[i].HeadMs
                    && segs[i + 1].StartTime > segs[i].EndTime;
        }
        var expectedLineage = ctx.Chart.OriginalObjects.Select((o, i) => (Object: o, Id: $"o{i}"))
            .Where(x => !replacedIds.Contains(x.Id))
            .Select(x => new LineageEntry("original", x.Object.Lane, x.Object.StartTime, x.Object.EndTime,
                x.Object.Sequence, null, null, null, null))
            .Concat(state.Plans.SelectMany(p => p.Segments.Select((s, i) => new LineageEntry("segment", p.Parent.Lane,
                s.Start, s.End, ctx.Chart.OriginalObjects[int.Parse(p.ParentId.AsSpan(1), CultureInfo.InvariantCulture)].Sequence,
                i, "articulation", ctx.Support(p).Tier.ToString(), null))))
            .Concat(state.Additions.Select(x => new LineageEntry("addition", x.Item.Lane, x.Item.Start, x.Item.End,
                null, null, R9Metrics.Source(x.Candidate), ctx.Support(x.Candidate).Tier.ToString(), x.Via)))
            .OrderBy(l => l.Start).ThenBy(l => l.Lane);
        bool lineageOk = lineage.Count == got.Length
            && lineage.OrderBy(l => l.Start).ThenBy(l => l.Lane).SequenceEqual(expectedLineage);
        bool version = parsed.Lines.Any(l => l.Trim().StartsWith("Version:", StringComparison.OrdinalIgnoreCase) && l.Trim().EndsWith($"[R9 {tag}]", StringComparison.Ordinal));
        bool beatmapId = parsed.Lines.Where(l => l.Trim().StartsWith("BeatmapID:", StringComparison.OrdinalIgnoreCase)).All(l => l.Trim() == "BeatmapID:0");
        return new(true, reconciled, noContacts, raw, covered, gaps, lineageOk, version, beatmapId, expected.Length, got.Length, null);
    }
}
