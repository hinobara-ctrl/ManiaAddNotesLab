using System.Collections.Immutable;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManiaAddNotesLab.Core;

internal enum P3CQueryMode
{
    ExplicitPhase,
    ReleaseBlindControl,
    InclusiveOccupancyControl
}

internal enum P3CLnInstantPhase
{
    Release,
    Interior,
    IncomingHead
}

internal enum P3CContextState
{
    NoComparableDonors,
    AllDonorsExplicitEmptyTap,
    UniqueNonEmptyTapAlternative,
    CompetingTapAlternatives
}

internal sealed record P3CLnSpan(
    OriginalObservationId Id,
    int Lane,
    int StartTimeMs,
    int EndTimeMs,
    decimal StartBeat,
    decimal EndBeat);

internal sealed record P3CTapPoint(
    OriginalObservationId Id,
    int Lane,
    int TimeMs,
    decimal Beat);

internal sealed record P3CLnPhaseState(
    ImmutableArray<int> OPrevLanes,
    ImmutableArray<int> ReleaseLanes,
    ImmutableArray<int> IncomingHeadLanes,
    ImmutableArray<int> InteriorLanes,
    ImmutableArray<int> OPostLanes,
    ImmutableArray<int> InclusiveOccupiedLanes,
    ImmutableArray<P3CLnSpan> OPrevMembers,
    ImmutableArray<P3CLnSpan> ReleaseMembers,
    ImmutableArray<P3CLnSpan> IncomingHeadMembers,
    ImmutableArray<P3CLnSpan> InteriorMembers,
    ImmutableArray<P3CLnSpan> OPostMembers)
{
    public bool VerifyAlgebraicIdentity()
    {
        var prevMinusR = OPrevLanes.Except(ReleaseLanes).Order().ToArray();
        if (!prevMinusR.SequenceEqual(InteriorLanes))
            return false;
        var postExpected = prevMinusR.Union(IncomingHeadLanes).Order().ToArray();
        if (!postExpected.SequenceEqual(OPostLanes))
            return false;

        var prevIds = OPrevMembers.Select(m => m.Id).ToHashSet();
        var rIds = ReleaseMembers.Select(m => m.Id).ToHashSet();
        if (!rIds.IsSubsetOf(prevIds))
            return false;
        prevIds.ExceptWith(rIds);
        var iIds = InteriorMembers.Select(m => m.Id).ToHashSet();
        if (!prevIds.SetEquals(iIds))
            return false;
        var postIdsExpected = new HashSet<OriginalObservationId>(prevIds);
        postIdsExpected.UnionWith(IncomingHeadMembers.Select(m => m.Id));
        return postIdsExpected.SetEquals(OPostMembers.Select(m => m.Id));
    }
}

internal sealed record P3CTapLnPairObservation(
    int TimeMs,
    decimal Beat,
    OriginalObservationId TapId,
    int TapLane,
    OriginalObservationId LnId,
    int LnLane,
    P3CLnInstantPhase LnPhase,
    int LnStartTimeMs,
    int LnEndTimeMs);

internal sealed record P3CTapResponseAlternative(
    string ResponseSignature,
    ImmutableArray<int> TapLanes,
    int DonorMultiplicity,
    bool IsExplicitEmptyTap,
    bool IsGeometricallyLegalAtTarget,
    ImmutableArray<int> DonorTimesMs);

internal sealed record P3CLaneEvidenceMultiplicity(
    int Lane,
    int DonorWitnessMultiplicity,
    bool IsGeometricallyLegal);

internal sealed record P3CEventObservationRow(
    string ChartId,
    string ChartFingerprint,
    P3CQueryMode QueryMode,
    int AnchoredIndex,
    int TimeMs,
    decimal Beat,
    int Keymode,
    string QuerySignature,
    P3CLnPhaseState Phase,
    ImmutableArray<P3CTapPoint> SimultaneousTaps,
    ImmutableArray<int> SimultaneousTapLanes,
    bool IsExplicitNoTapExposure,
    string ObservedTargetResponseSignature,
    int ComparableDonorCount,
    int RejectedSameSignatureByForbiddenIdentityOrEndpointCount,
    int TotalDonorWitnessMultiplicity,
    P3CContextState ContextState,
    ImmutableArray<P3CTapResponseAlternative> Alternatives,
    ImmutableArray<P3CLaneEvidenceMultiplicity> MarginalLaneEvidence,
    ImmutableArray<int> EvidenceTapLanes,
    ImmutableArray<int> GeometricallyLegalTapLanes,
    ImmutableArray<int> EvidenceLegalIntersectionLanes,
    ImmutableArray<int> EvidenceIllegalTapLanes,
    ImmutableArray<int> GeometryOnlyUnsupportedTapLanes,
    bool UniquePredictionMatchesTarget,
    bool UniquePredictionWrongForTarget,
    bool TargetSupportedAmongCompeting,
    int EventTapLnPairCount);

