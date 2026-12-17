using System.Collections.Immutable;
using ManiaAddNotesLab.Core;
using ManiaAddNotesLab.R7;

namespace ManiaAddNotesLab.Tests;

internal static class R8Fixtures
{
    internal static ManiaChart Chart(int keys, IEnumerable<ManiaObject> objects, params TimingPoint[] timing) => new()
    {
        KeyCount = keys, Lines = [], TimingPoints = timing.Length == 0 ? [new(0, 500)] : timing,
        OriginalObjects = objects.OrderBy(o => o.StartTime).ThenBy(o => o.Lane).Select((o, i) => o with { Sequence = i }).ToArray()
    };

    internal static string Id(ManiaChart chart, int lane, int start) =>
        $"o{chart.OriginalObjects.Select((o, i) => (o, i)).Single(x => x.o.Lane == lane && x.o.StartTime == start).i}";

    internal static MsObject Ms(ManiaChart chart, int lane, int start) =>
        MaterializedAudit.Originals(chart).Single(o => o.Lane == lane && o.Start == start);

    internal static Candidate Add(ManiaChart chart, int lane, int head, int? release = null) =>
        new(MapperEvidenceProfileBuilder.ComputeFingerprint(chart), new(lane, head, release), Relation.RiceRice, false, [], null, null, 0, 0);

    // Random valid originals: no overlap, no same head, no tap at an LN release; LN->LN contact allowed.
    internal static ManiaChart Random(int seed, int keys = 4, int perLane = 10, bool tempoChange = true)
    {
        var rng = new System.Random(seed);
        var objects = new List<ManiaObject>();
        for (int lane = 0; lane < keys; lane++)
        {
            int t = rng.Next(0, 4) * 125;
            bool previousLn = false;
            for (int i = 0; i < perLane; i++)
            {
                bool ln = rng.Next(3) > 0;
                if (ln)
                {
                    int end = t + 125 * rng.Next(1, 8);
                    objects.Add(ManiaObject.Ln(lane, t, end));
                    t = end + (rng.Next(4) == 0 ? 0 : 125 * rng.Next(1, 4));
                }
                else
                {
                    if (previousLn && objects[^1].EndTime == t) t += 125;
                    objects.Add(ManiaObject.Tap(lane, t));
                    t += 125 * rng.Next(1, 4);
                }
                previousLn = ln;
            }
        }
        return tempoChange ? Chart(keys, objects, new(0, 500), new(2000, 250)) : Chart(keys, objects);
    }
}

public class R8PositiveGapTests
{
    [Fact]
    public void PoolRejectsExactContactInBothDirectionsAndKeepsPositiveGap()
    {
        var chart = R8Fixtures.Chart(2,
        [
            ManiaObject.Ln(0, 0, 1000), ManiaObject.Ln(0, 1500, 2000),
            ManiaObject.Tap(1, 1000), ManiaObject.Tap(1, 1200), ManiaObject.Tap(1, 1300)
        ]);
        var pool = new CandidatePool(chart, _ => [], requirePositiveReleaseGap: true);
        var shapes = pool.Candidates.Select(c => c.Shape).ToHashSet();
        Assert.DoesNotContain(new Shape(0, 1000, 1200), shapes);   // head at an LN release
        Assert.DoesNotContain(new Shape(0, 1300, 1500), shapes);   // release at an LN head
        Assert.Contains(new Shape(0, 1200, 1300), shapes);         // positive gaps on both sides
        Assert.Contains(pool.Rejected, r => r.Shape == new Shape(0, 1000, 1200));
        Assert.DoesNotContain(new Shape(0, 1000, null), shapes);   // tap at an LN release
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)]
    [InlineData(7)] [InlineData(8)] [InlineData(9)] [InlineData(10)] [InlineData(11)] [InlineData(12)]
    public void BeatGeometryAndMaterializedMsAgreeUnderEveryInsertionOrder(int seed)
    {
        var chart = R8Fixtures.Random(seed);
        var pool = new CandidatePool(chart, _ => [], requirePositiveReleaseGap: true);
        var original = new MsLaneState(chart.KeyCount, MaterializedAudit.Originals(chart));
        foreach (var c in pool.Candidates)
            Assert.True(original.CanPlace(OutputState.Probe(c)));
        foreach (var (shape, _, _) in pool.Rejected)
            Assert.False(original.CanPlace(new MsObject(shape.Lane, shape.Head, shape.Release, "p", false)));

        var rng = new Random(seed * 31);
        for (int round = 0; round < 4; round++)
        {
            var order = pool.Candidates.OrderBy(_ => rng.Next()).ToArray();
            var beats = new CompositionState(pool);
            var ms = new OutputState(chart, int.MaxValue);
            foreach (var c in order)
                Assert.Equal(beats.TryAdd(c), ms.TryAdd(c) == ApplyOutcome.Applied);
            Assert.Empty(MaterializedAudit.Introduced(chart.KeyCount, ms.Output));
            Assert.Equal(MaterializedAudit.Audit(chart.KeyCount, MaterializedAudit.Originals(chart)).Length, ms.OriginalContacts);
        }
    }

    [Fact]
    public void OriginalContactsAreReportedAndNeverRepaired()
    {
        var chart = R8Fixtures.Chart(2, [ManiaObject.Ln(0, 0, 500), ManiaObject.Ln(0, 500, 900), ManiaObject.Tap(1, 700)]);
        var pool = new CandidatePool(chart, _ => [], requirePositiveReleaseGap: true);
        Assert.Equal(1, pool.OriginalZeroGapContacts);
        var contact = Assert.Single(MaterializedAudit.Audit(2, MaterializedAudit.Originals(chart)));
        Assert.Equal(ContactKind.ZeroGapAfterLnRelease, contact.Kind);
        Assert.False(contact.Introduced);
        var state = new OutputState(chart, 10);
        Assert.Equal(1, state.OriginalContacts);
        Assert.Equal(3, state.Output.Count());
    }

    [Fact]
    public void LnRiceContactsOverlapAndSimultaneousReleasesAcrossLanes()
    {
        var lanes = new MsLaneState(3, [new(0, 100, 500, "p", true)]);
        Assert.Equal(ContactKind.ZeroGapAfterLnRelease, lanes.Conflicts(new(0, 500, null, "t", false)).Single().Kind);
        Assert.Equal(ContactKind.SameHead, lanes.Conflicts(new(0, 100, null, "t", false)).Single().Kind);
        Assert.Equal(ContactKind.Overlap, lanes.Conflicts(new(0, 300, 700, "l", false)).Single().Kind);
        Assert.Equal(ContactKind.ZeroGapAfterLnRelease, lanes.Conflicts(new(0, 20, 100, "l", false)).Single().Kind);
        Assert.Equal(ContactKind.InvalidInterval, lanes.Conflicts(new(1, 300, 300, "l", false)).Single().Kind);
        Assert.True(lanes.CanPlace(new(0, 501, null, "t", false)));          // 1 ms: legal, not a style claim
        Assert.True(lanes.CanPlace(new(1, 100, 500, "x", false)));          // same release, other lane
        lanes.Insert(new(1, 100, 500, "x", false));
        Assert.True(lanes.CanPlace(new(2, 200, 500, "y", false)));
    }
}

