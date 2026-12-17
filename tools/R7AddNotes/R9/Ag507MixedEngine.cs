// R9 frozen copy of the R6 AG507Review MixedEngine used by the R7 AG507 CORPUS 2 replica.
// Source SHA-256 (as copied, before this header): 6ec1c174bd517ead3b2990cdfc5ee989fc5b6c6aecdd27b4178a9a4c1db23719. Behaviour unchanged; only this header added.
using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManiaAddNotesLab.Core;

internal enum RiceLnGenerativeScope
{
    // Variant 1 (rice-based-protocol.draft.md Pregunta 2): queries intact Rice events without active LN
    // against earlier witnesses without active LN, validated on full-chart original geometry (including all LNs).
    LnFreeRiceOnly,

    // Variant 2 (AG5-07 conservative extension): queries existing intact events under full joint Rice-LN signature
    // (Keymode, Intact Taps, LN Phase: O_prev, R, H, I, O_post, Inclusive Occupancy) keeping original LNs intact.
    JointRiceLnIntact, MixedIntactOnly
}

internal enum RiceLnIntactPopulationKind
{
    LnFreeIntactRice,
    AnchoredMixedRiceLn,
    AnchoredLnOnlyIntactEmptyTap,
    UnanchoredInteriorRiceWithoutLnEndpoint
}

internal enum RiceLnLaneBlockerKind
{
    NoneLegal,
    BlockedByIntactOriginalTap,
    BlockedByIncomingOriginalLnHead,
    BlockedBySustainedInteriorOriginalLn,
    BlockedByReleasingOriginalLn,
    BlockedBySameLaneLnRearticulation
}

internal enum RiceLnGenerativeContextState
{
    OutOfQueryScopeSeparatedPopulation,
    GeometricallySaturatedIntactState,
    NoComparableJointDonors,
    ExplicitEmptyAdditionOnly,
    EmptyCompetesWithNonEmptyAdditions,
    UniqueLegalSingleTapAddition,
    UniqueSingleTapGeometricallyIllegal,
    CompetingNonEmptyJointAdditions,
    MultiTapJointChordAdditionOnly
}

internal enum RiceLnWitnessDetailMode
{
    CompactWithTraceabilityRoute,
    FullWitnessArrays
}

internal sealed record RiceLnLaneGeometryDiagnosis(
    int Lane,
    bool IsGeometricallyLegalForNewTap,
    RiceLnLaneBlockerKind BlockerKind,
    int? BlockingObjectStartTimeMs,
    int? BlockingObjectEndTimeMs);

internal sealed record RiceLnJointDeltaAlternative(
    string DeltaSignature,
    int DeltaCardinality,
    ImmutableArray<int> AddedTapLanes,
    bool IsExplicitEmptyDelta,
    bool IsSingleTapCandidate,
    bool IsGeometricallyLegalOnFullOriginalChart,
    ImmutableArray<RiceLnLaneBlockerKind> CandidateBlockerKinds,
    int DonorMultiplicity,
    int FirstWitnessTimeMs,
    int LastWitnessTimeMs,
    string WitnessTraceDigestSha256,
    ImmutableArray<int>? FullWitnessTimesMs);

internal sealed record RiceLnConcreteWitnessRecord(
    int WitnessEventIndex,
    int WitnessTimeMs,
    decimal WitnessBeat,
    string WitnessFullJointSignature,
    string ObservedDeltaSignature,
    ImmutableArray<int> AddedTapLanes,
    ImmutableArray<OriginalObservationId> FullOriginalObjectIdsAtWitness,
    ImmutableArray<OriginalObservationId> MatchedIntactTapIdsAtWitness,
    ImmutableArray<OriginalObservationId> AddedTapObservationIdsAtWitness);

internal sealed record RiceLnConcreteEventTrace(
    string ChartId,
    string ChartFingerprint,
    RiceLnGenerativeScope Scope,
    int TargetTimeMs,
    decimal TargetBeat,
    RiceLnIntactPopulationKind PopulationKind,
    string JointQuerySignature,
    ImmutableArray<int> IntactTapLanes,
    ImmutableArray<int> GeometricallyLegalNewTapLanes,
    ImmutableArray<RiceLnConcreteWitnessRecord> AcceptedJointWitnesses,
    ImmutableDictionary<string, string> DigestByDeltaSignature);

internal sealed record RiceLnGenerativeEventRow(
    int EventIndex,
    int TimeMs,
    decimal Beat,
    int Keymode,
    RiceLnIntactPopulationKind PopulationKind,
    bool InExecutedQueryScope,
    bool SurvivesRemovingAllEventTaps,
    bool ConstitutesIndependentReconstructiveClock,
    string JointQuerySignature,
    string LnPhaseSignature,
    ImmutableArray<OriginalObservationId> IntactTapObservationIds,
    ImmutableArray<int> IntactTapLanes,
    P3CLnPhaseState LnPhase,
    ImmutableArray<int> TotalOccupiedLanesAtInstant,
    ImmutableArray<int> GeometricallyLegalNewTapLanes,
    ImmutableArray<RiceLnLaneGeometryDiagnosis> LaneGeometry,
    int TotalComparableJointDonors,
    int RejectedSamePhaseByCausalLnHygieneCount,
    int ExplicitEmptyDeltaDonorMultiplicity,
    int SingleTapAdditionDonorMultiplicity,
    int MultiTapJointAdditionDonorMultiplicity,
    RiceLnGenerativeContextState ContextState,
    ImmutableArray<RiceLnJointDeltaAlternative> JointAlternatives,
    ImmutableArray<int> ObservedSingleTapCandidateLanes,
    ImmutableArray<int> LegalSingleTapCandidateLanes,
    int? ConservativeStrictSingleTapLane,
    int? D0CompatiblePlusOneStrictLaneIgnoringEmptyHistory,
    int UnobservedMarginalPairCombinationsCount);

internal sealed record RiceLnInteriorFutureSeparatedSpec(
    string InvestigationId,
    string Status,
    int ObservedExistingInteriorRiceTapEvents,
    int ObservedExistingInteriorRiceTapObjects,
    bool SurvivesAllTapRemovalAsIndependentClock,
    bool ArbitraryNewTimestampsPermitted,
    string MethodologicalBoundaryNote);

