using System.Collections.Immutable;
using ManiaAddNotesLab.Core;
using Xunit.Abstractions;

public sealed class P3CControlsAndTests(ITestOutputHelper output)
{
    private static ManiaChart BuildChart(int keys, params ManiaObject[] objects)
    {
        var sequenced = objects
            .Select((o, idx) => o with { Sequence = idx })
            .ToArray();
        return new ManiaChart
        {
            KeyCount = keys,
            Lines = ["osu file format v14", "[General]", "Mode: 3", "[Difficulty]", $"CircleSize:{keys}", "[TimingPoints]", "0,500,4,2,0,100,1,0", "[HitObjects]"],
            TimingPoints = [new TimingPoint(0m, 500m)],
            OriginalObjects = sequenced
        };
    }

    [Fact]
    public void EqualOccupiedLnCountWithDifferentPhases_DistinguishedAndConservesOPostIdentity()
    {
        // Four disjoint blocks in 4K where the target instant always has |O_incl| = 2 on lanes {0, 1},
        // but with four distinct phase decompositions:
        // 1) t=1000: H={0,1}, O_prev={}, R={}, I={}, O_post={0,1}
        // 2) t=3500: O_prev={0}, R={}, I={0}, H={1}, O_post={0,1}
        // 3) t=6000: O_prev={0}, R={0}, I={}, H={1}, O_post={1}
        // 4) t=8000: O_prev={0,1}, R={0}, I={1}, H={}, O_post={1}
        var chart = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 1500),
            ManiaObject.Ln(1, 1000, 1500),
            ManiaObject.Tap(2, 1000),

            ManiaObject.Ln(0, 3000, 4500),
            ManiaObject.Ln(1, 3500, 4000),
            ManiaObject.Tap(3, 3500),

            ManiaObject.Ln(0, 5000, 6000),
            ManiaObject.Ln(1, 6000, 6500),

