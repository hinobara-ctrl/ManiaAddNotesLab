using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

internal enum TransitionType { LnReleaseToTap, LnReleaseToLnHead }
internal enum RetriggerScope { SameLane, CrossLane }
internal enum Availability { Causal, Retrospective }

// One observed original same-lane transition after an LN with a strictly positive gap.
internal sealed record RetriggerWitness(int Lane, string PreviousId, string NextId, int ReleaseMs, int HeadMs,
    decimal HeadBeat, decimal GapBeats, TransitionType Type)
{
    internal int GapMs => HeadMs - ReleaseMs;
}

// Evidence for one exact gap: its own witnesses and count, never an aggregate of all gaps.
internal sealed record RetriggerGapEvidence(decimal GapBeats, TransitionType Type, RetriggerScope Scope,
    Availability Availability, ImmutableArray<RetriggerWitness> Witnesses)
{
    internal int Count => Witnesses.Length;
    private ImmutableArray<string> witnessIds;
    internal ImmutableArray<string> WitnessIds => witnessIds.IsDefault
        ? witnessIds = Witnesses.Select(w => $"{w.PreviousId}>{w.NextId}").ToImmutableArray() : witnessIds;
}

internal sealed class RetriggerVocabulary
{
    internal ImmutableArray<RetriggerWitness> Witnesses { get; }

    internal RetriggerVocabulary(ManiaChart chart, BeatTimeline timeline)
    {
        var builder = ImmutableArray.CreateBuilder<RetriggerWitness>();
        var objects = MaterializedAudit.Originals(chart).ToArray();
        foreach (var lane in objects.GroupBy(o => o.Lane))
        {
            var ordered = lane.OrderBy(o => o.Start).ThenBy(o => o.Last).ToArray();
            for (int i = 1; i < ordered.Length; i++)
            {
                var previous = ordered[i - 1];
                var next = ordered[i];
                // No one-beat cut, no rounding: exact positive gaps only. Zero gaps are not vocabulary.
                if (!previous.IsLn || next.Start <= previous.End)
                    continue;
                var headBeat = timeline.ToBeatDecimal(next.Start);
                builder.Add(new(lane.Key, previous.Id, next.Id, previous.End!.Value, next.Start, headBeat,
                    Canonical(headBeat - timeline.ToBeatDecimal(previous.End!.Value)),
                    next.IsLn ? TransitionType.LnReleaseToLnHead : TransitionType.LnReleaseToTap));
            }
        }
        Witnesses = builder.OrderBy(w => w.HeadMs).ThenBy(w => w.Lane).ToImmutableArray();
    }

    // Same-lane and cross-lane are separate rows; the caller decides whether cross-lane is
    // admissible. Causal admits only transitions completed (head reached) at or before atMs.
    // Retrospective is chart-local and original-only. Excluded ids remove hidden answers.
    internal ImmutableArray<RetriggerGapEvidence> Query(int lane, int atMs, decimal atBeat, Availability availability,
        decimal? windowBeats = null, ISet<string>? excludedIds = null)
    {
        if (windowBeats is null && availability == Availability.Retrospective)
        {
            // Chart-global retrospective rows do not depend on the instant: cache per lane. An exclusion
            // rebuilds only the rows holding an excluded witness (same result as regrouping everything).
            if (!globalByLane.TryGetValue(lane, out var cached))
                globalByLane[lane] = cached = Group(Witnesses, lane, availability, null);
            if (excludedIds is null)
                return cached;
            var removed = excludedIds.Where(byId.ContainsKey).SelectMany(id => byId[id]).ToHashSet();
            if (removed.Count == 0)
                return cached;
            // The same exclusion recurs for every head inside one parent: reuse the last rebuild.
            string memoKey = $"{lane}|{string.Join(",", excludedIds.Order(StringComparer.Ordinal))}";
            if (lastExclusion is { } memo && memo.Key == memoKey)
                return memo.Rows;
            var keys = removed.Select(w => (w.GapBeats, w.Type, w.Lane == lane ? RetriggerScope.SameLane : RetriggerScope.CrossLane)).ToHashSet();
            var rebuilt = cached.Select(r => !keys.Contains((r.GapBeats, r.Type, r.Scope)) ? r
                    : new RetriggerGapEvidence(r.GapBeats, r.Type, r.Scope, r.Availability, r.Witnesses.Where(w => !removed.Contains(w)).ToImmutableArray()))
                .Where(r => r.Witnesses.Length > 0).ToImmutableArray();
            lastExclusion = (memoKey, rebuilt);
            return rebuilt;
        }
        IEnumerable<RetriggerWitness> source = Witnesses;
        if (windowBeats is decimal w)
        {
            int lo = LowerBoundBeat(atBeat - w), hi = LowerBoundBeat(atBeat + w, inclusive: true);
            source = Enumerable.Range(lo, Math.Max(0, hi - lo)).Select(i => Witnesses[i]);
        }
        if (availability == Availability.Causal)
            source = windowBeats is null ? Witnesses.Take(UpperBoundMs(atMs)) : source.Where(x => x.HeadMs <= atMs);
        return Group(source, lane, availability, excludedIds);
    }