public class R8BlockerTests
{
    [Fact]
    public void BlockersNameObjectsAndTheHoldCounterfactualExplainsOnlyHoldBlocks()
    {
        var chart = R8Fixtures.Chart(2, [ManiaObject.Ln(0, 0, 2000), ManiaObject.Tap(1, 1000), ManiaObject.Tap(0, 3000)]);
        var state = new MsLaneState(2, MaterializedAudit.Originals(chart));
        var hold = Blockers.Explain(state, new(0, 500, 800, "c", false));
        Assert.Equal([BlockerCause.BlockedByOriginalHold], hold.Causes.ToArray());
        Assert.Equal([R8Fixtures.Id(chart, 0, 0)], hold.BlockingIds.ToArray());
        Assert.True(hold.ExplainedByRemovingOriginalHolds);

        var mixed = Blockers.Explain(state, new(0, 1500, 3200, "c", false));
        Assert.True(mixed.Mixed);
        Assert.Contains(BlockerCause.BlockedByOriginalHead, mixed.Causes);
        Assert.False(mixed.ExplainedByRemovingOriginalHolds);

        Assert.Equal([BlockerCause.ZeroGapRejected], Blockers.Explain(state, new(0, 2000, 2500, "c", false)).Causes.ToArray());
        state.Insert(new(1, 1200, 1400, "a0", false));
        Assert.Equal([BlockerCause.BlockedBySyntheticPlacement], Blockers.Explain(state, new(1, 1300, null, "c", false)).Causes.ToArray());
        Assert.Equal([BlockerCause.InvalidMaterializedInterval], Blockers.Explain(state, new(1, 1300, 1300, "c", false)).Causes.ToArray());
        Assert.Equal([BlockerCause.BlockedBySpacing], Blockers.Explain(state, new(1, 1500, null, "c", false), stylisticMarginMs: 150).Causes.ToArray());
        Assert.True(Blockers.Explain(state, new(1, 1500, null, "c", false)).Legal);
    }
}

public class R8RetriggerTests
{
    private static ManiaChart Chart() => R8Fixtures.Chart(2,
    [
        ManiaObject.Ln(0, 0, 1000), ManiaObject.Ln(0, 1250, 2000), ManiaObject.Tap(0, 2500),
        ManiaObject.Ln(0, 3000, 3500), ManiaObject.Tap(0, 4500),
        ManiaObject.Ln(1, 0, 500), ManiaObject.Ln(1, 500, 900)
    ]);

