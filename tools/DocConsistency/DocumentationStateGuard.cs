using System.Collections.Immutable;

namespace DocConsistencyTool;

public sealed record DocumentationStateExpectation(
    string CurrentPhaseId,
    string CurrentPhaseStatus,
    string? CurrentPhaseOutcome,
    string? NextActionablePhaseId,
    string? NextActionablePhaseName,
    string NextActionableAuthorization,
    string? NextBehavioralPhaseId,
    string? NextBehavioralPhaseName,
    string NextBehavioralAuthorization,
    string BlockedPrerequisiteId,
    string BlockedPrerequisiteStatus,
    string BranchId,
    string BranchDecision,
    string BehaviorPolicyVersion,
    string BehaviorChange,
    string Retry,
    string Successor,
    int TestsPassed,
    int TestsFailed,
    int TestsSkipped,
    string TestVerification);

public sealed record PhaseContractProjection(
    string Id,
    string ContractKind,
    bool? BehaviorChange,
    string Status,
    string? Authorization);

public sealed record OfficialExecutionClosureProjection(
    string Status,
    string Outcome,
    string ExecutedPublicHead,
    string DocumentationClosureHead,
    bool ReceiptPresent,
    bool ReceiptConsumed,
    string ReceiptSha256,
    bool AuthorityStatePresent,
    string AuthorityState,
    string AuthorityStateSha256,
    string BindingDocumentSha256,
    string BindingFieldsSha256,
    string AdmissionFailure,
    string FailedLocation,
    string? ScientificOutcome,
    int ScientificPassesStarted,
    int ScientificPassesCompleted,
    string Retry,
    string Rearm,
    string DeleteToRetry,
    string SuccessorAuthorization,
    string RemediationAuthorization,
    string Promotion,
    bool BehaviorChange,
    string CorpusContinuityStatement,
    string Report);

public static class DocumentationStateGuard
{
    public static ImmutableArray<string> ValidatePhaseContracts(
        IEnumerable<PhaseContractProjection> phases)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        var values = phases.ToArray();
        foreach (var duplicate in values.GroupBy(x => x.Id, StringComparer.Ordinal)
                     .Where(x => x.Count() > 1))
            errors.Add($"Duplicate phase contract: {duplicate.Key}.");

        foreach (var phase in values)
        {
            switch (phase.ContractKind)
            {
                case "ResearchShadow":
                    if (phase.BehaviorChange is not false)
                        errors.Add($"ResearchShadow phase {phase.Id} must declare behaviorChange=false.");
                    break;
                case "BehaviorChanging":
                    if (phase.BehaviorChange is not true)
                        errors.Add($"BehaviorChanging phase {phase.Id} must declare behaviorChange=true.");
                    break;
                case "BlockedPrerequisite":
                    if (phase.Status != "BLOCKED")
                        errors.Add($"BlockedPrerequisite phase {phase.Id} must have status BLOCKED.");
                    break;
                case "Deferred":
                    if (phase.Status != "DEFERRED")
                        errors.Add($"Deferred phase {phase.Id} must have status DEFERRED.");
                    break;
                default:
                    errors.Add($"Phase {phase.Id} has unknown contract kind {phase.ContractKind}.");
                    break;
            }
        }

