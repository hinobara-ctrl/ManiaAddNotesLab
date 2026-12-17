using System.Collections.Immutable;
using System.Globalization;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// B: reconstructive LN selection. Each original LN that the query can describe is hidden together with
// the identities that reveal it (its release chord, the next object in its lane). The residual query
// returns joint alternatives (lane, duration[, end offset]); the whole LN shape is one unit. Selectors are
// simple and evaluated separately; ties are scored by uniform expectation. Alternatives that are not
// legal in the residual geometry are not offered. Causal and retrospective contracts stay separate.
internal sealed record LnAlternative(string Key, int Lane, decimal DurationBeats, int ReleaseMs, int Multiplicity,
    int Diversity, int NearestDonorMs, int LatestCausalDonorMs, int PrevContext, int PostContext, int JointContext,
    bool ReleaseGapSupported, string RelationClass);

internal sealed class SelectorTally
{
    internal int Answered;
    internal double Top1, Top3, Rank, LaneTop1, DurationTop1, ClassTop1;
    internal int Count;

    internal object Report(int population) => new
    {
        answered = Answered, top1 = Math.Round(Top1, 4), top3 = Math.Round(Top3, 4), rankSum = Math.Round(Rank, 4),
        laneTop1 = Math.Round(LaneTop1, 4), durationTop1 = Math.Round(DurationTop1, 4), classTop1 = Math.Round(ClassTop1, 4),
        population
    };
}

internal sealed class SelectionStudy(string population, R8Scope scope)
{
    internal string Population { get; } = population;
    internal R8Scope Scope { get; } = scope;
    internal int Holdouts, Offered, AnswerOffered, Competition, IllegalDropped, AnchorUnresolvable, Common;
    internal readonly Dictionary<string, SelectorTally> All = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, SelectorTally> CommonOnly = new(StringComparer.Ordinal);

    internal object Report() => new
    {
        population = Population, scope = Scope.ToString(), holdouts = Holdouts, offered = Offered, answerOffered = AnswerOffered,
        competition = Competition, illegalDropped = IllegalDropped, anchorUnresolvable = AnchorUnresolvable, common = Common,
        all = All.OrderBy(k => k.Key, StringComparer.Ordinal).ToDictionary(k => k.Key, k => k.Value.Report(Holdouts)),
        commonCompetitive = CommonOnly.OrderBy(k => k.Key, StringComparer.Ordinal).ToDictionary(k => k.Key, k => k.Value.Report(Common))
    };
}

internal sealed class LnSelectionStudy
{
    private readonly ManiaChart chart;
    private readonly BeatTimeline timeline;
    private readonly MsObject[] objects;
    private readonly Dictionary<string, MsObject> byId;
    private readonly int[] headTimes;
    private readonly Dictionary<int, MsObject[]> startsAt;
    private readonly Dictionary<int, MsObject[]> endsAt;
    private readonly Dictionary<string, string> nextInLane;
    private readonly MsLaneState lanes;
    private readonly decimal[] durations;
    private readonly Dictionary<decimal, int> firstCompletedByDuration;
    private readonly Dictionary<(TransitionType, decimal), List<(string Prev, string Next)>> gaps = [];
    private readonly Dictionary<string, decimal> durationOf;