    [Fact]
    public void GapsAreTypedPerWitnessWithoutOneBeatCutOrZeroGaps()
    {
        var chart = Chart();
        var vocabulary = new RetriggerVocabulary(chart, new BeatTimeline(chart.TimingPoints));
        Assert.Equal(3, vocabulary.Witnesses.Length);
        var rows = vocabulary.Query(0, 5000, 10m, Availability.Retrospective);
        Assert.All(rows, r => Assert.Equal(RetriggerScope.SameLane, r.Scope));
        Assert.Contains(rows, r => r.Type == TransitionType.LnReleaseToLnHead && r.GapBeats == 0.5m && r.Count == 1);
        Assert.Contains(rows, r => r.Type == TransitionType.LnReleaseToTap && r.GapBeats == 1m);
        Assert.Contains(rows, r => r.Type == TransitionType.LnReleaseToTap && r.GapBeats == 2m);
        Assert.All(vocabulary.Query(1, 5000, 10m, Availability.Retrospective), r => Assert.Equal(RetriggerScope.CrossLane, r.Scope));
        var causal = vocabulary.Query(0, 1250, 2.5m, Availability.Causal);
        Assert.Equal(0.5m, Assert.Single(causal).GapBeats);
        Assert.Empty(vocabulary.Query(0, 1250, 2.5m, Availability.Causal, excludedIds: new HashSet<string> { R8Fixtures.Id(chart, 0, 0) }));
    }
}

public class R8ArticulationTests
{
    // Parent [0, 4000] in lane 0; original heads at 1000/2000/3000 in lane 1; LN->LN gaps of
    // 0.5 and 0.2 beats observed in lane 2.
    internal static ManiaChart Chart() => R8Fixtures.Chart(3,
    [
        ManiaObject.Ln(0, 0, 4000), ManiaObject.Tap(1, 1000), ManiaObject.Tap(1, 2000), ManiaObject.Tap(1, 3000),
        ManiaObject.Ln(2, 5000, 5750), ManiaObject.Ln(2, 6000, 6500), ManiaObject.Ln(2, 7000, 7400), ManiaObject.Ln(2, 7500, 8000)
    ]);

    internal static (ManiaChart Chart, MsObject Parent, ImmutableArray<ArticulationCut> Cuts, IReadOnlySet<int> Observed) Setup()
    {
        var chart = Chart();
        var vocabulary = new RetriggerVocabulary(chart, new BeatTimeline(chart.TimingPoints));
        var cuts = Articulation.EnumerateCuts(chart, vocabulary, new());
        var parent = R8Fixtures.Ms(chart, 0, 0);
        return (chart, parent, cuts.Where(c => c.ParentId == parent.Id).ToImmutableArray(), Articulation.ObservedDurations(chart));
    }

    [Fact]
    public void CutsUseOriginalHeadsTypedGapsAndNoLegacyGate()
    {
        var (_, _, cuts, _) = Setup();
        Assert.Equal(9, cuts.Length);   // 3 original heads x 3 observed LN->LN gaps (0.5, 1 and 0.2 beats)
        Assert.All(cuts, c => Assert.Contains(c.HeadMs, new[] { 1000, 2000, 3000 }));
        Assert.Contains(cuts, c => c.HeadMs == 1000 && c.ReleaseMs == 750);
        Assert.Contains(cuts, c => c.HeadMs == 1000 && c.ReleaseMs == 900);
        Assert.All(cuts, c => Assert.True(c.HasLnToLnGap && !c.HasSameLaneGap));
        Assert.All(cuts, c => Assert.Equal(2, c.NonHeldColumns));   // legacy NonHeld<=1 gate would have refused
        Assert.All(cuts, c => Assert.False(c.LegacyWindowSupported)); // legacy +-4 beats/support 2 would have refused
    }

    [Fact]
    public void SingleAndMultipleOpeningsKeepOriginalEvidenceAndCountInteractions()
    {
        var (chart, parent, cuts, observed) = Setup();
        var one = Articulation.Plan(parent, cuts, new(1), observed)!;
        Assert.Equal((1000, 500), one.Cuts.Single().Key);   // equal support: earliest (H, R)
        var three = Articulation.Plan(parent, cuts, new(3), observed)!;
        Assert.True(three.IsWellFormed());
        Assert.Null(Articulation.Plan(parent, cuts, new(4), observed));
        Assert.Equal(4, three.Segments.Length);

        var state = new OutputState(chart, 3);
        Assert.Equal(ApplyOutcome.Applied, state.TryApply(three));
        Assert.Contains(state.Originals, o => o.Equals(parent));
        Assert.DoesNotContain(state.Output, o => o.Equals(parent));
        Assert.Equal(chart.OriginalObjects.Count - 1 + 4, state.Output.Count());
        var m = InteractionMetrics.Of(state, new BeatTimeline(chart.TimingPoints));
        Assert.Equal((3, 3, 3, 6, 3, 1, 3, 0), (m.NetObjects, m.AddedHeads, m.AddedReleases, m.AddedInteractions,
            m.AddedRetriggers, m.ArticulatedParents, m.ArticulationCount, m.IntroducedContacts));
        Assert.Equal(-three.Cuts.Sum(c => c.HeadMs - c.ReleaseMs), m.HeldMsDelta);
        Assert.Equal(5, chart.OriginalObjects.Count(o => o.EndTime.HasValue));   // originals untouched
    }

