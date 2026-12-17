using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// C1: support levels of one cut inside a concrete plan. They are properties, not admission rules.
// All levels are computed from original same-lane transitions only, in exact canonical beats, with
// every transition that involves the parent itself excluded. "Class" is the pertinent transition
// class of an opening: same-lane LN release -> LN head.
internal sealed record CutLevels(
    bool GapObserved, bool GapInClass, bool GapInClassAnyLane, bool LeftSegmentObserved, bool RightSegmentObserved,
    bool LeftFlank, bool RightFlank, bool JointArticulation)
{
    internal bool BothFlanksMarginal => LeftFlank && RightFlank;
    internal bool SegmentsObserved => LeftSegmentObserved && RightSegmentObserved;
}

// C2: admission witnesses authorize the class; priority witnesses are every typed gap row (four
// classes kept apart); complementary = priority witnesses outside the admission class. Witnesses
// are transitions (previous id > next id); one transition can demonstrate several relations.
internal sealed record CutWitnesses(int Admission, int SameLaneLnToTap, int CrossLaneLnToLn, int CrossLaneLnToTap,
    int R8AggregateSupport, int FlankWitnessesAlsoJoint)
{
    internal int Complementary => SameLaneLnToTap + CrossLaneLnToLn + CrossLaneLnToTap;
}

internal sealed record PlanSupport(ParentArticulationPlan Plan, ImmutableArray<CutLevels> Cuts,
    ImmutableArray<CutWitnesses> Witnesses, bool ChainObserved)
{
    internal bool All(Func<CutLevels, bool> level) => Cuts.All(level);
    internal int SupportedFlanks => Cuts.Sum(c => (c.LeftFlank ? 1 : 0) + (c.RightFlank ? 1 : 0));

    // Shared ordinal tiers (see EvidenceTier): joint exact for every cut, partial/marginal, geometry only.
    internal EvidenceTier Tier => Cuts.All(c => c.JointArticulation) || ChainObserved ? EvidenceTier.JointMemberClean
        : Cuts.All(c => c.GapObserved) ? EvidenceTier.MarginalOrPartial : EvidenceTier.GeometryOnly;

    // Inner ordinal within the marginal tier: class-pertinent gap before any gap. Used only as a
    // declared tie order inside a tier, never as a weight.
    internal int MarginalRank => Cuts.All(c => c.BothFlanksMarginal) ? 0 : Cuts.All(c => c.GapInClass) ? 1 : 2;
}

internal sealed class ArticulationEvidence
{
    private readonly BeatTimeline timeline;
    private readonly Dictionary<string, MsObject> byId;
    // Same-lane LN -> next transitions with positive gap.
    private readonly ImmutableArray<RetriggerWitness> transitions;
    private readonly Dictionary<decimal, List<RetriggerWitness>> lnToLnByGap = [];
    private readonly Dictionary<decimal, List<string>> lnByDuration = [];
    private readonly Dictionary<(decimal D, decimal G), List<RetriggerWitness>> left = [];
    private readonly Dictionary<(decimal G, decimal D), List<RetriggerWitness>> right = [];
    private readonly Dictionary<(decimal D1, decimal G, decimal D2), List<RetriggerWitness>> joint = [];
    // Maximal same-lane LN->LN runs as (ids, durations, gaps) for chain search.
    private readonly List<(string[] Ids, decimal[] Durations, decimal[] Gaps)> runs = [];
    private readonly Dictionary<(decimal, decimal, decimal), List<(int Run, int At)>> runIndex = [];
    private readonly RetriggerVocabulary vocabulary;

