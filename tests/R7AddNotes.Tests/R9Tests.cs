using System.Collections.Immutable;
using ManiaAddNotesLab.Core;
using ManiaAddNotesLab.R7;

namespace ManiaAddNotesLab.Tests;

internal static class R9Charts
{
    // The R7 AG507 synthetic fixture: strict singleton at 700, singleton competing with NONE at 1300.
    internal static ManiaChart Ag507() => R9Fixtures.FromObjects(4,
    [
        ManiaObject.Ln(3, 0, 500), ManiaObject.Tap(0, 100), ManiaObject.Tap(1, 100),
        ManiaObject.Ln(3, 600, 1100), ManiaObject.Tap(0, 700),
        ManiaObject.Ln(3, 1200, 1700), ManiaObject.Tap(0, 1300),
    ]);

    // An evidence-cited LN (head-group completion) blocked only by one original hold in its own lane, and a
    // cut of that hold (R=500, H=2500, gap 4 beats witnessed LN->LN in lane 3) that frees it.
    internal static ManiaChart Conditional() => R9Fixtures.FromObjects(4,
    [
        ManiaObject.Ln(1, 0, 4000), ManiaObject.Tap(2, 500), ManiaObject.Tap(0, 1000), ManiaObject.Tap(2, 2500),
        ManiaObject.Ln(3, 5000, 5500), ManiaObject.Ln(3, 7500, 8000),
        ManiaObject.Tap(0, 9000), ManiaObject.Ln(1, 9000, 9500),
    ]);

    // Lane 3 shows d1=1 beat, gap=0.5 beat, d2=1 beat twice in a row (a chain of two articulations).
    internal static ManiaChart Articulated() => R9Fixtures.FromObjects(4,
    [
        ManiaObject.Ln(3, 0, 500), ManiaObject.Ln(3, 750, 1250), ManiaObject.Ln(3, 1500, 2000),
        ManiaObject.Ln(0, 4000, 6000), ManiaObject.Tap(1, 4750), ManiaObject.Tap(2, 5500),
        ManiaObject.Ln(2, 8000, 8500), ManiaObject.Tap(1, 8000),
    ]);
}

public sealed class R9SupportTests
{
    [Fact]
    public void Ag507RowsBecomeCausalRiceLnCitationsWithNoneAndMembership()
    {
        var chart = R9Charts.Ag507();
        var fp = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
        var (rows, census) = Ag507Source.Query(chart, fp);
        var strict = rows.Single(r => r.Shape == new Shape(1, 700, null)).Citation;
        var competing = rows.Single(r => r.Shape == new Shape(1, 1300, null)).Citation;
        Assert.Equal(MembershipState.CandidateObservedUnique, strict.Membership);
        Assert.False(strict.ExplicitNoAddition);
        Assert.Equal(0, strict.NoneMultiplicity);
        Assert.Equal(MembershipState.CandidateObservedAmongAlternatives, competing.Membership);
        Assert.True(competing.ExplicitNoAddition);
        Assert.Equal(1, competing.NoneMultiplicity);
        Assert.All(rows, r => Assert.Equal(R8Scope.Causal, r.Citation.Scope));
        Assert.Equal(0, census.PhaseDisagreements);
        Assert.Equal(1, census.StrictU);
        // The pool accepts the family classification without exception.
        var ctx = new R9Context(chart);
        var c = ctx.Pool.Candidates.Single(x => x.Shape == new Shape(1, 1300, null));
        Assert.Equal(Relation.RiceLn, c.Family);
        Assert.Equal(NoneState.Competing, ctx.Support(c).None);
        Assert.Equal(EvidenceTier.JointMemberWithNone, ctx.Support(c).Tier);
        Assert.Equal(EvidenceTier.JointMemberClean, ctx.Support(ctx.Pool.Candidates.Single(x => x.Shape == new Shape(1, 700, null))).Tier);
    }