    [Fact]
    public void RoundingCollapseIsNeverACutAndBpmChangesKeepBeatGaps()
    {
        // A 1 ms gap at beatLength 1000 is 0.001 beat; at beatLength 10 it materializes as 0.01 ms -> R == H.
        var collapse = R8Fixtures.Chart(3,
        [
            ManiaObject.Ln(2, 1000, 2000), ManiaObject.Ln(2, 2001, 3000),
            ManiaObject.Ln(0, 10000, 10100), ManiaObject.Tap(1, 10050)
        ], new(0, 1000), new(10000, 10));
        var v = new RetriggerVocabulary(collapse, new BeatTimeline(collapse.TimingPoints));
        Assert.Single(v.Witnesses);
        Assert.Empty(Articulation.EnumerateCuts(collapse, v, new()));

        var tempo = R8Fixtures.Chart(3,
        [
            ManiaObject.Ln(2, 0, 500), ManiaObject.Ln(2, 750, 1000),       // 0.5 beat at 500 ms/beat
            ManiaObject.Ln(0, 4000, 5000), ManiaObject.Tap(1, 4500)
        ], new(0, 500), new(4000, 250));
        var t = new RetriggerVocabulary(tempo, new BeatTimeline(tempo.TimingPoints));
        var cut = Assert.Single(Articulation.EnumerateCuts(tempo, t, new()));
        Assert.Equal((4500, 4375), cut.Key);                               // 0.5 beat = 125 ms after the change
    }

    private static ArticulationCut Fake(string parent, int r, int h, int support) => new(parent, r, h, [],
        [new(1m, TransitionType.LnReleaseToLnHead, RetriggerScope.SameLane, Availability.Retrospective,
            Enumerable.Range(0, support).Select(i => new RetriggerWitness(0, $"{r}:{h}:{i}", "n", 0, 1, 1, 1, TransitionType.LnReleaseToLnHead)).ToImmutableArray())],
        1, 4, false);

    [Fact]
    public void BestChainCanExcludeTheBestSingleCut()
    {
        var parent = new MsObject(0, 0, 10000, "P", true);
        ArticulationCut[] cuts = [Fake("P", 600, 2600, 5), Fake("P", 900, 1000, 3), Fake("P", 1900, 2000, 3)];
        var empty = new HashSet<int>();
        Assert.Equal((2600, 600), Articulation.Plan(parent, cuts, new(1), empty)!.Cuts.Single().Key);
        var two = Articulation.Plan(parent, cuts, new(2), empty)!;
        Assert.Equal([(1000, 900), (2000, 1900)], two.Cuts.Select(c => c.Key).ToArray());
    }

    [Theory]
    [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)]
    [InlineData(6)] [InlineData(7)] [InlineData(8)] [InlineData(9)] [InlineData(10)]
    public void DynamicProgrammingMatchesTheExhaustiveOracle(int seed)
    {
        var rng = new Random(seed);
        var parent = new MsObject(0, 0, 10000, "P", true);
        for (int round = 0; round < 25; round++)
        {
            var cuts = Enumerable.Range(0, rng.Next(2, 13)).Select(_ =>
            {
                int h = rng.Next(2, 99) * 100;
                return Fake("P", h - rng.Next(1, 6) * 50, h, rng.Next(1, 6));
            }).DistinctBy(c => c.Key).ToArray();
            var observed = Enumerable.Range(1, 40).Select(i => i * 250).Where(_ => rng.Next(2) == 0).ToHashSet();
            foreach (bool requireObserved in new[] { false, true })
                for (int m = 1; m <= 4; m++)
                {
                    var options = new PlanOptions(m, requireObserved);
                    var dp = Articulation.Plan(parent, cuts, options, observed);
                    var oracle = Articulation.PlanExhaustive(parent, cuts, options, observed);
                    Assert.Equal(oracle?.Cuts.Select(c => c.Key).ToArray(), dp?.Cuts.Select(c => c.Key).ToArray());
                }
        }
    }
}

