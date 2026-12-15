using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;
using ManiaAddNotesLab.Core;

internal enum TapChartStatus
{
    Evaluated,
    ExcludedOutOfScope,
    IntegrityFailure
}

internal enum TapOutOfScopeCause
{
    InvalidKeyCount,
    MissingUninheritedTimingPoint,
    PriorAdditionsOrReplacementsPresent,
    SyntheticOriginalObject,
    UncertainOriginalOrigin,
    ObjectOutsideLaneBounds,
    LongNotePresent,
    DuplicateHeadPosition,
    ShadowDomainRejected
}

internal enum TapAbstentionCause
{
    NoneEligibleForU,
    SaturatedEvent,
    NoEarlierChordDonors,
    EmptyAlternativesDespiteDonors,
    SingleAlternativeIllegal,
    CompetingAlternativesAllIllegal,
    CompetingAlternativesSingleLegalNoBackoff,
    CompetingAlternativesMultipleLegal,
    SelectorAbstainedWithSingleLegalAlternative,
    InvalidatedByIntegrityFailure
}

internal enum TapIntegrityFailureKind
{
    CallbackStrictMismatch,
    CallbackReturnedNullLegalSet,
    CallbackLegalLaneOutOfRange,
    CallbackDuplicateLegalLane,
    CallbackOccupiedEventLaneMarkedLegal,
    CallbackStrictLaneOutOfRange,
    CallbackStrictLaneNotGeometricallyLegal,
    CallbackStrictLaneUnsupportedByEvidence
}

internal enum TapChartObservationalOutcome
{
    ExcludedOutOfScope,
    InvalidatedByIntegrityFailure,
    NoInRangeEvents,
    NoEligibleEvents,
    EligibleWithoutContrast,
    EligibleWithContrast
}

internal sealed record TapIntegrityFinding(
    TapIntegrityFailureKind Kind,
    int? EventTimeMs,
    string Detail);

internal readonly record struct TapClosedMsRange(int? StartMs = null, int? EndMs = null)
{
    public bool Contains(int timeMs) =>
        (StartMs is null || timeMs >= StartMs.Value)
        && (EndMs is null || timeMs <= EndMs.Value);

    public void Validate()
    {
        if (StartMs is not null && EndMs is not null && StartMs.Value > EndMs.Value)
            throw new ArgumentException("StartMs must be less than or equal to EndMs in a closed ms range.");
    }
}

internal sealed record TapAlternativeObservation(
    int CompletionLane,
    string RelationSignature,
    int WitnessCount,
    int PreRangeWitnessCount,
    bool IsGeometricallyLegal,
    ImmutableArray<string> WitnessSourceGroupIds,
    ImmutableArray<int> WitnessHeadTimes);

internal sealed record TapEventObservationRow(
    string ChartId,
    string ChartFingerprint,
    int EventIndexInRange,
    int TimeMs,
    int Keymode,
    ImmutableArray<OriginalObservationId> EventIds,
    ImmutableArray<int> OriginalTapLanes,
    bool IsHeadSaturated,
    int EarlierChordDonorGroupCount,
    ImmutableArray<TapAlternativeObservation> Alternatives,
    ImmutableArray<int> EvidenceLanes,
    ImmutableArray<int> LegalLanes,
    ImmutableArray<int> EvidenceLegalIntersectionLanes,
    int DistinctAlternativeCount,
    int TotalWitnessReferences,
    int DistinctWitnessSourceGroups,
    int PreRangeWitnessReferences,
    int MaxAlternativeWitnessMultiplicity,
    int? StrictLaneU,
    bool IsEligibleForU,
    bool IsControlCAvailable,
    ImmutableArray<int> ControlCandidatePoolLanes,
    ImmutableArray<int> ControlDistinctFromULanes,
    bool CanUAndCDiffer,
    bool AreUAndCIdenticalForced,
    bool StrictSelectedUnderCompetitionDiagnostic,
    TapAbstentionCause AbstentionCause,
    bool HasIntegrityFailure)
{
    public bool HasCompletionContext => DistinctAlternativeCount > 0;
    public bool IsSingleAlternative => DistinctAlternativeCount == 1;
    public bool HasCompetingAlternatives => DistinctAlternativeCount > 1;
    public bool IsGeometrySaturated => LegalLanes.IsEmpty;
}

internal sealed record TapObservationDenominators(
    int OfferedCharts,
    int ValidInScopeCharts,
    int OutOfScopeCharts,
    int IntegrityFailedCharts,
    int OriginalObjects,
    int OriginalEvents,
    int OutOfRangeEvents,
    int InRangeEvents,
    int WholeChartShadowQueries,
    int ExecutedRangeQueries,
    int EventsWithAlternatives,
    int UEligibleEvents);

internal sealed record TapAbstentionBreakdown(
    int SaturatedEvent,
    int NoEarlierChordDonors,
    int EmptyAlternativesDespiteDonors,
    int SingleAlternativeIllegal,
    int CompetingAlternativesAllIllegal,
    int CompetingAlternativesSingleLegalNoBackoff,
    int CompetingAlternativesMultipleLegal,
    int SelectorAbstainedWithSingleLegalAlternative)
{
    public int TotalAbstentions =>
        SaturatedEvent
        + NoEarlierChordDonors
        + EmptyAlternativesDespiteDonors
        + SingleAlternativeIllegal
        + CompetingAlternativesAllIllegal
        + CompetingAlternativesSingleLegalNoBackoff
        + CompetingAlternativesMultipleLegal
        + SelectorAbstainedWithSingleLegalAlternative;
}

