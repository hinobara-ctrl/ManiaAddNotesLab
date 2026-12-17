using ManiaAddNotesLab.Core;
using ManiaAddNotesLab.R7;

namespace ManiaAddNotesLab.Tests;

// Regression tests for the defects found by the post-R9 focused audit (see R9 AUDITORIA_FOCALIZADA.md).
public sealed class R9AuditTests
{
    // Parent o0 (lane 1, 0..9000) has six admitted cuts. The cited LN (1, 1000..1500) is freed only by cut
    // 500/2500; cut 5000/5500 is the only one with joint articulation evidence; the R8 aggregate prefers
    // 500/1000 and 2000/2500, which cover the conditional addition.
    internal static ManiaChart TwoCuts() => R9Fixtures.FromObjects(4,
    [
        ManiaObject.Ln(1, 0, 9000), ManiaObject.Tap(2, 500), ManiaObject.Tap(0, 1000), ManiaObject.Tap(2, 2500), ManiaObject.Tap(2, 5500),
        ManiaObject.Ln(3, 10000, 10500), ManiaObject.Ln(3, 12500, 13000),
        ManiaObject.Ln(3, 16000, 21000), ManiaObject.Ln(3, 21500, 25000), ManiaObject.Ln(2, 26000, 26500), ManiaObject.Ln(2, 27000, 27500),
        ManiaObject.Tap(0, 14000), ManiaObject.Ln(1, 14000, 14500),
    ]);

    private static ArticulationCut Cut(R9Context ctx, int r, int h) => ctx.Cuts.Single(c => c.ReleaseMs == r && c.HeadMs == h);

    [Fact]
    public void ConditionalAdditionNoLongerRetiresItsParent()
    {
        // Before the fix the parent stayed at one cut: the next-size R8 plan dropped 500/2500 and the
        // articulation unit was retired on the first conflict although a one-cut extension existed.
        var ctx = new R9Context(TwoCuts());
        var cond = Assert.Single(ctx.Conditional);
        var r = JointSelection.Run(ctx, new(100m, FidelityProfile.Supported, AggressivenessProfile.Neutral));
        var m = R9Metrics.Of(ctx, r);
        Assert.Equal(1, m.ConditionalAdditions);
        var plan = r.State.CurrentPlan(cond.ParentId)!;
        Assert.True(plan.Cuts.Length >= 2);
        Assert.Contains(plan.Cuts, c => c.ReleaseMs == 500 && c.HeadMs == 2500);
        Assert.Equal(0, m.IntroducedContacts);
    }

    [Fact]
    public void ConditionalOnAnOpenParentExtendsThePlanAtomically()
    {
        var ctx = new R9Context(TwoCuts());
        var cond = Assert.Single(ctx.Conditional);
        var parent = ctx.Parent(cond.ParentId);
        ParentArticulationPlan P(params (int R, int H)[] cuts) =>
            ParentArticulationPlan.Build(parent, cuts.Select(c => Cut(ctx, c.R, c.H)), ctx.ObservedDurationsMs);

        var s = new R9Output(ctx.Chart, ctx.Pool.Fingerprint, 10);
        Assert.Equal(ApplyOutcome.Applied, s.TrySetPlan(P((5000, 5500))));
        Assert.Equal(ApplyOutcome.GeometryConflict, s.TryAdd(cond.Candidate));
        string fp = s.Fingerprint;
        // An extension that does not free the shape: the addition fails and the previous plan is restored.
        Assert.Equal(ApplyOutcome.GeometryConflict, s.TryExtendCompound(P((2000, 2500), (5000, 5500)), cond.Candidate));
        Assert.Equal(fp, s.Fingerprint);
        Assert.Equal(1, s.Used);
        Assert.Single(s.CurrentPlan(parent.Id)!.Cuts);
        // A plan that drops a current cut is not an extension.
        Assert.Equal(ApplyOutcome.MalformedPlan, s.TryExtendCompound(P((500, 2500)), cond.Candidate));
        Assert.Equal(fp, s.Fingerprint);
        // Insufficient budget leaves the state untouched.
        var tight = new R9Output(ctx.Chart, ctx.Pool.Fingerprint, 2);
        Assert.Equal(ApplyOutcome.Applied, tight.TrySetPlan(P((5000, 5500))));
        string tfp = tight.Fingerprint;
        Assert.Equal(ApplyOutcome.InsufficientBudget, tight.TryExtendCompound(P((500, 2500), (5000, 5500)), cond.Candidate));
        Assert.Equal(tfp, tight.Fingerprint);
        // The freeing extension and the addition are applied together.
        Assert.Equal(ApplyOutcome.Applied, s.TryExtendCompound(P((500, 2500), (5000, 5500)), cond.Candidate));
        Assert.Equal(3, s.Used);
        Assert.Empty(MaterializedAudit.Introduced(4, s.Output));
    }

    [Fact]
    public void DeficitCauseIsJudgedAgainstExactCapacity()
    {
        foreach (var chart in new[] { TwoCuts(), R9Charts.Conditional(), R9Charts.Articulated(), R9Fixtures.Mixed() })
        {
            var ctx = new R9Context(chart);
            foreach (var f in Enum.GetValues<FidelityProfile>())
                foreach (bool open in new[] { true, false })
                {
                    var r = JointSelection.Run(ctx, new(100m, f, AggressivenessProfile.Neutral, Articulation: open));
                    if (r.State.Used == r.Requested) { Assert.Equal("none", r.DeficitCause); continue; }
                    Assert.NotEqual("admissibleUnitsExhausted", r.DeficitCause);
                    if (r.DeficitCause == "capacityReached")
                    {
                        Assert.Equal(0, r.AdmissibleConditional);
                        Assert.Equal(r.CapacityBound, r.State.Used);
                    }
                    if (r.DeficitCause == "selectorBelowCapacity") Assert.True(r.State.Used < r.CapacityBound);
                }
        }
    }

