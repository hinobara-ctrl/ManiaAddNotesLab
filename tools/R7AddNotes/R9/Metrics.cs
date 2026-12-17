using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// E2: structural description of a materialized chart. Separate coordinates, no difficulty estimate.
// Heads are attacks; sustained tails are not attacks. Windows are measurement scales only.
internal sealed record StructureVector(int Heads, int Releases, int Retriggers, long HeldMs, decimal MeanChord,
    int MultiHeadInstants, int OccupancyChangeInstants, decimal? SameLaneGapP10Beats, decimal? SameLaneGapMedianBeats,
    decimal PeakHeadsPerBeat, decimal PeakHeadsPer4Beats)
{
    internal static StructureVector Of(IEnumerable<MsObject> objects, BeatTimeline timeline)
    {
        var all = objects.ToArray();
        var heads = all.GroupBy(o => o.Start).Select(g => g.Count()).ToArray();
        var changes = new Dictionary<int, int>();
        foreach (var o in all.Where(o => o.IsLn))
        {
            changes[o.Start] = changes.GetValueOrDefault(o.Start) + 1;
            changes[o.End!.Value] = changes.GetValueOrDefault(o.End!.Value) - 1;
        }
        var gaps = all.GroupBy(o => o.Lane).SelectMany(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1)).Where(p => p.Second.Start > p.First.Last)
                .Select(p => timeline.ToBeatDecimal(p.Second.Start) - timeline.ToBeatDecimal(p.First.Last));
        }).Order().ToArray();
        int retriggers = all.GroupBy(o => o.Lane).Sum(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1)).Count(p => p.First.IsLn && p.Second.Start > p.First.End);
        });
        decimal Peak(decimal window)
        {
            var bins = all.GroupBy(o => (long)decimal.Floor(timeline.ToBeatDecimal(o.Start) / window)).Select(g => g.Count()).ToArray();
            return bins.Length == 0 ? 0 : bins.Max() / window;
        }
        return new(all.Length, all.Count(o => o.IsLn), retriggers, all.Where(o => o.IsLn).Sum(o => (long)(o.End!.Value - o.Start)),
            heads.Length == 0 ? 0 : (decimal)all.Length / heads.Length, heads.Count(h => h > 1),
            changes.Count(kv => kv.Value != 0),
            gaps.Length == 0 ? null : gaps[gaps.Length / 10], gaps.Length == 0 ? null : gaps[gaps.Length / 2],
            Peak(1m), Peak(4m));
    }

    internal object RatioTo(StructureVector o)
    {
        static decimal? R(decimal a, decimal b) => b == 0 ? null : Math.Round(a / b, 4);
        return new
        {
            heads = R(Heads, o.Heads), releases = R(Releases, o.Releases), retriggers = R(Retriggers, o.Retriggers),
            heldMs = R(HeldMs, o.HeldMs), meanChord = R(MeanChord, o.MeanChord), multiHeadInstants = R(MultiHeadInstants, o.MultiHeadInstants),
            occupancyChanges = R(OccupancyChangeInstants, o.OccupancyChangeInstants),
            gapP10 = SameLaneGapP10Beats is decimal a && o.SameLaneGapP10Beats is decimal b ? R(a, b) : null,
            gapMedian = SameLaneGapMedianBeats is decimal c && o.SameLaneGapMedianBeats is decimal d ? R(c, d) : null,
            peak1 = R(PeakHeadsPerBeat, o.PeakHeadsPerBeat), peak4 = R(PeakHeadsPer4Beats, o.PeakHeadsPer4Beats)
        };
    }
}

