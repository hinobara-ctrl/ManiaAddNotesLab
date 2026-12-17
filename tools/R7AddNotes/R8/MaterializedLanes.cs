using System.Collections.Immutable;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// R8 materialized geometry. Every check here is on the integer milliseconds that would be
// serialized, never on latent beats. A same-lane successor B of A is legal only when
// B.Start > A.Last, where Last is the release of an LN and the head of a tap. This is the
// "no generated zero gap" rule plus ordinary collision; it is not a stylistic margin.
internal readonly record struct MsObject(int Lane, int Start, int? End, string Id, bool Original)
{
    internal int Last => End ?? Start;
    internal bool IsLn => End.HasValue;
    internal static MsObject From(ManiaObject o, string id, bool original) => new(o.Lane, o.StartTime, o.EndTime, id, original);
    internal ManiaObject ToObject(int sequence) => End is int e
        ? ManiaObject.Ln(Lane, Start, e, synthetic: !Original, sequence: sequence)
        : ManiaObject.Tap(Lane, Start, synthetic: !Original, sequence: sequence);
}

internal enum ContactKind { InvalidInterval, SameHead, Overlap, ZeroGapAfterLnRelease }

internal sealed record LaneContact(ContactKind Kind, MsObject First, MsObject Second)
{
    internal bool Introduced => !(First.Original && Second.Original);
}

internal sealed class MsLaneState
{
    private readonly List<MsObject>[] lanes;

    internal MsLaneState(int keyCount, IEnumerable<MsObject> objects)
    {
        lanes = Enumerable.Range(0, keyCount).Select(_ => new List<MsObject>()).ToArray();
        foreach (var o in objects)
            lanes[o.Lane].Add(o);
        foreach (var lane in lanes)
            lane.Sort(Order);
    }

    internal int KeyCount => lanes.Length;
    internal IEnumerable<MsObject> All => lanes.SelectMany(l => l);
    internal IReadOnlyList<MsObject> Lane(int lane) => lanes[lane];
    internal MsLaneState Clone() => new(KeyCount, All);

    private static int Order(MsObject a, MsObject b)
    {
        int c = a.Start.CompareTo(b.Start);
        return c != 0 ? c : a.Last.CompareTo(b.Last);
    }

    // All same-lane objects that make the candidate illegal, with the reason. Empty means legal.
    internal ImmutableArray<LaneContact> Conflicts(MsObject candidate, ISet<string>? ignoredIds = null)
    {
        if (candidate.Lane < 0 || candidate.Lane >= lanes.Length || (candidate.End is int e && e <= candidate.Start))
            return [new(ContactKind.InvalidInterval, candidate, candidate)];
        var lane = lanes[candidate.Lane];
        int index = LowerBound(lane, candidate.Start);
        var result = ImmutableArray.CreateBuilder<LaneContact>();
        // Only the object immediately before and objects starting inside [Start, Last] can interact
        // with a valid, non-overlapping lane. Walk back past ignored ids.
        for (int i = index - 1; i >= 0; i--)
        {
            if (ignoredIds?.Contains(lane[i].Id) == true)
                continue;
            if (Classify(lane[i], candidate) is ContactKind kind)
                result.Add(new(kind, lane[i], candidate));
            break;
        }
        for (int i = index; i < lane.Count && lane[i].Start <= candidate.Last; i++)
        {
            if (ignoredIds?.Contains(lane[i].Id) == true)
                continue;
            if (Classify(candidate, lane[i]) is ContactKind kind)
                result.Add(new(kind, candidate, lane[i]));
        }
        return result.ToImmutable();
    }

    // Classify the pair ordered by start (first.Start <= second.Start).
    internal static ContactKind? Classify(MsObject first, MsObject second)
    {
        if (second.Start > first.Last)
            return null;
        if (second.Start == first.Start)
            return ContactKind.SameHead;
        if (second.Start == first.Last && first.IsLn)
            return ContactKind.ZeroGapAfterLnRelease;
        return ContactKind.Overlap;
    }

    internal bool CanPlace(MsObject candidate, ISet<string>? ignoredIds = null) => Conflicts(candidate, ignoredIds).IsEmpty;

    internal void Insert(MsObject o)
    {
        var lane = lanes[o.Lane];
        lane.Insert(LowerBound(lane, o.Start), o);
    }

    internal bool Remove(string id, int lane)
    {
        int i = lanes[lane].FindIndex(o => o.Id == id);
        if (i < 0)
            return false;
        lanes[lane].RemoveAt(i);
        return true;
    }

    private static int LowerBound(List<MsObject> lane, int start)
    {
        int lo = 0, hi = lane.Count;
        while (lo < hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (lane[mid].Start < start) lo = mid + 1; else hi = mid;
        }
        return lo;
    }
}

internal static class MaterializedAudit
{
    // Audits every consecutive same-lane pair after materialization. Original contacts are
    // reported (Introduced=false) and never repaired.
    internal static ImmutableArray<LaneContact> Audit(int keyCount, IEnumerable<MsObject> objects)
    {
        var result = ImmutableArray.CreateBuilder<LaneContact>();
        foreach (var lane in objects.GroupBy(o => o.Lane).OrderBy(g => g.Key))
        {
            var ordered = lane.OrderBy(o => o.Start).ThenBy(o => o.Last).ToArray();
            foreach (var o in ordered)
                if (o.Lane < 0 || o.Lane >= keyCount || (o.End is int e && e <= o.Start))
                    result.Add(new(ContactKind.InvalidInterval, o, o));
            // Keep the object with the latest Last seen so far: an LN can cover several successors.
            if (ordered.Length == 0)
                continue;
            var covering = ordered[0];
            for (int i = 1; i < ordered.Length; i++)
            {
                // covering has the greatest Last so far, so a clear pair with it is clear with all.
                if (MsLaneState.Classify(covering, ordered[i]) is ContactKind kind)
                    result.Add(new(kind, covering, ordered[i]));
                if (ordered[i].Last > covering.Last)
                    covering = ordered[i];
            }
        }
        return result.ToImmutable();
    }

    internal static ImmutableArray<LaneContact> Introduced(int keyCount, IEnumerable<MsObject> objects) =>
        Audit(keyCount, objects).Where(c => c.Introduced).ToImmutableArray();

    internal static IEnumerable<MsObject> Originals(ManiaChart chart) =>
        chart.OriginalObjects.Select((o, i) => MsObject.From(o, $"o{i}", true));
}