    internal ArticulationEvidence(ManiaChart chart, RetriggerVocabulary vocabulary)
    {
        timeline = new BeatTimeline(chart.TimingPoints);
        this.vocabulary = vocabulary;
        var objects = MaterializedAudit.Originals(chart).ToArray();
        byId = objects.ToDictionary(o => o.Id, StringComparer.Ordinal);
        transitions = vocabulary.Witnesses;
        foreach (var o in objects.Where(o => o.IsLn))
            Add(lnByDuration, Duration(o), o.Id);
        foreach (var w in transitions.Where(w => w.Type == TransitionType.LnReleaseToLnHead))
        {
            decimal d1 = Duration(byId[w.PreviousId]), d2 = Duration(byId[w.NextId]);
            Add(lnToLnByGap, w.GapBeats, w);
            Add(left, (d1, w.GapBeats), w);
            Add(right, (w.GapBeats, d2), w);
            Add(joint, (d1, w.GapBeats, d2), w);
        }
        foreach (var lane in objects.GroupBy(o => o.Lane))
        {
            var ordered = lane.OrderBy(o => o.Start).ThenBy(o => o.Last).ToArray();
            var ids = new List<string>();
            var durations = new List<decimal>();
            var gaps = new List<decimal>();
            void Flush()
            {
                if (ids.Count >= 2)
                {
                    int r = runs.Count;
                    runs.Add((ids.ToArray(), durations.ToArray(), gaps.ToArray()));
                    for (int i = 0; i + 1 < ids.Count; i++)
                        Add(runIndex, (durations[i], gaps[i], durations[i + 1]), (r, i));
                }
                ids.Clear(); durations.Clear(); gaps.Clear();
            }
            for (int i = 0; i < ordered.Length; i++)
            {
                var o = ordered[i];
                if (!o.IsLn) { Flush(); continue; }
                if (ids.Count > 0)
                {
                    var prev = byId[ids[^1]];
                    if (o.Start <= prev.End) { Flush(); }
                    else gaps.Add(RetriggerVocabulary.Canonical(timeline.ToBeatDecimal(o.Start) - timeline.ToBeatDecimal(prev.End!.Value)));
                }
                ids.Add(o.Id);
                durations.Add(Duration(o));
            }
            Flush();
        }
    }

    private decimal Duration(MsObject o) =>
        RetriggerVocabulary.Canonical(timeline.ToBeatDecimal(o.End!.Value) - timeline.ToBeatDecimal(o.Start));

    private decimal Beats(int fromMs, int toMs) =>
        RetriggerVocabulary.Canonical(timeline.ToBeatDecimal(toMs) - timeline.ToBeatDecimal(fromMs));

    private static void Add<TK, TV>(Dictionary<TK, List<TV>> map, TK key, TV value) where TK : notnull
    {
        if (!map.TryGetValue(key, out var list)) map[key] = list = [];
        list.Add(value);
    }

    private static bool Involves(RetriggerWitness w, string id) => w.PreviousId == id || w.NextId == id;

    private static bool Any<TK>(Dictionary<TK, List<RetriggerWitness>> map, TK key, string excluded) where TK : notnull =>
        map.TryGetValue(key, out var list) && list.Any(w => !Involves(w, excluded));

    internal bool DurationObserved(decimal beats, string excluded) =>
        lnByDuration.TryGetValue(beats, out var ids) && ids.Any(id => id != excluded);

    internal PlanSupport Describe(ParentArticulationPlan plan)
    {
        string parent = plan.ParentId;
        var levels = ImmutableArray.CreateBuilder<CutLevels>();
        var witnesses = ImmutableArray.CreateBuilder<CutWitnesses>();
        var segs = plan.Segments;
        for (int i = 0; i < plan.Cuts.Length; i++)
        {
            var cut = plan.Cuts[i];
            // Typed gap rows of this cut (exact witness gaps) plus the materialized gap; equal within one BPM section.
            var gapsToTry = cut.Gaps.Select(x => x.GapBeats).Append(Beats(cut.ReleaseMs, cut.HeadMs)).Distinct().ToArray();
            decimal dl = Beats(segs[i].Start, segs[i].End), dr = Beats(segs[i + 1].Start, segs[i + 1].End);
            bool lf = gapsToTry.Any(g => Any(left, (dl, g), parent)), rf = gapsToTry.Any(g => Any(right, (g, dr), parent));
            var jointGap = gapsToTry.Where(g => Any(joint, (dl, g, dr), parent)).Cast<decimal?>().FirstOrDefault();
            bool jt = jointGap.HasValue;
            bool anyLane = gapsToTry.Any(g => Any(lnToLnByGap, g, parent));
            levels.Add(new(cut.Gaps.Any(x => x.Count > 0), cut.HasSameLaneLnToLnGap, anyLane,
                DurationObserved(dl, parent), DurationObserved(dr, parent), lf, rf, jt));

            // Rows of one class differ by exact gap, and a transition has one gap, so rows are disjoint: sums are
            // distinct counts. A joint witness (d1, g, d2) is by construction a left and a right flank witness.
            int Count(TransitionType type, RetriggerScope scope) => cut.Gaps.Where(x => x.Type == type && x.Scope == scope).Sum(x => x.Count);
            int jointCount = jt ? joint[(dl, jointGap!.Value, dr)].Count(w => !Involves(w, parent)) : 0;
            witnesses.Add(new(Count(TransitionType.LnReleaseToLnHead, RetriggerScope.SameLane),
                Count(TransitionType.LnReleaseToTap, RetriggerScope.SameLane),
                Count(TransitionType.LnReleaseToLnHead, RetriggerScope.CrossLane),
                Count(TransitionType.LnReleaseToTap, RetriggerScope.CrossLane), cut.Support,
                jointCount));
        }
        return new(plan, levels.ToImmutable(), witnesses.ToImmutable(), ChainObserved(plan));
    }

