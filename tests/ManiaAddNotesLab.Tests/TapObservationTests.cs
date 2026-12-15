using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.Tests;

public sealed class TapObservationTests
{
    private static ManiaChart Chart(int keyCount, params (int Time, int Lane)[] heads) => new()
    {
        KeyCount = keyCount,
        Lines = [],
        TimingPoints = [new TimingPoint(0, 500)],
        OriginalObjects = heads.Select((h, i) => ManiaObject.Tap(h.Lane, h.Time, sequence: i)).ToArray()
    };

    private static ManiaChart Chart4K(params (int Time, int Lane)[] heads) => Chart(4, heads);

    // Antigravity fixtures with the real geometry callback. Only explicit
    // negative controls inject extra lane exclusions.
    private static Func<TapHeadShadow.Observation, (int[] Legal, int? StrictLane)> Selector(
        ManiaChart chart, Func<int, int, bool>? isBlockedOverride = null,
        List<int>? observedCallbackTimes = null)
    {
        var safety = new TapSafety(chart);
        return row =>
        {
            observedCallbackTimes?.Add(row.Time);
            var result = safety.Review(row);
            if (isBlockedOverride is null) return result;
            var legal = result.Legal.Where(lane => !isBlockedOverride(row.Time, lane)).ToArray();
            return (legal, TapSafety.Strict(row.Alternatives.Select(a => a.Key.CompletionLane).ToHashSet(), legal));
        };
    }

    [Fact]
    public void ZeroEligibleEvents_DistinguishesNoDonorsEmptyAlternativesAndEmptyChart()
    {
        // 1. Only single taps: zero earlier chord donors anywhere.
        var noDonorsChart = Chart4K((0, 0), (100, 1), (200, 2));
        var noDonorsReport = TapObservation.Observe(noDonorsChart, Selector(noDonorsChart), chartId: "zero-nodonors");
        Assert.Equal(TapChartStatus.Evaluated, noDonorsReport.Status);
        Assert.Equal(TapChartObservationalOutcome.NoEligibleEvents, noDonorsReport.Outcome);
        Assert.Empty(noDonorsReport.IntegrityFailures);
        Assert.Equal(0, noDonorsReport.UEligibleEvents);
        Assert.Equal(3, noDonorsReport.EventsWithoutCompletionContext);
        Assert.Equal(3, noDonorsReport.EventsWithNoEarlierDonors);
        Assert.Equal(0, noDonorsReport.EventsWithEmptyAlternativesDespiteDonors);
        Assert.Equal(3, noDonorsReport.Abstentions.NoEarlierChordDonors);

        // 2. Earlier chord donor [1,2] exists at t=100, but t=200 has [0] (unmatched reduced state -> empty E despite donors).
        var unmatchedDonorsChart = Chart4K((100, 1), (100, 2), (200, 0), (300, 3));
        var unmatchedReport = TapObservation.Observe(unmatchedDonorsChart, Selector(unmatchedDonorsChart), chartId: "zero-unmatched");
        Assert.Equal(TapChartStatus.Evaluated, unmatchedReport.Status);
        Assert.Equal(TapChartObservationalOutcome.NoEligibleEvents, unmatchedReport.Outcome);
        Assert.Empty(unmatchedReport.IntegrityFailures);
        Assert.Equal(0, unmatchedReport.UEligibleEvents);
        Assert.Equal(1, unmatchedReport.EventsWithNoEarlierDonors); // t=100 has 0 earlier donors
        Assert.Equal(2, unmatchedReport.EventsWithEmptyAlternativesDespiteDonors); // t=200 and t=300 have 1 earlier donor [1,2]
        Assert.Equal(2, unmatchedReport.Abstentions.EmptyAlternativesDespiteDonors);

        // 3. Empty tap-only chart: 0 original events, valid evaluated run with NoInRangeEvents.
        var emptyChart = Chart4K();
        var emptyReport = TapObservation.Observe(emptyChart, Selector(emptyChart), chartId: "zero-empty");
        Assert.Equal(TapChartStatus.Evaluated, emptyReport.Status);
        Assert.Equal(TapChartObservationalOutcome.NoInRangeEvents, emptyReport.Outcome);
        Assert.Empty(emptyReport.IntegrityFailures);
        Assert.Equal(0, emptyReport.UEligibleEvents);
        Assert.Equal(0, emptyReport.ExecutedQueries);
    }