    [Fact]
    public void RoutesSharingWitnessesAreDeduplicatedAndFlaggedAsDependent()
    {
        var chart = R9Charts.Ag507();
        var fp = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
        Citation C(string contract, params string[] w) => new(contract, fp, Relation.LnLn, Support.StructuralJoint, "a", null,
            [.. w], Membership: MembershipState.CandidateObservedAmongAlternatives, AlternativeCount: 2);
        var cand = new Candidate(fp, new(0, 100, 200), Relation.LnLn, false, [C("x", "o1", "o2"), C("y", "o2")], null, null, 0, 0);
        var s = SupportProfile.Of(cand);
        Assert.Equal(2, s.Routes);
        Assert.Equal(2, s.DistinctWitnesses);
        Assert.Equal(3, s.WitnessReferences);
        Assert.True(s.SharedWitnessAcrossRoutes);
        Assert.Equal(NoneState.NotEvaluated, s.None);
        var independent = cand with { Citations = [C("x", "o1"), C("y", "o2")] };
        Assert.False(SupportProfile.Of(independent).SharedWitnessAcrossRoutes);
        var none0 = cand with { Citations = [C("x", "o1") with { NoneMultiplicity = 0 }] };
        Assert.Equal(NoneState.NotObserved, SupportProfile.Of(none0).None);
        Assert.Equal(EvidenceTier.GeometryOnly, SupportProfile.Of(cand with { Citations = [] }).Tier);
    }

    [Fact]
    public void InteriorExposureCountsNoneAndExcludesOwnParentAndSharedWitnesses()
    {
        // Three identical parents (lane 0, 4 beats) with an anchor head at +1 beat (tap lane 3). Two have an
        // interior LN (lane 2) starting there; one is empty. A twin parent in lane 1 shares one witness.
        var objects = new List<ManiaObject>();
        for (int p = 0; p < 3; p++)
        {
            int o = 4000 * p;
            objects.Add(ManiaObject.Ln(0, o, o + 2000));
            objects.Add(ManiaObject.Tap(3, o + 500));
            if (p < 2) objects.Add(ManiaObject.Ln(2, o + 500, o + 1000));
        }
        objects.Add(ManiaObject.Ln(1, 0, 2000));
        var chart = R9Fixtures.FromObjects(4, objects);
        var index = new InteriorExposureIndex(chart);
        Assert.True(index.EmptyExposures >= 1);
        var q = InteriorExposureIndex.Key(4m, 1m, AnchorKind.Head);
        var own = MaterializedAudit.Originals(chart).Single(o => o.Lane == 0 && o.Start == 8000).Id;
        var (exposures, none) = index.Lookup(q, own);
        Assert.Equal(3, exposures);   // the other two lane-0 parents and the lane-1 twin
        Assert.Equal(0, none);
        var study = System.Text.Json.JsonSerializer.Serialize(index.AdmissionStudy());
        Assert.Contains("\"comparable\"", study);
    }
}

public sealed class R9ArticulationTests
{
    private static (R9Context Ctx, MsObject Parent) Setup()
    {
        var chart = R9Charts.Articulated();
        var ctx = new R9Context(chart);
        return (ctx, ctx.Parent(MaterializedAudit.Originals(chart).Single(o => o.Lane == 0 && o.IsLn).Id));
    }