internal sealed record TapChartObservationReport(
    string SchemaVersion,
    string ExperimentIdentity,
    string ChartId,
    string? ChartFingerprint,
    string? ByteSha256,
    TapClosedMsRange RequestedRange,
    TapChartStatus Status,
    TapChartObservationalOutcome Outcome,
    ImmutableArray<TapOutOfScopeCause> OutOfScopeCauses,
    ImmutableArray<TapIntegrityFinding> IntegrityFailures,
    int Keymode,
    int OriginalObjectCount,
    int OriginalEventCount,
    int InRangeEventCount,
    int OutOfRangeEventCount,
    int WholeChartShadowQueries,
    int ExecutedQueries,
    int EventsWithoutCompletionContext,
    int EventsWithNoEarlierDonors,
    int EventsWithEmptyAlternativesDespiteDonors,
    int EventsWithAlternatives,
    int TotalAlternativeInstances,
    int DistinctAlternativeRelationCount,
    int TotalWitnessReferences,
    int DistinctWitnessSourceGroupCount,
    int AlternativesWithMultipleWitnesses,
    int MaxWitnessMultiplicity,
    int InRangeEventsWithPreRangeWitnesses,
    int PreRangeWitnessReferenceCount,
    int SingleAlternativeEvents,
    int CompetingAlternativeEvents,
    int SaturatedEvents,
    int ZeroLegalLaneEvents,
    int TotalGeometricallyLegalCandidates,
    int EventsWithLegalCandidates,
    int TotalEvidenceLegalIntersectionCandidates,
    int EventsWithNonEmptyEvidenceLegalIntersection,
    int UEligibleEvents,
    int ControlCAvailableEvents,
    int UAndCCanDifferEvents,
    int UAndCIdenticalForcedEvents,
    TapAbstentionBreakdown Abstentions,
    TapObservationDenominators Denominators,
    ImmutableArray<TapEventObservationRow> Rows)
{
    public bool IsValidObservationalRun => Status == TapChartStatus.Evaluated && IntegrityFailures.IsEmpty;
}

internal sealed record TapPanelObservationSummary(
    string SchemaVersion,
    string ExperimentIdentity,
    string PanelId,
    TapObservationDenominators Denominators,
    int EventsWithoutCompletionContext,
    int EventsWithNoEarlierDonors,
    int EventsWithEmptyAlternativesDespiteDonors,
    int EventsWithAlternatives,
    int TotalAlternativeInstances,
    int DistinctAlternativeRelationSignaturesAcrossPanel,
    int TotalWitnessReferences,
    int AlternativesWithMultipleWitnesses,
    int MaxWitnessMultiplicity,
    int InRangeEventsWithPreRangeWitnesses,
    int SingleAlternativeEvents,
    int CompetingAlternativeEvents,
    int SaturatedEvents,
    int ZeroLegalLaneEvents,
    int TotalGeometricallyLegalCandidates,
    int TotalEvidenceLegalIntersectionCandidates,
    int UEligibleEvents,
    int ControlCAvailableEvents,
    int UAndCCanDifferEvents,
    int UAndCIdenticalForcedEvents,
    TapAbstentionBreakdown Abstentions,
    ImmutableArray<TapChartObservationReport> Charts);

// Derived from Antigravity AG2. Measure uses the verified byte envelope
// and native geometry. Observe also supports synthetic callback controls.
internal static class TapObservation
{
    public const string InstrumentSchemaVersion = "tap-observation.1";
    public const string ExperimentIdentity = "mapper-derived.tap-intact.1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string SerializeJson<T>(T value) => JsonSerializer.Serialize(value, JsonOptions);

    // Bind exact bytes, closed range and native geometry in one operation.
    // Never interpret a malformed chart or a broken callback as low coverage.
    public static TapChartObservationReport Measure(ReadOnlySpan<byte> bytes, TapPanelInput.Expected expected,
        TapClosedMsRange range, CancellationToken cancellation = default)
    {
        var chart = TapPanelInput.Check(bytes, expected, cancellation);
        TapSafety? safety = null;
        var report = Observe(chart, range, row =>
        {
            cancellation.ThrowIfCancellationRequested();
            return (safety ??= new TapSafety(chart)).Review(row);
        }, expected.Sha256, expected.Sha256);
        cancellation.ThrowIfCancellationRequested();
        if (report.Status == TapChartStatus.IntegrityFailure
            || report.OutOfScopeCauses.Any(c => c != TapOutOfScopeCause.LongNotePresent))
            throw new InvalidDataException("Panel chart failed integrity checks.");
        return report;
    }

    public static TapChartObservationReport Observe(
        ManiaChart chart,
        Func<TapHeadShadow.Observation, (int[] Legal, int? StrictLane)> evaluateGeometryAndStrictSelector,
        int? startMs = null,
        int? endMs = null,
        string? chartId = null,
        string? byteSha256 = null) =>
        Observe(chart, new TapClosedMsRange(startMs, endMs), evaluateGeometryAndStrictSelector, chartId, byteSha256);