    internal LnSelectionStudy(ManiaChart chart, RetriggerVocabulary vocabulary)
    {
        this.chart = chart;
        timeline = new BeatTimeline(chart.TimingPoints);
        objects = MaterializedAudit.Originals(chart).ToArray();
        byId = objects.ToDictionary(o => o.Id, StringComparer.Ordinal);
        startsAt = objects.GroupBy(o => o.Start).ToDictionary(g => g.Key, g => g.OrderBy(o => o.Lane).ToArray());
        endsAt = objects.Where(o => o.IsLn).GroupBy(o => o.End!.Value).ToDictionary(g => g.Key, g => g.ToArray());
        headTimes = startsAt.Keys.Order().ToArray();
        nextInLane = objects.GroupBy(o => o.Lane).SelectMany(g =>
        {
            var lane = g.OrderBy(o => o.Start).ToArray();
            return lane.Zip(lane.Skip(1), (a, b) => (a.Id, b.Id));
        }).ToDictionary(x => x.Item1, x => x.Item2, StringComparer.Ordinal);
        lanes = new MsLaneState(chart.KeyCount, objects);
        durationOf = objects.Where(o => o.IsLn).ToDictionary(o => o.Id, o => Beats(o.Start, o.End!.Value), StringComparer.Ordinal);
        durations = durationOf.Values.Distinct().Order().ToArray();
        firstCompletedByDuration = objects.Where(o => o.IsLn).GroupBy(o => durationOf[o.Id])
            .ToDictionary(g => g.Key, g => g.Min(o => o.End!.Value));
        foreach (var w in vocabulary.Witnesses)
        {
            if (!gaps.TryGetValue((w.Type, w.GapBeats), out var list)) gaps[(w.Type, w.GapBeats)] = list = [];
            list.Add((w.PreviousId, w.NextId));
        }
    }

    private decimal Beats(int from, int to) => RetriggerVocabulary.Canonical(timeline.ToBeatDecimal(to) - timeline.ToBeatDecimal(from));