        return errors.ToImmutable();
    }

    public static ImmutableArray<string> ValidateStateBlock(string documentName, string markdown,
        DocumentationStateExpectation expected)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        var fields = ParseStateBlock(documentName, markdown, errors);
        if (fields is null) return errors.ToImmutable();
        var currentValue = $"{expected.CurrentPhaseId} — {expected.CurrentPhaseStatus}"
            + (expected.CurrentPhaseOutcome is null ? string.Empty : $" — OUTCOME {expected.CurrentPhaseOutcome}");
        EqualNormalized("Current phase", currentValue, "current phase");
        EqualNormalized("Next actionable research candidate",
            expected.NextActionablePhaseId is null
                ? "none"
                : $"{expected.NextActionablePhaseId} — {expected.NextActionablePhaseName}",
            "next actionable phase");
        Equal("Next actionable authorization", expected.NextActionableAuthorization,
            "next actionable authorization");
        EqualNormalized("Next behavioral phase",
            expected.NextBehavioralPhaseId is null
                ? "none"
                : $"{expected.NextBehavioralPhaseId} — {expected.NextBehavioralPhaseName}",
            "next behavioral phase");
        Equal("Next behavioral authorization", expected.NextBehavioralAuthorization,
            "next behavioral authorization");
        EqualNormalized("Blocked prerequisite",
            $"{expected.BlockedPrerequisiteId} — {expected.BlockedPrerequisiteStatus}",
            "blocked prerequisite");
        EqualNormalized("Research branch", $"{expected.BranchId} — {expected.BranchDecision}",
            "research branch");
        Equal("Behavior policy", $"`{expected.BehaviorPolicyVersion}`", "behavior policy");
        Equal("Behavior change", expected.BehaviorChange, "behavior change");
        Equal("Retry", expected.Retry, "retry authority");
        Equal("Successor", expected.Successor, "successor authority");
        Equal("Tests", $"{expected.TestsPassed} passed / {expected.TestsFailed} failed / " +
            $"{expected.TestsSkipped} skipped", "test snapshot");
        Equal("Test verification", expected.TestVerification, "test verification provenance");
        return errors.ToImmutable();

        void Equal(string field, string wanted, string meaning)
        {
            if (!fields.TryGetValue(field, out var actual) || !string.Equals(actual, wanted,
                    StringComparison.Ordinal))
                errors.Add($"{documentName} PROJECT-STATE block does not reflect {meaning}: {wanted}");
        }
        void EqualNormalized(string field, string wanted, string meaning)
        {
            if (!fields.TryGetValue(field, out var actual)
                || !string.Equals(Normalize(actual), Normalize(wanted), StringComparison.Ordinal))
                errors.Add($"{documentName} PROJECT-STATE block does not reflect {meaning}: {wanted}");
        }
    }

    public static ImmutableArray<string> ValidatePostAttemptCurrentState(
        string currentPhase,
        bool postAttemptForensicsPresent,
        bool postAttemptPhasePresent,
        string? attempt,
        string? retry,
        string? successor)
    {
        const string expectedPhase = "LANE.0.CORRECTIVE_POST_ATTEMPT_FORENSICS";
        const string successorPhase = "LANE.0.CORRECTIVE_SUCCESSOR.PREREGISTRATION";
        const string auditPhase = "LANE.0.CORRECTIVE_SUCCESSOR.PHASE1_AUDIT";
        const string phase2 = "LANE.0.CORRECTIVE_SUCCESSOR.EXECUTION_PREPARATION";
        const string phase2Audit = "LANE.0.CORRECTIVE_SUCCESSOR.PHASE2_AUDIT";
        const string integrationPreregistration =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREREGISTRATION";
        const string integrationPreregistrationAudit =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREREGISTRATION_AUDIT";
        const string integrationImplementation =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_IMPLEMENTATION";
        const string integrationRemediation =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_AUDIT_REMEDIATION";
        const string integrationPrebindingHardening =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREBINDING_HARDENING";
        const string integrationPrebindingAuditRemediation =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREBINDING_AUDIT_REMEDIATION";
        const string finalAuthorityBoundaryRemediation =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_FINAL_AUTHORITY_BOUNDARY_REMEDIATION";
        const string atomicityProvenanceRemediation =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREBINDING_ATOMICITY_PROVENANCE_REMEDIATION";
        const string historicalValidationPortabilityRemediation =
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_HISTORICAL_VALIDATION_PORTABILITY_REMEDIATION";
        const string officialExecutionClosure =
            "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE";
        var errors = ImmutableArray.CreateBuilder<string>();
        if (!postAttemptForensicsPresent)
            errors.Add("Current state omits the post-attempt forensic object.");
        if (!postAttemptPhasePresent)
            errors.Add("Current state omits the post-attempt forensic phase.");
        if (postAttemptForensicsPresent
            && currentPhase is not (expectedPhase or successorPhase or auditPhase or phase2
                or phase2Audit or integrationPreregistration or integrationPreregistrationAudit
                or integrationImplementation or integrationRemediation
                or integrationPrebindingHardening or integrationPrebindingAuditRemediation
                or finalAuthorityBoundaryRemediation or atomicityProvenanceRemediation
                or historicalValidationPortabilityRemediation or officialExecutionClosure))
            errors.Add($"Consumed corrective attempt current phase requires post-attempt closure or its preregistered successor, not {currentPhase}.");
        if (attempt != "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED")
            errors.Add("Post-attempt current state must record the authorized corrective attempt as consumed.");
        if (retry != "PROHIBITED")
            errors.Add("Post-attempt current state must prohibit retry.");
        if (successor != "NOT_YET_PREREGISTERED_NOT_AUTHORIZED")
            errors.Add("Post-attempt current state must not authorize a successor.");
        return errors.ToImmutable();
    }

    public static ImmutableArray<string> ValidateOfficialExecutionClosure(
        string currentPhase,
        string? nextRecommendedPhase,
        string? nextRecommendedAction,
        string? nextBehavioralPhase,
        OfficialExecutionClosureProjection closure,
        PhaseContractProjection phaseContract)
    {
        const string phase = "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE";
        const string report = "docs/PHASE_LANE_0_CORRECTIVE_SUCCESSOR_OFFICIAL_EXECUTION_CLOSURE.md";
        var errors = ImmutableArray.CreateBuilder<string>();

        if (currentPhase != phase || nextRecommendedPhase is not null
            || nextRecommendedAction != "NONE" || nextBehavioralPhase is not null)
            errors.Add("Official execution closure must be the terminal current phase with no next action.");
        if (phaseContract.Id != phase || phaseContract.ContractKind != "ResearchShadow"
            || phaseContract.BehaviorChange is not false || phaseContract.Status != "COMPLETE"
            || phaseContract.Authorization != "NO_RETRY_OR_SUCCESSOR_AUTHORIZED")
            errors.Add("Official execution closure must remain ResearchShadow with behaviorChange=false and no successor authority.");
        if (closure.Status != "COMPLETE" || closure.Outcome != "NON_PUBLISHABLE"
            || closure.ExecutedPublicHead != "f439b1f05bef0a4442e09a018cf003cb0cf35b5e"
            || closure.DocumentationClosureHead != "0490e2962eecdde1a8b603d18cd647afbffbcf4e"
            || !closure.ReceiptPresent || !closure.ReceiptConsumed
            || closure.ReceiptSha256 != "1C7E263C0C16D8C44D57465390B73393B9940816D274DBE1D6FF8981FF33E8F7"
            || !closure.AuthorityStatePresent
            || closure.AuthorityState != "RECEIPT_VERIFIED_ATTEMPT_CONSUMED"
            || closure.AuthorityStateSha256 != "45460BE1AFE8319891CB64B1483EC0401B5BBA409E1B48B68855938EE54A2FA7"
            || closure.BindingDocumentSha256 != "A543A87DF7585DD54043544ACB1DCDAD6D647114D904D2EB3147925557503A51"
            || closure.BindingFieldsSha256 != "E601DC82D3B7A50165354A1E7D7A9A1C976783BCCC814774E0AF09D93E7E752C")
            errors.Add("Official execution closure identity or durable receipt state drifted.");
        if (closure.AdmissionFailure != "C11_EXACT_PATH_ADMISSION_LAYOUT_MISMATCH"
            || closure.FailedLocation != "LOCATION_00" || closure.ScientificOutcome is not null
            || closure.ScientificPassesStarted != 0 || closure.ScientificPassesCompleted != 0)
            errors.Add("Official execution closure must preserve the pre-science C11 admission failure.");
        if (closure.Retry != "PROHIBITED" || closure.Rearm != "PROHIBITED"
            || closure.DeleteToRetry != "PROHIBITED" || closure.SuccessorAuthorization != "NONE"
            || closure.RemediationAuthorization != "NONE" || closure.Promotion != "NONE")
            errors.Add("Official execution closure cannot authorize retry, remediation, successor or promotion.");
        if (closure.BehaviorChange || closure.Report != report
            || closure.CorpusContinuityStatement != "HUMAN-ATTESTED SAME SCIENTIFIC C11; THIS CLOSURE DOES NOT ADD A NEW CRYPTOGRAPHIC CORPUS-EQUIVALENCE CLAIM.")
            errors.Add("Official execution closure behavior, report or human-attested corpus statement drifted.");

        return errors.ToImmutable();
    }

    public static ImmutableArray<string> ValidateHistoricalCounterClosureIdentities(
        string expectedCanonicalContractIdentity,
        string recomputedCanonicalContractIdentity,
        string? declaredCanonicalContractIdentity,
        string expectedHistoricalImplementationIdentity,
        string currentRepairImplementationIdentity,
        string contractRepairImplementationIdentity,
        string stateRepairImplementationIdentity,
        string expectedHistoricalHarnessIdentity,
        string contractHarnessIdentity,
        string stateHarnessIdentity,
        string stateContractIdentity)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        if (recomputedCanonicalContractIdentity != expectedCanonicalContractIdentity
            || declaredCanonicalContractIdentity != expectedCanonicalContractIdentity
            || stateContractIdentity != expectedCanonicalContractIdentity)
            errors.Add("Historical counter-closure canonical contract identity drifted.");
        if (currentRepairImplementationIdentity != expectedHistoricalImplementationIdentity
            || contractRepairImplementationIdentity != expectedHistoricalImplementationIdentity
            || stateRepairImplementationIdentity != expectedHistoricalImplementationIdentity)
            errors.Add("Historical counter-closure repair implementation identity drifted.");
        if (contractHarnessIdentity != expectedHistoricalHarnessIdentity
            || stateHarnessIdentity != expectedHistoricalHarnessIdentity)
            errors.Add("Historical counter-closure harness snapshot drifted.");
        return errors.ToImmutable();
    }

    public static ImmutableArray<string> ValidateRoadmap(string markdown,
        DocumentationStateExpectation expected)
    {
        var errors = ImmutableArray.CreateBuilder<string>();
        CheckRow(expected.CurrentPhaseId, expected.CurrentPhaseStatus, expected.CurrentPhaseOutcome,
            "current phase");
        if (expected.NextActionablePhaseId is not null)
            CheckRow(expected.NextActionablePhaseId, "NEXT", expected.NextActionableAuthorization,
                "next actionable phase");
        if (expected.NextBehavioralPhaseId is not null)
            CheckRow(expected.NextBehavioralPhaseId, "FUTURE", expected.NextBehavioralAuthorization,
                "next behavioral phase");
        CheckRow(expected.BlockedPrerequisiteId, expected.BlockedPrerequisiteStatus, null,
            "blocked prerequisite");
        return errors.ToImmutable();

        void CheckRow(string id, string status, string? extra, string meaning)
        {
            var row = FindPhaseRow(markdown, id);
            if (row is null)
            {
                errors.Add($"ROADMAP.md has no exact row for {meaning} {id}.");
                return;
            }
            if (!Normalize(row).Contains(Normalize(status), StringComparison.Ordinal))
                errors.Add($"ROADMAP.md {meaning} {id} does not reflect status {status}.");
            if (extra is not null && !Normalize(row).Contains(Normalize(extra), StringComparison.Ordinal))
                errors.Add($"ROADMAP.md {meaning} {id} does not reflect {extra}.");
        }
    }

    public static string? FindPhaseRow(string markdown, string phaseId) => markdown
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .FirstOrDefault(line =>
        {
            if (!line.StartsWith('|')) return false;
            var firstCell = line.Split('|').Skip(1).FirstOrDefault()?.Trim() ?? string.Empty;
            var id = firstCell.Split('—', 2)[0].Trim();
            return string.Equals(id, phaseId, StringComparison.Ordinal);
        });

    private static Dictionary<string, string>? ParseStateBlock(string documentName, string markdown,
        ImmutableArray<string>.Builder errors)
    {
        const string begin = "<!-- PROJECT-STATE:BEGIN -->";
        const string end = "<!-- PROJECT-STATE:END -->";
        var start = markdown.IndexOf(begin, StringComparison.Ordinal);
        var finish = markdown.IndexOf(end, StringComparison.Ordinal);
        if (start < 0 || finish <= start
            || markdown.IndexOf(begin, start + begin.Length, StringComparison.Ordinal) >= 0
            || markdown.IndexOf(end, finish + end.Length, StringComparison.Ordinal) >= 0)
        {
            errors.Add($"{documentName} has no single valid PROJECT-STATE block.");
            return null;
        }
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var raw in markdown[(start + begin.Length)..finish]
                     .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = raw.Trim();
            if (line.EndsWith("<br>", StringComparison.Ordinal)) line = line[..^4];
            var separator = line.IndexOf(':');
            if (separator <= 0 || !fields.TryAdd(line[..separator].Trim(), line[(separator + 1)..].Trim()))
                errors.Add($"{documentName} PROJECT-STATE block contains an invalid or duplicate field: {raw}");
        }
        return fields;
    }

    private static string Normalize(string value) => new(value.Where(char.IsLetterOrDigit)
        .Select(char.ToUpperInvariant).ToArray());
}