    [Fact]
    public void JointArticulationAndChainUseOriginalTransitionsOnly()
    {
        var (ctx, parent) = Setup();
        var cuts = ctx.Cuts.Where(c => c.ParentId == parent.Id).ToArray();
        // Cut (4500, 4750): segments 1 beat and 2.5 beats; cut (5250, 5500) etc. Find a two-cut plan that
        // reproduces d=1, g=0.5, d=1, g=0.5, d=? and check flags on a single cut d1=1 g=0.5.
        var one = cuts.Where(c => c.ReleaseMs == 4500 && c.HeadMs == 4750).ToArray();
        Assert.Single(one);
        var plan = ParentArticulationPlan.Build(parent, one, ctx.ObservedDurationsMs);
        var s = ctx.Support(plan);
        Assert.True(s.Cuts[0].LeftFlank);
        Assert.True(s.Cuts[0].GapInClassAnyLane);
        Assert.False(s.Cuts[0].GapInClass);          // no LN->LN gap of 0.5 beat in the parent's own lane
        Assert.False(s.Cuts[0].JointArticulation);   // right segment is 2.5 beats, never observed after that gap
        var two = cuts.Where(c => (c.ReleaseMs, c.HeadMs) is (4500, 4750) or (5250, 5500)).ToArray();
        var chain = ParentArticulationPlan.Build(parent, two, ctx.ObservedDurationsMs);
        Assert.True(chain.IsWellFormed());
        var cs = ctx.Support(chain);
        Assert.All(cs.Cuts, c => Assert.True(c.BothFlanksMarginal));
        Assert.True(cs.Cuts[0].JointArticulation);
        Assert.Equal(EvidenceTier.JointMemberClean, cs.Tier);
        // 1, 0.5, 1, 0.5, 1: lane 3 shows exactly that run of three LNs.
        Assert.True(cs.ChainObserved);
    }

    [Fact]
    public void FlankDpEqualsExhaustiveOracle()
    {
        var (ctx, parent) = Setup();
        var cuts = ctx.Cuts.Where(c => c.ParentId == parent.Id).OrderBy(c => c.HeadMs).ThenBy(c => c.ReleaseMs).ToArray();
        Assert.InRange(cuts.Length, 2, 16);
        int max = Articulation.MaxChain(cuts);
        var dp = ctx.ArticulationEvidence.PlanByFlanks(parent, cuts, max, ctx.ObservedDurationsMs);
        for (int m = 1; m <= max; m++)
        {
            (int F, int S, (int, int)[] K)? best = null;
            for (int mask = 1; mask < 1 << cuts.Length; mask++)
            {
                if (System.Numerics.BitOperations.PopCount((uint)mask) != m) continue;
                var chosen = Enumerable.Range(0, cuts.Length).Where(i => (mask & (1 << i)) != 0).Select(i => cuts[i]).ToArray();
                var p = ParentArticulationPlan.Build(parent, chosen, ctx.ObservedDurationsMs);
                if (!p.IsWellFormed()) continue;
                var s = ctx.ArticulationEvidence.Describe(p);
                var item = (s.SupportedFlanks, p.Cuts.Sum(c => c.Support), p.Cuts.Select(c => c.Key).ToArray());
                if (best is not { } b || item.SupportedFlanks > b.F || (item.SupportedFlanks == b.F && (item.Item2 > b.S
                    || (item.Item2 == b.S && Earlier(item.Item3, b.K)))))
                    best = item;
            }
            Assert.NotNull(dp[m]);
            Assert.Equal(best!.Value.K, dp[m]!.Cuts.Select(c => c.Key).ToArray());
        }

        static bool Earlier((int, int)[] x, (int, int)[] y)
        {
            for (int i = 0; i < x.Length; i++)
                if (x[i] != y[i]) return x[i].CompareTo(y[i]) < 0;
            return false;
        }
    }
}

public sealed class R9CompositionTests
{
    private static IEnumerable<ManiaChart> Charts() =>
    [
        R9Fixtures.Mixed(), R9Charts.Conditional(), R9Charts.Articulated(), R9Fixtures.FromObjects(7, R8Run.Fixture().OriginalObjects),
        R9Fixtures.FromObjects(4, R8Fixtures.Random(3).OriginalObjects), R9Fixtures.FromObjects(4, R8Fixtures.Random(11).OriginalObjects)
    ];