    [Fact]
    public void SingleEligibleEvent_RecordsWitnessIntersectionAndContrast()
    {
        // [0,2] at t=100 teaches lane 2 for [0] at t=200; [0,3] at t=300 is after t=200 and cannot contaminate t=200.
        var chart = Chart4K((100, 0), (100, 2), (200, 0), (300, 0), (300, 3));
        var report = TapObservation.Observe(chart, Selector(chart), chartId: "single-eligible");

        Assert.Equal(TapChartStatus.Evaluated, report.Status);
        Assert.Equal(TapChartObservationalOutcome.EligibleWithContrast, report.Outcome);
        Assert.Equal(4, report.Keymode);
        Assert.Equal(5, report.OriginalObjectCount);
        Assert.Equal(3, report.OriginalEventCount);
        Assert.Equal(3, report.ExecutedQueries);
        Assert.Equal(1, report.UEligibleEvents);
        Assert.Equal(1, report.ControlCAvailableEvents);
        Assert.Equal(1, report.UAndCCanDifferEvents);
        Assert.Equal(0, report.UAndCIdenticalForcedEvents);

        var eligibleRow = Assert.Single(report.Rows, r => r.IsEligibleForU);
        Assert.Equal(200, eligibleRow.TimeMs);
        Assert.Equal(2, eligibleRow.StrictLaneU);
        Assert.Equal<int>([2], eligibleRow.EvidenceLanes);
        Assert.Equal<int>([1, 2, 3], eligibleRow.LegalLanes);
        Assert.Equal<int>([2], eligibleRow.EvidenceLegalIntersectionLanes);
        Assert.Equal<int>([1, 3], eligibleRow.ControlDistinctFromULanes);
        Assert.True(eligibleRow.CanUAndCDiffer);
        Assert.False(eligibleRow.AreUAndCIdenticalForced);
        Assert.Equal(TapAbstentionCause.NoneEligibleForU, eligibleRow.AbstentionCause);
    }

    [Fact]
    public void MultipleEligibleEvents_TracksWitnessMultiplicityRelationsAndSaturatedEvent()
    {
        var chart = Chart4K(
            (100, 0), (100, 2), // donor 1 for [0]->2
            (200, 0), (200, 2), // donor 2 for [0]->2 (multiplicity = 2, still 1 distinct alternative)
            (300, 0),           // eligible #1: U=2 with 2 witnesses
            (350, 1), (350, 3), // donor 1 for [1]->3
            (400, 1),           // eligible #2: U=3 with 1 witness
            (500, 0), (500, 1), (500, 2), (500, 3), // saturated 4K chord: |G|==0, |E|==0
            (600, 0));          // eligible #3: U=2 with 2 witnesses ([0,1,2,3] reduces to 3-chords, not [0])

        var report = TapObservation.Observe(chart, Selector(chart), chartId: "multi-eligible");

        Assert.Equal(TapChartStatus.Evaluated, report.Status);
        Assert.Equal(3, report.UEligibleEvents);
        Assert.Equal(3, report.SingleAlternativeEvents);
        Assert.Equal(0, report.CompetingAlternativeEvents);
        Assert.Equal(1, report.SaturatedEvents);
        Assert.Equal(1, report.ZeroLegalLaneEvents);
        Assert.Equal(1, report.Abstentions.SaturatedEvent);
        Assert.Equal(2, report.DistinctAlternativeRelationCount); // K:4|T:0|L:|C:2:TapHead and K:4|T:1|L:|C:3:TapHead
        Assert.Equal(2, report.AlternativesWithMultipleWitnesses); // t=300 and t=600
        Assert.Equal(2, report.MaxWitnessMultiplicity);
        Assert.Equal(5, report.TotalWitnessReferences); // 2 + 1 + 2

        var row300 = report.Rows.Single(r => r.TimeMs == 300);
        Assert.Equal(1, row300.DistinctAlternativeCount);
        Assert.Equal(2, row300.TotalWitnessReferences);
        Assert.Equal<int>([100, 200], Assert.Single(row300.Alternatives).WitnessHeadTimes);

        var row500 = report.Rows.Single(r => r.TimeMs == 500);
        Assert.True(row500.IsHeadSaturated);
        Assert.True(row500.IsGeometrySaturated);
        Assert.Equal(TapAbstentionCause.SaturatedEvent, row500.AbstentionCause);
    }

