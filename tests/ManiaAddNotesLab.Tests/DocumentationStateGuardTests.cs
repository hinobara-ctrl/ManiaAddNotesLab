using DocConsistencyTool;

namespace ManiaAddNotesLab.Tests;

public sealed class DocumentationStateGuardTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void ConsistentLivingStateBlockPassesRegardlessOfFieldOrder(string newline)
    {
        var reordered = StateBlock().ReplaceLineEndings(newline)
            .Replace("Current phase: E.1 — COMPLETE — OUTCOME B<br>" + newline, string.Empty)
            .Replace("<!-- PROJECT-STATE:END -->",
                $"Current phase: E.1 — COMPLETE — OUTCOME B<br>{newline}<!-- PROJECT-STATE:END -->");

        var errors = DocumentationStateGuard.ValidateStateBlock("README.md", reordered, Expected);
        Assert.True(errors.IsEmpty, string.Join(Environment.NewLine, errors));
    }

    [Fact]
    public void StaleReadmeCurrentPhaseFails()
    {
        var errors = DocumentationStateGuard.ValidateStateBlock("README.md",
            StateBlock().Replace("Current phase: E.1", "Current phase: E"), Expected);

        Assert.Contains(errors, error => error.Contains("current phase", StringComparison.Ordinal));
    }

    [Fact]
    public void StaleProjectStatusBlockerFails()
    {
        var errors = DocumentationStateGuard.ValidateStateBlock("PROJECT_STATUS.md",
            StateBlock().Replace("F2.ACQ — BLOCKED", "F2.ACQ — NEXT"), Expected);

        Assert.Contains(errors, error => error.Contains("blocked prerequisite", StringComparison.Ordinal));
    }

    [Fact]
    public void RoadmapStaleCurrentPhaseFails()
    {
        var errors = DocumentationStateGuard.ValidateRoadmap(
            Roadmap().Replace("E.1 — Current", "E — Current"), Expected);

        Assert.Contains(errors, error => error.Contains("current phase E.1", StringComparison.Ordinal));
    }

    [Fact]
    public void RoadmapStaleNextActionablePhaseFails()
    {
        var errors = DocumentationStateGuard.ValidateRoadmap(
            Roadmap().Replace("D1.0 — Composition research", "E.2 — Adaptive"), Expected);

        Assert.Contains(errors, error => error.Contains("next actionable phase D1", StringComparison.Ordinal));
    }

    [Fact]
    public void RoadmapStaleBlockedPrerequisiteFails()
    {
        var errors = DocumentationStateGuard.ValidateRoadmap(
            Roadmap().Replace("BLOCKED / CONDITIONAL", "NEXT / CONDITIONAL"), Expected);

        Assert.Contains(errors, error => error.Contains("blocked prerequisite F2.ACQ", StringComparison.Ordinal));
    }

    [Fact]
    public void BehaviorPolicyMismatchFails()
    {
        var errors = DocumentationStateGuard.ValidateStateBlock("README.md",
            StateBlock().Replace("legacy-experimental.1", "experimental.2"), Expected);

        Assert.Contains(errors, error => error.Contains("behavior policy", StringComparison.Ordinal));
    }

    [Fact]
    public void NextResearchCandidateDoesNotAuthorizeBehavioralPhase()
    {
        var errors = DocumentationStateGuard.ValidateStateBlock("README.md",
            StateBlock().Replace("Next behavioral authorization: NOT_AUTHORIZED",
                "Next behavioral authorization: AUTHORIZED"), Expected);

        Assert.Contains(errors, error => error.Contains("behavioral authorization", StringComparison.Ordinal));
    }

    [Fact]
    public void ResearchShadowContractWithNoBehaviorChangePasses()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePhaseContracts([
            new PhaseContractProjection("D1.0", "ResearchShadow", false, "NEXT", "NOT_AUTHORIZED")
        ]));
    }

    [Fact]
    public void BehavioralContractWithBehaviorChangePasses()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePhaseContracts([
            new PhaseContractProjection("D1", "BehaviorChanging", true, "FUTURE", "NOT_AUTHORIZED")
        ]));
    }

    [Fact]
    public void BehavioralContractMarkedNoBehaviorChangeFails()
    {
        var errors = DocumentationStateGuard.ValidatePhaseContracts([
            new PhaseContractProjection("D1", "BehaviorChanging", false, "FUTURE", "NOT_AUTHORIZED")
        ]);

        Assert.Contains(errors, error => error.Contains("behaviorChange=true", StringComparison.Ordinal));
    }

    [Fact]
    public void ResearchShadowContractMarkedBehaviorChangeFails()
    {
        var errors = DocumentationStateGuard.ValidatePhaseContracts([
            new PhaseContractProjection("D1.0", "ResearchShadow", true, "NEXT", "NOT_AUTHORIZED")
        ]);

        Assert.Contains(errors, error => error.Contains("behaviorChange=false", StringComparison.Ordinal));
    }

    [Fact]
    public void BlockedAndDeferredContractsRemainDistinct()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePhaseContracts([
            new PhaseContractProjection("F2.ACQ", "BlockedPrerequisite", false, "BLOCKED", "CONDITIONAL_ON_EXTERNAL_DATA"),
            new PhaseContractProjection("C2", "Deferred", null, "DEFERRED", null)
        ]));
    }

    [Fact]
    public void TestSnapshotMismatchFails()
    {
        var errors = DocumentationStateGuard.ValidateStateBlock("README.md",
            StateBlock().Replace("518 passed", "517 passed"), Expected);

        Assert.Contains(errors, error => error.Contains("test snapshot", StringComparison.Ordinal));
    }

    [Fact]
    public void ConsumedAttemptRejectsHistoricalHardeningAsCurrent()
    {
        var errors = DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.HARDENING", true, true, "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED",
            "PROHIBITED", "NOT_YET_PREREGISTERED_NOT_AUTHORIZED");

        Assert.Contains(errors, error => error.Contains("current phase", StringComparison.Ordinal));
    }

    [Fact]
    public void ConsumedAttemptAllowsPreregisteredSuccessorWithoutRewritingHistoricalForensics()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.PREREGISTRATION", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
    }

    [Fact]
    public void ConsumedAttemptAllowsPublishedSuccessorAuditClosure()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.PHASE1_AUDIT", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
    }

    [Fact]
    public void ConsumedAttemptAllowsNonAuthorizingSuccessorExecutionPreparation()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.EXECUTION_PREPARATION", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
    }

    [Fact]
    public void ConsumedAttemptAllowsNonAuthorizingSuccessorPhase2AuditClosure()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.PHASE2_AUDIT", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
    }

    [Fact]
    public void ConsumedAttemptAllowsNonAuthorizingIntegrationPreregistration()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREREGISTRATION", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
    }

    [Fact]
    public void ConsumedAttemptAllowsNonAuthorizingIntegrationPreregistrationAuditClosure()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREREGISTRATION_AUDIT", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
    }

    [Fact]
    public void PostAttemptStateRejectsPermittedRetry()
    {
        var errors = DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_POST_ATTEMPT_FORENSICS", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PERMITTED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED");

        Assert.Contains(errors, error => error.Contains("prohibit retry", StringComparison.Ordinal));
    }

    [Fact]
    public void PostAttemptStateRejectsAuthorizedSuccessor()
    {
        var errors = DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_POST_ATTEMPT_FORENSICS", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED", "AUTHORIZED");

        Assert.Contains(errors, error => error.Contains("successor", StringComparison.Ordinal));
    }

    [Fact]
    public void ForensicObjectRequiresPostAttemptPhase()
    {
        var errors = DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_POST_ATTEMPT_FORENSICS", true, false,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED");

        Assert.Contains(errors, error => error.Contains("forensic phase", StringComparison.Ordinal));
    }

    [Fact]
    public void OfficialExecutionClosureIsAcceptedAsTerminalCurrentState()
    {
        Assert.Empty(DocumentationStateGuard.ValidateOfficialExecutionClosure(
            "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE", null, "NONE", null,
            OfficialClosure(), OfficialClosureContract()));
    }

    [Fact]
    public void StalePrebindingStateIsRejectedAfterOfficialClosure()
    {
        var errors = DocumentationStateGuard.ValidateOfficialExecutionClosure(
            "LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_HISTORICAL_VALIDATION_PORTABILITY_REMEDIATION",
            null, "FINAL_INDEPENDENT_PREBINDING_REAUDIT", null,
            OfficialClosure(), OfficialClosureContract());

        Assert.Contains(errors, error => error.Contains("terminal current phase", StringComparison.Ordinal));
    }

    [Fact]
    public void OfficialClosureRejectsRetrySuccessorAndRemediationAuthority()
    {
        foreach (var altered in new[]
                 {
                     OfficialClosure() with { Retry = "PERMITTED" },
                     OfficialClosure() with { SuccessorAuthorization = "AUTHORIZED" },
                     OfficialClosure() with { RemediationAuthorization = "AUTHORIZED" }
                 })
        {
            var errors = DocumentationStateGuard.ValidateOfficialExecutionClosure(
                "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE", null, "NONE", null,
                altered, OfficialClosureContract());
            Assert.Contains(errors, error => error.Contains("cannot authorize", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void OfficialClosureRemainsResearchShadowWithoutBehaviorChange()
    {
        var errors = DocumentationStateGuard.ValidateOfficialExecutionClosure(
            "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE", null, "NONE", null,
            OfficialClosure() with { BehaviorChange = true },
            OfficialClosureContract() with { BehaviorChange = true });

        Assert.Contains(errors, error => error.Contains("ResearchShadow", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("behavior", StringComparison.Ordinal));
    }

    [Fact]
    public void HistoricalForensicsAndBlockedF2AcquisitionRemainSeparateFromCurrentClosure()
    {
        Assert.Empty(DocumentationStateGuard.ValidatePostAttemptCurrentState(
            "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE", true, true,
            "AUTHORIZED_CORRECTIVE_ATTEMPT_CONSUMED", "PROHIBITED",
            "NOT_YET_PREREGISTERED_NOT_AUTHORIZED"));
        Assert.Empty(DocumentationStateGuard.ValidatePhaseContracts([
            OfficialClosureContract(),
            new PhaseContractProjection("F2.ACQ", "BlockedPrerequisite", false, "BLOCKED",
                "CONDITIONAL_ON_EXTERNAL_DATA")
        ]));
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("PROJECT_STATUS.md")]
    public void StateBlockRejectsStaleReadyForPublicationReviewAfterAttemptConsumed(string document)
    {
        var errors = DocumentationStateGuard.ValidateStateBlock(document,
            StateBlock().Replace("Current phase: E.1 — COMPLETE — OUTCOME B",
                "Current phase: LANE.0.HARDENING — COMPLETE — OUTCOME READY_FOR_PUBLICATION_REVIEW"),
            Expected);

        Assert.Contains(errors, error => error.Contains("current phase", StringComparison.Ordinal));
    }

    [Fact]
    public void HistoricalHarnessSnapshotDoesNotRequireCurrentMutableHarnessIdentity()
    {
        const string canonical = "221D5133D8058FEBEAEA0A13F83058219D900261B033282EE389A82BA20FAAF7";
        const string implementation = "2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9";
        const string harness = "1EFC2B824FAA6F0798C3FFA679FCA073939D88B2C751612C06BB75C240E96309";

        Assert.Empty(DocumentationStateGuard.ValidateHistoricalCounterClosureIdentities(
            canonical, canonical, canonical, implementation, implementation, implementation,
            implementation, harness, harness, harness, canonical));
    }

    [Fact]
    public void HistoricalRepairImplementationDriftRemainsDetectable()
    {
        const string canonical = "221D5133D8058FEBEAEA0A13F83058219D900261B033282EE389A82BA20FAAF7";
        const string implementation = "2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9";
        const string harness = "1EFC2B824FAA6F0798C3FFA679FCA073939D88B2C751612C06BB75C240E96309";

        var errors = DocumentationStateGuard.ValidateHistoricalCounterClosureIdentities(
            canonical, canonical, canonical, implementation, "CURRENT_REPAIR_DRIFT",
            implementation, implementation, harness, harness, harness, canonical);

        Assert.Contains(errors, error => error.Contains("repair implementation", StringComparison.Ordinal));
    }

    [Fact]
    public void ExactPhaseRowsKeepBlockedPrerequisiteSeparateFromActionableCandidate()
    {
        var roadmap = Roadmap() + "\n| F2 — Parent | COMPLETE | Historical branch row. |";

        Assert.Empty(DocumentationStateGuard.ValidateRoadmap(roadmap, Expected));
        Assert.Contains("D1.0 — Composition research", DocumentationStateGuard.FindPhaseRow(roadmap, "D1.0"));
        Assert.Contains("D1 — ChordCompletion", DocumentationStateGuard.FindPhaseRow(roadmap, "D1"));
        Assert.Contains("F2.ACQ — Acquisition", DocumentationStateGuard.FindPhaseRow(roadmap, "F2.ACQ"));
        Assert.Contains("F2 — Parent", DocumentationStateGuard.FindPhaseRow(roadmap, "F2"));
    }

    private static DocumentationStateExpectation Expected => new(
        "E.1", "COMPLETE", "B", "D1.0", "Resulting-State Composition Feasibility / Shadow",
        "NOT_AUTHORIZED", "D1", "ChordCompletion Resulting-State A/B", "NOT_AUTHORIZED",
        "F2.ACQ", "BLOCKED", "F2", "CONTINUE_CONDITIONALLY",
        "legacy-experimental.1", "none", "prohibited",
        "not preregistered / not authorized", 518, 0, 0, "CURRENT_TEST_RUN");

    private static PhaseContractProjection OfficialClosureContract() => new(
        "LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE", "ResearchShadow", false,
        "COMPLETE", "NO_RETRY_OR_SUCCESSOR_AUTHORIZED");

    private static OfficialExecutionClosureProjection OfficialClosure() => new(
        "COMPLETE", "NON_PUBLISHABLE",
        "f439b1f05bef0a4442e09a018cf003cb0cf35b5e",
        "0490e2962eecdde1a8b603d18cd647afbffbcf4e",
        true, true,
        "1C7E263C0C16D8C44D57465390B73393B9940816D274DBE1D6FF8981FF33E8F7",
        true, "RECEIPT_VERIFIED_ATTEMPT_CONSUMED",
        "45460BE1AFE8319891CB64B1483EC0401B5BBA409E1B48B68855938EE54A2FA7",
        "A543A87DF7585DD54043544ACB1DCDAD6D647114D904D2EB3147925557503A51",
        "E601DC82D3B7A50165354A1E7D7A9A1C976783BCCC814774E0AF09D93E7E752C",
        "C11_EXACT_PATH_ADMISSION_LAYOUT_MISMATCH", "LOCATION_00", null, 0, 0,
        "PROHIBITED", "PROHIBITED", "PROHIBITED", "NONE", "NONE", "NONE", false,
        "HUMAN-ATTESTED SAME SCIENTIFIC C11; THIS CLOSURE DOES NOT ADD A NEW CRYPTOGRAPHIC CORPUS-EQUIVALENCE CLAIM.",
        "docs/PHASE_LANE_0_CORRECTIVE_SUCCESSOR_OFFICIAL_EXECUTION_CLOSURE.md");

    private static string StateBlock() => """
        Historical reports are deliberately outside this living-state projection.
        <!-- PROJECT-STATE:BEGIN -->
        Current phase: E.1 — COMPLETE — OUTCOME B<br>
        Next actionable research candidate: D1.0 — Resulting-State Composition Feasibility / Shadow<br>
        Next actionable authorization: NOT_AUTHORIZED<br>
        Next behavioral phase: D1 — ChordCompletion Resulting-State A/B<br>
        Next behavioral authorization: NOT_AUTHORIZED<br>
        Blocked prerequisite: F2.ACQ — BLOCKED<br>
        Research branch: F2 — CONTINUE CONDITIONALLY<br>
        Behavior policy: `legacy-experimental.1`<br>
        Behavior change: none<br>
        Retry: prohibited<br>
        Successor: not preregistered / not authorized<br>
        Tests: 518 passed / 0 failed / 0 skipped
        Test verification: CURRENT_TEST_RUN
        <!-- PROJECT-STATE:END -->
        """;

    private static string Roadmap() => """
        | Fase | Estado | Propósito |
        |---|---|---|
        | E.1 — Current | COMPLETE — OUTCOME B | Closed. |
        | D1.0 — Composition research | NEXT / NOT_AUTHORIZED | Actionable candidate. |
        | D1 — ChordCompletion Resulting-State A/B | FUTURE / NOT_AUTHORIZED | Behavioral phase. |
        | F2.ACQ — Acquisition | BLOCKED / CONDITIONAL | External dependency. |
        """;
}