    [Fact]
    public void EveryProfileKeepsIntegrityBudgetAndOriginals()
    {
        foreach (var chart in Charts())
        {
            var before = chart.OriginalObjects.ToArray();
            var ctx = new R9Context(chart);
            foreach (var request in R9Run.Requests())
            {
                var r = JointSelection.Run(ctx, request);
                var m = R9Metrics.Of(ctx, r);
                Assert.Equal(0, m.IntroducedContacts);
                Assert.True(r.State.Used <= r.Requested);
                Assert.Equal(m.AddedTaps + m.AddedLongNotes + m.Cuts, m.NetObjects);
                Assert.Equal(r.State.Output.Count(), chart.OriginalObjects.Count + m.NetObjects);
                Assert.Equal(m.AddedHeads + m.AddedReleases, m.AddedInteractions);
                Assert.Equal("notEvaluated", m.WholeCompositionJointSupport);
                Assert.Equal(r.Trace.Where(t => t.Outcome == ApplyOutcome.Applied).Sum(t => t.Cost), r.State.Used);
                foreach (var p in r.State.Plans)
                    Assert.True(p.IsWellFormed());
            }
            Assert.Equal(before, chart.OriginalObjects.ToArray());
        }
    }

    [Fact]
    public void DensityZeroDoesNothingAndAchievedDensityIsMonotone()
    {
        foreach (var chart in Charts())
        {
            var ctx = new R9Context(chart);
            foreach (var f in Enum.GetValues<FidelityProfile>())
                foreach (var a in Enum.GetValues<AggressivenessProfile>())
                {
                    Assert.Equal(0, JointSelection.Run(ctx, new(0m, f, a)).State.Used);
                    int last = 0;
                    foreach (var d in new[] { 1m, 3m, 5m, 10m, 20m, 30m, 60m })
                    {
                        int used = JointSelection.Run(ctx, new(d, f, a)).State.Used;
                        Assert.True(used >= last, $"{f}/{a}/{d}");
                        last = used;
                    }
                }
        }
    }

    [Fact]
    public void RepeatedRunsAreIdenticalAndStateIsNotShared()
    {
        var ctx = new R9Context(R9Fixtures.Mixed());
        var req = new R9Request(30m, FidelityProfile.Exploratory, AggressivenessProfile.Intense);
        var a = JointSelection.Run(ctx, req);
        JointSelection.Run(ctx, req with { Fidelity = FidelityProfile.Unconstrained });
        var b = JointSelection.Run(ctx, req);
        Assert.Equal(a.State.Fingerprint, b.State.Fingerprint);
        Assert.NotSame(a.State, b.State);
    }

    [Fact]
    public void ExclusiveOpportunitiesAddAtMostOneAlternativePerOpportunity()
    {
        foreach (var chart in Charts())
        {
            var ctx = new R9Context(chart);
            var r = JointSelection.Run(ctx, new(60m, FidelityProfile.Supported, AggressivenessProfile.Neutral, ExclusiveOpportunities: true));
            var keys = r.State.Additions.SelectMany(a => ctx.Opportunity(a.Candidate).Opportunities).ToArray();
            Assert.Equal(keys.Length, keys.Distinct().Count());
        }
    }

    [Fact]
    public void CapacityEqualsExhaustiveOracleAndPlansNeverBlockPoolAdditions()
    {
        foreach (var chart in Charts())
        {
            var ctx = new R9Context(chart);
            var rng = new System.Random(5);
            for (int trial = 0; trial < 6; trial++)
            {
                var subset = ctx.Pool.Candidates.OrderBy(_ => rng.Next()).Take(12).ToArray();
                int oracle = 0;
                for (int mask = 1; mask < 1 << subset.Length; mask++)
                {
                    int pc = System.Numerics.BitOperations.PopCount((uint)mask);
                    if (pc <= oracle) continue;
                    var s = new R9Output(chart, ctx.Pool.Fingerprint, pc);
                    if (Enumerable.Range(0, subset.Length).Where(i => (mask & (1 << i)) != 0).All(i => s.TryAdd(subset[i]) == ApplyOutcome.Applied))
                        oracle = pc;
                }
                Assert.Equal(oracle, Capacity.Additions(subset));
            }
            // Open every parent maximally, then every pool-legal addition must still be placeable alone.
            var state = new R9Output(chart, ctx.Pool.Fingerprint, int.MaxValue);
            foreach (var (id, bySize) in ctx.Plans(FidelityProfile.Exploratory))
                Assert.Equal(ApplyOutcome.Applied, state.TrySetPlan(bySize.Last(p => p is not null)!));
            foreach (var c in ctx.Pool.Candidates)
                Assert.True(state.Lanes.CanPlace(new MsObject(c.Shape.Lane, c.Shape.Head, c.Shape.Release, "p", false)));
        }
    }
}