public class R8ParentCompositionTests
{
    [Fact]
    public void ConflictsRollbackBudgetAndSameParentPlans()
    {
        var (chart, parent, cuts, observed) = R8ArticulationTests.Setup();
        var one = ParentArticulationPlan.Build(parent, [cuts.Single(c => c.Key == (1000, 750))], observed); // [0,750] + [1000,4000]
        var two = Articulation.Plan(parent, cuts, new(2), observed)!;

        var state = new OutputState(chart, 10);
        Assert.Equal(ApplyOutcome.GeometryConflict, state.TryAdd(R8Fixtures.Add(chart, 0, 800)));   // inside the hold
        Assert.Equal(ApplyOutcome.Applied, state.TryApply(one));
        Assert.Equal(ApplyOutcome.ParentAlreadyArticulated, state.TryApply(two));
        Assert.Equal(ApplyOutcome.GeometryConflict, state.TryAdd(R8Fixtures.Add(chart, 0, 750)));   // tap at the new release
        Assert.Equal(ApplyOutcome.GeometryConflict, state.TryAdd(R8Fixtures.Add(chart, 0, 1000)));  // tap at the new head
        Assert.Equal(ApplyOutcome.GeometryConflict, state.TryAdd(R8Fixtures.Add(chart, 0, 800, 1000))); // zero gap into it
        Assert.Equal(ApplyOutcome.Applied, state.TryAdd(R8Fixtures.Add(chart, 0, 800, 900)));        // inside the opened gap
        Assert.Empty(MaterializedAudit.Introduced(3, state.Output));

        var rolled = new OutputState(chart, 10);
        var before = rolled.Fingerprint;
        Assert.False(rolled.TryBatch([one, R8Fixtures.Add(chart, 0, 750)]));
        Assert.Equal(before, rolled.Fingerprint);
        Assert.Equal(0, rolled.Used);
        Assert.Empty(rolled.Plans);
        Assert.Equal(ApplyOutcome.Applied, rolled.TryApply(one));

        var small = new OutputState(chart, 1);
        Assert.Equal(ApplyOutcome.InsufficientBudget, small.TryApply(two));
        Assert.Equal(0, small.Used);
        Assert.Equal(chart.OriginalObjects.Count, small.Output.Count());
    }

    [Fact]
    public void MalformedPlansIncompatibleCutsAndCollapsedSegmentsAreRejected()
    {
        var (chart, parent, cuts, observed) = R8ArticulationTests.Setup();
        var c750 = cuts.Single(c => c.Key == (1000, 750));
        var c900 = cuts.Single(c => c.Key == (1000, 900));
        var incompatible = ParentArticulationPlan.Build(parent, [c750, c900], observed);
        Assert.False(incompatible.IsWellFormed());
        Assert.Equal(ApplyOutcome.MalformedPlan, new OutputState(chart, 10).TryApply(incompatible));
        var collapsed = ParentArticulationPlan.Build(parent, [c750 with { ReleaseMs = 1000 }], observed);
        Assert.Equal(ApplyOutcome.MalformedPlan, new OutputState(chart, 10).TryApply(collapsed));
        var foreign = ParentArticulationPlan.Build(parent with { End = 4100 }, [c750], observed);
        Assert.Equal(ApplyOutcome.ParentNotOriginal, new OutputState(chart, 10).TryApply(foreign));
    }

    [Fact]
    public void ComposerUsesWholeValidatedPlansUnderSharedBudgetDeterministically()
    {
        var (chart, parent, cuts, observed) = R8ArticulationTests.Setup();
        var pool = new CandidatePool(chart, _ => [], requirePositiveReleaseGap: true);
        // Budget 2 of 8 originals at 25 %: the largest fitting validated plan has 2 cuts.
        var profile = new R8Profile("open", 25m, R8Fidelity.GeometryOnly, Articulation: true, Order: UnitOrder.PlansFirst);
        var run = R8Composition.Run(pool, cuts, profile);
        var applied = Assert.Single(run.PlanTrace);
        Assert.Equal((parent.Id, 2, ApplyOutcome.Applied), applied);
        Assert.Equal(2, run.Metrics.NetObjects);
        Assert.Equal(run.OutputFingerprint, R8Composition.Run(pool, cuts, profile).OutputFingerprint);
        Assert.Equal(0, run.Metrics.IntroducedContacts);
        var expected = Articulation.Plan(parent, cuts, new(2), observed)!;
        Assert.Equal(-expected.Cuts.Sum(c => c.HeadMs - c.ReleaseMs), run.Metrics.HeldMsDelta);
        var strict = R8Composition.Run(pool, cuts, profile with { Fidelity = R8Fidelity.StrictUnique });
        Assert.Empty(strict.PlanTrace);   // cross-lane gaps only: the strict opening contract abstains
    }
}

public class R8HeadGroupTests
{
    internal static ManiaChart Chart() => R8Fixtures.Chart(4,
    [
        ManiaObject.Ln(0, 0, 500), ManiaObject.Ln(1, 0, 500),          // donor: {0} + lane 1, 1 beat
        ManiaObject.Ln(0, 2000, 2500),                                   // target
        ManiaObject.Ln(0, 4000, 4500), ManiaObject.Ln(2, 4000, 5000),    // alternative: {0} + lane 2, 2 beats
        ManiaObject.Ln(0, 6000, 6500),                                   // repeat without completion
        ManiaObject.Ln(1, 8000, 8500)                                    // translated target
    ]);

    [Fact]
    public void ExactCompletionsExposeAlternativesNoneAndCausalScope()
    {
        var index = new HeadGroupIndex(Chart());
        var retro = index.Query(2000, LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal);
        Assert.Equal([(1, 2500), (2, 3000)], retro.Select(p => (p.Lane, p.ReleaseMs)).ToArray());
        Assert.All(retro, p => Assert.Equal(MembershipState.CandidateObservedAmongAlternatives, p.Evidence.Membership));
        Assert.All(retro, p => Assert.Equal(1, p.Evidence.NoAdditionObservations));
        Assert.True(retro[0].ReleaseEqualsMemberRelease);
        var causal = Assert.Single(index.Query(2000, LaneRepresentation.Exact, R8Scope.Causal));
        Assert.Equal((1, MembershipState.CandidateObservedUnique, 0), (causal.Lane, causal.Evidence.Membership, causal.Evidence.NoAdditionObservations));
        Assert.Equal([0], index.Query(8000, LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal).Select(p => p.Lane).ToArray());
        Assert.Equal([0, 2, 3], index.Query(8000, LaneRepresentation.Translated, R8Scope.RetrospectiveChartLocal).Select(p => p.Lane).ToArray());
    }