internal sealed record RiceLnGenerativeDenominators(
    int Keymode,
    int OriginalTotalObjects,
    int OriginalTapObjects,
    int OriginalLongNoteObjects,
    int ExistingCanonicalEventTimestamps,
    int LnFreeIntactRiceEvents,
    int AnchoredMixedRiceLnEvents,
    int AnchoredLnOnlyEmptyTapEvents,
    int UnanchoredInteriorRiceWithoutEndpointEvents,
    int ExecutedIntactQueries,
    int SeparatedOutOfScopeEvents,
    int GeometricallySaturatedEvents,
    int NoComparableJointDonorEvents,
    int ExplicitEmptyAdditionOnlyEvents,
    int EmptyCompetesWithNonEmptyEvents,
    int UniqueLegalSingleTapAdditionEvents,
    int UniqueSingleTapIllegalEvents,
    int CompetingNonEmptyAdditionEvents,
    int MultiTapJointChordOnlyEvents,
    int TotalAcceptedJointWitnessReferences,
    int TotalSingleTapWitnessReferences,
    int TotalExplicitEmptyWitnessReferences,
    int TotalMultiTapWitnessReferences,
    int MaxAlternativeDonorMultiplicity,
    int EventsWithCausalLnHygieneExclusions,
    int EventsWithUnobservedMarginalPairCombinations);

internal sealed record RiceLnGenerativeChartReport(
    string SchemaVersion,
    string ProtocolAuthorityNotice,
    bool RealCorpusExecutionAuthorized,
    string ChartId,
    string ChartFingerprint,
    RiceLnGenerativeScope Scope,
    RiceLnWitnessDetailMode WitnessDetailMode,
    bool ZeroArbitraryTimestampsIntroduced,
    bool OriginalLongNotesPreservedIntact,
    bool FullOriginalChartGeometryEvaluated,
    RiceLnGenerativeDenominators Denominators,
    RiceLnInteriorFutureSeparatedSpec SeparatedUnanchoredInteriorSpec,
    ImmutableArray<RiceLnGenerativeEventRow> Events);