    public static TapChartObservationReport Observe(
        ManiaChart chart,
        TapClosedMsRange range,
        Func<TapHeadShadow.Observation, (int[] Legal, int? StrictLane)> evaluateGeometryAndStrictSelector,
        string? chartId = null,
        string? byteSha256 = null)
    {
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(evaluateGeometryAndStrictSelector);
        range.Validate();

        var originalEventsDistinctCount = chart.OriginalObjects.Select(x => x.StartTime).Distinct().Count();
        var preScopeCauses = ClassifyPreInspectScopeExclusions(chart);
        var fingerprint = TapHeadShadow.Invariant(() => TryComputeChartFingerprint(chart));
        var resolvedId = !string.IsNullOrWhiteSpace(chartId)
            ? chartId
            : fingerprint is not null ? $"chart-{fingerprint[..12]}" : "chart-out-of-scope";

        if (!preScopeCauses.IsEmpty)
        {
            return BuildOutOfScopeReport(resolvedId, fingerprint, byteSha256, range, chart.KeyCount,
                chart.OriginalObjects.Count, originalEventsDistinctCount, preScopeCauses);
        }

        ImmutableArray<TapHeadShadow.Observation> shadowRows;
        try
        {
            // Required contract: invoke TapHeadShadow.Inspect directly as-is.
            shadowRows = TapHeadShadow.Inspect(chart);
        }
        catch (ArgumentException)
        {
            var shadowCauses = ClassifyTapHeadShadowDomainCauses(chart);
            if (shadowCauses.IsEmpty)
                shadowCauses = [TapOutOfScopeCause.ShadowDomainRejected];
            return BuildOutOfScopeReport(resolvedId, fingerprint, byteSha256, range, chart.KeyCount,
                chart.OriginalObjects.Count, originalEventsDistinctCount, shadowCauses);
        }

        return EvaluateShadowRows(chart, resolvedId, fingerprint!, byteSha256, range, shadowRows,
            evaluateGeometryAndStrictSelector);
    }