    // Same value, one representation (0.5 and 0.50 are one gap): removes trailing zeros of the scale.
    internal static decimal Canonical(decimal value) => value / 1.0000000000000000000000000000m;

    private readonly Dictionary<int, ImmutableArray<RetriggerGapEvidence>> globalByLane = [];
    private (string Key, ImmutableArray<RetriggerGapEvidence> Rows)? lastExclusion;
    private Dictionary<string, RetriggerWitness[]> byId => idIndex ??= Witnesses
        .SelectMany(w => new[] { (Id: w.PreviousId, W: w), (Id: w.NextId, W: w) })
        .GroupBy(x => x.Id, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Select(x => x.W).ToArray(), StringComparer.Ordinal);
    private Dictionary<string, RetriggerWitness[]>? idIndex;

    // Witnesses are ordered by head beat, hence by head ms: count of witnesses with HeadMs <= ms.
    private int UpperBoundMs(int ms)
    {
        int lo = 0, hi = Witnesses.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (Witnesses[mid].HeadMs <= ms) lo = mid + 1; else hi = mid;
        }
        return lo;
    }

    private static ImmutableArray<RetriggerGapEvidence> Group(IEnumerable<RetriggerWitness> source, int lane,
        Availability availability, ISet<string>? excludedIds) => source
        .Where(w => excludedIds is null || (!excludedIds.Contains(w.PreviousId) && !excludedIds.Contains(w.NextId)))
        .GroupBy(w => (w.GapBeats, w.Type, Scope: w.Lane == lane ? RetriggerScope.SameLane : RetriggerScope.CrossLane))
        .OrderBy(g => g.Key.Scope).ThenBy(g => g.Key.Type).ThenBy(g => g.Key.GapBeats)
        .Select(g => new RetriggerGapEvidence(g.Key.GapBeats, g.Key.Type, g.Key.Scope, availability, g.ToImmutableArray()))
        .ToImmutableArray();

    private int LowerBoundBeat(decimal beat, bool inclusive = false)
    {
        int lo = 0, hi = Witnesses.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            bool left = inclusive ? Witnesses[mid].HeadBeat <= beat : Witnesses[mid].HeadBeat < beat;
            if (left) lo = mid + 1; else hi = mid;
        }
        return lo;
    }

    internal object Summary() => new
    {
        witnesses = Witnesses.Length,
        lnToLn = Witnesses.Count(w => w.Type == TransitionType.LnReleaseToLnHead),
        lnToTap = Witnesses.Count(w => w.Type == TransitionType.LnReleaseToTap),
        distinctGapBeats = Witnesses.Select(w => w.GapBeats).Distinct().Count(),
        distinctGapBeatsLnToLn = Witnesses.Where(w => w.Type == TransitionType.LnReleaseToLnHead).Select(w => w.GapBeats).Distinct().Count(),
        overOneBeat = Witnesses.Count(w => w.GapBeats > 1)
    };
}
