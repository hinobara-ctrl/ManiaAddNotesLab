using ManiaAddNotesLab.Core;
using ManiaAddNotesLab.R7;

namespace ManiaAddNotesLab.Tests;

public class CompositionTests
{
    private static ManiaChart Clock() => new()
    {
        KeyCount = 4,
        Lines = [],
        TimingPoints = [new(0, 500), new(250, 250)],
        OriginalObjects =
        [
            ManiaObject.Tap(3, 0, sequence: 0),
            ManiaObject.Tap(3, 100, sequence: 1),
            ManiaObject.Tap(3, 200, sequence: 2),
            ManiaObject.Tap(3, 300, sequence: 3),
            ManiaObject.Tap(3, 400, sequence: 4),
            ManiaObject.Tap(3, 500, sequence: 5),
            ManiaObject.Ln(2, 50, 525, sequence: 6)
        ]
    };

    private static QueryCandidate Ln(string key, int head, int release, string witness) =>
        new(new(0, head, release), new("fixture-lnl", key, Relation.LnLn, Support.ContextualJoint,
            $"anchor:{head}", "parent:fixture", [witness]));

    private static CandidatePool Pool(ManiaChart chart) => new(chart,
        fingerprint => [Ln(fingerprint, 100, 400, "source:0"), Ln(fingerprint, 200, 500, "source:1")]);

    private static Candidate At(CandidatePool pool, int lane, int head, int? release = null) =>
        pool.Candidates.Single(c => c.Shape == new Shape(lane, head, release));

    [Fact]
    public void DuplicateTapAndOverlappingHoldsRejectTheSecond()
    {
        var pool = Pool(Clock());
        var tap = At(pool, 0, 0);
        var left = At(pool, 0, 100, 400);
        var right = At(pool, 0, 200, 500);
        var single = new CompositionState(pool);
        Assert.True(single.TryAdd(tap));
        Assert.False(single.TryAdd(tap));
        Assert.True(single.TryAdd(left));
        Assert.False(single.TryAdd(right));

        var reverse = new CompositionState(pool);
        Assert.True(reverse.TryAdd(right));
        Assert.False(reverse.TryAdd(left));
        Assert.Equal(new Shape(0, 200, 500), Assert.Single(reverse.Applied).Shape);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(200)]
    [InlineData(400)]
    public void TapConflictsWithHoldIncludingReleaseInBothOrders(int instant)
    {
        var pool = Pool(Clock());
        var ln = At(pool, 0, 100, 400);
        var tap = At(pool, 0, instant);
        var startHold = new CompositionState(pool);
        var startTap = new CompositionState(pool);
        Assert.True(startHold.TryAdd(ln));
        Assert.False(startHold.TryAdd(tap));
        Assert.True(startTap.TryAdd(tap));
        Assert.False(startTap.TryAdd(ln));
    }

    [Fact]
    public void ExactTouchingRearticulationCommitsAndKeepsDurableCoordinates()
    {
        var chart = Clock();
        var pool = Pool(chart);
        var state = new CompositionState(pool);
        Assert.True(state.TryBatch([At(pool, 0, 100, 200), At(pool, 0, 200, 300)]));
        Assert.Equal(2, state.Applied.Length);
        Assert.Empty(chart.AddedObjects);
        Assert.Empty(chart.ArticulationReplacements);
        Assert.Equal(pool.Fingerprint, MapperEvidenceProfileBuilder.ComputeFingerprint(chart));
        Assert.Equal(0.3m, At(pool, 0, 200, 300).DurationBeats);
    }

    [Fact]
    public void FailedBatchLeavesGeometryAndLineageAtPreviousCommit()
    {
        var pool = Pool(Clock());
        var state = new CompositionState(pool);
        var preserved = At(pool, 1, 0);
        Assert.True(state.TryAdd(preserved));
        var fingerprint = state.MaterializedFingerprint;
        Assert.False(state.TryBatch([At(pool, 0, 100, 400), At(pool, 0, 200, 500)]));
        Assert.Equal(fingerprint, state.MaterializedFingerprint);
        Assert.Same(preserved, Assert.Single(state.Applied));
        Assert.True(state.TryAdd(At(pool, 0, 200, 500)));
    }