    [Fact]
    public void PoolAcceptsHeadGroupLnAndStrictComparatorDropsSupportedAlternatives()
    {
        var chart = Chart();
        var index = new HeadGroupIndex(chart);
        var pool = new CandidatePool(chart, fp => index.Candidates(fp, LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal), requirePositiveReleaseGap: true);
        var cited = pool.Candidates.Where(c => c.Citations.Any(x => x.Family == Relation.LnHeadGroup)).ToArray();
        Assert.Contains(cited, c => c.Shape == new Shape(1, 2000, 2500));
        Assert.DoesNotContain(cited, c => c.Shape.Head == 2000 && R8Composition.Admits(c, R8Fidelity.StrictUnique));
        Assert.Contains(cited, c => c.Shape == new Shape(0, 8000, 8500) && R8Composition.Admits(c, R8Fidelity.StrictUnique));
        Assert.Contains(cited, c => R8Composition.Admits(c, R8Fidelity.Membership) && c.Shape == new Shape(1, 2000, 2500));
    }

    [Fact]
    public void HoldoutReconstructionCountsComparableAndMembers()
    {
        var index = new HeadGroupIndex(Chart());
        var exact = index.Reconstruct(LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal);
        Assert.Equal((4, 2, 0, 2), (exact.Holdouts, exact.Comparable, exact.Members, exact.NoObservedRelation));
    }
}

public class R8InteriorTests
{
    internal static ManiaChart Chart() => R8Fixtures.Chart(4,
    [
        ManiaObject.Ln(0, 0, 1000), ManiaObject.Ln(1, 250, 750), ManiaObject.Tap(3, 250), ManiaObject.Tap(2, 500),
        ManiaObject.Ln(0, 2000, 3000), ManiaObject.Tap(3, 2250),
        ManiaObject.Ln(0, 4000, 5000), ManiaObject.Ln(1, 4250, 5000), ManiaObject.Tap(3, 4250),
        ManiaObject.Ln(0, 6000, 7000), ManiaObject.Ln(1, 6250, 7500), ManiaObject.Tap(3, 6250),
        ManiaObject.Ln(2, 7000, 8000), ManiaObject.Tap(3, 7250)
    ]);

    [Fact]
    public void ThreeFamiliesAreClassifiedAndShortParentsAreNotCapped()
    {
        var index = new InteriorRelationIndex(Chart());
        var lane0 = index.Occurrences.Where(o => o.Parent.Lane == 0).ToArray();
        Assert.Equal([InteriorClass.Contained, InteriorClass.EqualEnd, InteriorClass.Crossing], lane0.Select(o => o.Class).ToArray());
        var target = index.Propose(InteriorRepresentation.RetrospectiveExactJoint).Where(p => p.Parent.Start == 2000).ToArray();
        Assert.Equal([2750, 3000, 3500], target.Select(p => p.ReleaseMs).Order().ToArray());
        Assert.Equal([InteriorClass.Contained, InteriorClass.EqualEnd, InteriorClass.Crossing],
            target.OrderBy(p => p.ReleaseMs).Select(p => p.Class!.Value).ToArray());
        Assert.All(target, p => Assert.Equal(MembershipState.CandidateObservedAmongAlternatives, p.Evidence.Membership));
        Assert.Throws<ArgumentException>(() => index.Propose(InteriorRepresentation.RetrospectiveTemporalOnly));
    }

    [Fact]
    public void CausalScopeRequiresCompletedDonorsAndDropsParentDuration()
    {
        var index = new InteriorRelationIndex(Chart());
        var causal = index.Propose(InteriorRepresentation.CausalCompleted);
        var p2 = Assert.Single(causal, p => p.Parent.Start == 2000);
        Assert.Equal((2750, MembershipState.CandidateObservedUnique), (p2.ReleaseMs, p2.Evidence.Membership));
        Assert.Null(p2.Class);
        // Control F: the crossing witness [6250, 7500] is still held at 7250, so it cannot support that anchor causally.
        Assert.DoesNotContain(causal, p => p.AnchorMs == 7250 && p.Evidence.JointWitnessIds.Contains(R8Fixtures.Id(Chart(), 1, 6250)));
        Assert.Contains(index.Propose(InteriorRepresentation.RetrospectiveNoAnchorKind),
            p => p.AnchorMs == 7250 && p.Evidence.JointWitnessIds.Contains(R8Fixtures.Id(Chart(), 1, 6250)));
    }