    [Fact]
    public void CausalPopulationsNeverUseFutureReleaseGapGeometry()
    {
        var chart = R9Fixtures.Mixed();
        var study = new LnSelectionStudy(chart, new RetriggerVocabulary(chart, new BeatTimeline(chart.TimingPoints)));
        var causal = new[]
        {
            study.HeadGroups(new HeadGroupIndex(chart), R8Scope.Causal),
            study.Interiors(new InteriorRelationIndex(chart), InteriorRepresentation.CausalCompleted),
        };
        Assert.All(causal, s => Assert.DoesNotContain("releaseGap+multiplicity", s.All.Keys));
    }

    [Fact]
    public void CausalHeadSelectionIsUnchangedByLaterObstaclesAndDurations()
    {
        ManiaObject[] prefix =
        [
            ManiaObject.Tap(0, 0), ManiaObject.Ln(1, 0, 500),
            ManiaObject.Tap(0, 1000), ManiaObject.Ln(2, 1000, 1500),
            ManiaObject.Tap(0, 2000), ManiaObject.Ln(1, 2000, 2500)
        ];
        SelectionStudy Evaluate(IEnumerable<ManiaObject> objects)
        {
            var chart = R9Fixtures.FromObjects(4, objects);
            var study = new LnSelectionStudy(chart, new RetriggerVocabulary(chart, new BeatTimeline(chart.TimingPoints)));
            return study.HeadGroups(new HeadGroupIndex(chart), R8Scope.Causal);
        }
        var prefixOnly = Evaluate(prefix);
        var withFuture = Evaluate([.. prefix, ManiaObject.Tap(2, 2200), ManiaObject.Ln(3, 3000, 3750)]);
        Assert.Equal(0, withFuture.IllegalDropped);
        Assert.Equal(prefixOnly.All["G-uniform"].Top1, withFuture.All["G-uniform"].Top1);
        Assert.Equal(0.5, withFuture.All["E-uniform"].Top1);
    }

    [Fact]
    public void ExportVerifiesLineageAndPreservesAnExistingSidecar()
    {
        var ctx = new R9Context(R9Charts.Articulated());
        var result = JointSelection.Run(ctx, new(60m, FidelityProfile.Exploratory, AggressivenessProfile.Neutral));
        var (osu, lineage) = R9Export.Build(ctx, result.State, "review", SegmentSamplePolicy.DefaultSamples);
        Assert.True(R9Export.Verify(ctx, result.State, osu, lineage, "review").AllPassed);
        int segment = lineage.FindIndex(l => l.Kind == "segment");
        Assert.True(segment >= 0);
        lineage[segment] = lineage[segment] with { ParentSequence = -1 };
        Assert.False(R9Export.Verify(ctx, result.State, osu, lineage, "review").LineageComplete);

        string path = Path.Combine(Path.GetTempPath(), $"r9-{Guid.NewGuid():N}.osu");
        string sidecar = path + ".lineage.json";
        File.WriteAllText(sidecar, "previous");
        try
        {
            Assert.Throws<IOException>(() => R9Export.Write(path, osu, lineage));
            Assert.False(File.Exists(path));
            Assert.Equal("previous", File.ReadAllText(sidecar));
        }
        finally
        {
            File.Delete(path);
            File.Delete(sidecar);
        }
    }

    [Fact]
    public void FlanksFirstPlansAreOptInAndNeverHaveFewerSupportedFlanks()
    {
        foreach (var chart in new[] { TwoCuts(), R9Charts.Articulated(), R9Fixtures.Mixed() })
        {
            var ctx = new R9Context(chart);
            var r8 = ctx.Plans(FidelityProfile.Exploratory);
            var flanks = ctx.Plans(FidelityProfile.Exploratory, PlanObjective.FlanksFirst);
            foreach (var (parent, plans) in r8)
                for (int k = 1; k < plans.Length; k++)
                    if (plans[k] is { } p && flanks[parent][k] is { } q)
                        Assert.True(ctx.Support(q).SupportedFlanks >= ctx.Support(p).SupportedFlanks);
            var run = JointSelection.Run(ctx, new(30m, FidelityProfile.Supported, AggressivenessProfile.Neutral, Plan: PlanObjective.FlanksFirst));
            Assert.Equal(0, R9Metrics.Of(ctx, run).IntroducedContacts);
            Assert.EndsWith("-flanks", run.Request.Name);
        }
        // In the two-cut fixture the one-cut flank plan is the jointly supported cut the R8 sum passes over.
        var two = new R9Context(TwoCuts());
        var one = two.Plans(FidelityProfile.Exploratory, PlanObjective.FlanksFirst)["o0"][1]!;
        Assert.Equal(EvidenceTier.JointMemberClean, two.Support(one).Tier);
        Assert.NotEqual(EvidenceTier.JointMemberClean, two.Support(two.Plans(FidelityProfile.Exploratory)["o0"][1]!).Tier);
    }
}