    [Fact]
    public void SeparatelySupportedPlacementsDoNotClaimCompoundEvidence()
    {
        var chart = Clock();
        var pool = new CandidatePool(chart, fingerprint =>
            [Ln(fingerprint, 100, 200, "source:0"), Ln(fingerprint, 200, 300, "source:1")]);
        var profile = new Profile("supported", 100m, Aggressiveness.WiderGapFirst, Fidelity.RequireJoint);
        var result = Composition.Run(pool, profile);
        Assert.Equal(2, result.Added.Length);
        Assert.Equal(5, result.Deficit);
        Assert.All(result.Added, c => Assert.True(c.HasContextualJoint));
        Assert.Equal("notEvaluated", result.CompositionWitnessStatus);
        Assert.Equal(result.Added.Select(c => c.Shape), Composition.Run(pool, profile).Added.Select(c => c.Shape));
        Assert.Equal(result.TrajectoryFingerprint, Composition.Run(pool, profile).TrajectoryFingerprint);
    }

    [Fact]
    public void DensityZeroKeepsOriginalAndHigherRequestCanSaturate()
    {
        var chart = new ManiaChart
        {
            KeyCount = 1, Lines = [], TimingPoints = [new(0, 500)],
            OriginalObjects = [ManiaObject.Tap(0, 0), ManiaObject.Tap(0, 500, sequence: 1)]
        };
        var pool = new CandidatePool(chart, _ => []);
        var profile = new Profile("zero", 0m, Aggressiveness.NarrowerGapFirst, Fidelity.GeometryOnly);
        var zero = Composition.Run(pool, profile);
        Assert.Empty(zero.Added);
        Assert.Equal(0, zero.Deficit);
        var saturation = Composition.Run(pool, profile with { DensityPercent = 100m });
        Assert.Empty(saturation.Added);
        Assert.Equal(2, saturation.Deficit);
    }

    [Fact]
    public void SmallExactCapacityExposesDifferentGreedyCompositionOrders()
    {
        var pool = Pool(Clock());
        var longHold = At(pool, 0, 100, 400);
        var left = At(pool, 0, 100, 200);
        var right = At(pool, 0, 200, 300);
        Assert.Equal(2, Composition.ExactFixtureCapacity(pool, [longHold, left, right]));
        var state = new CompositionState(pool);
        Assert.True(state.TryAdd(longHold));
        Assert.False(state.TryAdd(left));
        Assert.False(state.TryAdd(right));
        var alternative = new CompositionState(pool);
        Assert.True(alternative.TryBatch([left, right]));
    }

    [Fact]
    public void EvidenceForAnExplicitEmptyAlternativeRemainsSeparateFromJointSupport()
    {
        var chart = Clock();
        var pool = new CandidatePool(chart, fingerprint =>
        {
            var item = Ln(fingerprint, 100, 200, "source:0");
            return [item, item with { Citation = item.Citation with { Support = Support.Absent, ExplicitNoAddition = true } }];
        });
        var shape = At(pool, 0, 100, 200);
        Assert.True(shape.HasExplicitNoAddition);
        Assert.True(shape.HasJoint);
        Assert.Empty(Composition.Run(pool,
            new("conservative", 100, Aggressiveness.WiderGapFirst, Fidelity.RequireJoint)).Added);
    }

    [Fact]
    public void PoolRejectsCrossChartClaimsAndGeometryRejectsForeignCandidates()
    {
        var chart = Clock();
        Assert.Throws<InvalidDataException>(() => new CandidatePool(chart, _ => [Ln("wrong", 100, 400, "source:0")]));
        var first = Pool(chart);
        var second = Pool(chart);
        var state = new CompositionState(second);
        Assert.Throws<ArgumentException>(() => state.TryAdd(At(first, 0, 100, 400)));
    }
}