// AG5-07: Conservative extension from P3.C.0 (held-out reconstruction) toward a joint generative Rice-LN query
// over existing intact chart timestamps. Keeps original LNs intact, evaluates LaneGeometryIndex across ALL
// original objects, requires compatible joint witnesses (never unioning marginal lane evidence), differentiates
// explicit empty addition ("NONE") from lack of donors, and keeps unanchored interior Rice events clearly bounded.
internal static class RiceLnGenerativeQuery
{
    public const string SchemaVersion = "ag507-rice-ln-generative-intact.1";
    public const string ProtocolPendingApprovalNotice =
        "SYNTHETIC_AND_PREREGISTERED_SPEC_ONLY_REAL_CORPUS_EXECUTION_REQUIRES_PROTOCOL_APPROVAL";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private static readonly JsonSerializerOptions CompactJsonOptions = new()
    {
        WriteIndented = false,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string SerializeJson<T>(T value, bool indented = true) =>
        JsonSerializer.Serialize(value, indented ? JsonOptions : CompactJsonOptions);

    public static RiceLnGenerativeChartReport EvaluateIntactChart(
        ManiaChart chart,
        RiceLnGenerativeScope scope = RiceLnGenerativeScope.JointRiceLnIntact,
        RiceLnWitnessDetailMode detailMode = RiceLnWitnessDetailMode.CompactWithTraceabilityRoute,
        string? chartId = null,
        bool realCorpusProtocolApproved = false)
    {
        RequireValidIntactOriginalChart(chart);

        if (realCorpusProtocolApproved)
        {
            throw new InvalidOperationException(
                "AG5-07 real-map execution is locked in R5 until independent protocol approval is issued outside this prompt.");
        }

        return TapHeadShadow.Invariant(() =>
        {
            var fingerprint = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
            var resolvedId = string.IsNullOrWhiteSpace(chartId) ? $"ag507-{fingerprint[..12]}" : chartId;
            var snapshots = BuildExistingIntactSnapshots(chart, out var fullGeometry);
            var rows = EvaluateSnapshots(snapshots, chart.KeyCount, scope, detailMode, fullGeometry);

            var interiorPopRows = rows
                .Where(r => r.PopulationKind == RiceLnIntactPopulationKind.UnanchoredInteriorRiceWithoutLnEndpoint)
                .ToArray();

            var interiorSpec = new RiceLnInteriorFutureSeparatedSpec(
                InvestigationId: "ag507-interior-without-local-ln-anchor.future-separated",
                Status: "SEPARATED_PREPARATION_NOT_INDEPENDENT_RECONSTRUCTIVE_CLOCK",
                ObservedExistingInteriorRiceTapEvents: interiorPopRows.Length,
                ObservedExistingInteriorRiceTapObjects: interiorPopRows.Sum(r => r.IntactTapLanes.Length),
                SurvivesAllTapRemovalAsIndependentClock: false,
                ArbitraryNewTimestampsPermitted: false,
                MethodologicalBoundaryNote:
                    "These existing intact Rice events occur strictly inside active LNs (Start < t < End) with H(t)=R(t)=empty; they vanish if all taps at t are removed, so they NEVER form a reconstructive clock and any future interior query without local tap/LN anchor must be preregistered separately.");

            var denoms = BuildDenominators(chart, rows);

            return new RiceLnGenerativeChartReport(
                SchemaVersion: SchemaVersion,
                ProtocolAuthorityNotice: ProtocolPendingApprovalNotice,
                RealCorpusExecutionAuthorized: false,
                ChartId: resolvedId,
                ChartFingerprint: fingerprint,
                Scope: scope,
                WitnessDetailMode: detailMode,
                ZeroArbitraryTimestampsIntroduced: VerifyZeroArbitraryTimestamps(chart, rows),
                OriginalLongNotesPreservedIntact: true,
                FullOriginalChartGeometryEvaluated: true,
                Denominators: denoms,
                SeparatedUnanchoredInteriorSpec: interiorSpec,
                Events: rows);
        });
    }

    // AG5-01 & AG5-07 Concrete Traceability Route:
    // Reconstructs full witness lineage (IDs, timestamps, beats, delta signatures, and SHA-256 digests)
    // for any specific timestamp in the chart so compact aggregation never loses concrete verifiability.
    public static RiceLnConcreteEventTrace TraceConcreteEvent(
        ManiaChart chart,
        int targetTimeMs,
        RiceLnGenerativeScope scope = RiceLnGenerativeScope.JointRiceLnIntact,
        string? chartId = null)
    {
        RequireValidIntactOriginalChart(chart);

        return TapHeadShadow.Invariant(() =>
        {
            var fingerprint = MapperEvidenceProfileBuilder.ComputeFingerprint(chart);
            var resolvedId = string.IsNullOrWhiteSpace(chartId) ? $"ag507-{fingerprint[..12]}" : chartId;
            var snapshots = BuildExistingIntactSnapshots(chart, out _);
            var targetIdx = Array.FindIndex(snapshots, s => s.TimeMs == targetTimeMs);
            if (targetIdx < 0)
                throw new ArgumentOutOfRangeException(nameof(targetTimeMs), $"Timestamp {targetTimeMs} ms is not an existing canonical event.");

            var target = snapshots[targetIdx];
            var acceptedRecords = new List<RiceLnConcreteWitnessRecord>();

            if (IsInScope(target.PopulationKind, scope))
            {
                var causalPrevStarts = target.Phase.OPrevMembers.Select(m => m.StartTimeMs).ToHashSet();
                for (var j = 0; j < targetIdx; j++)
                {
                    var cand = snapshots[j];
                    if (cand.TimeMs >= target.TimeMs)
                        continue;
                    if (!IsInScope(cand.PopulationKind, scope))
                        continue;
                    if (!string.Equals(cand.LnPhaseSignature, target.LnPhaseSignature, StringComparison.Ordinal))
                        continue;
                    if ((target.TapBitmask & ~cand.TapBitmask) != 0)
                        continue;
                    if (ViolatesCausalLnHygiene(cand, target, causalPrevStarts))
                        continue;

                    var deltaMask = cand.TapBitmask & ~target.TapBitmask;
                    var deltaLanes = MaskToSortedLanes(deltaMask, chart.KeyCount);
                    var deltaSig = P3CObservation.FormatResponseSignature(deltaLanes);

                    var matchedTapIds = cand.Taps
                        .Where(t => (target.TapBitmask & (1 << t.Lane)) != 0)
                        .Select(t => t.Id)
                        .OrderBy(id => id.Value)
                        .ToImmutableArray();
                    var addedTapIds = cand.Taps
                        .Where(t => (deltaMask & (1 << t.Lane)) != 0)
                        .Select(t => t.Id)
                        .OrderBy(id => id.Value)
                        .ToImmutableArray();

                    acceptedRecords.Add(new RiceLnConcreteWitnessRecord(
                        WitnessEventIndex: cand.Index,
                        WitnessTimeMs: cand.TimeMs,
                        WitnessBeat: cand.Beat,
                        WitnessFullJointSignature: cand.JointQuerySignature,
                        ObservedDeltaSignature: deltaSig,
                        AddedTapLanes: deltaLanes,
                        FullOriginalObjectIdsAtWitness: cand.AllOriginalIdsSorted,
                        MatchedIntactTapIdsAtWitness: matchedTapIds,
                        AddedTapObservationIdsAtWitness: addedTapIds));
                }
            }

            var digests = acceptedRecords
                .GroupBy(w => w.ObservedDeltaSignature, StringComparer.Ordinal)
                .ToImmutableDictionary(
                    g => g.Key,
                    g => ComputeWitnessTraceDigest(g.Select(x => (x.WitnessTimeMs, x.WitnessEventIndex, x.AddedTapObservationIdsAtWitness))),
                    StringComparer.Ordinal);

            return new RiceLnConcreteEventTrace(
                ChartId: resolvedId,
                ChartFingerprint: fingerprint,
                Scope: scope,
                TargetTimeMs: target.TimeMs,
                TargetBeat: target.Beat,
                PopulationKind: target.PopulationKind,
                JointQuerySignature: target.JointQuerySignature,
                IntactTapLanes: target.TapLanes,
                GeometricallyLegalNewTapLanes: target.LegalNewTapLanes,
                AcceptedJointWitnesses: acceptedRecords.ToImmutableArray(),
                DigestByDeltaSignature: digests);
        });
    }

    public static string BuildJointQuerySignature(int keyCount, ImmutableArray<int> intactTapLanes, P3CLnPhaseState lnPhase) =>
        $"K:{keyCount}|T:{JoinLanes(intactTapLanes)}|OP:{JoinLanes(lnPhase.OPrevLanes)}|R:{JoinLanes(lnPhase.ReleaseLanes)}|H:{JoinLanes(lnPhase.IncomingHeadLanes)}|I:{JoinLanes(lnPhase.InteriorLanes)}|POST:{JoinLanes(lnPhase.OPostLanes)}|INCL:{JoinLanes(lnPhase.InclusiveOccupiedLanes)}";

    public static string BuildLnPhaseSignature(int keyCount, P3CLnPhaseState lnPhase) =>
        $"K:{keyCount}|OP:{JoinLanes(lnPhase.OPrevLanes)}|R:{JoinLanes(lnPhase.ReleaseLanes)}|H:{JoinLanes(lnPhase.IncomingHeadLanes)}|I:{JoinLanes(lnPhase.InteriorLanes)}|POST:{JoinLanes(lnPhase.OPostLanes)}|INCL:{JoinLanes(lnPhase.InclusiveOccupiedLanes)}";

    private static IntactEventSnapshot[] BuildExistingIntactSnapshots(
        ManiaChart chart,
        out LaneGeometryIndex fullOriginalGeometry)
    {
        var timeline = new BeatTimeline(chart.TimingPoints);
        var keys = chart.KeyCount;

        var allObs = chart.OriginalObjects
            .Select((obj, idx) =>
            {
                var startBeat = timeline.ToBeatDecimal(obj.StartTime);
                var endBeat = obj.Type == ManiaObjectType.LongNote
                    ? timeline.ToBeatDecimal(obj.EndTime!.Value)
                    : startBeat;
                return (Obj: obj, Id: new OriginalObservationId(idx), StartBeat: startBeat, EndBeat: endBeat);
            })
            .ToArray();

        // Existing timestamps ONLY: union of original tap timestamps, original LN head timestamps, and original LN release timestamps.
        var existingTimes = allObs
            .SelectMany(x => x.Obj.Type == ManiaObjectType.LongNote
                ? new[] { x.Obj.StartTime, x.Obj.EndTime!.Value }
                : [x.Obj.StartTime])
            .Distinct()
            .Order()
            .ToArray();

        foreach (var t in existingTimes)
        {
            var b = timeline.ToBeatDecimal(t);
            if (timeline.ToTimeMilliseconds(b) != t)
                throw new InvalidDataException($"Non-bijective canonical timestamp at {t} ms.");
        }

        var timedOriginals = allObs
            .Select(x => new TimedManiaObject(x.Obj, x.StartBeat, x.EndBeat))
            .ToArray();
        fullOriginalGeometry = new LaneGeometryIndex(keys, timedOriginals);

        var lns = allObs
            .Where(x => x.Obj.Type == ManiaObjectType.LongNote)
            .Select(x => new P3CLnSpan(x.Id, x.Obj.Lane, x.Obj.StartTime, x.Obj.EndTime!.Value, x.StartBeat, x.EndBeat))
            .OrderBy(x => x.StartTimeMs)
            .ThenBy(x => x.Lane)
            .ThenBy(x => x.Id.Value)
            .ToArray();

        var tapsByTime = allObs
            .Where(x => x.Obj.Type == ManiaObjectType.Tap)
            .Select(x => new P3CTapPoint(x.Id, x.Obj.Lane, x.Obj.StartTime, x.StartBeat))
            .GroupBy(x => x.TimeMs)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray());

        // Use line-sweep / active set over sorted timestamps so even 5,422 events x 407 LNs builds in < 10 ms!
        var lnsByStart = lns.OrderBy(x => x.StartTimeMs).ToArray();
        var lnCursor = 0;
        var activeWindow = new List<P3CLnSpan>();

        var snapshots = new IntactEventSnapshot[existingTimes.Length];
        var statsScratch = new AddNotesStatistics();

        for (var idx = 0; idx < existingTimes.Length; idx++)
        {
            var t = existingTimes[idx];
            var beat = timeline.ToBeatDecimal(t);

            while (lnCursor < lnsByStart.Length && lnsByStart[lnCursor].StartTimeMs <= t)
            {
                activeWindow.Add(lnsByStart[lnCursor]);
                lnCursor++;
            }
            activeWindow.RemoveAll(x => x.EndTimeMs < t);

            var oPrev = activeWindow.Where(x => x.StartTimeMs < t && x.EndTimeMs >= t)
                .OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
            var r = activeWindow.Where(x => x.EndTimeMs == t)
                .OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
            var h = activeWindow.Where(x => x.StartTimeMs == t)
                .OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
            var interior = activeWindow.Where(x => x.StartTimeMs < t && x.EndTimeMs > t)
                .OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();
            var oPost = activeWindow.Where(x => x.StartTimeMs <= t && x.EndTimeMs > t)
                .OrderBy(x => x.Lane).ThenBy(x => x.Id.Value).ToImmutableArray();

            var oPrevLanes = DistinctLanes(oPrev);
            var rLanes = DistinctLanes(r);
            var hLanes = DistinctLanes(h);
            var iLanes = DistinctLanes(interior);
            var oPostLanes = DistinctLanes(oPost);
            var inclLnLanes = oPrevLanes.Union(hLanes).Order().ToImmutableArray();

            var phase = new P3CLnPhaseState(
                oPrevLanes, rLanes, hLanes, iLanes, oPostLanes, inclLnLanes,
                oPrev, r, h, interior, oPost);

            var eventTaps = tapsByTime.GetValueOrDefault(t, []);
            var tapLanes = eventTaps.Select(x => x.Lane).Order().ToImmutableArray();
            var tapIds = eventTaps.Select(x => x.Id).OrderBy(x => x.Value).ToImmutableArray();
            var tapMask = LanesToMask(tapLanes);

            var hasAnchorEndpoint = !rLanes.IsEmpty || !hLanes.IsEmpty;
            RiceLnIntactPopulationKind popKind;
            if (hasAnchorEndpoint)
            {
                popKind = tapLanes.IsEmpty
                    ? RiceLnIntactPopulationKind.AnchoredLnOnlyIntactEmptyTap
                    : RiceLnIntactPopulationKind.AnchoredMixedRiceLn;
            }
            else if (!inclLnLanes.IsEmpty)
            {
                popKind = RiceLnIntactPopulationKind.UnanchoredInteriorRiceWithoutLnEndpoint;
            }
            else
            {
                popKind = RiceLnIntactPopulationKind.LnFreeIntactRice;
            }

            // Full-chart original geometry diagnosis on every lane 0..K-1.
            var legalLanes = fullOriginalGeometry.FindLegalTapLanes(beat, statsScratch).Order().ToImmutableArray();
            var laneDiagBuilder = ImmutableArray.CreateBuilder<RiceLnLaneGeometryDiagnosis>(keys);
            for (var lane = 0; lane < keys; lane++)
            {
                var insp = fullOriginalGeometry.InspectTapLane(lane, beat);
                if (insp.IsLegal)
                {
                    laneDiagBuilder.Add(new RiceLnLaneGeometryDiagnosis(lane, true, RiceLnLaneBlockerKind.NoneLegal, null, null));
                }
                else
                {
                    var prevBlocks = insp.Previous is not null && insp.Previous.EndBeat >= beat;
                    var nextBlocksAtBeat = insp.Next is not null && insp.Next.StartBeat == beat;

                    RiceLnLaneBlockerKind kind;
                    int? bStart;
                    int? bEnd;

                    if (prevBlocks && nextBlocksAtBeat && insp.Next!.Object.Type == ManiaObjectType.LongNote)
                    {
                        kind = RiceLnLaneBlockerKind.BlockedBySameLaneLnRearticulation;
                        bStart = insp.Previous!.Object.StartTime;
                        bEnd = insp.Next.Object.EndTime;
                    }
                    else if (nextBlocksAtBeat && insp.Next!.Object.Type == ManiaObjectType.Tap)
                    {
                        kind = RiceLnLaneBlockerKind.BlockedByIntactOriginalTap;
                        bStart = insp.Next.Object.StartTime;
                        bEnd = null;
                    }
                    else if (nextBlocksAtBeat && insp.Next!.Object.Type == ManiaObjectType.LongNote)
                    {
                        kind = RiceLnLaneBlockerKind.BlockedByIncomingOriginalLnHead;
                        bStart = insp.Next.Object.StartTime;
                        bEnd = insp.Next.Object.EndTime;
                    }
                    else if (prevBlocks && insp.Previous!.EndBeat == beat)
                    {
                        kind = RiceLnLaneBlockerKind.BlockedByReleasingOriginalLn;
                        bStart = insp.Previous.Object.StartTime;
                        bEnd = insp.Previous.Object.EndTime;
                    }
                    else
                    {
                        kind = RiceLnLaneBlockerKind.BlockedBySustainedInteriorOriginalLn;
                        bStart = insp.Previous!.Object.StartTime;
                        bEnd = insp.Previous.Object.EndTime;
                    }

                    laneDiagBuilder.Add(new RiceLnLaneGeometryDiagnosis(lane, false, kind, bStart, bEnd));
                }
            }

            var activeLns = oPrev.Concat(h).DistinctBy(x => x.Id).OrderBy(x => x.Id.Value).ToImmutableArray();
            var activeIdSet = activeLns.Select(x => x.Id).Concat(tapIds).ToHashSet();
            var allOriginalIdsSorted = activeLns.Select(x => x.Id).Concat(tapIds).OrderBy(x => x.Value).ToImmutableArray();
            var totalOccupied = tapLanes.Union(inclLnLanes).Order().ToImmutableArray();

            snapshots[idx] = new IntactEventSnapshot(
                Index: idx,
                TimeMs: t,
                Beat: beat,
                PopulationKind: popKind,
                SurvivesAllTapRemoval: hasAnchorEndpoint,
                JointQuerySignature: BuildJointQuerySignature(keys, tapLanes, phase),
                LnPhaseSignature: BuildLnPhaseSignature(keys, phase),
                Taps: eventTaps,
                TapIds: tapIds,
                TapLanes: tapLanes,
                TapBitmask: tapMask,
                Phase: phase,
                TotalOccupiedLanes: totalOccupied,
                LegalNewTapLanes: legalLanes,
                LaneGeometry: laneDiagBuilder.MoveToImmutable(),
                ActiveLns: activeLns,
                ActiveIdSet: activeIdSet,
                AllOriginalIdsSorted: allOriginalIdsSorted);
        }

        return snapshots;
    }