public sealed class R9AtomicityTests
{
    private static (R9Context Ctx, ConditionalCandidate Cond) Setup()
    {
        var ctx = new R9Context(R9Charts.Conditional());
        return (ctx, Assert.Single(ctx.Conditional));
    }

    [Fact]
    public void ConditionalCandidateKeepsOriginalCitationsAndIsFreedOnlyByItsCut()
    {
        var (ctx, cond) = Setup();
        Assert.Equal(new Shape(1, 1000, 1500), cond.Candidate.Shape);
        Assert.All(cond.Candidate.Citations, c => Assert.All(c.Witnesses, w => Assert.DoesNotContain("#", w)));
        Assert.Contains(cond.FreeingCuts, c => c.ReleaseMs == 500 && c.HeadMs == 2500);
        // Without the plan the addition is a geometry conflict; the compound is applied atomically.
        var s = new R9Output(ctx.Chart, ctx.Pool.Fingerprint, 10);
        Assert.Equal(ApplyOutcome.GeometryConflict, s.TryAdd(cond.Candidate));
        var plan = ParentArticulationPlan.Build(ctx.Parent(cond.ParentId), [cond.FreeingCuts.First(c => c.HeadMs == 2500)], ctx.ObservedDurationsMs);
        var tight = new R9Output(ctx.Chart, ctx.Pool.Fingerprint, 1);
        string fp = tight.Fingerprint;
        Assert.Equal(ApplyOutcome.InsufficientBudget, tight.TryCompound(plan, cond.Candidate));
        Assert.Equal(fp, tight.Fingerprint);
        Assert.Equal(ApplyOutcome.Applied, s.TryCompound(plan, cond.Candidate));
        Assert.Equal(2, s.Used);
        Assert.Equal(ApplyOutcome.ParentAlreadyArticulated, s.TryCompound(plan, cond.Candidate));
        Assert.Empty(MaterializedAudit.Introduced(4, s.Output));
    }

    [Fact]
    public void SelectorUsesCompoundOnlyWhenConditionalIsEnabled()
    {
        var (ctx, _) = Setup();
        var on = R9Metrics.Of(ctx, JointSelection.Run(ctx, new(100m, FidelityProfile.Supported, AggressivenessProfile.Neutral)));
        var off = R9Metrics.Of(ctx, JointSelection.Run(ctx, new(100m, FidelityProfile.Supported, AggressivenessProfile.Neutral, Conditional: false)));
        Assert.Equal(1, on.ConditionalAdditions);
        Assert.Equal(0, off.ConditionalAdditions);
        Assert.Equal(0, on.IntroducedContacts);
    }