    // C1.9: the full sequence d1 g1 d2 ... g_m d_{m+1} occurs as consecutive original same-lane LNs.
    internal bool ChainObserved(ParentArticulationPlan plan)
    {
        var d = plan.Segments.Select(s => Beats(s.Start, s.End)).ToArray();
        var g = plan.Cuts.Select(c => Beats(c.ReleaseMs, c.HeadMs)).ToArray();
        if (!runIndex.TryGetValue((d[0], g[0], d[1]), out var starts))
            return false;
        foreach (var (r, at) in starts)
        {
            var run = runs[r];
            if (at + d.Length > run.Ids.Length || run.Ids.Skip(at).Take(d.Length).Contains(plan.ParentId))
                continue;
            bool ok = true;
            for (int i = 0; i < g.Length && ok; i++)
                ok = run.Durations[at + i] == d[i] && run.Gaps[at + i] == g[i] && run.Durations[at + i + 1] == d[i + 1];
            if (ok)
                return true;
        }
        return false;
    }

    // C5: alternative plan objective — maximize the number of supported flanks, then the R8 support sum,
    // then the lexicographically earliest (H, R) sequence. Pairwise-decomposable: the segment between
    // consecutive cuts i and j decides right(i) and left(j). Exact DP; returns plans for sizes 1..maxCuts.
    internal ParentArticulationPlan?[] PlanByFlanks(MsObject parent, IReadOnlyList<ArticulationCut> cuts, int maxCuts,
        IReadOnlySet<int> observedDurationsMs)
    {
        var plans = new ParentArticulationPlan?[maxCuts + 1];
        var c = cuts.Where(x => x.ParentId == parent.Id).OrderBy(x => x.HeadMs).ThenBy(x => x.ReleaseMs).ToArray();
        if (maxCuts <= 0 || c.Length == 0)
            return plans;
        var g = c.Select(x => Beats(x.ReleaseMs, x.HeadMs)).ToArray();
        int Left(int j, int fromMs) => Any(left, (Beats(fromMs, c[j].ReleaseMs), g[j]), parent.Id) ? 1 : 0;
        int Right(int i, int toMs) => Any(right, (g[i], Beats(c[i].HeadMs, toMs)), parent.Id) ? 1 : 0;
        var best = new (int Flanks, int Support, int[] Path)?[c.Length, maxCuts + 1];
        for (int j = 0; j < c.Length; j++)
        {
            best[j, 1] = (Left(j, parent.Start), c[j].Support, [j]);
            for (int k = 2; k <= maxCuts; k++)
                for (int i = 0; i < j; i++)
                {
                    if (c[i].HeadMs >= c[j].ReleaseMs || best[i, k - 1] is not { } prev)
                        continue;
                    var item = (prev.Flanks + Right(i, c[j].ReleaseMs) + Left(j, c[i].HeadMs), prev.Support + c[j].Support,
                        (int[])[.. prev.Path, j]);
                    if (best[j, k] is not { } cur || Better(item, cur, c))
                        best[j, k] = item;
                }
        }
        for (int k = 1; k <= maxCuts; k++)
        {
            (int, int, int[])? answer = null;
            for (int j = 0; j < c.Length; j++)
                if (best[j, k] is { } full)
                {
                    var closed = (full.Flanks + Right(j, parent.End!.Value), full.Support, full.Path);
                    if (answer is not { } a || Better(closed, a, c))
                        answer = closed;
                }
            plans[k] = answer is { } found ? ParentArticulationPlan.Build(parent, found.Item3.Select(i => c[i]), observedDurationsMs) : null;
        }
        return plans;
    }

    private static bool Better((int Flanks, int Support, int[] Path) x, (int Flanks, int Support, int[] Path) y, ArticulationCut[] c)
    {
        if (x.Flanks != y.Flanks) return x.Flanks > y.Flanks;
        if (x.Support != y.Support) return x.Support > y.Support;
        for (int i = 0; i < Math.Min(x.Path.Length, y.Path.Length); i++)
        {
            var kx = c[x.Path[i]].Key;
            var ky = c[y.Path[i]].Key;
            if (kx != ky) return kx.CompareTo(ky) < 0;
        }
        return false;
    }
}
