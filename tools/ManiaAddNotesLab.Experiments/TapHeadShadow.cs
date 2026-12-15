using System.Collections.Immutable;
using System.Globalization;
using ManiaAddNotesLab.Core;

// Whole-chart scope is explicit. Within a tap-only chart, only earlier groups
// may witness an intact event. No hidden member, geometry, admission or RNG.
internal static class TapHeadShadow
{
    internal sealed record Observation(string Fingerprint, int Time,
        ImmutableArray<OriginalObservationId> EventIds,
        ImmutableArray<ChordCompletionRelation> Alternatives);

    internal static void RequireOriginal(ManiaChart chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        if (chart.KeyCount is < 1 or > 18 || chart.AddedObjects.Count != 0
            || chart.ArticulationReplacements.Count != 0 || chart.TimingPoints.Count == 0
            || chart.TimingPoints.Any(p => p is null || p.BeatLength <= 0)
            || chart.OriginalObjects.Any(x => x is null || x.IsSynthetic || x.Origin != AddedObjectOrigin.None
                || x.Lane < 0 || x.Lane >= chart.KeyCount || x.Type != ManiaObjectType.Tap || x.EndTime != null
                || !OriginalTapFields(x, chart.KeyCount))
            || chart.OriginalObjects.DistinctBy(x => (x.StartTime, x.Lane)).Count() != chart.OriginalObjects.Count)
            throw new ArgumentException("Expected an original tap-only chart with distinct heads.", nameof(chart));
    }

    // The parser clamps x and treats every non-LN type as a tap. Check the
    // original fields it retains before accepting that normalization.
    private static bool OriginalTapFields(ManiaObject head, int keys)
    {
        if (head.RawLine is null) return true; // constructed fixture
        var f = head.RawLine.Split(',', 5);
        static bool Read(string v, out int n) =>
            int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
        return f.Length == 5 && Read(f[0], out int x) && x is >= 0 and < 512 && x * keys / 512 == head.Lane
            && Read(f[2], out int time) && time == head.StartTime
            && Read(f[3], out int bits) && (bits & ~(4 | 16 | 32 | 64)) == 1;
    }

    // Legacy identity builders interpolate signed integers in CurrentCulture.
    // Scope their formatting to this synchronous experiment only.
    internal static T Invariant<T>(Func<T> build)
    {
        var saved = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            return build();
        }
        finally { CultureInfo.CurrentCulture = saved; }
    }

    internal static ImmutableArray<Observation> Inspect(ManiaChart chart) => Invariant(() => InspectOriginal(chart));

    private static ImmutableArray<Observation> InspectOriginal(ManiaChart chart)
    {
        RequireOriginal(chart);
        var result = ChordCompletionResearch.Evaluate(chart);
        var relations = result.Relations.ToLookup(r => r.Key.ReducedStateSignature, StringComparer.Ordinal);
        var rows = ImmutableArray.CreateBuilder<Observation>();
        foreach (var group in chart.OriginalObjects.Select((x, i) => (Head: x, Id: new OriginalObservationId(i)))
                     .GroupBy(x => x.Head.StartTime).OrderBy(g => g.Key))
        {
            var ids = group.Select(x => x.Id).ToImmutableArray();
            var state = new OriginalHeadState(chart.KeyCount,
                group.Select(x => x.Head.Lane).Order().ToImmutableArray(), [], [], ids);
            var alternatives = relations[state.StructuralSignature]
                .Select(r => r with { Witnesses = r.Witnesses.TakeWhile(w => w.HeadTime < group.Key).ToImmutableArray() })
                .Where(r => !r.Witnesses.IsEmpty).ToImmutableArray();
            rows.Add(new(result.ChartFingerprint, group.Key, ids, alternatives));
        }
        return rows.ToImmutable();
    }
}