    private static ImmutableArray<RiceLnGenerativeEventRow> EvaluateSnapshots(
        IntactEventSnapshot[] snapshots,
        int keys,
        RiceLnGenerativeScope scope,
        RiceLnWitnessDetailMode detailMode,
        LaneGeometryIndex fullGeometry)
    {
        _ = fullGeometry;
        // Pre-index in-scope snapshots by LnPhaseSignature so donor lookup only visits matching LN phase buckets!
        // Within each LN phase bucket, further sub-index by TapBitmask for O(1) subset retrieval even on 5,422-event 4K charts!
        var phaseBuckets = new Dictionary<string, Dictionary<int, List<IntactEventSnapshot>>>(StringComparer.Ordinal);
        var rows = ImmutableArray.CreateBuilder<RiceLnGenerativeEventRow>(snapshots.Length);

        for (var i = 0; i < snapshots.Length; i++)
        {
            var target = snapshots[i];
            var inScope = IsInScope(target.PopulationKind, scope);

            if (!inScope)
            {
                rows.Add(BuildOutOfScopeRow(target, keys));
                continue;
            }

            var legalSet = target.LegalNewTapLanes.ToHashSet();
            var hasActiveLns = !target.ActiveLns.IsEmpty;
            var causalPrevStarts = hasActiveLns
                ? target.Phase.OPrevMembers.Select(m => m.StartTimeMs).ToHashSet()
                : null;

            var deltaBuckets = new Dictionary<int, DeltaAccumulator>();
            var totalComparable = 0;
            var rejectedByHygiene = 0;

            if (phaseBuckets.TryGetValue(target.LnPhaseSignature, out var maskMap))
            {
                foreach (var (donorTapMask, donorList) in maskMap)
                {
                    if ((target.TapBitmask & ~donorTapMask) != 0)
                        continue; // donor does not contain all intact taps of target

                    var deltaMask = donorTapMask & ~target.TapBitmask;

                    foreach (var cand in donorList)
                    {
                        if (cand.TimeMs >= target.TimeMs)
                            continue;

                        if (hasActiveLns && ViolatesCausalLnHygiene(cand, target, causalPrevStarts!))
                        {
                            rejectedByHygiene++;
                            continue;
                        }

                        totalComparable++;
                        if (!deltaBuckets.TryGetValue(deltaMask, out var acc))
                        {
                            acc = new DeltaAccumulator(deltaMask, MaskToSortedLanes(deltaMask, keys), detailMode == RiceLnWitnessDetailMode.FullWitnessArrays);
                            deltaBuckets[deltaMask] = acc;
                        }

                        acc.AddWitness(cand, deltaMask);
                    }
                }
            }

            var alternatives = deltaBuckets.Values
                .Select(acc => acc.ToAlternative(legalSet, target.LaneGeometry))
                .OrderBy(a => a.IsExplicitEmptyDelta ? 0 : 1)
                .ThenBy(a => a.DeltaCardinality)
                .ThenBy(a => a.DeltaSignature, StringComparer.Ordinal)
                .ToImmutableArray();

            var emptyMult = alternatives.Where(a => a.IsExplicitEmptyDelta).Sum(a => a.DonorMultiplicity);
            var singleMult = alternatives.Where(a => a.IsSingleTapCandidate).Sum(a => a.DonorMultiplicity);
            var multiMult = alternatives.Where(a => a.DeltaCardinality >= 2).Sum(a => a.DonorMultiplicity);

            var singleAlts = alternatives.Where(a => a.IsSingleTapCandidate).ToArray();
            var nonEmptyAlts = alternatives.Where(a => !a.IsExplicitEmptyDelta).ToArray();

            var observedSingleLanes = singleAlts.Select(a => a.AddedTapLanes[0]).Order().ToImmutableArray();
            var legalSingleLanes = singleAlts.Where(a => a.IsGeometricallyLegalOnFullOriginalChart)
                .Select(a => a.AddedTapLanes[0]).Order().ToImmutableArray();

            // D0-compatible +1 strict lane (considers only +1 single-tap alternatives, matching TapHeadShadow/TapSafety on tap-only charts):
            int? d0PlusOneStrict = singleAlts.Length == 1 && singleAlts[0].IsGeometricallyLegalOnFullOriginalChart
                ? singleAlts[0].AddedTapLanes[0]
                : null;

            // Conservative joint generative strict lane (additionally requires zero competing explicit-empty or multi-tap alternatives):
            int? conservativeStrict = emptyMult == 0
                && nonEmptyAlts.Length == 1
                && nonEmptyAlts[0].IsSingleTapCandidate
                && nonEmptyAlts[0].IsGeometricallyLegalOnFullOriginalChart
                    ? nonEmptyAlts[0].AddedTapLanes[0]
                    : null;

            var contextState = ClassifyGenerativeContextState(
                target.LegalNewTapLanes.IsEmpty,
                totalComparable,
                emptyMult,
                nonEmptyAlts,
                singleAlts);

            // Count how many pairwise unions {c1, c2} of distinct observed +1 single-tap candidates were NEVER observed as a joint +2 witness!
            var observedJointMasks = deltaBuckets.Keys.ToHashSet();
            var unobservedMarginalPairs = 0;
            for (var a = 0; a < observedSingleLanes.Length; a++)
            {
                for (var b = a + 1; b < observedSingleLanes.Length; b++)
                {
                    var pairMask = (1 << observedSingleLanes[a]) | (1 << observedSingleLanes[b]);
                    if (!observedJointMasks.Contains(pairMask))
                        unobservedMarginalPairs++;
                }
            }

            rows.Add(new RiceLnGenerativeEventRow(
                EventIndex: target.Index,
                TimeMs: target.TimeMs,
                Beat: target.Beat,
                Keymode: keys,
                PopulationKind: target.PopulationKind,
                InExecutedQueryScope: true,
                SurvivesRemovingAllEventTaps: target.SurvivesAllTapRemoval,
                ConstitutesIndependentReconstructiveClock: target.SurvivesAllTapRemoval,
                JointQuerySignature: target.JointQuerySignature,
                LnPhaseSignature: target.LnPhaseSignature,
                IntactTapObservationIds: target.TapIds,
                IntactTapLanes: target.TapLanes,
                LnPhase: target.Phase,
                TotalOccupiedLanesAtInstant: target.TotalOccupiedLanes,
                GeometricallyLegalNewTapLanes: target.LegalNewTapLanes,
                LaneGeometry: target.LaneGeometry,
                TotalComparableJointDonors: totalComparable,
                RejectedSamePhaseByCausalLnHygieneCount: rejectedByHygiene,
                ExplicitEmptyDeltaDonorMultiplicity: emptyMult,
                SingleTapAdditionDonorMultiplicity: singleMult,
                MultiTapJointAdditionDonorMultiplicity: multiMult,
                ContextState: contextState,
                JointAlternatives: alternatives,
                ObservedSingleTapCandidateLanes: observedSingleLanes,
                LegalSingleTapCandidateLanes: legalSingleLanes,
                ConservativeStrictSingleTapLane: conservativeStrict,
                D0CompatiblePlusOneStrictLaneIgnoringEmptyHistory: d0PlusOneStrict,
                UnobservedMarginalPairCombinationsCount: unobservedMarginalPairs));

            // Insert current snapshot into phaseBuckets so strictly later events t' > t can query it as an earlier witness.
            if (!phaseBuckets.TryGetValue(target.LnPhaseSignature, out var targetMaskMap))
            {
                targetMaskMap = new Dictionary<int, List<IntactEventSnapshot>>();
                phaseBuckets[target.LnPhaseSignature] = targetMaskMap;
            }
            if (!targetMaskMap.TryGetValue(target.TapBitmask, out var listForMask))
            {
                listForMask = [];
                targetMaskMap[target.TapBitmask] = listForMask;
            }
            listForMask.Add(target);
        }

        return rows.MoveToImmutable();
    }

