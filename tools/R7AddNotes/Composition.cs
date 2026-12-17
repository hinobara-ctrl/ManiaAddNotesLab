using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

internal enum Aggressiveness { WiderGapFirst, NarrowerGapFirst }
internal enum Fidelity { RequireJoint, PreferJoint, GeometryOnly }
internal enum EventOrder { Earliest, BisectedRank }

internal sealed record Profile(string Name, decimal DensityPercent, Aggressiveness Aggressiveness,
    Fidelity Fidelity, EventOrder EventOrder = EventOrder.BisectedRank);

internal sealed record CompositionResult(Profile Profile, int Requested, int OriginalLegalCandidates,
    int EligibleCandidates, int BlockedByMutableGeometry, ImmutableArray<Candidate> Added,
    int Deficit, string TrajectoryFingerprint, string PlacementSetFingerprint)
{
    // These are individually cited additions. The result has no whole-transformation witness.
    public string CompositionWitnessStatus => "notEvaluated";
}

internal sealed class CompositionState
{
    private readonly CandidatePool pool;
    private readonly HashSet<Candidate> permitted;
    private readonly List<TimedManiaObject> committed = [];
    private readonly List<Candidate> applied = [];
    private LaneGeometryIndex geometry;

    internal CompositionState(CandidatePool pool)
    {
        this.pool = pool;
        permitted = new(pool.Candidates, ReferenceEqualityComparer.Instance);
        geometry = pool.NewGeometry([]);
    }

    internal ImmutableArray<Candidate> Applied => applied.ToImmutableArray();
    internal string MaterializedFingerprint => geometry.MaterializedStateHash();

    internal bool TryAdd(Candidate candidate)
    {
        if (!TryProject(candidate, geometry, committed.Count, out var item))
            return false;
        geometry.Insert(item);
        committed.Add(item);
        applied.Add(candidate);
        return true;
    }

    // Stage a multi-object intervention against a scratch geometry. Failure preserves
    // all prior commits and does not release any partial evidence or objects.
    internal bool TryBatch(IReadOnlyList<Candidate> candidates)
    {
        var stagedGeometry = pool.NewGeometry(committed);
        var staged = new List<TimedManiaObject>();
        foreach (var candidate in candidates)
        {
            if (!TryProject(candidate, stagedGeometry, committed.Count + staged.Count, out var item))
                return false;
            stagedGeometry.Insert(item);
            staged.Add(item);
        }
        geometry = stagedGeometry;
        committed.AddRange(staged);
        applied.AddRange(candidates);
        return true;
    }

    private bool TryProject(Candidate candidate, LaneGeometryIndex current, int sequence,
        out TimedManiaObject item)
    {
        if (!permitted.Contains(candidate))
            throw new ArgumentException("Candidate does not belong to this original universe.", nameof(candidate));
        var obj = candidate.Shape.ToObject(sequence);
        item = pool.Playable.Project(new(obj, 0, 0));
        return CandidatePool.IsLegal(current, candidate.Shape, item.StartBeat, item.EndBeat, pool.RequiresPositiveReleaseGap);
    }
}

internal static class Composition
{
    internal static CompositionResult Run(CandidatePool pool, Profile profile)
    {
        if (profile.DensityPercent < 0 || profile.DensityPercent > 100
            || !Enum.IsDefined(profile.Aggressiveness) || !Enum.IsDefined(profile.Fidelity)
            || !Enum.IsDefined(profile.EventOrder))
            throw new ArgumentOutOfRangeException(nameof(profile));

        int requested = (int)decimal.Floor(pool.OriginalCount * profile.DensityPercent / 100m);
        var admissible = pool.Candidates.Where(c => profile.Fidelity != Fidelity.RequireJoint
            || (c.HasJoint && !c.HasExplicitNoAddition && !c.HasContradiction)).ToArray();
        var ranks = EventRanks(admissible.Select(c => c.Shape.Head), profile.EventOrder);
        var ordered = admissible
            .OrderBy(c => Preference(c, profile.Fidelity))
            .ThenBy(c => profile.Aggressiveness == Aggressiveness.NarrowerGapFirst
                ? c.NearestGapBeats ?? decimal.MaxValue : -(c.NearestGapBeats ?? decimal.MaxValue))
            .ThenBy(c => ranks[c.Shape.Head])
            .ThenBy(c => c.Shape.Head)
            .ThenBy(c => c.Shape.Lane)
            .ThenBy(c => c.Shape.Release);
        var state = new CompositionState(pool);
        int attempted = 0, blocked = 0;
        foreach (var candidate in ordered)
        {
            if (attempted - blocked == requested)
                break;
            attempted++;
            if (!state.TryAdd(candidate))
                blocked++;
        }
        var additions = state.Applied;
        return new(profile, requested, pool.Candidates.Length, admissible.Length, blocked,
            additions, requested - additions.Length, state.MaterializedFingerprint, PlacementSetFingerprint(additions));
    }

    private static string PlacementSetFingerprint(IEnumerable<Candidate> additions)
    {
        var canonical = additions.Select(c => c.Shape).OrderBy(s => s.Head).ThenBy(s => s.Lane)
            .ThenBy(s => s.Release).Select(s => FormattableString.Invariant($"{s.Head},{s.Lane},{s.Release}"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", canonical))));
    }

    // Equal-count event control within the same fidelity and gap priorities. It bisects ranks of existing event times and adds no new clock.
    private static Dictionary<int, int> EventRanks(IEnumerable<int> times, EventOrder eventOrder)
    {
        int[] ordered = times.Distinct().Order().ToArray();
        if (eventOrder == EventOrder.Earliest)
            return ordered.Select((time, rank) => (time, rank)).ToDictionary(x => x.time, x => x.rank);

        var ranks = new Dictionary<int, int>();
        var ranges = new Queue<(int From, int To)>();
        if (ordered.Length != 0)
            ranges.Enqueue((0, ordered.Length - 1));
        while (ranges.TryDequeue(out var range))
        {
            int middle = range.From + (range.To - range.From) / 2;
            ranks.Add(ordered[middle], ranks.Count);
            if (range.From < middle)
                ranges.Enqueue((range.From, middle - 1));
            if (middle < range.To)
                ranges.Enqueue((middle + 1, range.To));
        }
        return ranks;
    }

    private static int Preference(Candidate candidate, Fidelity fidelity)
    {
        if (fidelity != Fidelity.PreferJoint)
            return 0;
        if (candidate.HasContradiction)
            return 3;
        if (!candidate.HasJoint || candidate.HasExplicitNoAddition)
            return 2;
        return candidate.HasContextualJoint ? 0 : 1;
    }

    // Exact count oracle for small synthetic portfolios only. No claim of optimality is
    // made for the greedy corpus runner.
    internal static int ExactFixtureCapacity(CandidatePool pool, IReadOnlyList<Candidate> candidates)
    {
        if (candidates.Count > 16)
            throw new ArgumentOutOfRangeException(nameof(candidates));
        int maximum = 0;
        var subset = new List<Candidate>();
        for (int mask = 1; mask < (1 << candidates.Count); mask++)
        {
            if (System.Numerics.BitOperations.PopCount((uint)mask) <= maximum)
                continue;
            subset.Clear();
            for (int i = 0; i < candidates.Count; i++)
                if ((mask & (1 << i)) != 0)
                    subset.Add(candidates[i]);
            if (new CompositionState(pool).TryBatch(subset))
                maximum = subset.Count;
        }
        return maximum;
    }
}