internal sealed record P3CDenominators(
    int Keymode,
    int OriginalTotalObjects,
    int OriginalLongNoteObjects,
    int OriginalTapObjects,
    int TotalDistinctObjectTimestamps,
    int AnchoredClockEvents,
    int AnchoredEventsWithTaps,
    int AnchoredEventsWithoutTaps,
    int UnanchoredTapOnlyEvents,
    int AnchoredTapObjects,
    int UnanchoredTapObjects,
    int ExecutedAnchoredQueries,
    int EventsWithNoComparableDonors,
    int EventsWithForbiddenDonorRejections,
    int EventsWithExplicitEmptyTapDonorsOnly,
    int EventsWithUniqueNonEmptyTapAlternative,
    int EventsWithCompetingTapAlternatives,
    int EventsUniquePredictionMatchesTarget,
    int EventsUniquePredictionWrongForTarget,
    int EventsTargetSupportedAmongCompeting,
    int TotalTapLnPairs,
    int ReleaseTapLnPairs,
    int InteriorTapLnPairs,
    int IncomingHeadTapLnPairs);

internal sealed record P3CChartObservationReport(
    string SchemaVersion,
    string ChartId,
    string ChartFingerprint,
    P3CQueryMode QueryMode,
    bool ClockSurvivesAllAnchoredTapRemovals,
    bool AllPhaseIdentitiesVerified,
    P3CDenominators Denominators,
    ImmutableArray<P3CEventObservationRow> AnchoredEvents,
    ImmutableArray<int> UnanchoredTapOnlyTimesMs,
    ImmutableArray<P3CTapLnPairObservation> TapLnPairs);

internal sealed record P3CDonorHygieneAudit(
    int FutureOrSameTimeLeakageCount,
    int SharedObjectIdentityLeakageCount,
    int ForbiddenEndpointLeakageCount,
    int CrossChartLeakageCount)
{
    public int TotalViolations =>
        FutureOrSameTimeLeakageCount
        + SharedObjectIdentityLeakageCount
        + ForbiddenEndpointLeakageCount
        + CrossChartLeakageCount;
}

internal sealed record P3CModeComparisonRow(
    P3CQueryMode Mode,
    int AnchoredPopulationEvents,
    int NoComparableDonors,
    int ExplicitEmptyTapUnique,
    int UniqueNonEmptyTap,
    int CompetingAlternatives,
    int UniqueMatchesTarget,
    int UniqueWrongForTarget,
    int CompetingSupportingTarget);

internal sealed record P3CPhaseControlComparisonReport(
    string ChartId,
    string ChartFingerprint,
    bool SamePopulationAndTargetResponses,
    P3CModeComparisonRow ExplicitPhase,
    P3CModeComparisonRow ReleaseBlindControl,
    P3CModeComparisonRow InclusiveOccupancyControl);

internal sealed record P3CPermutationControlResult(
    string AuthorityNotice,
    bool IsSyntheticFixtureOnly,
    string ChartId,
    P3CQueryMode QueryMode,
    int AnchoredPopulationEvents,
    int TotalInclusiveStrata,
    int ExchangeableStrataCount,
    int ExchangeableEventCount,
    int SingletonStratumEventCount,
    int DrawsExecuted,
    int ObservedExactUniqueMatches,
    double MeanPermutedExactUniqueMatches,
    int MinPermutedExactUniqueMatches,
    int MaxPermutedExactUniqueMatches,
    int DrawsGreaterOrEqualObserved,
    bool ClockPreservedAcrossDraws,
    bool MarginalResponsesPreservedAcrossDraws,
    int PermutationGeometryViolationCount);