    private static RiceLnGenerativeContextState ClassifyGenerativeContextState(
        bool isGeometricallySaturated,
        int totalComparableDonors,
        int emptyMultiplicity,
        RiceLnJointDeltaAlternative[] nonEmptyAlts,
        RiceLnJointDeltaAlternative[] singleAlts)
    {
        if (isGeometricallySaturated)
            return RiceLnGenerativeContextState.GeometricallySaturatedIntactState;
        if (totalComparableDonors == 0)
            return RiceLnGenerativeContextState.NoComparableJointDonors;
        if (nonEmptyAlts.Length == 0)
            return RiceLnGenerativeContextState.ExplicitEmptyAdditionOnly;
        if (emptyMultHasCompetition(emptyMultiplicity, nonEmptyAlts))
            return RiceLnGenerativeContextState.EmptyCompetesWithNonEmptyAdditions;
        if (nonEmptyAlts.Length == 1 && singleAlts.Length == 1)
        {
            return singleAlts[0].IsGeometricallyLegalOnFullOriginalChart
                ? RiceLnGenerativeContextState.UniqueLegalSingleTapAddition
                : RiceLnGenerativeContextState.UniqueSingleTapGeometricallyIllegal;
        }
        if (singleAlts.Length == 0 && nonEmptyAlts.All(a => a.DeltaCardinality >= 2))
            return RiceLnGenerativeContextState.MultiTapJointChordAdditionOnly;

        return RiceLnGenerativeContextState.CompetingNonEmptyJointAdditions;

        static bool emptyMultHasCompetition(int emptyMult, RiceLnJointDeltaAlternative[] nonEmpty) =>
            emptyMult > 0 && nonEmpty.Length > 0;
    }