    private static TapChartObservationReport EvaluateShadowRows(
        ManiaChart chart,
        string chartId,
        string expectedFingerprint,
        string? byteSha256,
        TapClosedMsRange range,
        ImmutableArray<TapHeadShadow.Observation> shadowRows,
        Func<TapHeadShadow.Observation, (int[] Legal, int? StrictLane)> evaluateGeometryAndStrictSelector)
    {
        if (!shadowRows.Select(r => r.Time).SequenceEqual(chart.OriginalObjects.Select(o => o.StartTime).Distinct().Order())
            || shadowRows.Any(row => row.Fingerprint != expectedFingerprint))
            throw new InvalidDataException("Incomplete or foreign shadow rows.");
        var integrityFailures = new List<TapIntegrityFinding>();

        // Precompute sorted chord donor timestamps (original simultaneous head groups with size >= 2)
        // to distinguish AbsenceOfDonors from EmptyAlternativesDespiteDonors without recalculating D0.
        var chordDonorTimes = chart.OriginalObjects
            .GroupBy(x => x.StartTime)
            .Where(g => g.Count() >= 2)
            .Select(g => g.Key)
            .OrderBy(t => t)
            .ToArray();

        var originalLanesByTime = chart.OriginalObjects
            .GroupBy(x => x.StartTime)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => x.Lane).OrderBy(l => l).ToImmutableArray());

        var rowsBuilder = ImmutableArray.CreateBuilder<TapEventObservationRow>();
        var executedQueries = 0;

        for (var i = 0; i < shadowRows.Length; i++)
        {
            var shadow = shadowRows[i];
            if (!range.Contains(shadow.Time))
                continue;

            var eventIndexInRange = executedQueries++;
            var originalLanes = originalLanesByTime[shadow.Time];
            var originalLaneSet = originalLanes.ToHashSet();
            var isHeadSaturated = originalLanes.Length == chart.KeyCount;
            var earlierChordDonorCount = CountStrictlyLessThan(chordDonorTimes, shadow.Time);

            var (rawLegal, strictLane) = evaluateGeometryAndStrictSelector(shadow);
            var rowIntegrityFailed = ValidateCallbackResult(
                chart.KeyCount, shadow, originalLaneSet, rawLegal, strictLane, integrityFailures);

            var normalizedLegal = rawLegal is null
                ? ImmutableArray<int>.Empty
                : rawLegal.Where(l => l >= 0 && l < chart.KeyCount).Distinct().OrderBy(l => l).ToImmutableArray();
            var legalSet = normalizedLegal.ToHashSet();

            var altObservations = shadow.Alternatives.Select(alt =>
            {
                var preRangeCount = range.StartMs is int startBound
                    ? alt.Witnesses.Count(w => w.HeadTime < startBound)
                    : 0;
                return new TapAlternativeObservation(
                    alt.Key.CompletionLane,
                    alt.Key.RelationSignature,
                    alt.Witnesses.Length,
                    preRangeCount,
                    legalSet.Contains(alt.Key.CompletionLane),
                    alt.Witnesses.Select(w => w.SourceGroupId).ToImmutableArray(),
                    alt.Witnesses.Select(w => w.HeadTime).ToImmutableArray());
            }).ToImmutableArray();

            // Preserve TapHeadShadow's deterministic alternative lane list, plus sorted set intersection E ∩ G.
            var evidenceLanes = shadow.Alternatives.Select(a => a.Key.CompletionLane).ToImmutableArray();
            var intersectionLanes = evidenceLanes.Where(legalSet.Contains).Distinct().OrderBy(l => l).ToImmutableArray();

            var totalWitnessRefs = shadow.Alternatives.Sum(a => a.Witnesses.Length);
            var distinctWitnessGroups = shadow.Alternatives
                .SelectMany(a => a.Witnesses)
                .Select(w => w.SourceGroupId)
                .Distinct(StringComparer.Ordinal)
                .Count();
            var preRangeWitnessRefs = altObservations.Sum(a => a.PreRangeWitnessCount);
            var maxMultiplicity = shadow.Alternatives.IsEmpty
                ? 0
                : shadow.Alternatives.Max(a => a.Witnesses.Length);

            var rowHasAnyIntegrityIssue = rowIntegrityFailed
                || integrityFailures.Any(f => f.EventTimeMs == shadow.Time || f.EventTimeMs is null);

            var isEligibleForU = !rowHasAnyIntegrityIssue && strictLane is not null;
            var isControlAvailable = isEligibleForU && !normalizedLegal.IsEmpty;
            var controlPool = isControlAvailable ? normalizedLegal : ImmutableArray<int>.Empty;
            var controlDistinctFromU = isControlAvailable
                ? normalizedLegal.Where(l => l != strictLane!.Value).ToImmutableArray()
                : ImmutableArray<int>.Empty;
            var canDiffer = isControlAvailable && !controlDistinctFromU.IsEmpty;
            var identicalForced = isControlAvailable && controlDistinctFromU.IsEmpty;
            var strictUnderCompetitionDiag = strictLane is not null && shadow.Alternatives.Length > 1;

            var abstentionCause = ClassifyAbstentionCause(
                rowHasAnyIntegrityIssue,
                isEligibleForU,
                isHeadSaturated,
                earlierChordDonorCount,
                shadow.Alternatives.Length,
                intersectionLanes.Length);

            rowsBuilder.Add(new TapEventObservationRow(
                ChartId: chartId,
                ChartFingerprint: shadow.Fingerprint,
                EventIndexInRange: eventIndexInRange,
                TimeMs: shadow.Time,
                Keymode: chart.KeyCount,
                EventIds: shadow.EventIds,
                OriginalTapLanes: originalLanes,
                IsHeadSaturated: isHeadSaturated,
                EarlierChordDonorGroupCount: earlierChordDonorCount,
                Alternatives: altObservations,
                EvidenceLanes: evidenceLanes,
                LegalLanes: normalizedLegal,
                EvidenceLegalIntersectionLanes: intersectionLanes,
                DistinctAlternativeCount: shadow.Alternatives.Length,
                TotalWitnessReferences: totalWitnessRefs,
                DistinctWitnessSourceGroups: distinctWitnessGroups,
                PreRangeWitnessReferences: preRangeWitnessRefs,
                MaxAlternativeWitnessMultiplicity: maxMultiplicity,
                StrictLaneU: isEligibleForU ? strictLane : null,
                IsEligibleForU: isEligibleForU,
                IsControlCAvailable: isControlAvailable,
                ControlCandidatePoolLanes: controlPool,
                ControlDistinctFromULanes: controlDistinctFromU,
                CanUAndCDiffer: canDiffer,
                AreUAndCIdenticalForced: identicalForced,
                StrictSelectedUnderCompetitionDiagnostic: strictUnderCompetitionDiag,
                AbstentionCause: abstentionCause,
                HasIntegrityFailure: rowHasAnyIntegrityIssue));
        }

        var rows = rowsBuilder.ToImmutable();
        var immutableFailures = integrityFailures.ToImmutableArray();
        var hasIntegrityFailure = !immutableFailures.IsEmpty;

        // If any chart-level integrity failure occurred, invalidate all rows cleanly.
        if (hasIntegrityFailure && rows.Any(r => !r.HasIntegrityFailure))
        {
            rows = rows.Select(r => r with
            {
                StrictLaneU = null,
                IsEligibleForU = false,
                IsControlCAvailable = false,
                ControlCandidatePoolLanes = [],
                ControlDistinctFromULanes = [],
                CanUAndCDiffer = false,
                AreUAndCIdenticalForced = false,
                AbstentionCause = TapAbstentionCause.InvalidatedByIntegrityFailure,
                HasIntegrityFailure = true
            }).ToImmutableArray();
        }

        var inRangeCount = rows.Length;
        var outOfRangeCount = shadowRows.Length - inRangeCount;
        var validRows = hasIntegrityFailure ? ImmutableArray<TapEventObservationRow>.Empty : rows;

        var abstentions = new TapAbstentionBreakdown(
            SaturatedEvent: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.SaturatedEvent),
            NoEarlierChordDonors: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.NoEarlierChordDonors),
            EmptyAlternativesDespiteDonors: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.EmptyAlternativesDespiteDonors),
            SingleAlternativeIllegal: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.SingleAlternativeIllegal),
            CompetingAlternativesAllIllegal: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.CompetingAlternativesAllIllegal),
            CompetingAlternativesSingleLegalNoBackoff: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.CompetingAlternativesSingleLegalNoBackoff),
            CompetingAlternativesMultipleLegal: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.CompetingAlternativesMultipleLegal),
            SelectorAbstainedWithSingleLegalAlternative: validRows.Count(r => r.AbstentionCause == TapAbstentionCause.SelectorAbstainedWithSingleLegalAlternative));

        var uEligibleCount = validRows.Count(r => r.IsEligibleForU);
        var controlAvailableCount = validRows.Count(r => r.IsControlCAvailable);
        var canDifferCount = validRows.Count(r => r.CanUAndCDiffer);
        var identicalForcedCount = validRows.Count(r => r.AreUAndCIdenticalForced);
        var eventsWithAlternatives = validRows.Count(r => r.HasCompletionContext);
        var eventsWithoutContext = validRows.Count(r => !r.HasCompletionContext);

        var status = hasIntegrityFailure ? TapChartStatus.IntegrityFailure : TapChartStatus.Evaluated;
        var outcome = hasIntegrityFailure
            ? TapChartObservationalOutcome.InvalidatedByIntegrityFailure
            : inRangeCount == 0
                ? TapChartObservationalOutcome.NoInRangeEvents
                : uEligibleCount == 0
                    ? TapChartObservationalOutcome.NoEligibleEvents
                    : canDifferCount == 0
                        ? TapChartObservationalOutcome.EligibleWithoutContrast
                        : TapChartObservationalOutcome.EligibleWithContrast;

        var denominators = new TapObservationDenominators(
            OfferedCharts: 1,
            ValidInScopeCharts: hasIntegrityFailure ? 0 : 1,
            OutOfScopeCharts: 0,
            IntegrityFailedCharts: hasIntegrityFailure ? 1 : 0,
            OriginalObjects: chart.OriginalObjects.Count,
            OriginalEvents: shadowRows.Length,
            OutOfRangeEvents: outOfRangeCount,
            InRangeEvents: inRangeCount,
            WholeChartShadowQueries: shadowRows.Length,
            ExecutedRangeQueries: executedQueries,
            EventsWithAlternatives: eventsWithAlternatives,
            UEligibleEvents: uEligibleCount);

        var distinctRelations = validRows
            .SelectMany(r => r.Alternatives)
            .Select(a => a.RelationSignature)
            .Distinct(StringComparer.Ordinal)
            .Count();
        var distinctWitnessGroupsChart = validRows
            .SelectMany(r => r.Alternatives)
            .SelectMany(a => a.WitnessSourceGroupIds)
            .Distinct(StringComparer.Ordinal)
            .Count();
        var multiWitnessAlts = validRows
            .SelectMany(r => r.Alternatives)
            .Count(a => a.WitnessCount > 1);
        var maxWitnessMult = validRows.IsEmpty
            ? 0
            : validRows.Max(r => r.MaxAlternativeWitnessMultiplicity);

        return new TapChartObservationReport(
            SchemaVersion: InstrumentSchemaVersion,
            ExperimentIdentity: ExperimentIdentity,
            ChartId: chartId,
            ChartFingerprint: expectedFingerprint,
            ByteSha256: byteSha256,
            RequestedRange: range,
            Status: status,
            Outcome: outcome,
            OutOfScopeCauses: [],
            IntegrityFailures: immutableFailures,
            Keymode: chart.KeyCount,
            OriginalObjectCount: chart.OriginalObjects.Count,
            OriginalEventCount: shadowRows.Length,
            InRangeEventCount: inRangeCount,
            OutOfRangeEventCount: outOfRangeCount,
            WholeChartShadowQueries: shadowRows.Length,
            ExecutedQueries: executedQueries,
            EventsWithoutCompletionContext: eventsWithoutContext,
            EventsWithNoEarlierDonors: validRows.Count(r => !r.HasCompletionContext && !r.IsHeadSaturated && r.EarlierChordDonorGroupCount == 0),
            EventsWithEmptyAlternativesDespiteDonors: validRows.Count(r => !r.HasCompletionContext && !r.IsHeadSaturated && r.EarlierChordDonorGroupCount > 0),
            EventsWithAlternatives: eventsWithAlternatives,
            TotalAlternativeInstances: validRows.Sum(r => r.DistinctAlternativeCount),
            DistinctAlternativeRelationCount: distinctRelations,
            TotalWitnessReferences: validRows.Sum(r => r.TotalWitnessReferences),
            DistinctWitnessSourceGroupCount: distinctWitnessGroupsChart,
            AlternativesWithMultipleWitnesses: multiWitnessAlts,
            MaxWitnessMultiplicity: maxWitnessMult,
            InRangeEventsWithPreRangeWitnesses: validRows.Count(r => r.PreRangeWitnessReferences > 0),
            PreRangeWitnessReferenceCount: validRows.Sum(r => r.PreRangeWitnessReferences),
            SingleAlternativeEvents: validRows.Count(r => r.IsSingleAlternative),
            CompetingAlternativeEvents: validRows.Count(r => r.HasCompetingAlternatives),
            SaturatedEvents: validRows.Count(r => r.IsHeadSaturated),
            ZeroLegalLaneEvents: validRows.Count(r => r.IsGeometrySaturated),
            TotalGeometricallyLegalCandidates: validRows.Sum(r => r.LegalLanes.Length),
            EventsWithLegalCandidates: validRows.Count(r => !r.LegalLanes.IsEmpty),
            TotalEvidenceLegalIntersectionCandidates: validRows.Sum(r => r.EvidenceLegalIntersectionLanes.Length),
            EventsWithNonEmptyEvidenceLegalIntersection: validRows.Count(r => !r.EvidenceLegalIntersectionLanes.IsEmpty),
            UEligibleEvents: uEligibleCount,
            ControlCAvailableEvents: controlAvailableCount,
            UAndCCanDifferEvents: canDifferCount,
            UAndCIdenticalForcedEvents: identicalForcedCount,
            Abstentions: abstentions,
            Denominators: denominators,
            Rows: rows);
    }

    public static TapPanelObservationSummary Aggregate(
        string panelId,
        IEnumerable<TapChartObservationReport> chartReports)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(panelId);
        ArgumentNullException.ThrowIfNull(chartReports);

        var charts = chartReports.ToImmutableArray();
        if (charts.DistinctBy(c => c.ChartId).Count() != charts.Length
            || charts.Where(c => c.ChartFingerprint != null).GroupBy(c => c.ChartFingerprint).Any(g => g.Count() > 1)
            || charts.Where(c => c.ByteSha256 != null).GroupBy(c => c.ByteSha256).Any(g => g.Count() > 1))
            throw new InvalidDataException("Duplicate chart.");
        var valid = charts.Where(c => c.IsValidObservationalRun).ToImmutableArray();

        var denominators = new TapObservationDenominators(
            OfferedCharts: charts.Length,
            ValidInScopeCharts: charts.Count(c => c.Status == TapChartStatus.Evaluated),
            OutOfScopeCharts: charts.Count(c => c.Status == TapChartStatus.ExcludedOutOfScope),
            IntegrityFailedCharts: charts.Count(c => c.Status == TapChartStatus.IntegrityFailure),
            OriginalObjects: charts.Sum(c => c.OriginalObjectCount),
            OriginalEvents: charts.Sum(c => c.OriginalEventCount),
            OutOfRangeEvents: valid.Sum(c => c.OutOfRangeEventCount),
            InRangeEvents: valid.Sum(c => c.InRangeEventCount),
            WholeChartShadowQueries: valid.Sum(c => c.WholeChartShadowQueries),
            ExecutedRangeQueries: valid.Sum(c => c.ExecutedQueries),
            EventsWithAlternatives: valid.Sum(c => c.EventsWithAlternatives),
            UEligibleEvents: valid.Sum(c => c.UEligibleEvents));

        var abstentions = new TapAbstentionBreakdown(
            SaturatedEvent: valid.Sum(c => c.Abstentions.SaturatedEvent),
            NoEarlierChordDonors: valid.Sum(c => c.Abstentions.NoEarlierChordDonors),
            EmptyAlternativesDespiteDonors: valid.Sum(c => c.Abstentions.EmptyAlternativesDespiteDonors),
            SingleAlternativeIllegal: valid.Sum(c => c.Abstentions.SingleAlternativeIllegal),
            CompetingAlternativesAllIllegal: valid.Sum(c => c.Abstentions.CompetingAlternativesAllIllegal),
            CompetingAlternativesSingleLegalNoBackoff: valid.Sum(c => c.Abstentions.CompetingAlternativesSingleLegalNoBackoff),
            CompetingAlternativesMultipleLegal: valid.Sum(c => c.Abstentions.CompetingAlternativesMultipleLegal),
            SelectorAbstainedWithSingleLegalAlternative: valid.Sum(c => c.Abstentions.SelectorAbstainedWithSingleLegalAlternative));

        var distinctSignatures = valid
            .SelectMany(c => c.Rows)
            .SelectMany(r => r.Alternatives)
            .Select(a => a.RelationSignature)
            .Distinct(StringComparer.Ordinal)
            .Count();

        return new TapPanelObservationSummary(
            SchemaVersion: InstrumentSchemaVersion,
            ExperimentIdentity: ExperimentIdentity,
            PanelId: panelId,
            Denominators: denominators,
            EventsWithoutCompletionContext: valid.Sum(c => c.EventsWithoutCompletionContext),
            EventsWithNoEarlierDonors: valid.Sum(c => c.EventsWithNoEarlierDonors),
            EventsWithEmptyAlternativesDespiteDonors: valid.Sum(c => c.EventsWithEmptyAlternativesDespiteDonors),
            EventsWithAlternatives: valid.Sum(c => c.EventsWithAlternatives),
            TotalAlternativeInstances: valid.Sum(c => c.TotalAlternativeInstances),
            DistinctAlternativeRelationSignaturesAcrossPanel: distinctSignatures,
            TotalWitnessReferences: valid.Sum(c => c.TotalWitnessReferences),
            AlternativesWithMultipleWitnesses: valid.Sum(c => c.AlternativesWithMultipleWitnesses),
            MaxWitnessMultiplicity: valid.IsEmpty ? 0 : valid.Max(c => c.MaxWitnessMultiplicity),
            InRangeEventsWithPreRangeWitnesses: valid.Sum(c => c.InRangeEventsWithPreRangeWitnesses),
            SingleAlternativeEvents: valid.Sum(c => c.SingleAlternativeEvents),
            CompetingAlternativeEvents: valid.Sum(c => c.CompetingAlternativeEvents),
            SaturatedEvents: valid.Sum(c => c.SaturatedEvents),
            ZeroLegalLaneEvents: valid.Sum(c => c.ZeroLegalLaneEvents),
            TotalGeometricallyLegalCandidates: valid.Sum(c => c.TotalGeometricallyLegalCandidates),
            TotalEvidenceLegalIntersectionCandidates: valid.Sum(c => c.TotalEvidenceLegalIntersectionCandidates),
            UEligibleEvents: valid.Sum(c => c.UEligibleEvents),
            ControlCAvailableEvents: valid.Sum(c => c.ControlCAvailableEvents),
            UAndCCanDifferEvents: valid.Sum(c => c.UAndCCanDifferEvents),
            UAndCIdenticalForcedEvents: valid.Sum(c => c.UAndCIdenticalForcedEvents),
            Abstentions: abstentions,
            Charts: charts);
    }
    private static ImmutableArray<TapOutOfScopeCause> ClassifyPreInspectScopeExclusions(ManiaChart chart)
    {
        var causes = ImmutableArray.CreateBuilder<TapOutOfScopeCause>();
        if (chart.KeyCount is < 1 or > 18)
            causes.Add(TapOutOfScopeCause.InvalidKeyCount);
        if (!chart.TimingPoints.Any(t => t.BeatLength > 0))
            causes.Add(TapOutOfScopeCause.MissingUninheritedTimingPoint);
        if (chart.AddedObjects.Count > 0 || chart.ArticulationReplacements.Count > 0)
            causes.Add(TapOutOfScopeCause.PriorAdditionsOrReplacementsPresent);

        // If pre-inspect exclusions already apply, also record any object-level domain exclusions for full visibility.
        if (causes.Count > 0)
            causes.AddRange(ClassifyTapHeadShadowDomainCauses(chart));

        return causes.Distinct().ToImmutableArray();
    }

    private static ImmutableArray<TapOutOfScopeCause> ClassifyTapHeadShadowDomainCauses(ManiaChart chart)
    {
        var causes = ImmutableArray.CreateBuilder<TapOutOfScopeCause>();
        if (chart.OriginalObjects.Any(x => x.IsSynthetic))
            causes.Add(TapOutOfScopeCause.SyntheticOriginalObject);
        if (chart.OriginalObjects.Any(x => x.Origin != AddedObjectOrigin.None))
            causes.Add(TapOutOfScopeCause.UncertainOriginalOrigin);
        if (chart.OriginalObjects.Any(x => x.Lane < 0 || x.Lane >= chart.KeyCount))
            causes.Add(TapOutOfScopeCause.ObjectOutsideLaneBounds);
        if (chart.OriginalObjects.Any(x => x.Type != ManiaObjectType.Tap || x.EndTime != null))
            causes.Add(TapOutOfScopeCause.LongNotePresent);
        if (chart.OriginalObjects.DistinctBy(x => (x.StartTime, x.Lane)).Count() != chart.OriginalObjects.Count)
            causes.Add(TapOutOfScopeCause.DuplicateHeadPosition);
        return causes.ToImmutable();
    }

    private static bool ValidateCallbackResult(
        int keyCount,
        TapHeadShadow.Observation shadow,
        HashSet<int> occupiedOriginalLanes,
        int[]? rawLegal,
        int? strictLane,
        List<TapIntegrityFinding> findings)
    {
        var failed = false;
        if (rawLegal is null)
        {
            findings.Add(new(TapIntegrityFailureKind.CallbackReturnedNullLegalSet, shadow.Time,
                $"Callback returned null Legal array at t={shadow.Time}."));
            return true;
        }

        var legalSeen = new HashSet<int>();
        foreach (var lane in rawLegal)
        {
            if (lane < 0 || lane >= keyCount)
            {
                findings.Add(new(TapIntegrityFailureKind.CallbackLegalLaneOutOfRange, shadow.Time,
                    $"Callback returned out-of-range legal lane {lane} for K={keyCount} at t={shadow.Time}."));
                failed = true;
            }
            if (!legalSeen.Add(lane))
            {
                findings.Add(new(TapIntegrityFailureKind.CallbackDuplicateLegalLane, shadow.Time,
                    $"Callback returned duplicate legal lane {lane} at t={shadow.Time}."));
                failed = true;
            }
            if (occupiedOriginalLanes.Contains(lane))
            {
                findings.Add(new(TapIntegrityFailureKind.CallbackOccupiedEventLaneMarkedLegal, shadow.Time,
                    $"Callback marked already-occupied original tap lane {lane} as legal at t={shadow.Time}."));
                failed = true;
            }
        }

        if (strictLane is int u)
        {
            if (u < 0 || u >= keyCount)
            {
                findings.Add(new(TapIntegrityFailureKind.CallbackStrictLaneOutOfRange, shadow.Time,
                    $"Callback returned out-of-range StrictLane {u} for K={keyCount} at t={shadow.Time}."));
                failed = true;
            }
            if (!legalSeen.Contains(u))
            {
                findings.Add(new(TapIntegrityFailureKind.CallbackStrictLaneNotGeometricallyLegal, shadow.Time,
                    $"Callback returned StrictLane {u} outside Legal set at t={shadow.Time}."));
                failed = true;
            }
            if (!shadow.Alternatives.Any(a => a.Key.CompletionLane == u))
            {
                findings.Add(new(TapIntegrityFailureKind.CallbackStrictLaneUnsupportedByEvidence, shadow.Time,
                    $"Callback returned StrictLane {u} without matching alternative in E at t={shadow.Time}."));
                failed = true;
            }
        }

        if (TapSafety.Strict(shadow.Alternatives.Select(a => a.Key.CompletionLane).ToHashSet(), rawLegal) != strictLane)
        {
            findings.Add(new(TapIntegrityFailureKind.CallbackStrictMismatch, shadow.Time,
                "Strict admission disagrees with the frozen rule."));
            failed = true;
        }

        return failed;
    }

    private static TapAbstentionCause ClassifyAbstentionCause(
        bool hasIntegrityFailure,
        bool isEligibleForU,
        bool isHeadSaturated,
        int earlierChordDonorCount,
        int distinctAlternativeCount,
        int legalIntersectionCount)
    {
        if (hasIntegrityFailure)
            return TapAbstentionCause.InvalidatedByIntegrityFailure;
        if (isEligibleForU)
            return TapAbstentionCause.NoneEligibleForU;

        if (distinctAlternativeCount == 0)
        {
            if (isHeadSaturated)
                return TapAbstentionCause.SaturatedEvent;
            return earlierChordDonorCount == 0
                ? TapAbstentionCause.NoEarlierChordDonors
                : TapAbstentionCause.EmptyAlternativesDespiteDonors;
        }

        if (distinctAlternativeCount == 1)
        {
            return legalIntersectionCount == 0
                ? TapAbstentionCause.SingleAlternativeIllegal
                : TapAbstentionCause.SelectorAbstainedWithSingleLegalAlternative;
        }

        return legalIntersectionCount switch
        {
            0 => TapAbstentionCause.CompetingAlternativesAllIllegal,
            1 => TapAbstentionCause.CompetingAlternativesSingleLegalNoBackoff,
            _ => TapAbstentionCause.CompetingAlternativesMultipleLegal
        };
    }

    private static TapChartObservationReport BuildOutOfScopeReport(
        string chartId,
        string? fingerprint,
        string? byteSha256,
        TapClosedMsRange range,
        int keymode,
        int originalObjectCount,
        int originalEventCount,
        ImmutableArray<TapOutOfScopeCause> causes)
    {
        var denominators = new TapObservationDenominators(
            OfferedCharts: 1,
            ValidInScopeCharts: 0,
            OutOfScopeCharts: 1,
            IntegrityFailedCharts: 0,
            OriginalObjects: originalObjectCount,
            OriginalEvents: originalEventCount,
            OutOfRangeEvents: 0,
            InRangeEvents: 0,
            WholeChartShadowQueries: 0,
            ExecutedRangeQueries: 0,
            EventsWithAlternatives: 0,
            UEligibleEvents: 0);

        return new TapChartObservationReport(
            SchemaVersion: InstrumentSchemaVersion,
            ExperimentIdentity: ExperimentIdentity,
            ChartId: chartId,
            ChartFingerprint: fingerprint,
            ByteSha256: byteSha256,
            RequestedRange: range,
            Status: TapChartStatus.ExcludedOutOfScope,
            Outcome: TapChartObservationalOutcome.ExcludedOutOfScope,
            OutOfScopeCauses: causes,
            IntegrityFailures: [],
            Keymode: keymode,
            OriginalObjectCount: originalObjectCount,
            OriginalEventCount: originalEventCount,
            InRangeEventCount: 0,
            OutOfRangeEventCount: 0,
            WholeChartShadowQueries: 0,
            ExecutedQueries: 0,
            EventsWithoutCompletionContext: 0,
            EventsWithNoEarlierDonors: 0,
            EventsWithEmptyAlternativesDespiteDonors: 0,
            EventsWithAlternatives: 0,
            TotalAlternativeInstances: 0,
            DistinctAlternativeRelationCount: 0,
            TotalWitnessReferences: 0,
            DistinctWitnessSourceGroupCount: 0,
            AlternativesWithMultipleWitnesses: 0,
            MaxWitnessMultiplicity: 0,
            InRangeEventsWithPreRangeWitnesses: 0,
            PreRangeWitnessReferenceCount: 0,
            SingleAlternativeEvents: 0,
            CompetingAlternativeEvents: 0,
            SaturatedEvents: 0,
            ZeroLegalLaneEvents: 0,
            TotalGeometricallyLegalCandidates: 0,
            EventsWithLegalCandidates: 0,
            TotalEvidenceLegalIntersectionCandidates: 0,
            EventsWithNonEmptyEvidenceLegalIntersection: 0,
            UEligibleEvents: 0,
            ControlCAvailableEvents: 0,
            UAndCCanDifferEvents: 0,
            UAndCIdenticalForcedEvents: 0,
            Abstentions: new TapAbstentionBreakdown(0, 0, 0, 0, 0, 0, 0, 0),
            Denominators: denominators,
            Rows: []);
    }

    private static string? TryComputeChartFingerprint(ManiaChart chart) =>
        chart.KeyCount is >= 1 and <= 18
            ? MapperEvidenceProfileBuilder.ComputeFingerprint(chart)
            : null;

    private static int CountStrictlyLessThan(int[] sortedValues, int target)
    {
        var lo = 0;
        var hi = sortedValues.Length;
        while (lo < hi)
        {
            var mid = lo + ((hi - lo) >> 1);
            if (sortedValues[mid] < target) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }
}