    [Fact]
    public void FailedPlanUpgradeRestoresThePreviousPlanExactly()
    {
        var (ctx, cond) = Setup();
        var parent = ctx.Parent(cond.ParentId);
        var cut = cond.FreeingCuts.First(c => c.HeadMs == 2500);
        var s = new R9Output(ctx.Chart, ctx.Pool.Fingerprint, 10);
        Assert.Equal(ApplyOutcome.Applied, s.TryCompound(ParentArticulationPlan.Build(parent, [cut], ctx.ObservedDurationsMs), cond.Candidate));
        string fp = s.Fingerprint;
        int used = s.Used;
        // Any two-cut plan of this parent covers the addition placed in the first gap or not; try all.
        foreach (var other in ctx.Cuts.Where(c => c.ParentId == parent.Id && c.ReleaseMs > cut.HeadMs))
        {
            var upgrade = ParentArticulationPlan.Build(parent, [cut, other], ctx.ObservedDurationsMs);
            if (!upgrade.IsWellFormed()) continue;
            var outcome = s.TrySetPlan(upgrade);
            if (outcome == ApplyOutcome.Applied) { Assert.Equal(used + 1, s.Used); return; }
            Assert.Equal(fp, s.Fingerprint);
            Assert.Equal(used, s.Used);
        }
        // Covering upgrade: a single cut whose gap no longer contains the addition fails and restores.
        var covering = ctx.Cuts.Where(c => c.ParentId == parent.Id && c.HeadMs < 1000).Select(c => ParentArticulationPlan.Build(parent, [c, cut], ctx.ObservedDurationsMs))
            .FirstOrDefault(p => p.IsWellFormed());
        if (covering is not null)
        {
            var o = s.TrySetPlan(covering);
            Assert.True(o == ApplyOutcome.Applied || s.Fingerprint == fp);
        }
    }

    [Fact]
    public void ForeignManipulatedAndNonOriginalPlansAreRefusedWithoutChange()
    {
        var chart = R9Charts.Articulated();
        var ctx = new R9Context(chart);
        var s = new R9Output(chart, ctx.Pool.Fingerprint, 10);
        string fp = s.Fingerprint;
        var foreign = ctx.Pool.Candidates[0] with { ChartFingerprint = "other" };
        Assert.Equal(ApplyOutcome.ForeignCandidate, s.TryAdd(foreign));
        var parent = ctx.Parent(MaterializedAudit.Originals(chart).Single(o => o.Lane == 0 && o.IsLn).Id);
        var cut = ctx.Cuts.First(c => c.ParentId == parent.Id);
        var good = ParentArticulationPlan.Build(parent, [cut], ctx.ObservedDurationsMs);
        var collapsed = good with { Segments = [good.Segments[0] with { End = good.Segments[0].Start }, good.Segments[1]] };
        Assert.Equal(ApplyOutcome.MalformedPlan, s.TrySetPlan(collapsed));
        var fake = good with { Parent = parent with { Start = parent.Start + 1 } };
        Assert.Equal(ApplyOutcome.ParentNotOriginal, s.TrySetPlan(fake));
        Assert.Equal(fp, s.Fingerprint);
        Assert.Equal(0, s.Used);
    }

    [Fact]
    public void ApplicationOrderNeverIntroducesContacts()
    {
        foreach (int seed in new[] { 1, 2, 3, 4 })
        {
            var chart = R9Fixtures.FromObjects(4, R8Fixtures.Random(seed, perLane: 14).OriginalObjects);
            var ctx = new R9Context(chart);
            var rng = new System.Random(seed);
            var units = ctx.Pool.Candidates.Cast<object>()
                .Concat(ctx.Plans(FidelityProfile.Exploratory).Values.SelectMany(v => v.Where(p => p is not null)).Cast<object>())
                .OrderBy(_ => rng.Next()).ToArray();
            var s = new R9Output(chart, ctx.Pool.Fingerprint, int.MaxValue);
            foreach (var u in units)
                _ = u is Candidate c ? s.TryAdd(c) : s.TrySetPlan((ParentArticulationPlan)u);
            Assert.Empty(MaterializedAudit.Introduced(4, s.Output));
        }
    }
}

public sealed class R9SelectionTests
{
    [Fact]
    public void HiddenHeadGroupAnswerIsNotItsOwnEvidence()
    {
        // The completion {0:T, 1:L 1 beat} occurs once: hiding it leaves no donor.
        var chart = R9Fixtures.FromObjects(4, [ManiaObject.Tap(0, 0), ManiaObject.Ln(1, 0, 500), ManiaObject.Tap(0, 2000), ManiaObject.Tap(2, 3000)]);
        var timeline = new BeatTimeline(chart.TimingPoints);
        var study = new LnSelectionStudy(chart, new RetriggerVocabulary(chart, timeline)).HeadGroups(new HeadGroupIndex(chart), R8Scope.RetrospectiveChartLocal);
        Assert.Equal(1, study.Holdouts);
        Assert.Equal(0, study.AnswerOffered);
    }