    private static RiceLnGenerativeEventRow BuildOutOfScopeRow(IntactEventSnapshot s, int keys) =>
        new(
            EventIndex: s.Index,
            TimeMs: s.TimeMs,
            Beat: s.Beat,
            Keymode: keys,
            PopulationKind: s.PopulationKind,
            InExecutedQueryScope: false,
            SurvivesRemovingAllEventTaps: s.SurvivesAllTapRemoval,
            ConstitutesIndependentReconstructiveClock: s.SurvivesAllTapRemoval,
            JointQuerySignature: s.JointQuerySignature,
            LnPhaseSignature: s.LnPhaseSignature,
            IntactTapObservationIds: s.TapIds,
            IntactTapLanes: s.TapLanes,
            LnPhase: s.Phase,
            TotalOccupiedLanesAtInstant: s.TotalOccupiedLanes,
            GeometricallyLegalNewTapLanes: s.LegalNewTapLanes,
            LaneGeometry: s.LaneGeometry,
            TotalComparableJointDonors: 0,
            RejectedSamePhaseByCausalLnHygieneCount: 0,
            ExplicitEmptyDeltaDonorMultiplicity: 0,
            SingleTapAdditionDonorMultiplicity: 0,
            MultiTapJointAdditionDonorMultiplicity: 0,
            ContextState: RiceLnGenerativeContextState.OutOfQueryScopeSeparatedPopulation,
            JointAlternatives: [],
            ObservedSingleTapCandidateLanes: [],
            LegalSingleTapCandidateLanes: [],
            ConservativeStrictSingleTapLane: null,
            D0CompatiblePlusOneStrictLaneIgnoringEmptyHistory: null,
            UnobservedMarginalPairCombinationsCount: 0);