    [Fact]
    public void ReleaseChordAndNextObjectAreRemovedWithTheHiddenWitness()
    {
        var chart = Chart();
        var index = new InteriorRelationIndex(chart);
        var w1 = R8Fixtures.Ms(chart, 1, 250);
        var hidden = index.DependentIdentities(w1);
        Assert.Contains(R8Fixtures.Id(chart, 1, 4250), hidden);          // next object in the witness lane
        var w3 = R8Fixtures.Ms(chart, 1, 4250);
        Assert.Contains(R8Fixtures.Id(chart, 0, 4000), index.DependentIdentities(w3)); // parent releasing at W3.end
        var summary = index.Reconstruct(InteriorRepresentation.RetrospectiveExactJoint);
        Assert.Equal(summary.Holdouts, summary.Comparable + summary.NoObservedRelation + summary.Unresolvable);
    }

    [Fact]
    public void StrictComparatorDropsAlternativesThatMembershipKeepsAndTheLedgerReconciles()
    {
        var chart = Chart();
        var index = new InteriorRelationIndex(chart);
        var pool = new CandidatePool(chart, fp => index.Candidates(fp, InteriorRepresentation.RetrospectiveExactJoint), requirePositiveReleaseGap: true);
        var strict = R8Composition.Run(pool, [], new("strict", 100m, R8Fidelity.StrictUnique));
        var member = R8Composition.Run(pool, [], new("member", 100m, R8Fidelity.Membership));
        Assert.DoesNotContain(strict.Applied, s => s.Release.HasValue);
        Assert.Contains(member.Applied, s => s == new Shape(1, 2250, 2750) || s == new Shape(1, 2250, 3000) || s == new Shape(1, 2250, 3500));

        var rows = LnFlow.Ledger(pool, member);
        var ln = LnFlow.Summarize("ln", rows.Where(r => r.Shape.Release.HasValue));
        Assert.Equal(ln.Offered, ln.LegalOriginal + ln.GeometryInvalid);
        Assert.Equal(ln.LegalOriginal, ln.AdmittedByFidelity + ln.RejectedBySupport);
        Assert.True(ln.Applied + ln.BlockedByComposition <= ln.Selected && ln.Selected <= ln.AdmittedByFidelity);
        Assert.True(ln.JointButGeometryInvalid >= 1);
        Assert.True(ln.CompetitionAmongJoint >= 3);
        var strictLn = LnFlow.Summarize("ln", LnFlow.Ledger(pool, strict).Where(r => r.Shape.Release.HasValue));
        Assert.Equal(0, strictLn.Applied);
        Assert.True(strictLn.JointButRejectedBySupport >= 3);
    }
}

public class R8SaturationTests
{
    [Fact]
    public void TapSpaceCanExistWithoutRoomForObservedLnDurations()
    {
        var objects = new List<ManiaObject> { ManiaObject.Ln(0, 20000, 22000) };
        for (int t = 0; t < 30000; t += 100)
        {
            int lane = (t / 100) % 4;
            if (lane == 0 && t >= 19900 && t <= 22100) continue;
            objects.Add(ManiaObject.Tap(lane, t));
        }
        var p = Saturation.Profile(R8Fixtures.Chart(4, objects));
        Assert.True(p.TapSlots > 10 * p.LnSlotsShortestDuration);
        Assert.True(p.LnObjectRatio < 0.01m);

        var wall = Saturation.Profile(R8Fixtures.Chart(4, Enumerable.Range(0, 4).Select(l => ManiaObject.Ln(l, 0, 4000))));
        Assert.Equal(1m, wall.FullWallFraction);
        Assert.Equal(0, wall.TapSlots);
        Assert.Equal(0, wall.InteriorHeadCuts);
        Assert.Equal(1m, wall.LnObjectRatio);
    }
}

public class R8OptimizationEquivalenceTests
{
    private static string Rows(ImmutableArray<RetriggerGapEvidence> rows) => string.Join("|", rows.Select(r =>
        $"{r.GapBeats}/{r.Type}/{r.Scope}:{string.Join(",", r.WitnessIds)}"));

    [Theory]
    [InlineData(21)] [InlineData(22)] [InlineData(23)] [InlineData(24)]
    public void CachedExclusionEqualsFullRegroupAndCausalPrefixEqualsFilter(int seed)
    {
        var chart = R8Fixtures.Random(seed, keys: 5, perLane: 25);
        var timeline = new BeatTimeline(chart.TimingPoints);
        var v = new RetriggerVocabulary(chart, timeline);
        var ids = MaterializedAudit.Originals(chart).Select(o => o.Id).ToArray();
        var rng = new Random(seed);
        for (int k = 0; k < 40; k++)
        {
            int lane = rng.Next(chart.KeyCount);
            var excluded = new HashSet<string> { ids[rng.Next(ids.Length)], ids[rng.Next(ids.Length)] };
            int at = rng.Next(0, 20000);
            var beat = timeline.ToBeatDecimal(at);
            Assert.Equal(Rows(v.Query(lane, at, beat, Availability.Retrospective, 1_000_000m, excluded)),
                Rows(v.Query(lane, at, beat, Availability.Retrospective, null, excluded)));
            Assert.Equal(Rows(v.Query(lane, at, beat, Availability.Causal, 1_000_000m, excluded)),
                Rows(v.Query(lane, at, beat, Availability.Causal, null, excluded)));
        }
    }