    [Fact]
    public void DonorAtTheHiddenReleaseChordIsExcluded()
    {
        // Two groups {0:T,1:L(1 beat)}; the second starts exactly at the first one's release (500 ms):
        // each one's only donor reveals the other's release, so neither is offered.
        var chart = R9Fixtures.FromObjects(4, [ManiaObject.Tap(0, 0), ManiaObject.Ln(1, 0, 500), ManiaObject.Tap(0, 500), ManiaObject.Ln(2, 500, 1000)]);
        var timeline = new BeatTimeline(chart.TimingPoints);
        var study = new LnSelectionStudy(chart, new RetriggerVocabulary(chart, timeline)).HeadGroups(new HeadGroupIndex(chart), R8Scope.RetrospectiveChartLocal);
        Assert.Equal(0, study.AnswerOffered);
    }

    [Fact]
    public void ReconstructionIsScoredPerHoldoutWithTiesByExpectation()
    {
        var chart = R9Fixtures.Mixed();
        var ctx = new R9Context(chart);
        var study = new LnSelectionStudy(chart, ctx.Vocabulary).HeadGroups(new HeadGroupIndex(chart), R8Scope.RetrospectiveChartLocal);
        foreach (var (_, t) in study.All)
        {
            Assert.True(t.Top1 <= t.Answered + 1e-9);
            Assert.True(t.Top1 <= t.Top3 + 1e-9);
        }
        Assert.True(study.All["E-uniform"].Top1 <= study.AnswerOffered + 1e-9);
    }
}

public sealed class R9ExportTests
{
    [Fact]
    public void RoundTripReconcilesObjectsLineageGapsAndMetadata()
    {
        foreach (var chart in new[] { R9Fixtures.Mixed(), R9Charts.Conditional(), R9Charts.Articulated() })
        {
            var ctx = new R9Context(chart);
            foreach (var f in new[] { FidelityProfile.Supported, FidelityProfile.Exploratory, FidelityProfile.Unconstrained })
            {
                var r = JointSelection.Run(ctx, new(60m, f, AggressivenessProfile.Intense));
                foreach (var policy in Enum.GetValues<SegmentSamplePolicy>())
                {
                    var (osu, lineage) = R9Export.Build(ctx, r.State, "t1", policy);
                    var rt = R9Export.Verify(ctx, r.State, osu, lineage, "t1");
                    Assert.True(rt.AllPassed, System.Text.Json.JsonSerializer.Serialize(rt));
                }
            }
        }
    }

    [Fact]
    public void SegmentSamplePolicyIsExplicitAndWriterNeverOverwrites()
    {
        var chart = R9Charts.Articulated();
        var ctx = new R9Context(chart);
        var r = JointSelection.Run(ctx, new(60m, FidelityProfile.Exploratory, AggressivenessProfile.Neutral));
        Assert.NotEmpty(r.State.Plans);
        var (plain, lineage) = R9Export.Build(ctx, r.State, "s", SegmentSamplePolicy.DefaultSamples);
        var (inherit, _) = R9Export.Build(ctx, r.State, "s", SegmentSamplePolicy.AllSegmentsInheritParent);
        Assert.Contains(",128,0,", plain);
        Assert.Contains(":1:2:0:0:", inherit);
        Assert.Contains("BeatmapID:0", plain);
        var dir = Directory.CreateTempSubdirectory("r9-export-");
        try
        {
            var path = Path.Combine(dir.FullName, "out.osu");
            R9Export.Write(path, plain, lineage);
            Assert.Throws<IOException>(() => R9Export.Write(path, plain, lineage));
            Assert.True(File.Exists(path + ".lineage.json"));
        }
        finally { dir.Delete(true); }
    }
}