    private static bool IsInScope(RiceLnIntactPopulationKind kind, RiceLnGenerativeScope scope) =>
        scope switch
        {
            RiceLnGenerativeScope.LnFreeRiceOnly => kind == RiceLnIntactPopulationKind.LnFreeIntactRice,
            RiceLnGenerativeScope.JointRiceLnIntact => true,
            RiceLnGenerativeScope.MixedIntactOnly => kind is RiceLnIntactPopulationKind.AnchoredMixedRiceLn
                or RiceLnIntactPopulationKind.UnanchoredInteriorRiceWithoutLnEndpoint,
            _ => throw new ArgumentOutOfRangeException(nameof(scope))
        };

    // Purely causal LN hygiene predicate (proven equivalent in AG4-03 Theorem 2, reading ZERO timestamps > target.TimeMs):
    private static bool ViolatesCausalLnHygiene(
        IntactEventSnapshot cand,
        IntactEventSnapshot target,
        HashSet<int> targetCausalPrevStartsStrictlyBeforeT)
    {
        if (cand.ActiveIdSet.Overlaps(target.ActiveIdSet))
            return true;

        foreach (var ln in cand.ActiveLns)
        {
            if (ln.EndTimeMs >= target.TimeMs || targetCausalPrevStartsStrictlyBeforeT.Contains(ln.EndTimeMs))
                return true;
        }

        return false;
    }

    private static bool VerifyZeroArbitraryTimestamps(ManiaChart chart, ImmutableArray<RiceLnGenerativeEventRow> rows)
    {
        var allowed = chart.OriginalObjects
            .SelectMany(o => o.Type == ManiaObjectType.LongNote
                ? new[] { o.StartTime, o.EndTime!.Value }
                : [o.StartTime])
            .ToHashSet();
        return rows.All(r => allowed.Contains(r.TimeMs)) && rows.Length == allowed.Count;
    }