// P3.C.0 minimal executable Rice-LN observational instrument.
// Uses the union of original LN heads and LN releases as an independent clock,
// enforces O_post = (O_prev - R) U H, uses zero future release features and zero ms tolerances.
internal static class P3CObservation
{
    public const string SchemaVersion = "p3c0-rice-ln-observation.1";
    public const string SyntheticAuthorityNotice = "SYNTHETIC_FIXTURE_ONLY_NO_REAL_CORPUS_RATE_AUTHORITY";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string SerializeJson<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    public static P3CChartObservationReport Observe(
        ManiaChart chart,
        P3CQueryMode queryMode = P3CQueryMode.ExplicitPhase,
        string? chartId = null,
        Func<int, decimal, ImmutableArray<int>>? customLegalTapEvaluator = null)
    {
        RequireValidOriginalChart(chart);

        return TapHeadShadow.Invariant(() =>
        {
            var fingerprint = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
            var resolvedId = string.IsNullOrWhiteSpace(chartId) ? $"p3c-{fingerprint[..12]}" : chartId;
            var timeline = new BeatTimeline(chart.TimingPoints);
            var keys = chart.KeyCount;

            var allObservations = chart.OriginalObjects
                .Select((obj, idx) => (Obj: obj, Id: new OriginalObservationId(idx), StartBeat: timeline.ToBeatDecimal(obj.StartTime),
                    EndBeat: obj.Type == ManiaObjectType.LongNote ? timeline.ToBeatDecimal(obj.EndTime!.Value) : timeline.ToBeatDecimal(obj.StartTime)))
                .ToArray();

            // Enforce exact canonical beat-millisecond bijection on all observed timestamps (zero arbitrary ms tolerance).
            foreach (var time in allObservations
                         .SelectMany(x => x.Obj.Type == ManiaObjectType.LongNote
                             ? new[] { x.Obj.StartTime, x.Obj.EndTime!.Value }
                             : [x.Obj.StartTime])
                         .Distinct()
                         .Order())
            {
                var beat = timeline.ToBeatDecimal(time);
                if (timeline.ToTimeMilliseconds(beat) != time)
                    throw new InvalidDataException($"Non-bijective canonical timestamp at {time} ms.");
            }

            var lns = allObservations
                .Where(x => x.Obj.Type == ManiaObjectType.LongNote)
                .Select(x => new P3CLnSpan(x.Id, x.Obj.Lane, x.Obj.StartTime, x.Obj.EndTime!.Value, x.StartBeat, x.EndBeat))
                .OrderBy(x => x.StartTimeMs)
                .ThenBy(x => x.Lane)
                .ThenBy(x => x.Id.Value)
                .ToArray();

            var taps = allObservations
                .Where(x => x.Obj.Type == ManiaObjectType.Tap)
                .Select(x => new P3CTapPoint(x.Id, x.Obj.Lane, x.Obj.StartTime, x.StartBeat))
                .OrderBy(x => x.TimeMs)
                .ThenBy(x => x.Lane)
                .ThenBy(x => x.Id.Value)
                .ToArray();

            // Independent P3.C.0 clock: union of original LN heads and original LN releases ONLY.
            var anchoredClock = ComputeIndependentLnClock(chart.OriginalObjects);
            var clockSet = anchoredClock.ToHashSet();

            var tapsByTime = taps
                .GroupBy(t => t.TimeMs)
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray());

            var unanchoredTapTimes = tapsByTime.Keys
                .Where(t => !clockSet.Contains(t))
                .Order()
                .ToImmutableArray();
            var unanchoredTapObjectCount = unanchoredTapTimes.Sum(t => tapsByTime[t].Length);

            // Verify clock invariance when removing all taps at every anchored event (or all taps globally).
            var tapFreeChartObjects = chart.OriginalObjects.Where(o => o.Type != ManiaObjectType.Tap).ToArray();
            var clockSurvivesTapRemoval = anchoredClock.SequenceEqual(ComputeIndependentLnClock(tapFreeChartObjects));

            // Precompute anchored event structural snapshots.
            var snapshots = new AnchoredSnapshot[anchoredClock.Length];
            var allIdentitiesOk = true;
            var pairsBuilder = ImmutableArray.CreateBuilder<P3CTapLnPairObservation>();

            for (var idx = 0; idx < anchoredClock.Length; idx++)
            {
                var t = anchoredClock[idx];
                var beat = timeline.ToBeatDecimal(t);

                var oPrev = lns.Where(x => x.StartTimeMs < t && x.EndTimeMs >= t).OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
                var r = lns.Where(x => x.EndTimeMs == t).OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
                var h = lns.Where(x => x.StartTimeMs == t).OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
                var interior = lns.Where(x => x.StartTimeMs < t && x.EndTimeMs > t).OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
                var oPost = lns.Where(x => x.StartTimeMs <= t && x.EndTimeMs > t).OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();

                var oPrevLanes = DistinctSortedLanes(oPrev);
                var rLanes = DistinctSortedLanes(r);
                var hLanes = DistinctSortedLanes(h);
                var iLanes = DistinctSortedLanes(interior);
                var oPostLanes = DistinctSortedLanes(oPost);
                var inclLanes = oPrevLanes.Union(hLanes).Order().ToImmutableArray();

                var phase = new P3CLnPhaseState(
                    oPrevLanes, rLanes, hLanes, iLanes, oPostLanes, inclLanes,
                    oPrev, r, h, interior, oPost);

                if (!phase.VerifyAlgebraicIdentity())
                    allIdentitiesOk = false;

                var eventTaps = tapsByTime.GetValueOrDefault(t, []);
                var tapLanes = eventTaps.Select(x => x.Lane).Order().ToImmutableArray();

                // Evaluate tap legality on chart geometry with ONLY the queried instant's taps held out.
                ImmutableArray<int> legalLanes;
                if (customLegalTapEvaluator is not null)
                {
                    legalLanes = customLegalTapEvaluator(t, beat).Distinct().Where(l => l >= 0 && l < keys).Order().ToImmutableArray();
                }
                else
                {
                    var heldOutTimed = allObservations
                        .Where(x => !(x.Obj.Type == ManiaObjectType.Tap && x.Obj.StartTime == t))
                        .Select(x => new TimedManiaObject(x.Obj, x.StartBeat, x.EndBeat))
                        .ToArray();
                    var geo = new LaneGeometryIndex(keys, heldOutTimed);
                    legalLanes = geo.FindLegalTapLanes(beat, new AddNotesStatistics()).Order().ToImmutableArray();
                }

                // Build separated Tap x LN pairs with exact object multiplicity and phase provenance.
                var eventPairCount = 0;
                foreach (var tap in eventTaps)
                {
                    foreach (var relLn in r)
                    {
                        pairsBuilder.Add(new P3CTapLnPairObservation(t, beat, tap.Id, tap.Lane, relLn.Id, relLn.Lane,
                            P3CLnInstantPhase.Release, relLn.StartTimeMs, relLn.EndTimeMs));
                        eventPairCount++;
                    }
                    foreach (var intLn in interior)
                    {
                        pairsBuilder.Add(new P3CTapLnPairObservation(t, beat, tap.Id, tap.Lane, intLn.Id, intLn.Lane,
                            P3CLnInstantPhase.Interior, intLn.StartTimeMs, intLn.EndTimeMs));
                        eventPairCount++;
                    }
                    foreach (var headLn in h)
                    {
                        pairsBuilder.Add(new P3CTapLnPairObservation(t, beat, tap.Id, tap.Lane, headLn.Id, headLn.Lane,
                            P3CLnInstantPhase.IncomingHead, headLn.StartTimeMs, headLn.EndTimeMs));
                        eventPairCount++;
                    }
                }

                var activeLns = oPrev.Concat(h).DistinctBy(x => x.Id).OrderBy(x => x.Id.Value).ToImmutableArray();
                var allIds = activeLns.Select(x => x.Id).Concat(eventTaps.Select(x => x.Id)).ToImmutableHashSet();

                snapshots[idx] = new AnchoredSnapshot(
                    idx,
                    t,
                    beat,
                    BuildQuerySignature(keys, phase, queryMode),
                    phase,
                    eventTaps,
                    tapLanes,
                    FormatResponseSignature(tapLanes),
                    legalLanes,
                    activeLns,
                    allIds,
                    eventPairCount);
            }

            var rows = EvaluateRowsFromSnapshots(resolvedId, fingerprint, keys, queryMode, snapshots);
            var pairs = pairsBuilder.ToImmutable();
            var denominators = BuildDenominators(keys, chart.OriginalObjects.Count, lns.Length, taps.Length,
                allObservations.Select(x => x.Obj.StartTime)
                    .Concat(lns.Select(x => x.EndTimeMs))
                    .Distinct().Count(),
                unanchoredTapTimes.Length,
                unanchoredTapObjectCount,
                rows,
                pairs);

            return new P3CChartObservationReport(
                SchemaVersion,
                resolvedId,
                fingerprint,
                queryMode,
                clockSurvivesTapRemoval,
                allIdentitiesOk,
                denominators,
                rows,
                unanchoredTapTimes,
                pairs);
        });
    }

    public static P3CPhaseControlComparisonReport ComparePhaseAgainstReleaseControls(
        ManiaChart chart,
        string? chartId = null)
    {
        var explicitReport = Observe(chart, P3CQueryMode.ExplicitPhase, chartId);
        var releaseBlindReport = Observe(chart, P3CQueryMode.ReleaseBlindControl, chartId);
        var inclusiveReport = Observe(chart, P3CQueryMode.InclusiveOccupancyControl, chartId);

        var samePopAndTargets =
            explicitReport.AnchoredEvents.Select(e => (e.TimeMs, e.ObservedTargetResponseSignature))
                .SequenceEqual(releaseBlindReport.AnchoredEvents.Select(e => (e.TimeMs, e.ObservedTargetResponseSignature)))
            && explicitReport.AnchoredEvents.Select(e => (e.TimeMs, e.ObservedTargetResponseSignature))
                .SequenceEqual(inclusiveReport.AnchoredEvents.Select(e => (e.TimeMs, e.ObservedTargetResponseSignature)));

        return new P3CPhaseControlComparisonReport(
            explicitReport.ChartId,
            explicitReport.ChartFingerprint,
            samePopAndTargets,
            SummarizeMode(explicitReport),
            SummarizeMode(releaseBlindReport),
            SummarizeMode(inclusiveReport));
    }

    // Independent post-construction donor hygiene auditor (verifies causal order, disjoint identities, and endpoints).
    public static P3CDonorHygieneAudit AuditAcceptedDonors(
        P3CEventObservationRow target,
        IEnumerable<P3CEventObservationRow> candidateDonors)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(candidateDonors);

        var targetIds = ActiveIdsOf(target);
        var targetForbiddenEndpoints = ActiveEndpointsOf(target);
        targetForbiddenEndpoints.Add(target.TimeMs);

        var futureOrSame = 0;
        var sharedId = 0;
        var forbiddenEndpoint = 0;
        var crossChart = 0;

        foreach (var donor in candidateDonors)
        {
            if (!string.Equals(donor.ChartFingerprint, target.ChartFingerprint, StringComparison.Ordinal))
            {
                crossChart++;
                continue;
            }
            if (donor.TimeMs >= target.TimeMs || donor.Beat >= target.Beat)
                futureOrSame++;

            var donorIds = ActiveIdsOf(donor);
            if (donorIds.Overlaps(targetIds))
                sharedId++;

            var donorActiveLns = donor.Phase.OPrevMembers.Concat(donor.Phase.IncomingHeadMembers).DistinctBy(x => x.Id);
            if (donorActiveLns.Any(ln => ln.EndTimeMs >= target.TimeMs || targetForbiddenEndpoints.Contains(ln.EndTimeMs)))
                forbiddenEndpoint++;
        }

        return new P3CDonorHygieneAudit(futureOrSame, sharedId, forbiddenEndpoint, crossChart);
    }

    // Stratified permutation control preserving independent LN clock, exact legal tap geometry G(t),
    // and marginal tap response multiset within inclusive LN occupancy strata O_incl(t).
    public static P3CPermutationControlResult RunStratifiedPermutationControl(
        ManiaChart chart,
        int draws,
        IRandomSource rng,
        P3CQueryMode queryMode = P3CQueryMode.ExplicitPhase,
        string? chartId = null)
    {
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(draws);

        var baseReport = Observe(chart, queryMode, chartId);
        var rows = baseReport.AnchoredEvents;
        var observedMatches = rows.Count(r => r.UniquePredictionMatchesTarget);

        // Group indices by exact inclusive LN occupancy signature (hence identical legal tap set G(t)).
        var strata = rows
            .Select((row, idx) => (Row: row, Index: idx, StratumKey: LaneListSignature(row.Phase.InclusiveOccupiedLanes)))
            .GroupBy(x => x.StratumKey, StringComparer.Ordinal)
            .Select(g => g.Select(x => x.Index).ToArray())
            .ToArray();

        var exchangeableStrata = strata.Count(s => s.Length >= 2);
        var exchangeableEvents = strata.Where(s => s.Length >= 2).Sum(s => s.Length);
        var singletonEvents = rows.Length - exchangeableEvents;

        var originalClock = rows.Select(r => r.TimeMs).ToArray();
        var originalMultiset = rows.Select(r => r.ObservedTargetResponseSignature).Order(StringComparer.Ordinal).ToArray();

        var sumPermuted = 0L;
        var minPermuted = int.MaxValue;
        var maxPermuted = int.MinValue;
        var geObserved = 0;
        var clockPreserved = true;
        var multisetPreserved = true;
        var geoViolations = 0;

        var permutedResponses = new ImmutableArray<int>[rows.Length];

        for (var d = 0; d < draws; d++)
        {
            foreach (var stratum in strata)
            {
                if (stratum.Length == 1)
                {
                    var only = stratum[0];
                    permutedResponses[only] = rows[only].SimultaneousTapLanes;
                    continue;
                }

                var pool = stratum.Select(i => rows[i].SimultaneousTapLanes).ToArray();
                for (var i = pool.Length - 1; i > 0; i--)
                {
                    var swap = rng.Next(i + 1);
                    (pool[i], pool[swap]) = (pool[swap], pool[i]);
                }
                for (var i = 0; i < stratum.Length; i++)
                    permutedResponses[stratum[i]] = pool[i];
            }

            if (!rows.Select(r => r.TimeMs).SequenceEqual(originalClock))
                clockPreserved = false;

            var drawMultiset = permutedResponses.Select(FormatResponseSignature).Order(StringComparer.Ordinal).ToArray();
            if (!drawMultiset.SequenceEqual(originalMultiset))
                multisetPreserved = false;

            for (var i = 0; i < rows.Length; i++)
            {
                var legal = rows[i].GeometricallyLegalTapLanes.ToHashSet();
                if (permutedResponses[i].Any(l => !legal.Contains(l)))
                    geoViolations++;
            }

            var drawMatches = CountUniqueMatchesUnderResponses(rows, permutedResponses);
            sumPermuted += drawMatches;
            if (drawMatches < minPermuted) minPermuted = drawMatches;
            if (drawMatches > maxPermuted) maxPermuted = drawMatches;
            if (drawMatches >= observedMatches) geObserved++;
        }

        return new P3CPermutationControlResult(
            SyntheticAuthorityNotice,
            IsSyntheticFixtureOnly: true,
            baseReport.ChartId,
            queryMode,
            rows.Length,
            strata.Length,
            exchangeableStrata,
            exchangeableEvents,
            singletonEvents,
            draws,
            observedMatches,
            (double)sumPermuted / draws,
            minPermuted,
            maxPermuted,
            geObserved,
            clockPreserved,
            multisetPreserved,
            geoViolations);
    }

    internal static string BuildQuerySignature(int keyCount, P3CLnPhaseState phase, P3CQueryMode mode) =>
        mode switch
        {
            P3CQueryMode.ExplicitPhase =>
                $"K:{keyCount}|OP:{LaneListSignature(phase.OPrevLanes)}|R:{LaneListSignature(phase.ReleaseLanes)}|H:{LaneListSignature(phase.IncomingHeadLanes)}|I:{LaneListSignature(phase.InteriorLanes)}|POST:{LaneListSignature(phase.OPostLanes)}",
            P3CQueryMode.ReleaseBlindControl =>
                $"K:{keyCount}|OP:{LaneListSignature(phase.OPrevLanes)}|H:{LaneListSignature(phase.IncomingHeadLanes)}",
            P3CQueryMode.InclusiveOccupancyControl =>
                $"K:{keyCount}|INCL:{LaneListSignature(phase.InclusiveOccupiedLanes)}",
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

    internal static string FormatResponseSignature(ImmutableArray<int> sortedTapLanes) =>
        sortedTapLanes.IsEmpty ? "NONE" : LaneListSignature(sortedTapLanes);

    private static string LaneListSignature(ImmutableArray<int> sortedLanes) =>
        string.Join(',', sortedLanes.Select(l => l.ToString(CultureInfo.InvariantCulture)));

    private static int[] ComputeIndependentLnClock(IEnumerable<ManiaObject> objects) =>
        objects
            .Where(o => o.Type == ManiaObjectType.LongNote)
            .SelectMany(o => new[] { o.StartTime, o.EndTime!.Value })
            .Distinct()
            .Order()
            .ToArray();

    private static ImmutableArray<int> DistinctSortedLanes(ImmutableArray<P3CLnSpan> spans) =>
        spans.Select(s => s.Lane).Distinct().Order().ToImmutableArray();

    private static void RequireValidOriginalChart(ManiaChart chart)
    {
        ArgumentNullException.ThrowIfNull(chart);
        if (chart.KeyCount is < 1 or > 18
            || chart.AddedObjects.Count != 0
            || chart.ArticulationReplacements.Count != 0
            || !chart.TimingPoints.Any(t => t is not null && t.BeatLength > 0))
            throw new ArgumentException("Invalid chart header, timing points, or prior synthetic mutations.", nameof(chart));

        foreach (var obj in chart.OriginalObjects)
        {
            if (obj is null || obj.IsSynthetic || obj.Origin != AddedObjectOrigin.None
                || obj.Lane < 0 || obj.Lane >= chart.KeyCount)
                throw new ArgumentException("Chart contains synthetic, non-original, or out-of-range objects.", nameof(chart));
            if (obj.Type == ManiaObjectType.Tap && obj.EndTime is not null)
                throw new ArgumentException("Tap object cannot carry EndTime.", nameof(chart));
            if (obj.Type == ManiaObjectType.LongNote && (obj.EndTime is null || obj.EndTime.Value <= obj.StartTime))
                throw new ArgumentException("LongNote must have EndTime > StartTime.", nameof(chart));
        }

        if (chart.OriginalObjects.DistinctBy(x => (x.StartTime, x.Lane)).Count() != chart.OriginalObjects.Count)
            throw new ArgumentException("Duplicate head at same timestamp and lane.", nameof(chart));

        foreach (var laneGroup in chart.OriginalObjects.GroupBy(x => x.Lane))
        {
            var ordered = laneGroup.OrderBy(x => x.StartTime).ToArray();
            for (var i = 1; i < ordered.Length; i++)
            {
                var prev = ordered[i - 1];
                var next = ordered[i];
                var prevEnd = prev.Type == ManiaObjectType.LongNote ? prev.EndTime!.Value : prev.StartTime;
                if (prev.Type == ManiaObjectType.LongNote && next.Type == ManiaObjectType.Tap && prevEnd >= next.StartTime)
                    throw new ArgumentException("Tap collides with active or releasing LN on same lane.", nameof(chart));
                if (prevEnd > next.StartTime)
                    throw new ArgumentException("Overlapping objects on same lane.", nameof(chart));
            }
        }
    }

    private static ImmutableArray<P3CEventObservationRow> EvaluateRowsFromSnapshots(
        string chartId,
        string fingerprint,
        int keys,
        P3CQueryMode mode,
        AnchoredSnapshot[] snapshots)
    {
        var rows = ImmutableArray.CreateBuilder<P3CEventObservationRow>(snapshots.Length);

        for (var i = 0; i < snapshots.Length; i++)
        {
            var target = snapshots[i];
            var legalSet = target.LegalTapLanes.ToHashSet();
            var targetEndpoints = target.ActiveLns.SelectMany(x => new[] { x.StartTimeMs, x.EndTimeMs }).ToHashSet();
            targetEndpoints.Add(target.TimeMs);

            var acceptedDonors = new List<AnchoredSnapshot>();
            var rejectedByForbidden = 0;

            for (var j = 0; j < i; j++)
            {
                var candidate = snapshots[j];
                if (candidate.TimeMs >= target.TimeMs)
                    continue;
                if (!string.Equals(candidate.QuerySignature, target.QuerySignature, StringComparison.Ordinal))
                    continue;

                var sharesIdentity = candidate.AllObservationIds.Overlaps(target.AllObservationIds);
                var hasForbiddenEndpoint = candidate.ActiveLns.Any(ln =>
                    ln.EndTimeMs >= target.TimeMs || targetEndpoints.Contains(ln.EndTimeMs));

                if (sharesIdentity || hasForbiddenEndpoint)
                {
                    rejectedByForbidden++;
                    continue;
                }

                acceptedDonors.Add(candidate);
            }

            var alternatives = acceptedDonors
                .GroupBy(d => d.ResponseSignature, StringComparer.Ordinal)
                .OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g =>
                {
                    var sampleLanes = g.First().TapLanes;
                    var isEmpty = sampleLanes.IsEmpty;
                    var isLegal = sampleLanes.All(legalSet.Contains);
                    return new P3CTapResponseAlternative(
                        g.Key,
                        sampleLanes,
                        g.Count(),
                        isEmpty,
                        isLegal,
                        g.Select(d => d.TimeMs).Order().ToImmutableArray());
                })
                .ToImmutableArray();

            var marginalLaneEvidence = acceptedDonors
                .SelectMany(d => d.TapLanes)
                .GroupBy(l => l)
                .OrderBy(g => g.Key)
                .Select(g => new P3CLaneEvidenceMultiplicity(g.Key, g.Count(), legalSet.Contains(g.Key)))
                .ToImmutableArray();

            var evidenceLanes = marginalLaneEvidence.Select(m => m.Lane).ToImmutableArray();
            var intersectionLanes = evidenceLanes.Where(legalSet.Contains).ToImmutableArray();
            var illegalEvidenceLanes = evidenceLanes.Where(l => !legalSet.Contains(l)).ToImmutableArray();
            var evidenceSet = evidenceLanes.ToHashSet();
            var geometryOnlyLanes = target.LegalTapLanes.Where(l => !evidenceSet.Contains(l)).ToImmutableArray();

            var contextState = acceptedDonors.Count == 0
                ? P3CContextState.NoComparableDonors
                : alternatives.Length == 1
                    ? alternatives[0].IsExplicitEmptyTap
                        ? P3CContextState.AllDonorsExplicitEmptyTap
                        : P3CContextState.UniqueNonEmptyTapAlternative
                    : P3CContextState.CompetingTapAlternatives;

            var uniqueMatches = alternatives.Length == 1
                && alternatives[0].IsGeometricallyLegalAtTarget
                && string.Equals(alternatives[0].ResponseSignature, target.ResponseSignature, StringComparison.Ordinal);

            var uniqueWrong = alternatives.Length == 1
                && (!alternatives[0].IsGeometricallyLegalAtTarget
                    || !string.Equals(alternatives[0].ResponseSignature, target.ResponseSignature, StringComparison.Ordinal));

            var supportedAmongCompeting = alternatives.Length > 1
                && alternatives.Any(a => a.IsGeometricallyLegalAtTarget
                    && string.Equals(a.ResponseSignature, target.ResponseSignature, StringComparison.Ordinal));

            rows.Add(new P3CEventObservationRow(
                chartId,
                fingerprint,
                mode,
                target.Index,
                target.TimeMs,
                target.Beat,
                keys,
                target.QuerySignature,
                target.Phase,
                target.Taps,
                target.TapLanes,
                target.TapLanes.IsEmpty,
                target.ResponseSignature,
                acceptedDonors.Count,
                rejectedByForbidden,
                alternatives.Sum(a => a.DonorMultiplicity),
                contextState,
                alternatives,
                marginalLaneEvidence,
                evidenceLanes,
                target.LegalTapLanes,
                intersectionLanes,
                illegalEvidenceLanes,
                geometryOnlyLanes,
                uniqueMatches,
                uniqueWrong,
                supportedAmongCompeting,
                target.PairCount));
        }

        return rows.MoveToImmutable();
    }

    private static int CountUniqueMatchesUnderResponses(
        ImmutableArray<P3CEventObservationRow> rows,
        ImmutableArray<int>[] responses)
    {
        var activeIdsByRow = rows.Select(ActiveLnOnlyIdsOf).ToArray();
        var activeLnsByRow = rows.Select(r => r.Phase.OPrevMembers.Concat(r.Phase.IncomingHeadMembers).DistinctBy(x => x.Id).ToArray()).ToArray();
        var responseSigs = responses.Select(FormatResponseSignature).ToArray();
        var matches = 0;

        for (var i = 0; i < rows.Length; i++)
        {
            var target = rows[i];
            var targetEndpoints = activeLnsByRow[i].SelectMany(x => new[] { x.StartTimeMs, x.EndTimeMs }).ToHashSet();
            targetEndpoints.Add(target.TimeMs);

            string? firstSig = null;
            ImmutableArray<int> firstLanes = default;
            var hasDonor = false;
            var competing = false;

            for (var j = 0; j < i; j++)
            {
                var cand = rows[j];
                if (cand.TimeMs >= target.TimeMs)
                    continue;
                if (!string.Equals(cand.QuerySignature, target.QuerySignature, StringComparison.Ordinal))
                    continue;
                if (activeIdsByRow[j].Overlaps(activeIdsByRow[i]))
                    continue;
                if (activeLnsByRow[j].Any(ln => ln.EndTimeMs >= target.TimeMs || targetEndpoints.Contains(ln.EndTimeMs)))
                    continue;

                var donorSig = responseSigs[j];
                if (!hasDonor)
                {
                    hasDonor = true;
                    firstSig = donorSig;
                    firstLanes = responses[j];
                }
                else if (!string.Equals(firstSig, donorSig, StringComparison.Ordinal))
                {
                    competing = true;
                    break;
                }
            }

            if (hasDonor && !competing && string.Equals(firstSig, responseSigs[i], StringComparison.Ordinal))
            {
                var legal = target.GeometricallyLegalTapLanes.ToHashSet();
                if (firstLanes.All(legal.Contains))
                    matches++;
            }
        }

        return matches;
    }

    private static P3CDenominators BuildDenominators(
        int keys,
        int totalObjects,
        int lnObjects,
        int tapObjects,
        int distinctTimestamps,
        int unanchoredTapEvents,
        int unanchoredTapObjects,
        ImmutableArray<P3CEventObservationRow> rows,
        ImmutableArray<P3CTapLnPairObservation> pairs)
    {
        var withTaps = rows.Count(r => !r.IsExplicitNoTapExposure);
        var withoutTaps = rows.Count(r => r.IsExplicitNoTapExposure);
        var anchoredTaps = rows.Sum(r => r.SimultaneousTaps.Length);

        return new P3CDenominators(
            Keymode: keys,
            OriginalTotalObjects: totalObjects,
            OriginalLongNoteObjects: lnObjects,
            OriginalTapObjects: tapObjects,
            TotalDistinctObjectTimestamps: distinctTimestamps,
            AnchoredClockEvents: rows.Length,
            AnchoredEventsWithTaps: withTaps,
            AnchoredEventsWithoutTaps: withoutTaps,
            UnanchoredTapOnlyEvents: unanchoredTapEvents,
            AnchoredTapObjects: anchoredTaps,
            UnanchoredTapObjects: unanchoredTapObjects,
            ExecutedAnchoredQueries: rows.Length,
            EventsWithNoComparableDonors: rows.Count(r => r.ContextState == P3CContextState.NoComparableDonors),
            EventsWithForbiddenDonorRejections: rows.Count(r => r.RejectedSameSignatureByForbiddenIdentityOrEndpointCount > 0),
            EventsWithExplicitEmptyTapDonorsOnly: rows.Count(r => r.ContextState == P3CContextState.AllDonorsExplicitEmptyTap),
            EventsWithUniqueNonEmptyTapAlternative: rows.Count(r => r.ContextState == P3CContextState.UniqueNonEmptyTapAlternative),
            EventsWithCompetingTapAlternatives: rows.Count(r => r.ContextState == P3CContextState.CompetingTapAlternatives),
            EventsUniquePredictionMatchesTarget: rows.Count(r => r.UniquePredictionMatchesTarget),
            EventsUniquePredictionWrongForTarget: rows.Count(r => r.UniquePredictionWrongForTarget),
            EventsTargetSupportedAmongCompeting: rows.Count(r => r.TargetSupportedAmongCompeting),
            TotalTapLnPairs: pairs.Length,
            ReleaseTapLnPairs: pairs.Count(p => p.LnPhase == P3CLnInstantPhase.Release),
            InteriorTapLnPairs: pairs.Count(p => p.LnPhase == P3CLnInstantPhase.Interior),
            IncomingHeadTapLnPairs: pairs.Count(p => p.LnPhase == P3CLnInstantPhase.IncomingHead));
    }

    private static P3CModeComparisonRow SummarizeMode(P3CChartObservationReport report) =>
        new(
            report.QueryMode,
            report.Denominators.AnchoredClockEvents,
            report.Denominators.EventsWithNoComparableDonors,
            report.Denominators.EventsWithExplicitEmptyTapDonorsOnly,
            report.Denominators.EventsWithUniqueNonEmptyTapAlternative,
            report.Denominators.EventsWithCompetingTapAlternatives,
            report.Denominators.EventsUniquePredictionMatchesTarget,
            report.Denominators.EventsUniquePredictionWrongForTarget,
            report.Denominators.EventsTargetSupportedAmongCompeting);

    private static HashSet<OriginalObservationId> ActiveIdsOf(P3CEventObservationRow row) =>
        row.Phase.OPrevMembers.Select(m => m.Id)
            .Concat(row.Phase.IncomingHeadMembers.Select(m => m.Id))
            .Concat(row.SimultaneousTaps.Select(t => t.Id))
            .ToHashSet();

    private static HashSet<OriginalObservationId> ActiveLnOnlyIdsOf(P3CEventObservationRow row) =>
        row.Phase.OPrevMembers.Select(m => m.Id)
            .Concat(row.Phase.IncomingHeadMembers.Select(m => m.Id))
            .ToHashSet();

    private static HashSet<int> ActiveEndpointsOf(P3CEventObservationRow row) =>
        row.Phase.OPrevMembers.Concat(row.Phase.IncomingHeadMembers)
            .SelectMany(m => new[] { m.StartTimeMs, m.EndTimeMs })
            .ToHashSet();

    private sealed record AnchoredSnapshot(
        int Index,
        int TimeMs,
        decimal Beat,
        string QuerySignature,
        P3CLnPhaseState Phase,
        ImmutableArray<P3CTapPoint> Taps,
        ImmutableArray<int> TapLanes,
        string ResponseSignature,
        ImmutableArray<int> LegalTapLanes,
        ImmutableArray<P3CLnSpan> ActiveLns,
        ImmutableHashSet<OriginalObservationId> AllObservationIds,
        int PairCount);
}