    [Fact]
    public void CompetingAlternatives_AbstainsWithoutBackoffAndNeverAttributesContradiction()
    {
        var chart = Chart4K(
            (100, 0), (100, 2),
            (200, 0), (200, 3),
            (300, 0),  // E={2,3}, G={1,2,3} -> E∩G={2,3} (multiple legal competitors)
            (400, 0),  // E={2,3}, G={1,3}   -> E∩G={3}   (1 illegal competitor, no backoff!)
            (500, 0)); // E={2,3}, G={1}     -> E∩G={}    (all competitors illegal)

        var selector = Selector(chart, isBlockedOverride: (time, lane) =>
            (time == 400 && lane == 2)
            || (time == 500 && lane is 2 or 3));

        var report = TapObservation.Observe(chart, selector, chartId: "competition-cases");

        Assert.Equal(TapChartStatus.Evaluated, report.Status);
        Assert.Equal(0, report.UEligibleEvents);
        Assert.Equal(3, report.CompetingAlternativeEvents);
        Assert.Equal(1, report.Abstentions.CompetingAlternativesMultipleLegal);
        Assert.Equal(1, report.Abstentions.CompetingAlternativesSingleLegalNoBackoff);
        Assert.Equal(1, report.Abstentions.CompetingAlternativesAllIllegal);

        var row400 = report.Rows.Single(r => r.TimeMs == 400);
        Assert.Equal<int>([2, 3], row400.EvidenceLanes);
        Assert.Equal<int>([1, 3], row400.LegalLanes);
        Assert.Equal<int>([3], row400.EvidenceLegalIntersectionLanes);
        Assert.False(row400.IsEligibleForU);
        Assert.Equal(TapAbstentionCause.CompetingAlternativesSingleLegalNoBackoff, row400.AbstentionCause);

        var serialized = TapObservation.SerializeJson(report);
        Assert.DoesNotContain("contradiction", serialized, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SupportedButIllegalAlternative_PreservesEvidenceAndDistinguishesFromEmptyAlternatives()
    {
        var chart = Chart4K((100, 0), (100, 2), (200, 0));
        var selector = Selector(chart, isBlockedOverride: (time, lane) => time == 200 && lane == 2);

        var report = TapObservation.Observe(chart, selector, chartId: "illegal-single");

        Assert.Equal(TapChartStatus.Evaluated, report.Status);
        Assert.Empty(report.IntegrityFailures);
        Assert.Equal(0, report.UEligibleEvents);
        Assert.Equal(1, report.SingleAlternativeEvents);
        Assert.Equal(0, report.EventsWithEmptyAlternativesDespiteDonors);
        Assert.Equal(1, report.Abstentions.SingleAlternativeIllegal);

        var row200 = report.Rows.Single(r => r.TimeMs == 200);
        Assert.Equal<int>([2], row200.EvidenceLanes);
        Assert.Equal<int>([1, 3], row200.LegalLanes);
        Assert.Empty(row200.EvidenceLegalIntersectionLanes);
        var alt = Assert.Single(row200.Alternatives);
        Assert.Equal(2, alt.CompletionLane);
        Assert.False(alt.IsGeometricallyLegal);
        Assert.Equal(1, alt.WitnessCount);
    }

    [Fact]
    public void IdenticalUAndCForced_VersusContrastPossibleCases_UnderCanonicalGeometry()
    {
        // Pure canonical 4K geometry:
        // t=100: [0,1,2,3] teaches 3-chord -> 4th lane completions.
        // t=200: [0,1,2] has E=[3] and canonical G=[3] (|G|==1), so U=3 and C is forced to choose 3 (no contrast!).
        var forcedChart = Chart4K(
            (100, 0), (100, 1), (100, 2), (100, 3),
            (200, 0), (200, 1), (200, 2));

        var forcedReport = TapObservation.Observe(forcedChart, Selector(forcedChart), chartId: "u-eq-c-only");
        Assert.Equal(TapChartObservationalOutcome.EligibleWithoutContrast, forcedReport.Outcome);
        Assert.Equal(1, forcedReport.UEligibleEvents);
        Assert.Equal(1, forcedReport.ControlCAvailableEvents);
        Assert.Equal(1, forcedReport.UAndCIdenticalForcedEvents);
        Assert.Equal(0, forcedReport.UAndCCanDifferEvents);

        var forcedRow = forcedReport.Rows.Single(r => r.TimeMs == 200);
        Assert.Equal(3, forcedRow.StrictLaneU);
        Assert.Equal<int>([3], forcedRow.ControlCandidatePoolLanes);
        Assert.Empty(forcedRow.ControlDistinctFromULanes);
        Assert.True(forcedRow.AreUAndCIdenticalForced);
        Assert.False(forcedRow.CanUAndCDiffer);

        // Combined chart with both forced-identical (t=200) and contrast-possible (t=300 and 400).
        var mixedChart = Chart4K(
            (100, 0), (100, 1), (100, 2), (100, 3),
            (200, 0), (200, 1), (200, 2),
            (300, 0), (300, 2),
            (400, 0));

        var mixedReport = TapObservation.Observe(mixedChart, Selector(mixedChart), chartId: "u-c-mixed");
        Assert.Equal(TapChartObservationalOutcome.EligibleWithContrast, mixedReport.Outcome);
        // The earlier [0,1,2] also completes [0,2] at 300 via lane 1.
        Assert.Equal(1, mixedReport.Rows.Single(r => r.TimeMs == 300).StrictLaneU);
        Assert.Equal(3, mixedReport.UEligibleEvents);
        Assert.Equal(3, mixedReport.ControlCAvailableEvents);
        Assert.Equal(1, mixedReport.UAndCIdenticalForcedEvents);
        Assert.Equal(2, mixedReport.UAndCCanDifferEvents);
    }

    [Fact]
    public void ClosedRangeAndEarlierOutOfRangeDonors_IncludeBoundariesUsePrefixAndExcludeFuture()
    {
        var chart = Chart4K(
            (50, 0), (50, 2),   // pre-range donor #1
            (199, 0), (199, 2), // pre-range donor #2 (just outside startMs=200)
            (200, 0),           // lower closed boundary: included, sees 2 pre-range witnesses
            (250, 1),           // inside range: unmatched
            (300, 0),           // upper closed boundary: included, sees 2 pre-range witnesses
            (301, 0), (301, 3), // post-range chord (just outside endMs=300): excluded and cannot teach t<=300
            (400, 0));          // post-range event: excluded

        var callbackTimes = new List<int>();
        var selector = Selector(chart, observedCallbackTimes: callbackTimes);
        var report = TapObservation.Observe(chart, selector, startMs: 200, endMs: 300, chartId: "closed-range");

        Assert.Equal<int>([200, 250, 300], callbackTimes);
        Assert.Equal(7, report.OriginalEventCount);
        Assert.Equal(7, report.WholeChartShadowQueries);
        Assert.Equal(3, report.InRangeEventCount);
        Assert.Equal(4, report.OutOfRangeEventCount);
        Assert.Equal(3, report.ExecutedQueries);
        Assert.Equal(2, report.UEligibleEvents);
        Assert.Equal(2, report.InRangeEventsWithPreRangeWitnesses);
        Assert.Equal(4, report.PreRangeWitnessReferenceCount);

        Assert.Throws<ArgumentException>(() =>
            TapObservation.Observe(chart, selector, startMs: 301, endMs: 300));
    }
}