    private static RiceLnGenerativeDenominators BuildDenominators(
        ManiaChart chart,
        ImmutableArray<RiceLnGenerativeEventRow> rows)
    {
        var taps = chart.OriginalObjects.Count(o => o.Type == ManiaObjectType.Tap);
        var lns = chart.OriginalObjects.Count(o => o.Type == ManiaObjectType.LongNote);
        var executed = rows.Where(r => r.InExecutedQueryScope).ToArray();

        return new RiceLnGenerativeDenominators(
            Keymode: chart.KeyCount,
            OriginalTotalObjects: chart.OriginalObjects.Count,
            OriginalTapObjects: taps,
            OriginalLongNoteObjects: lns,
            ExistingCanonicalEventTimestamps: rows.Length,
            LnFreeIntactRiceEvents: rows.Count(r => r.PopulationKind == RiceLnIntactPopulationKind.LnFreeIntactRice),
            AnchoredMixedRiceLnEvents: rows.Count(r => r.PopulationKind == RiceLnIntactPopulationKind.AnchoredMixedRiceLn),
            AnchoredLnOnlyEmptyTapEvents: rows.Count(r => r.PopulationKind == RiceLnIntactPopulationKind.AnchoredLnOnlyIntactEmptyTap),
            UnanchoredInteriorRiceWithoutEndpointEvents: rows.Count(r => r.PopulationKind == RiceLnIntactPopulationKind.UnanchoredInteriorRiceWithoutLnEndpoint),
            ExecutedIntactQueries: executed.Length,
            SeparatedOutOfScopeEvents: rows.Length - executed.Length,
            GeometricallySaturatedEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.GeometricallySaturatedIntactState),
            NoComparableJointDonorEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.NoComparableJointDonors),
            ExplicitEmptyAdditionOnlyEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.ExplicitEmptyAdditionOnly),
            EmptyCompetesWithNonEmptyEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.EmptyCompetesWithNonEmptyAdditions),
            UniqueLegalSingleTapAdditionEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.UniqueLegalSingleTapAddition),
            UniqueSingleTapIllegalEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.UniqueSingleTapGeometricallyIllegal),
            CompetingNonEmptyAdditionEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.CompetingNonEmptyJointAdditions),
            MultiTapJointChordOnlyEvents: executed.Count(r => r.ContextState == RiceLnGenerativeContextState.MultiTapJointChordAdditionOnly),
            TotalAcceptedJointWitnessReferences: executed.Sum(r => r.TotalComparableJointDonors),
            TotalSingleTapWitnessReferences: executed.Sum(r => r.SingleTapAdditionDonorMultiplicity),
            TotalExplicitEmptyWitnessReferences: executed.Sum(r => r.ExplicitEmptyDeltaDonorMultiplicity),
            TotalMultiTapWitnessReferences: executed.Sum(r => r.MultiTapJointAdditionDonorMultiplicity),
            MaxAlternativeDonorMultiplicity: executed.SelectMany(r => r.JointAlternatives).Select(a => a.DonorMultiplicity).DefaultIfEmpty(0).Max(),
            EventsWithCausalLnHygieneExclusions: executed.Count(r => r.RejectedSamePhaseByCausalLnHygieneCount > 0),
            EventsWithUnobservedMarginalPairCombinations: executed.Count(r => r.UnobservedMarginalPairCombinationsCount > 0));
    }

    private static void RequireValidIntactOriginalChart(ManiaChart chart)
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
                throw new ArgumentException("Tap cannot carry EndTime.", nameof(chart));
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

    private static int LanesToMask(ImmutableArray<int> lanes)
    {
        var mask = 0;
        foreach (var l in lanes)
            mask |= 1 << l;
        return mask;
    }

    private static ImmutableArray<int> MaskToSortedLanes(int mask, int keys)
    {
        if (mask == 0)
            return [];
        var b = ImmutableArray.CreateBuilder<int>();
        for (var l = 0; l < keys; l++)
        {
            if ((mask & (1 << l)) != 0)
                b.Add(l);
        }
        return b.ToImmutable();
    }

    private static ImmutableArray<int> DistinctLanes(ImmutableArray<P3CLnSpan> spans) =>
        spans.Select(s => s.Lane).Distinct().Order().ToImmutableArray();

    private static string JoinLanes(ImmutableArray<int> lanes) =>
        string.Join(',', lanes.Select(l => l.ToString(CultureInfo.InvariantCulture)));

    private static string ComputeWitnessTraceDigest(
        IEnumerable<(int TimeMs, int EventIndex, ImmutableArray<OriginalObservationId> AddedIds)> items)
    {
        using var incremental = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> buf = stackalloc byte[64];
        foreach (var (t, idx, ids) in items)
        {
            var head = FormattableString.Invariant($"{t}:{idx}:");
            var len = Encoding.ASCII.GetBytes(head, buf);
            incremental.AppendData(buf[..len]);
            for (var k = 0; k < ids.Length; k++)
            {
                var idText = k == 0
                    ? ids[k].Value.ToString(CultureInfo.InvariantCulture)
                    : "," + ids[k].Value.ToString(CultureInfo.InvariantCulture);
                var idLen = Encoding.ASCII.GetBytes(idText, buf);
                incremental.AppendData(buf[..idLen]);
            }
            incremental.AppendData(";"u8);
        }
        return Convert.ToHexString(incremental.GetHashAndReset())[..16];
    }

    private sealed class DeltaAccumulator
    {
        private readonly int _deltaMask;
        private readonly ImmutableArray<int> _deltaLanes;
        private readonly bool _retainFullTimes;
        private readonly List<int>? _times;
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        private int _count;
        private int _firstTime = int.MaxValue;
        private int _lastTime = int.MinValue;

        public DeltaAccumulator(int deltaMask, ImmutableArray<int> deltaLanes, bool retainFullTimes)
        {
            _deltaMask = deltaMask;
            _deltaLanes = deltaLanes;
            _retainFullTimes = retainFullTimes;
            if (retainFullTimes)
                _times = [];
        }

        public void AddWitness(IntactEventSnapshot cand, int deltaMask)
        {
            _count++;
            if (cand.TimeMs < _firstTime) _firstTime = cand.TimeMs;
            if (cand.TimeMs > _lastTime) _lastTime = cand.TimeMs;
            _times?.Add(cand.TimeMs);

            Span<byte> buf = stackalloc byte[64];
            var prefix = FormattableString.Invariant($"{cand.TimeMs}:{cand.Index}:");
            var pLen = Encoding.ASCII.GetBytes(prefix, buf);
            _hash.AppendData(buf[..pLen]);

            if (deltaMask != 0)
            {
                var first = true;
                foreach (var tap in cand.Taps)
                {
                    if ((deltaMask & (1 << tap.Lane)) == 0)
                        continue;
                    var s = first
                        ? tap.Id.Value.ToString(CultureInfo.InvariantCulture)
                        : "," + tap.Id.Value.ToString(CultureInfo.InvariantCulture);
                    var sLen = Encoding.ASCII.GetBytes(s, buf);
                    _hash.AppendData(buf[..sLen]);
                    first = false;
                }
            }
            _hash.AppendData(";"u8);
        }

        public RiceLnJointDeltaAlternative ToAlternative(
            HashSet<int> legalSet,
            ImmutableArray<RiceLnLaneGeometryDiagnosis> laneGeo)
        {
            _ = _deltaMask;
            var isEmpty = _deltaLanes.IsEmpty;
            var isLegal = _deltaLanes.All(legalSet.Contains);
            var blockers = _deltaLanes
                .Where(l => !legalSet.Contains(l))
                .Select(l => laneGeo[l].BlockerKind)
                .Distinct()
                .ToImmutableArray();

            var digest = Convert.ToHexString(_hash.GetHashAndReset())[..16];
            _hash.Dispose();

            return new RiceLnJointDeltaAlternative(
                DeltaSignature: P3CObservation.FormatResponseSignature(_deltaLanes),
                DeltaCardinality: _deltaLanes.Length,
                AddedTapLanes: _deltaLanes,
                IsExplicitEmptyDelta: isEmpty,
                IsSingleTapCandidate: _deltaLanes.Length == 1,
                IsGeometricallyLegalOnFullOriginalChart: isLegal,
                CandidateBlockerKinds: blockers,
                DonorMultiplicity: _count,
                FirstWitnessTimeMs: _firstTime,
                LastWitnessTimeMs: _lastTime,
                WitnessTraceDigestSha256: digest,
                FullWitnessTimesMs: _retainFullTimes ? _times!.Order().ToImmutableArray() : null);
        }
    }

    private sealed record IntactEventSnapshot(
        int Index,
        int TimeMs,
        decimal Beat,
        RiceLnIntactPopulationKind PopulationKind,
        bool SurvivesAllTapRemoval,
        string JointQuerySignature,
        string LnPhaseSignature,
        ImmutableArray<P3CTapPoint> Taps,
        ImmutableArray<OriginalObservationId> TapIds,
        ImmutableArray<int> TapLanes,
        int TapBitmask,
        P3CLnPhaseState Phase,
        ImmutableArray<int> TotalOccupiedLanes,
        ImmutableArray<int> LegalNewTapLanes,
        ImmutableArray<RiceLnLaneGeometryDiagnosis> LaneGeometry,
        ImmutableArray<P3CLnSpan> ActiveLns,
        HashSet<OriginalObservationId> ActiveIdSet,
        ImmutableArray<OriginalObservationId> AllOriginalIdsSorted);
}