    [Theory]
    [InlineData(31)] [InlineData(32)] [InlineData(33)]
    public void SharedPlanCacheGivesTheSameOutputsAsFreshPlanning(int seed)
    {
        var chart = R8Fixtures.Random(seed, keys: 4, perLane: 30);
        var v = new RetriggerVocabulary(chart, new BeatTimeline(chart.TimingPoints));
        var cuts = Articulation.EnumerateCuts(chart, v, new());
        var pool = new CandidatePool(chart, _ => [], requirePositiveReleaseGap: true);
        var cache = new R8Composition.PlanCache(chart, cuts);
        foreach (var density in new[] { 3m, 10m, 1m })
            foreach (var fidelity in Enum.GetValues<R8Fidelity>())
                foreach (var order in Enum.GetValues<UnitOrder>())
                {
                    var profile = new R8Profile("p", density, fidelity, Articulation: true, Order: order);
                    var shared = R8Composition.Run(pool, cuts, profile, cache);
                    var fresh = R8Composition.Run(pool, cuts, profile);
                    Assert.Equal(fresh.OutputFingerprint, shared.OutputFingerprint);
                    Assert.Equal(fresh.PlanTrace.ToArray(), shared.PlanTrace.ToArray());
                    Assert.Equal(0, shared.Metrics.IntroducedContacts);
                }
    }
}

public class R8IntegrationRegressions
{
    [Fact]
    public void CausalHeadGroupDoesNotUseTheTargetsFutureRelease()
    {
        static ManiaChart Chart(int targetEnd) => R8Fixtures.Chart(4,
            [ManiaObject.Ln(0, 0, 500), ManiaObject.Ln(1, 0, 700), ManiaObject.Ln(0, 2000, targetEnd)]);
        var original = new HeadGroupIndex(Chart(2500));
        var changed = new HeadGroupIndex(Chart(2800));

        var expected = Assert.Single(original.Query(2000, LaneRepresentation.Exact, R8Scope.Causal));
        var actual = Assert.Single(changed.Query(2000, LaneRepresentation.Exact, R8Scope.Causal));
        Assert.Equal(expected.Shape, actual.Shape);
        Assert.Equal(expected.Evidence.QueryIdentity, actual.Evidence.QueryIdentity);
        Assert.Null(actual.ReleaseEqualsMemberRelease);
        Assert.Empty(changed.Query(2000, LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal));
    }

    [Fact]
    public void PlanCannotReplaceTheParentWithUnrelatedSegments()
    {
        var (chart, parent, cuts, observed) = R8ArticulationTests.Setup();
        var plan = ParentArticulationPlan.Build(parent, [cuts.Single(c => c.Key == (1000, 750))], observed);
        var state = new OutputState(chart, 10);
        var before = state.Fingerprint;

        var invalid = plan with { Segments = [new(100, 400, true), new(1500, 3000, true)] };
        Assert.Equal(ApplyOutcome.MalformedPlan, state.TryApply(invalid));
        Assert.Equal(before, state.Fingerprint);
        Assert.Equal(0, state.Used);
    }

    [Fact]
    public void ForeignCandidateAndUnknownBatchCannotMutateOutput()
    {
        var (chart, parent, cuts, observed) = R8ArticulationTests.Setup();
        var other = R8Fixtures.Chart(3, [ManiaObject.Tap(2, 42)]);
        var plan = ParentArticulationPlan.Build(parent, [cuts.Single(c => c.Key == (1000, 750))], observed);
        var state = new OutputState(chart, 10);
        var before = state.Fingerprint;

        Assert.Equal(ApplyOutcome.ForeignCandidate, state.TryAdd(R8Fixtures.Add(other, 2, 42)));
        Assert.Throws<ArgumentException>(() => state.TryBatch([plan, new object()]));
        Assert.Equal(before, state.Fingerprint);
        Assert.Equal(0, state.Used);
    }

    [Fact]
    public void StrictOpeningRequiresSameLaneAndLnToLnFromTheSameWitnessClass()
    {
        var (_, parent, cuts, observed) = R8ArticulationTests.Setup();
        var cut = cuts.Single(c => c.Key == (1000, 750));
        var lnToLn = cut.Gaps.First(g => g.Type == TransitionType.LnReleaseToLnHead)
            with { Scope = RetriggerScope.CrossLane };
        var lnToTap = lnToLn with { Scope = RetriggerScope.SameLane, Type = TransitionType.LnReleaseToTap };
        var plan = ParentArticulationPlan.Build(parent, [cut with { Gaps = [lnToLn, lnToTap] }], observed);

        Assert.True(R8Composition.Admits(plan, R8Fidelity.Membership));
        Assert.False(R8Composition.Admits(plan, R8Fidelity.StrictUnique));
    }
}