    // Identities that reveal a hidden LN: itself, every object starting or releasing at its release, and
    // the next object in its own lane.
    internal HashSet<string> Dependents(MsObject x)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal) { x.Id };
        foreach (var o in startsAt.GetValueOrDefault(x.End!.Value) ?? []) ids.Add(o.Id);
        foreach (var o in endsAt.GetValueOrDefault(x.End!.Value) ?? []) ids.Add(o.Id);
        if (nextInLane.TryGetValue(x.Id, out var next)) ids.Add(next);
        return ids;
    }

    // Exact-lane configuration of the nearest head instant before (or after) t with a visible object.
    private string?[]? configs;

    internal string? Context(int t, bool after, ISet<string> hidden)
    {
        configs ??= headTimes.Select(h => string.Join("|", startsAt[h].Select(o => $"{o.Lane}:{(o.IsLn ? "L" : "T")}"))).ToArray();
        int i = Array.BinarySearch(headTimes, t);
        int j = i >= 0 ? (after ? i + 1 : i - 1) : (after ? ~i : ~i - 1);
        for (; j >= 0 && j < headTimes.Length; j += after ? 1 : -1)
        {
            var group = startsAt[headTimes[j]];
            if (!group.Any(o => hidden.Contains(o.Id)))
                return configs[j];
            var visible = group.Where(o => !hidden.Contains(o.Id)).ToArray();
            if (visible.Length > 0)
                return string.Join("|", visible.Select(o => $"{o.Lane}:{(o.IsLn ? "L" : "T")}"));
        }
        return null;
    }

    private bool Legal(int lane, int head, int release, ISet<string> hidden, R8Scope scope)
    {
        if (scope == R8Scope.Causal)
        {
            // Visible heads at this instant and holds already active may block a candidate.
            // Later heads are unknown and cannot veto a reconstructive prediction.
            var (previous, _) = Around(lane, head, hidden, includeNext: false);
            return release > head && (previous is not { } observed || observed.Last < head);
        }
        return lanes.Conflicts(new MsObject(lane, head, release, "probe", false), hidden).IsEmpty;
    }

    // First visible object of the lane with Start > t, and last visible object with Start <= t.
    private (MsObject? Previous, MsObject? Next) Around(int lane, int t, ISet<string> hidden, bool includeNext = true)
    {
        var list = lanes.Lane(lane);
        int lo = 0, hi = list.Count;
        while (lo < hi) { int mid = (lo + hi) >> 1; if (list[mid].Start <= t) lo = mid + 1; else hi = mid; }
        MsObject? next = null, previous = null;
        if (includeNext)
            for (int i = lo; i < list.Count; i++) if (!hidden.Contains(list[i].Id)) { next = list[i]; break; }
        for (int i = lo - 1; i >= 0; i--) if (!hidden.Contains(list[i].Id)) { previous = list[i]; break; }
        return (previous, next);
    }

    private bool ReleaseGapSupported(int lane, int release, ISet<string> hidden)
    {
        if (Around(lane, release, hidden).Next is not { } n)
            return false;
        var key = (n.IsLn ? TransitionType.LnReleaseToLnHead : TransitionType.LnReleaseToTap, Beats(release, n.Start));
        return gaps.TryGetValue(key, out var ws) && ws.Any(w => !hidden.Contains(w.Prev) && !hidden.Contains(w.Next));
    }

    private int GeometricUniverse(int head, int excludedLane, ISet<string> hidden, R8Scope scope, out bool answerInG,
        int answerLane, decimal answerDuration)
    {
        // Universe G: free lanes x durations observed among original LNs, legal in the residual geometry.
        // Release ms is monotone in duration, so the legal durations of a lane form a prefix.
        bool causal = scope == R8Scope.Causal;
        var knownDurations = causal ? durations.Where(d => firstCompletedByDuration[d] <= head).ToArray() : durations;
        var hb = timeline.ToBeatDecimal(head);
        int count = 0;
        answerInG = false;
        foreach (int lane in Enumerable.Range(0, chart.KeyCount).Where(l => l != excludedLane))
        {
            var (previous, next) = Around(lane, head, hidden, includeNext: !causal);
            if (previous is { } p && p.Last >= head)
                continue;
            int limit = next?.Start ?? int.MaxValue;
            int lo = 0, hi = knownDurations.Length;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (timeline.ToTimeMilliseconds(hb + knownDurations[mid]) < limit) lo = mid + 1; else hi = mid; }
            int first = 0;
            while (first < lo && timeline.ToTimeMilliseconds(hb + knownDurations[first]) <= head) first++;
            count += lo - first;
            if (lane == answerLane)
                for (int i = first; i < lo; i++) if (knownDurations[i] == answerDuration) answerInG = true;
        }
        return count;
    }

    // Head-group LN (C1.2 relation): retrospective exact or causal.
    internal SelectionStudy HeadGroups(HeadGroupIndex index, R8Scope scope)
    {
        var study = new SelectionStudy("headGroupLn", scope);
        foreach (int head in index.Heads)
        {
            var group = index.Group(head);
            if (group.Length < 2)
                continue;
            foreach (var x in group.Where(m => m.IsLn))
            {
                var target = byId[x.Id];
                HashSet<string> hidden = scope == R8Scope.Causal ? [x.Id] : Dependents(target);
                var dependentHeads = hidden.Where(id => id != x.Id).Select(id => byId[id].Start).ToHashSet();
                var proposals = index.Query(head, LaneRepresentation.Exact, scope, new HashSet<string> { x.Id });
                string? prev = Context(head, false, hidden), post = scope == R8Scope.Causal ? null : Context(head, true, hidden);
                var alts = new List<LnAlternative>();
                foreach (var p in proposals)
                {
                    var donors = p.DonorHeads.Where(h => !dependentHeads.Contains(h)).ToArray();
                    if (donors.Length == 0 || p.Evidence.Membership == MembershipState.UnresolvableExactIdentity)
                        continue;
                    if (!Legal(p.Lane, head, p.ReleaseMs, hidden, scope)) { study.IllegalDropped++; continue; }
                    int pc = donors.Count(d => prev is not null && Context(d, false, hidden) == prev);
                    int qc = donors.Count(d => post is not null && Context(d, true, hidden) == post);
                    int jc = donors.Count(d => prev is not null && post is not null && Context(d, false, hidden) == prev && Context(d, true, hidden) == post);
                    alts.Add(new(Inv($"{p.Lane}/{p.DurationBeats:G29}"), p.Lane, p.DurationBeats, p.ReleaseMs, donors.Length, donors.Length,
                        donors.Min(d => Math.Abs(d - head)), donors.Where(d => d < head).DefaultIfEmpty(int.MinValue).Max(),
                        pc, qc, jc, scope != R8Scope.Causal && ReleaseGapSupported(p.Lane, p.ReleaseMs, hidden), "head"));
                }
                int gCount = GeometricUniverse(head, -1, hidden, scope, out bool inG,
                    x.Lane, x.DurationBeats);
                Score(study, alts, Inv($"{x.Lane}/{x.DurationBeats:G29}"), x.Lane, x.DurationBeats, "head", gCount, inG,
                    prev is not null, post is not null);
            }
        }
        return study;
    }

    // Interior LN with an LN parent (R8 interior relation), retrospective exact joint or causal completed.
    internal SelectionStudy Interiors(InteriorRelationIndex index, InteriorRepresentation rep)
    {
        var scope = rep == InteriorRepresentation.CausalCompleted ? R8Scope.Causal : R8Scope.RetrospectiveChartLocal;
        var study = new SelectionStudy("interiorLn", scope);
        foreach (var o in index.Occurrences)
        {
            var (hidden, kind, results, answer) = index.Holdout(o, rep);
            if (kind == AnchorKind.None)
            {
                study.Holdouts++;
                study.AnchorUnresolvable++;
                continue;
            }
            var hiddenSet = new HashSet<string>(hidden, StringComparer.Ordinal);
            int a = o.AnchorMs;
            var ab = timeline.ToBeatDecimal(a);
            string? prev = Context(a, false, hiddenSet), post = scope == R8Scope.Causal ? null : Context(a, true, hiddenSet);
            var alts = new List<LnAlternative>();
            foreach (var (key, donors) in results)
            {
                var s = donors[0];
                int lane = o.Parent.Lane + s.LaneDelta;
                int release = timeline.ToTimeMilliseconds(ab + s.DurationBeats);
                if (lane < 0 || lane >= chart.KeyCount || release <= a)
                    continue;
                if (!Legal(lane, a, release, hiddenSet, scope)) { study.IllegalDropped++; continue; }
                int pc = donors.Count(d => prev is not null && Context(d.AnchorMs, false, hiddenSet) == prev);
                int qc = donors.Count(d => post is not null && Context(d.AnchorMs, true, hiddenSet) == post);
                int jc = donors.Count(d => prev is not null && post is not null && Context(d.AnchorMs, false, hiddenSet) == prev
                    && Context(d.AnchorMs, true, hiddenSet) == post);
                string cls = release < o.Parent.End ? "contained" : release == o.Parent.End ? "equalEnd" : "crossing";
                alts.Add(new(key, lane, s.DurationBeats, release, donors.Count, donors.Select(d => d.Parent.Id).Distinct().Count(),
                    donors.Min(d => Math.Abs(d.AnchorMs - a)), donors.Where(d => d.AnchorMs < a).Select(d => d.AnchorMs).DefaultIfEmpty(int.MinValue).Max(),
                    pc, qc, jc, scope != R8Scope.Causal && ReleaseGapSupported(lane, release, hiddenSet), cls));
            }
            int gCount = GeometricUniverse(a, o.Parent.Lane, hiddenSet, scope, out bool inG, o.Witness.Lane, o.DurationBeats);
            Score(study, alts, answer, o.Witness.Lane, o.DurationBeats, o.Class switch
            {
                InteriorClass.Contained => "contained", InteriorClass.EqualEnd => "equalEnd", _ => "crossing"
            }, gCount, inG, prev is not null, post is not null);
        }
        return study;
    }

    private static string Inv(FormattableString s) => s.ToString(CultureInfo.InvariantCulture);

    private delegate (IReadOnlyList<LnAlternative> Subset, Func<LnAlternative, double> Score)? Selector(IReadOnlyList<LnAlternative> alts);

    private static readonly (string Name, bool RetroOnly, Selector Select)[] Selectors =
    [
        ("E-uniform", false, alts => (alts, _ => 0)),
        ("multiplicity", false, alts => (alts, a => a.Multiplicity)),
        ("diversity", false, alts => (alts, a => a.Diversity)),
        ("recency-nearest", true, alts => (alts, a => -a.NearestDonorMs)),
        ("recency-latest-causal", false, alts => alts.Any(a => a.LatestCausalDonorMs > int.MinValue)
            ? (alts.Where(a => a.LatestCausalDonorMs > int.MinValue).ToArray(), a => a.LatestCausalDonorMs) : null),
        ("ctxPrev-uniform", false, alts => Sub(alts, a => a.PrevContext > 0, _ => 0)),
        ("ctxPrev+multiplicity", false, alts => Sub(alts, a => a.PrevContext > 0, a => a.PrevContext)),
        ("ctxPost-uniform", true, alts => Sub(alts, a => a.PostContext > 0, _ => 0)),
        ("ctxPost+multiplicity", true, alts => Sub(alts, a => a.PostContext > 0, a => a.PostContext)),
        ("ctxJoint+multiplicity", true, alts => Sub(alts, a => a.JointContext > 0, a => a.JointContext)),
        ("backoff-joint-prev-mult", false, alts => Sub(alts, a => a.JointContext > 0, a => a.JointContext)
            ?? Sub(alts, a => a.PrevContext > 0, a => a.PrevContext) ?? (alts, a => a.Multiplicity)),
        // Retrospective only: the release gap is measured to the next object after the hidden release (future
        // geometry). Before the R9 audit it was also reported under the causal contract; those figures are retracted.
        ("releaseGap+multiplicity", true, alts => Sub(alts, a => a.ReleaseGapSupported, a => a.Multiplicity)),
    ];

    private static (IReadOnlyList<LnAlternative>, Func<LnAlternative, double>)? Sub(IReadOnlyList<LnAlternative> alts,
        Func<LnAlternative, bool> keep, Func<LnAlternative, double> score)
    {
        var s = alts.Where(keep).ToArray();
        return s.Length == 0 ? null : (s, score);
    }

    private void Score(SelectionStudy study, List<LnAlternative> alts, string answer, int answerLane, decimal answerDuration,
        string answerClass, int gCount, bool inG, bool hasPrev, bool hasPost)
    {
        study.Holdouts++;
        if (alts.Count > 0) study.Offered++;
        bool offered = alts.Any(a => a.Key == answer);
        if (offered) study.AnswerOffered++;
        bool competition = alts.Count > 1;
        if (competition) study.Competition++;
        bool retro = study.Scope == R8Scope.RetrospectiveChartLocal;
        bool common = competition && offered && Sub(alts, a => a.PrevContext > 0, _ => 0) is not null
            && (!retro || Sub(alts, a => a.JointContext > 0, _ => 0) is not null);
        if (common) study.Common++;
        void Add(string name, bool answered, double top1, double top3, double rank, double lane, double dur, double cls)
        {
            foreach (var (map, include) in new[] { (study.All, true), (study.CommonOnly, common) })
            {
                if (!include) continue;
                if (!map.TryGetValue(name, out var t)) map[name] = t = new();
                t.Count++;
                if (!answered) continue;
                t.Answered++; t.Top1 += top1; t.Top3 += top3; t.Rank += rank; t.LaneTop1 += lane; t.DurationTop1 += dur; t.ClassTop1 += cls;
            }
        }
        Add("G-uniform", gCount > 0, inG && gCount > 0 ? 1.0 / gCount : 0, inG && gCount > 0 ? Math.Min(1, 3.0 / gCount) : 0, 0, 0, 0, 0);
        if (alts.Count == 0)
            return;
        foreach (var (name, retroOnly, select) in Selectors)
        {
            if (retroOnly && !retro)
                continue;
            if (select(alts) is not { } chosen)
            {
                Add(name, false, 0, 0, 0, 0, 0, 0);
                continue;
            }
            var (subset, score) = chosen;
            double best = subset.Max(score);
            var top = subset.Where(a => score(a) == best).ToArray();
            var ans = subset.FirstOrDefault(a => a.Key == answer);
            double top1 = 0, top3 = 0, rank = 0;
            if (ans is not null)
            {
                double s = score(ans);
                int greater = subset.Count(a => score(a) > s), ties = subset.Count(a => score(a) == s);
                top1 = greater == 0 ? 1.0 / ties : 0;
                top3 = greater >= 3 ? 0 : Math.Min(1.0, (3.0 - greater) / ties);
                rank = greater + (ties + 1) / 2.0;
            }
            Add(name, true, top1, top3, rank,
                top.Count(a => a.Lane == answerLane) / (double)top.Length,
                top.Count(a => a.DurationBeats == answerDuration) / (double)top.Length,
                top.Count(a => a.RelationClass == answerClass) / (double)top.Length);
        }
    }
}