            ManiaObject.Ln(0, 7000, 8000),
            ManiaObject.Ln(1, 7000, 9000),
            ManiaObject.Tap(2, 8000));

        var explicitReport = P3CObservation.Observe(chart, P3CQueryMode.ExplicitPhase, "adv-equal-occ");
        var inclusiveReport = P3CObservation.Observe(chart, P3CQueryMode.InclusiveOccupancyControl, "adv-equal-occ");

        Assert.True(explicitReport.AllPhaseIdentitiesVerified);
        Assert.True(explicitReport.ClockSurvivesAllAnchoredTapRemovals);

        int[] targetTimes = [1000, 3500, 6000, 8000];
        var explicitTargets = targetTimes.Select(t => explicitReport.AnchoredEvents.Single(r => r.TimeMs == t)).ToArray();
        var inclusiveTargets = targetTimes.Select(t => inclusiveReport.AnchoredEvents.Single(r => r.TimeMs == t)).ToArray();

        // All 4 instants have identical inclusive occupied lanes {0, 1} (count = 2).
        foreach (var row in explicitTargets)
            Assert.Equal<int>([0, 1], row.Phase.InclusiveOccupiedLanes);

        // ExplicitPhase produces 4 mutually distinct query signatures; InclusiveOccupancy collapses all 4 into 1.
        Assert.Equal(4, explicitTargets.Select(r => r.QuerySignature).Distinct(StringComparer.Ordinal).Count());
        Assert.Single(inclusiveTargets.Select(r => r.QuerySignature).Distinct(StringComparer.Ordinal));
    }

    [Fact]
    public void SimultaneousHeadsAndReleases_CrossLaneAndSameLaneRearticulation_PreserveIdsEndpointsAndPairs()
    {
        // At t=2000:
        // - Lane 0 releases LN O0 [1000..2000] AND starts LN O1 [2000..3000] (same-lane release + head!)
        // - Lane 1 releases LN O2 [1000..2000]
        // - Lane 2 is interior LN O3 [1000..3000]
        // - Simultaneous Tap O4 on lane 3 at t=2000.
        var chart = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 2000),
            ManiaObject.Ln(0, 2000, 3000),
            ManiaObject.Ln(1, 1000, 2000),
            ManiaObject.Ln(2, 1000, 3000),
            ManiaObject.Tap(3, 2000));

        var report = P3CObservation.Observe(chart, P3CQueryMode.ExplicitPhase, "adv-simul-hr");
        Assert.True(report.AllPhaseIdentitiesVerified);
        Assert.Equal([1000, 2000, 3000], report.AnchoredEvents.Select(e => e.TimeMs).ToArray());

        var row2000 = report.AnchoredEvents.Single(e => e.TimeMs == 2000);
        Assert.Equal<int>([0, 1, 2], row2000.Phase.OPrevLanes);
        Assert.Equal<int>([0, 1], row2000.Phase.ReleaseLanes);
        Assert.Equal<int>([0], row2000.Phase.IncomingHeadLanes);
        Assert.Equal<int>([2], row2000.Phase.InteriorLanes);
        Assert.Equal<int>([0, 2], row2000.Phase.OPostLanes); // (O_prev {0,1,2} - R {0,1}) U H {0} = {0, 2}

        // Original IDs and endpoints preserved across all 4 active LNs at t=2000.
        Assert.Contains(row2000.Phase.ReleaseMembers, m => m.Id.Value == 0 && m.StartTimeMs == 1000 && m.EndTimeMs == 2000);
        Assert.Contains(row2000.Phase.IncomingHeadMembers, m => m.Id.Value == 1 && m.StartTimeMs == 2000 && m.EndTimeMs == 3000);
        Assert.Contains(row2000.Phase.ReleaseMembers, m => m.Id.Value == 2 && m.StartTimeMs == 1000 && m.EndTimeMs == 2000);
        Assert.Contains(row2000.Phase.InteriorMembers, m => m.Id.Value == 3 && m.StartTimeMs == 1000 && m.EndTimeMs == 3000);

        // 1 tap x 4 active LN instances (2 releases + 1 interior + 1 incoming head) = 4 Tap x LN pairs in 1 event.
        Assert.Equal(4, row2000.EventTapLnPairCount);
        Assert.Equal(4, report.Denominators.TotalTapLnPairs);
        Assert.Equal(2, report.Denominators.ReleaseTapLnPairs);
        Assert.Equal(1, report.Denominators.InteriorTapLnPairs);
        Assert.Equal(1, report.Denominators.IncomingHeadTapLnPairs);
    }

    [Fact]
    public void ExplicitAbsenceOfTaps_DistinguishedFromLackOfDonors()
    {
        // Block 1 (t=1000..1500): LN on lane 0, explicit NO taps at t=1000 -> lack of earlier donors.
        // Block 2 (t=3000..3500): LN on lane 0, explicit NO taps at t=3000 -> sees t=1000 as donor with empty tap response!
        var chart = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 1500),
            ManiaObject.Ln(0, 3000, 3500));

        var report = P3CObservation.Observe(chart, P3CQueryMode.ExplicitPhase, "adv-empty-vs-nodonor");

        var first = report.AnchoredEvents.Single(r => r.TimeMs == 1000);
        Assert.True(first.IsExplicitNoTapExposure);
        Assert.Equal(0, first.ComparableDonorCount);
        Assert.Equal(P3CContextState.NoComparableDonors, first.ContextState);

        var second = report.AnchoredEvents.Single(r => r.TimeMs == 3000);
        Assert.True(second.IsExplicitNoTapExposure);
        Assert.Equal(1, second.ComparableDonorCount);
        Assert.Equal(P3CContextState.AllDonorsExplicitEmptyTap, second.ContextState);
        Assert.Single(second.Alternatives);
        Assert.True(second.Alternatives[0].IsExplicitEmptyTap);
        Assert.Equal("NONE", second.Alternatives[0].ResponseSignature);
        Assert.True(second.UniquePredictionMatchesTarget);

        Assert.Equal(4, report.Denominators.AnchoredEventsWithoutTaps);
        Assert.Equal(0, report.Denominators.AnchoredEventsWithTaps);
        Assert.Equal(2, report.Denominators.EventsWithNoComparableDonors);
        Assert.Equal(2, report.Denominators.EventsWithExplicitEmptyTapDonorsOnly);
    }

    [Fact]
    public void CompetingAlternatives_PreservesDonorMultiplicitiesAndSeparatesEventAndPairDenominators()
    {
        // Four disjoint donors with H={0} in 4K:
        // - t=1000: tap {2}
        // - t=2000: tap {2} (multiplicity 2 for response "2")
        // - t=3000: tap {1, 3} (multiplicity 1 for chord response "1,3")
        // - t=4000: explicit no tap [] (multiplicity 1 for response "NONE")
        // Target at t=5000: H={0}, tap {2}
        var chart = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 1400), ManiaObject.Tap(2, 1000),
            ManiaObject.Ln(0, 2000, 2400), ManiaObject.Tap(2, 2000),
            ManiaObject.Ln(0, 3000, 3400), ManiaObject.Tap(1, 3000), ManiaObject.Tap(3, 3000),
            ManiaObject.Ln(0, 4000, 4400),
            ManiaObject.Ln(0, 5000, 5400), ManiaObject.Tap(2, 5000));

        var report = P3CObservation.Observe(chart, P3CQueryMode.ExplicitPhase, "adv-competing-mult");
        var target = report.AnchoredEvents.Single(r => r.TimeMs == 5000);

        Assert.Equal(P3CContextState.CompetingTapAlternatives, target.ContextState);
        Assert.Equal(4, target.ComparableDonorCount);
        Assert.Equal(4, target.TotalDonorWitnessMultiplicity);
        Assert.Equal(3, target.Alternatives.Length);
        Assert.True(target.TargetSupportedAmongCompeting);
        Assert.False(target.UniquePredictionMatchesTarget);

        var alt2 = target.Alternatives.Single(a => a.ResponseSignature == "2");
        Assert.Equal(2, alt2.DonorMultiplicity);
        Assert.Equal<int>([1000, 2000], alt2.DonorTimesMs);

        var alt13 = target.Alternatives.Single(a => a.ResponseSignature == "1,3");
        Assert.Equal(1, alt13.DonorMultiplicity);

        var altNone = target.Alternatives.Single(a => a.ResponseSignature == "NONE");
        Assert.Equal(1, altNone.DonorMultiplicity);
        Assert.True(altNone.IsExplicitEmptyTap);

        // Event denominator (10 anchored events) vs Tap x LN pair denominator (5 taps across 4 events x 1 LN = 5 pairs).
        Assert.Equal(10, report.Denominators.AnchoredClockEvents);
        Assert.Equal(4, report.Denominators.AnchoredEventsWithTaps);
        Assert.Equal(5, report.Denominators.AnchoredTapObjects);
        Assert.Equal(5, report.Denominators.TotalTapLnPairs);
    }

    [Fact]
    public void VanishingTapInstants_NotInventedAsAnchoredInteriorEvents_AndClockSurvivesTapRemoval()
    {
        // LN spans [1000..3000] on lane 0.
        // Tap at t=1000 is anchored by LN head.
        // Tap at t=2000 occurs strictly inside LN [1000..3000] with NO LN head or release at 2000!
        // Tap at t=4000 occurs in free space with NO LN at all.
        var withTaps = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 3000),
            ManiaObject.Tap(1, 1000),
            ManiaObject.Tap(2, 2000),
            ManiaObject.Tap(3, 4000));

        var withoutTaps = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 3000));

        var reportWithTaps = P3CObservation.Observe(withTaps, P3CQueryMode.ExplicitPhase, "adv-vanishing");
        var reportWithoutTaps = P3CObservation.Observe(withoutTaps, P3CQueryMode.ExplicitPhase, "adv-vanishing-notaps");

        Assert.True(reportWithTaps.ClockSurvivesAllAnchoredTapRemovals);
        Assert.Equal([1000, 3000], reportWithTaps.AnchoredEvents.Select(e => e.TimeMs).ToArray());
        Assert.Equal([1000, 3000], reportWithoutTaps.AnchoredEvents.Select(e => e.TimeMs).ToArray());
        Assert.Equal<int>([2000, 4000], reportWithTaps.UnanchoredTapOnlyTimesMs);
        Assert.Equal(2, reportWithTaps.Denominators.UnanchoredTapOnlyEvents);
        Assert.Equal(2, reportWithTaps.Denominators.UnanchoredTapObjects);
        Assert.Equal(1, reportWithTaps.Denominators.AnchoredTapObjects);
    }

    [Fact]
    public void CausalFeatureBarrier_MutatingFutureLnReleaseEndpointsDoesNotAlterEarlierQuery()
    {
        var shortFuture = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 1400), ManiaObject.Ln(1, 1200, 1600), ManiaObject.Tap(2, 1200),
            ManiaObject.Ln(0, 3000, 3400), ManiaObject.Ln(1, 3200, 3500), ManiaObject.Tap(2, 3200));

        var longFuture = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 1400), ManiaObject.Ln(1, 1200, 1600), ManiaObject.Tap(2, 1200),
            ManiaObject.Ln(0, 3000, 8000), ManiaObject.Ln(1, 3200, 9500), ManiaObject.Tap(2, 3200));

        var rShort = P3CObservation.Observe(shortFuture, P3CQueryMode.ExplicitPhase);
        var rLong = P3CObservation.Observe(longFuture, P3CQueryMode.ExplicitPhase);

        var qShort = rShort.AnchoredEvents.Single(e => e.TimeMs == 3200);
        var qLong = rLong.AnchoredEvents.Single(e => e.TimeMs == 3200);

        Assert.Equal(qShort.QuerySignature, qLong.QuerySignature);
        Assert.Equal(qShort.ComparableDonorCount, qLong.ComparableDonorCount);
        Assert.Equal(qShort.ObservedTargetResponseSignature, qLong.ObservedTargetResponseSignature);
        Assert.True(qShort.UniquePredictionMatchesTarget && qLong.UniquePredictionMatchesTarget);
    }

    [Fact]
    public void ForbiddenIdentitiesAndEndpoints_ExcludedDuringObservationAndCaughtByIndependentAuditor()
    {
        // Pedal LN O0 on lane 0 spans [500..4500].
        // t=1000: I={0}, H={1} (LN [1000..1500]), Tap {2}
        // t=2000: I={0}, H={1} (LN [2000..2500]), Tap {2} -> shares pedal LN O0 (and O0.EndTime=4500 > 2000)! Must reject t=1000!
        // t=6000: fresh pedal LN [5500..7500] on lane 0 + LN [6000..6500] on lane 1, Tap {2} -> disjoint from t=1000 and t=2000! Accepts both!
        var chart = BuildChart(
            4,
            ManiaObject.Ln(0, 500, 4500),
            ManiaObject.Ln(1, 1000, 1500), ManiaObject.Tap(2, 1000),
            ManiaObject.Ln(1, 2000, 2500), ManiaObject.Tap(2, 2000),

            ManiaObject.Ln(0, 5500, 7500),
            ManiaObject.Ln(1, 6000, 6500), ManiaObject.Tap(2, 6000));

        var report = P3CObservation.Observe(chart, P3CQueryMode.ExplicitPhase, "adv-forbidden-id");
        var row1000 = report.AnchoredEvents.Single(e => e.TimeMs == 1000);
        var row2000 = report.AnchoredEvents.Single(e => e.TimeMs == 2000);
        var row6000 = report.AnchoredEvents.Single(e => e.TimeMs == 6000);

        Assert.Equal(row1000.QuerySignature, row2000.QuerySignature);
        Assert.Equal(0, row2000.ComparableDonorCount);
        Assert.Equal(1, row2000.RejectedSameSignatureByForbiddenIdentityOrEndpointCount);
        Assert.Equal(P3CContextState.NoComparableDonors, row2000.ContextState);

        Assert.Equal(2, row6000.ComparableDonorCount);
        Assert.Equal(0, row6000.RejectedSameSignatureByForbiddenIdentityOrEndpointCount);
        Assert.True(row6000.UniquePredictionMatchesTarget);

        // Verify independent auditor catches injected contaminated, future, and cross-chart donors.
        var foreignChart = BuildChart(4, ManiaObject.Ln(0, 100, 300));
        var foreignRow = P3CObservation.Observe(foreignChart).AnchoredEvents[0];

        var cleanAudit = P3CObservation.AuditAcceptedDonors(row6000, [row1000, row2000]);
        Assert.Equal(0, cleanAudit.TotalViolations);

        var dirtyAudit = P3CObservation.AuditAcceptedDonors(row2000, [row1000, row6000, foreignRow]);
        Assert.Equal(1, dirtyAudit.SharedObjectIdentityLeakageCount);
        Assert.True(dirtyAudit.ForbiddenEndpointLeakageCount >= 1);
        Assert.Equal(1, dirtyAudit.FutureOrSameTimeLeakageCount);
        Assert.Equal(1, dirtyAudit.CrossChartLeakageCount);
    }

    [Fact]
    public void EvidenceVsGeometry_SeparatesSupportedLegalIllegalAndUnsupportedLegalLanes()
    {
        // 4K chart: donor at t=1000 has H={0} and tap {2}.
        // Target at t=3000 has H={0} and tap {2}: native legal lanes G = {1, 2, 3}, evidence E = {2}.
        var chart = BuildChart(
            4,
            ManiaObject.Ln(0, 1000, 1500), ManiaObject.Tap(2, 1000),
            ManiaObject.Ln(0, 3000, 3500), ManiaObject.Tap(2, 3000));

        var nativeReport = P3CObservation.Observe(chart, P3CQueryMode.ExplicitPhase, "adv-ev-geo-native");
        var nativeRow = nativeReport.AnchoredEvents.Single(e => e.TimeMs == 3000);
        Assert.Equal<int>([2], nativeRow.EvidenceTapLanes);
        Assert.Equal<int>([1, 2, 3], nativeRow.GeometricallyLegalTapLanes);
        Assert.Equal<int>([2], nativeRow.EvidenceLegalIntersectionLanes);
        Assert.Empty(nativeRow.EvidenceIllegalTapLanes);
        Assert.Equal<int>([1, 3], nativeRow.GeometryOnlyUnsupportedTapLanes);
        Assert.True(nativeRow.UniquePredictionMatchesTarget);

        // Restricted geometry control at t=3000 where lane 2 is geometrically blocked (only {1, 3} legal):
        // Evidence E={2} disagrees with Geometry G={1,3} -> EvidenceIllegalTapLanes=[2] and prediction rejected!
        var constrainedReport = P3CObservation.Observe(
            chart,
            P3CQueryMode.ExplicitPhase,
            "adv-ev-geo-constrained",
            customLegalTapEvaluator: (time, _) => time == 3000 ? [1, 3] : [1, 2, 3]);
        var constrainedRow = constrainedReport.AnchoredEvents.Single(e => e.TimeMs == 3000);
        Assert.Equal<int>([2], constrainedRow.EvidenceTapLanes);
        Assert.Equal<int>([1, 3], constrainedRow.GeometricallyLegalTapLanes);
        Assert.Empty(constrainedRow.EvidenceLegalIntersectionLanes);
        Assert.Equal<int>([2], constrainedRow.EvidenceIllegalTapLanes);
        Assert.False(constrainedRow.UniquePredictionMatchesTarget);
        Assert.True(constrainedRow.UniquePredictionWrongForTarget);
    }

    [Fact]
    public void ExplicitPhaseVsReleaseOmittedControls_SamePopulationAndTarget_ResolvesPhaseDependentTapResponses()
    {
        // Synthetic 4K fixture with 3 disjoint blocks. Within each block, three instants share
        // identical occupied lanes {0, 1}:
        // - Sub-case A (Release on 0 + Head on 1): O_prev={0}, R={0}, I={}, H={1}, O_post={1} -> Tap {2}
        // - Sub-case B (Interior on 0 + Head on 1): O_prev={0}, R={}, I={0}, H={1}, O_post={0,1} -> Tap {3}
        // - Sub-case C (Head on 0 + Head on 1): O_prev={}, R={}, I={}, H={0,1}, O_post={0,1} -> Explicit no tap []
        //Notice A and B even share identical O_prev={0} and H={1}, differing ONLY in whether lane 0 releases!
        var objects = new List<ManiaObject>();
        for (var block = 0; block < 3; block++)
        {
            var baseT = 1000 + block * 10_000;

            // Sub-case A at baseT + 1000
            objects.Add(ManiaObject.Ln(0, baseT, baseT + 1000));
            objects.Add(ManiaObject.Ln(1, baseT + 1000, baseT + 1500));
            objects.Add(ManiaObject.Tap(2, baseT + 1000));

            // Sub-case B at baseT + 3500
            objects.Add(ManiaObject.Ln(0, baseT + 3000, baseT + 4500));
            objects.Add(ManiaObject.Ln(1, baseT + 3500, baseT + 4000));
            objects.Add(ManiaObject.Tap(3, baseT + 3500));

            // Sub-case C at baseT + 6000
            objects.Add(ManiaObject.Ln(0, baseT + 6000, baseT + 6500));
            objects.Add(ManiaObject.Ln(1, baseT + 6000, baseT + 6500));
        }

        var chart = BuildChart(4, [.. objects]);
        var cmp = P3CObservation.ComparePhaseAgainstReleaseControls(chart, "p3c-phase-vs-controls");

        output.WriteLine($"[AG3-04-CMP] Mode=ExplicitPhase      pop={cmp.ExplicitPhase.AnchoredPopulationEvents} noDonor={cmp.ExplicitPhase.NoComparableDonors} emptyUnique={cmp.ExplicitPhase.ExplicitEmptyTapUnique} tapUnique={cmp.ExplicitPhase.UniqueNonEmptyTap} competing={cmp.ExplicitPhase.CompetingAlternatives} uniqueMatch={cmp.ExplicitPhase.UniqueMatchesTarget} uniqueWrong={cmp.ExplicitPhase.UniqueWrongForTarget}");
        output.WriteLine($"[AG3-04-CMP] Mode=ReleaseBlind       pop={cmp.ReleaseBlindControl.AnchoredPopulationEvents} noDonor={cmp.ReleaseBlindControl.NoComparableDonors} emptyUnique={cmp.ReleaseBlindControl.ExplicitEmptyTapUnique} tapUnique={cmp.ReleaseBlindControl.UniqueNonEmptyTap} competing={cmp.ReleaseBlindControl.CompetingAlternatives} uniqueMatch={cmp.ReleaseBlindControl.UniqueMatchesTarget} uniqueWrong={cmp.ReleaseBlindControl.UniqueWrongForTarget}");
        output.WriteLine($"[AG3-04-CMP] Mode=InclusiveOccupancy pop={cmp.InclusiveOccupancyControl.AnchoredPopulationEvents} noDonor={cmp.InclusiveOccupancyControl.NoComparableDonors} emptyUnique={cmp.InclusiveOccupancyControl.ExplicitEmptyTapUnique} tapUnique={cmp.InclusiveOccupancyControl.UniqueNonEmptyTap} competing={cmp.InclusiveOccupancyControl.CompetingAlternatives} uniqueMatch={cmp.InclusiveOccupancyControl.UniqueMatchesTarget} uniqueWrong={cmp.InclusiveOccupancyControl.UniqueWrongForTarget}");

        Assert.True(cmp.SamePopulationAndTargetResponses);
        Assert.Equal(cmp.ExplicitPhase.AnchoredPopulationEvents, cmp.ReleaseBlindControl.AnchoredPopulationEvents);
        Assert.Equal(cmp.ExplicitPhase.AnchoredPopulationEvents, cmp.InclusiveOccupancyControl.AnchoredPopulationEvents);

        // ExplicitPhase resolves later blocks uniquely without false competition, whereas ReleaseBlind and InclusiveOccupancy lose unique matches to phase-conflated competition or wrong single-donor matches.
        Assert.True(cmp.ExplicitPhase.UniqueMatchesTarget > cmp.ReleaseBlindControl.UniqueMatchesTarget);
        Assert.True(cmp.ReleaseBlindControl.UniqueMatchesTarget >= cmp.InclusiveOccupancyControl.UniqueMatchesTarget);
        Assert.True(cmp.ReleaseBlindControl.CompetingAlternatives > cmp.ExplicitPhase.CompetingAlternatives);
        Assert.True(cmp.InclusiveOccupancyControl.CompetingAlternatives > cmp.ExplicitPhase.CompetingAlternatives);
    }

    [Fact]
    public void StratifiedPermutationControl_PreparedDeterministicallyWithZeroGeometryViolationsAndNoCorpusClaim()
    {
        var objects = new List<ManiaObject>();
        for (var block = 0; block < 4; block++)
        {
            var baseT = 1000 + block * 10_000;
            objects.Add(ManiaObject.Ln(0, baseT, baseT + 1000));
            objects.Add(ManiaObject.Ln(1, baseT + 1000, baseT + 1500));
            objects.Add(ManiaObject.Tap(2, baseT + 1000));

            objects.Add(ManiaObject.Ln(0, baseT + 3000, baseT + 4500));
            objects.Add(ManiaObject.Ln(1, baseT + 3500, baseT + 4000));
            objects.Add(ManiaObject.Tap(3, baseT + 3500));

            objects.Add(ManiaObject.Ln(0, baseT + 6000, baseT + 6500));
            objects.Add(ManiaObject.Ln(1, baseT + 6000, baseT + 6500));
        }

        var chart = BuildChart(4, [.. objects]);
        var perm1 = P3CObservation.RunStratifiedPermutationControl(chart, draws: 200, new SeededRandom(20260903), P3CQueryMode.ExplicitPhase, "p3c-perm-fixture");
        var perm2 = P3CObservation.RunStratifiedPermutationControl(chart, draws: 200, new SeededRandom(20260903), P3CQueryMode.ExplicitPhase, "p3c-perm-fixture");

        output.WriteLine($"[AG3-04-PERM] authority={perm1.AuthorityNotice} draws={perm1.DrawsExecuted} pop={perm1.AnchoredPopulationEvents} strata={perm1.TotalInclusiveStrata} exchStrata={perm1.ExchangeableStrataCount} exchEvents={perm1.ExchangeableEventCount} observedMatches={perm1.ObservedExactUniqueMatches} meanPermMatches={perm1.MeanPermutedExactUniqueMatches:F2} range=[{perm1.MinPermutedExactUniqueMatches}..{perm1.MaxPermutedExactUniqueMatches}] geObs={perm1.DrawsGreaterOrEqualObserved} geoViolations={perm1.PermutationGeometryViolationCount}");

        Assert.True(perm1.IsSyntheticFixtureOnly);
        Assert.Equal(P3CObservation.SyntheticAuthorityNotice, perm1.AuthorityNotice);
        Assert.True(perm1.ClockPreservedAcrossDraws);
        Assert.True(perm1.MarginalResponsesPreservedAcrossDraws);
        Assert.Equal(0, perm1.PermutationGeometryViolationCount);
        Assert.Equal(perm1.MeanPermutedExactUniqueMatches, perm2.MeanPermutedExactUniqueMatches);
        Assert.Equal(perm1.DrawsGreaterOrEqualObserved, perm2.DrawsGreaterOrEqualObserved);
        Assert.True(perm1.ObservedExactUniqueMatches > perm1.MeanPermutedExactUniqueMatches);
    }
}