internal sealed record R9Metrics(
    int Requested, int NetObjects, int Deficit, string DeficitCause,
    int AddedTaps, int AddedLongNotes, int ConditionalAdditions, int ArticulatedParents, int Cuts, int MaxCutsOnOneParent,
    int AddedHeads, int AddedReleases, int AddedInteractions, int AddedRetriggers, long HeldMsDelta, decimal HeldBeatDelta,
    int IntroducedContacts, int OriginalContacts,
    ImmutableDictionary<string, int> AdditionsBySource, ImmutableDictionary<string, int> NetObjectsByTier,
    int CompositionHeadInstants, int CompositionHeadConfigsObserved, int CompositionTransitions, int CompositionTransitionsObserved,
    decimal? AddedVsOriginalHeadCorrelation4Beats, decimal? LaneSelectionBiasTv, decimal? TimeSelectionBiasTv)
{
    // E4: whole-composition joint support is never claimed from member support.
    public string WholeCompositionJointSupport => "notEvaluated";

    internal static string Source(Candidate c)
    {
        if (c.Citations.IsDefaultOrEmpty) return "geometryOnly";
        var contracts = c.Citations.Select(x => x.Contract).Distinct().Order(StringComparer.Ordinal).ToArray();
        string Short(string k) => k.StartsWith("r9.ag507", StringComparison.Ordinal) ? "ag507RiceLn"
            : k.StartsWith("r8.head-group", StringComparison.Ordinal) ? "headGroupLn"
            : k.StartsWith("r9.interior", StringComparison.Ordinal) || k.StartsWith("r8.interior", StringComparison.Ordinal) ? "interiorLn"
            : k.Contains("rice", StringComparison.OrdinalIgnoreCase) ? "clearRice" : k;
        return string.Join("+", contracts.Select(Short).Distinct());
    }

    internal static R9Metrics Of(R9Context ctx, R9Result result, IReadOnlyCollection<(int Lane, int Head)>? available = null)
    {
        var state = result.State;
        var timeline = ctx.Pool.Timeline;
        var adds = state.Additions;
        var plans = state.Plans.ToArray();
        int taps = adds.Count(a => !a.Item.IsLn), lns = adds.Count - taps, cuts = plans.Sum(p => p.Cuts.Length);
        decimal Held(IEnumerable<MsObject> xs) => xs.Where(o => o.IsLn).Sum(o => timeline.ToBeatDecimal(o.End!.Value) - timeline.ToBeatDecimal(o.Start));
        long HeldMs(IEnumerable<MsObject> xs) => xs.Where(o => o.IsLn).Sum(o => (long)(o.End!.Value - o.Start));
        static IEnumerable<(int, int, int)> Retriggers(IEnumerable<MsObject> objects) => objects.GroupBy(o => o.Lane).SelectMany(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1)).Where(p => p.First.IsLn && p.Second.Start > p.First.End)
                .Select(p => (g.Key, p.First.End!.Value, p.Second.Start));
        });
        var originalPairs = Retriggers(state.Originals).ToHashSet();
        var output = state.Output.ToArray();
        var tiers = new Dictionary<string, int>();
        foreach (var a in adds)
            Inc(tiers, ctx.Support(a.Candidate).Tier.ToString());
        foreach (var p in plans)
            Inc(tiers, "cut:" + ctx.Support(p).Tier, p.Cuts.Length);
        var sources = new Dictionary<string, int>();
        foreach (var a in adds)
            Inc(sources, Source(a.Candidate) + (a.Via is null ? "" : "|conditional"));

        // Composition evidence (E4): head configurations (exact lanes and kinds) at instants that gained a
        // head, and new same-lane transitions after an LN (type, exact gap) observed among originals.
        var originalConfigs = state.Originals.GroupBy(o => o.Start).Select(g => Config(g)).ToHashSet(StringComparer.Ordinal);
        // New attacks: additions and cut heads. A first segment keeps the parent head, which is not new.
        var newHeads = adds.Select(a => a.Item.Start).Concat(plans.SelectMany(p => p.Cuts.Select(c => c.HeadMs))).ToArray();
        var newHeadInstants = newHeads.ToHashSet();
        var outputByHead = output.GroupBy(o => o.Start).ToDictionary(g => g.Key, g => g.ToArray());
        int configs = newHeadInstants.Count, configsObserved = newHeadInstants.Count(t => originalConfigs.Contains(Config(outputByHead[t])));
        var vocabularyKeys = ctx.Vocabulary.Witnesses.Select(w => (w.Type, w.GapBeats)).ToHashSet();
        var newTransitions = output.GroupBy(o => o.Lane).SelectMany(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1)).Where(p => p.First.IsLn && p.Second.Start > p.First.End && !(p.First.Original && p.Second.Original));
        }).Select(p => (p.Second.IsLn ? TransitionType.LnReleaseToLnHead : TransitionType.LnReleaseToTap,
            RetriggerVocabulary.Canonical(timeline.ToBeatDecimal(p.Second.Start) - timeline.ToBeatDecimal(p.First.End!.Value)))).ToArray();

        // Temporal distribution (measurement scale: 4 beats).
        long Bin(int ms) => (long)decimal.Floor(timeline.ToBeatDecimal(ms) / 4m);
        var originalBins = state.Originals.GroupBy(o => Bin(o.Start)).ToDictionary(g => g.Key, g => g.Count());
        var addedBins = newHeads.GroupBy(Bin).ToDictionary(g => g.Key, g => g.Count());
        decimal? correlation = Pearson(originalBins.Keys.Union(addedBins.Keys).Select(k => ((double)originalBins.GetValueOrDefault(k), (double)addedBins.GetValueOrDefault(k))).ToArray());

        // Selection bias (D3): selected additions against admissible additions, by lane and by time quartile.
        decimal? laneTv = null, timeTv = null;
        var admissible = available ?? ctx.Pool.Candidates.Where(c => ctx.Admits(c, result.Request.Fidelity)).Select(c => (c.Shape.Lane, c.Shape.Head)).ToArray();
        if (adds.Count > 0 && admissible.Count > 0)
        {
            laneTv = Tv(admissible.Select(a => a.Lane), adds.Select(a => a.Item.Lane));
            int first = state.Originals.Min(o => o.Start), last = state.Originals.Max(o => o.Last);
            int Quartile(int t) => Math.Clamp((int)(4L * (t - first) / Math.Max(1, last - first + 1)), 0, 3);
            timeTv = Tv(admissible.Select(a => Quartile(a.Head)), adds.Select(a => Quartile(a.Item.Start)));
        }
        return new(result.Requested, state.Used, result.Requested - state.Used, result.DeficitCause, taps, lns,
            adds.Count(a => a.Via is not null), plans.Length, cuts, plans.Length == 0 ? 0 : plans.Max(p => p.Cuts.Length),
            taps + lns + cuts, lns + cuts, taps + 2 * lns + 2 * cuts, Retriggers(output).Count(p => !originalPairs.Contains(p)),
            HeldMs(output) - HeldMs(state.Originals), Held(output) - Held(state.Originals),
            MaterializedAudit.Introduced(state.KeyCount, output).Length, state.OriginalContacts,
            sources.ToImmutableDictionary(), tiers.ToImmutableDictionary(),
            configs, configsObserved, newTransitions.Length, newTransitions.Count(vocabularyKeys.Contains),
            correlation, laneTv, timeTv);
    }

    private static string Config(IEnumerable<MsObject> group) =>
        string.Join("|", group.OrderBy(o => o.Lane).Select(o => $"{o.Lane}:{(o.IsLn ? "L" : "T")}"));

    private static void Inc(Dictionary<string, int> map, string key, int by = 1) => map[key] = map.GetValueOrDefault(key) + by;

    private static decimal? Tv<T>(IEnumerable<T> reference, IEnumerable<T> selected) where T : notnull
    {
        var r = reference.GroupBy(x => x).ToDictionary(g => g.Key, g => (decimal)g.Count());
        var s = selected.GroupBy(x => x).ToDictionary(g => g.Key, g => (decimal)g.Count());
        decimal rn = r.Values.Sum(), sn = s.Values.Sum();
        if (rn == 0 || sn == 0) return null;
        return Math.Round(r.Keys.Union(s.Keys).Sum(k => Math.Abs(r.GetValueOrDefault(k) / rn - s.GetValueOrDefault(k) / sn)) / 2, 4);
    }

    private static decimal? Pearson((double X, double Y)[] p)
    {
        if (p.Length < 3) return null;
        double mx = p.Average(x => x.X), my = p.Average(x => x.Y);
        double sxy = p.Sum(x => (x.X - mx) * (x.Y - my)), sxx = p.Sum(x => (x.X - mx) * (x.X - mx)), syy = p.Sum(x => (x.Y - my) * (x.Y - my));
        return sxx == 0 || syy == 0 ? null : Math.Round((decimal)(sxy / Math.Sqrt(sxx * syy)), 4);
    }
}
