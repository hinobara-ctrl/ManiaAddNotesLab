using System.Diagnostics;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// R9 observation contract: aggregates only. No times, ids, placements, file names or text leave the process.
internal static class R9Run
{
    internal const string Identity = "r9.joint-selection.1";

    internal static readonly decimal[] Densities = [3m, 5m, 10m, 20m, 30m];

    // Prospective matrix (R9 protocol): main grid + strategy, exclusivity and family ablations.
    internal static IEnumerable<R9Request> Requests()
    {
        foreach (var d in Densities)
            foreach (var f in Enum.GetValues<FidelityProfile>())
                foreach (var a in Enum.GetValues<AggressivenessProfile>())
                    yield return new(d, f, a);
        foreach (var d in new[] { 3m, 10m, 30m })
        {
            yield return new(d, FidelityProfile.Supported, AggressivenessProfile.Neutral, JointStrategy.EvidenceOnly);
            yield return new(d, FidelityProfile.Supported, AggressivenessProfile.Intense, JointStrategy.StructureOnly);
            yield return new(d, FidelityProfile.Supported, AggressivenessProfile.Intense, JointStrategy.StructureThenEvidence);
            yield return new(d, FidelityProfile.Supported, AggressivenessProfile.Neutral, JointStrategy.UnbiasedOrder);
            yield return new(d, FidelityProfile.Supported, AggressivenessProfile.Neutral, ExclusiveOpportunities: true);
        }
        yield return new(10m, FidelityProfile.Strict, AggressivenessProfile.Neutral, ExclusiveOpportunities: true);
        yield return new(10m, FidelityProfile.Supported, AggressivenessProfile.Neutral, Articulation: false);
        yield return new(10m, FidelityProfile.Supported, AggressivenessProfile.Neutral, Conditional: false);
    }

    // R8 orders as comparators on the same R9 pool and cuts.
    internal static IEnumerable<R8Profile> R8Comparators()
    {
        foreach (var d in new[] { 3m, 10m, 30m })
        {
            yield return new($"r8-Membership-{d}-additionsFirst", d, R8Fidelity.Membership, Articulation: true);
            yield return new($"r8-Membership-{d}-plansFirst", d, R8Fidelity.Membership, Articulation: true, Order: UnitOrder.PlansFirst);
        }
        yield return new("r8-StrictUnique-3-additionsFirst", 3m, R8Fidelity.StrictUnique, Articulation: true);
    }

    internal static object Observe(string id, string role, ManiaChart chart, bool full = true)
    {
        var watch = Stopwatch.StartNew();
        var phases = new Dictionary<string, long>();
        long mark = 0;
        void Lap(string name) { phases[name] = watch.ElapsedMilliseconds - mark; mark = watch.ElapsedMilliseconds; }

        var ctx = new R9Context(chart);
        var pool = ctx.Pool;
        Lap("context");
        var supports = pool.Candidates.Select(c => (c, s: ctx.Support(c))).ToArray();
        var census = new
        {
            id, role, keymode = chart.KeyCount, originals = chart.OriginalObjects.Count,
            originalLongNotes = chart.OriginalObjects.Count(o => o.EndTime.HasValue),
            legal = pool.Candidates.Length, rejected = pool.Rejected.Length, pool.OriginalZeroGapContacts,
            legalByFamily = Count(pool.Candidates.Select(c => c.Family.ToString())),
            citedLegalBySource = Count(pool.Candidates.Where(c => !c.Citations.IsDefaultOrEmpty).Select(R9Metrics.Source)),
            citedRejected = pool.Rejected.Count(r => !r.Citations.IsDefaultOrEmpty),
            citedRejectedLn = pool.Rejected.Count(r => !r.Citations.IsDefaultOrEmpty && r.Shape.Release.HasValue),
            tierByKind = Count(supports.Select(x => $"{(x.c.Shape.Release is null ? "tap" : "ln")}:{x.s.Tier}")),
            membershipByKind = Count(supports.Where(x => x.s.Routes > 0).Select(x => $"{(x.c.Shape.Release is null ? "tap" : "ln")}:{x.s.Membership}")),
            noneByKind = Count(supports.Where(x => x.s.Routes > 0).Select(x => $"{(x.c.Shape.Release is null ? "tap" : "ln")}:{x.s.None}")),
            multiRoute = supports.Count(x => x.s.Routes > 1),
            multiRouteSharedWitness = supports.Count(x => x.s.SharedWitnessAcrossRoutes),
            multiContract = supports.Count(x => x.s.Contracts.Length > 1),
            ag507 = ctx.Ag507,
            conditional = ctx.ConditionalCensus
        };
        Lap("census");

        object? selection = null, articulation = null;
        if (full)
        {
            var study = new LnSelectionStudy(chart, ctx.Vocabulary);
            var heads = new HeadGroupIndex(chart);
            var interiors = new InteriorRelationIndex(chart);
            selection = new
            {
                headRetro = study.HeadGroups(heads, R8Scope.RetrospectiveChartLocal).Report(),
                headCausal = study.HeadGroups(heads, R8Scope.Causal).Report(),
                interiorRetro = study.Interiors(interiors, InteriorRepresentation.RetrospectiveExactJoint).Report(),
                interiorCausal = study.Interiors(interiors, InteriorRepresentation.CausalCompleted).Report(),
                interiorAdmission = new InteriorExposureIndex(chart).AdmissionStudy()
            };
            Lap("selection");
            articulation = ArticulationStudy(ctx);
            Lap("articulation");
        }

        var capacity = Enum.GetValues<FidelityProfile>().ToDictionary(f => f.ToString(), f => new
        {
            additions = Capacity.Additions(pool.Candidates.Where(c => ctx.Admits(c, f))),
            plans = Capacity.Plans(ctx.OpenableCuts.Where(c => R9Context.AdmitsCut(c, f))),
            admissibleAdditions = pool.Candidates.Count(c => ctx.Admits(c, f)),
            parentsWithAdmittedCuts = ctx.OpenableCuts.Where(c => R9Context.AdmitsCut(c, f)).Select(c => c.ParentId).Distinct().Count(),
            conditional = ctx.Conditional.Count(c => ctx.Admits(c.Candidate, f) && c.FreeingCuts.Any(x => R9Context.AdmitsCut(x, f)))
        });
        var enumerated = new { legal = pool.Candidates.Length, rejected = pool.Rejected.Length, cuts = ctx.Cuts.Length,
            openableCuts = ctx.OpenableCuts.Length, contactParents = ctx.ContactParents.Count };
        Lap("capacity");

        var runs = new List<object>();
        var exports = new List<object>();
        foreach (var request in Requests())
        {
            long t0 = watch.ElapsedMilliseconds;
            var result = JointSelection.Run(ctx, request);
            long t1 = watch.ElapsedMilliseconds;
            var metrics = R9Metrics.Of(ctx, result);
            runs.Add(new
            {
                profile = request.Name, request.DensityPercent, fidelity = request.Fidelity.ToString(),
                aggressiveness = request.Aggressiveness.ToString(), strategy = request.Strategy.ToString(),
                request.Articulation, request.Conditional, request.ExclusiveOpportunities,
                result.AdmissibleAdditions, result.AdmissibleParents, result.AdmissibleConditional, result.CapacityBound,
                metrics, wholeComposition = metrics.WholeCompositionJointSupport,
                appliedAdditionsByFamilyAndTier = Count(result.State.Additions.Select(a =>
                    $"{a.Candidate.Family}:{ctx.Support(a.Candidate).Tier}")),
                appliedPlansByTier = Count(result.State.Plans.Select(p => ctx.Support(p).Tier.ToString())),
                outcomes = Count(result.Trace.Select(t => $"{t.Kind}:{t.Outcome}")),
                structure = StructureVector.Of(result.State.Output, pool.Timeline).RatioTo(StructureVector.Of(result.State.Originals, pool.Timeline)),
                composeMs = t1 - t0, metricsMs = watch.ElapsedMilliseconds - t1
            });
            if (request.Strategy == JointStrategy.EvidenceThenStructure && request.DensityPercent == 10m && request.Aggressiveness != AggressivenessProfile.Restrained
                && request.Fidelity is FidelityProfile.Supported or FidelityProfile.Unconstrained && request.Articulation && request.Conditional && !request.ExclusiveOpportunities
                && chart.OriginalObjects.All(o => o.RawLine is not null))
            {
                // In-memory round trip only: the serialized derivative never leaves memory or the process.
                var (osu, lineage) = R9Export.Build(ctx, result.State, "rt", SegmentSamplePolicy.DefaultSamples);
                var rt = R9Export.Verify(ctx, result.State, osu, lineage, "rt");
                exports.Add(new { profile = request.Name, rt.AllPassed, report = rt with { Failure = rt.Failure is null ? null : "redacted" } });
            }
        }
        Lap("composition");
        var r8 = R8Comparators().Select(p =>
        {
            var run = R8Composition.Run(pool, ctx.Cuts, p);
            return new { profile = p.Name, run.Metrics.NetObjects, run.Metrics.Requested, run.Metrics.AddedTaps, run.Metrics.AddedLongNotes,
                run.Metrics.ArticulatedParents, run.Metrics.ArticulationCount, run.Metrics.AddedInteractions, run.Metrics.AddedRetriggers,
                run.Metrics.HeldMsDelta, run.Metrics.IntroducedContacts };
        }).ToArray();
        Lap("r8Comparators");
        return new
        {
            census, selection, articulation, enumerated, capacity, runs, r8Comparators = r8, roundTrips = exports,
            phasesMs = phases, wallMs = watch.ElapsedMilliseconds, managedBytes = GC.GetTotalMemory(false)
        };
    }

    private static Dictionary<string, int> Count(IEnumerable<string> keys) =>
        keys.GroupBy(k => k, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Count());

    // C1-C3 on a fixed population (every enumerated cut as its own one-cut plan), then C5 plan objectives on
    // a fixed population of parents and sizes. The flank DP is quadratic; parents with more than 300 cuts are
    // skipped for it and counted (resource bound declared before execution, not a behavioural cap).
    internal static object ArticulationStudy(R9Context ctx)
    {
        var levels = new Dictionary<string, int>(StringComparer.Ordinal);
        int cuts = 0, admissionZeroPriorityPositive = 0;
        long admission = 0, complementary = 0, flankAlsoJoint = 0;
        var cross = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var cut in ctx.Cuts)
        {
            var plan = ParentArticulationPlan.Build(ctx.Parent(cut.ParentId), [cut], ctx.ObservedDurationsMs);
            if (!plan.IsWellFormed()) continue;
            var s = ctx.ArticulationEvidence.Describe(plan);
            var l = s.Cuts[0];
            var w = s.Witnesses[0];
            cuts++;
            void Inc(string k) => levels[k] = levels.GetValueOrDefault(k) + 1;
            if (l.GapObserved) Inc("gapObserved");
            if (l.GapInClass) Inc("gapInClassSameLane");
            if (l.GapInClassAnyLane) Inc("gapInClassAnyLane");
            if (l.SegmentsObserved) Inc("segmentsObserved");
            if (l.LeftFlank) Inc("leftFlank");
            if (l.RightFlank) Inc("rightFlank");
            if (l.BothFlanksMarginal) Inc("bothFlanks");
            if (l.JointArticulation) Inc("joint");
            if (s.ChainObserved) Inc("chain");
            if (cut.HasLnToLnGap) Inc("r8MembershipAdmits");
            string key = $"{(l.GapInClass ? "S" : "-")}{(l.GapInClassAnyLane ? "A" : "-")}{(l.SegmentsObserved ? "D" : "-")}{(l.BothFlanksMarginal ? "F" : l.LeftFlank || l.RightFlank ? "f" : "-")}{(l.JointArticulation ? "J" : "-")}";
            cross[key] = cross.GetValueOrDefault(key) + 1;
            admission += w.Admission;
            complementary += w.Complementary;
            flankAlsoJoint += w.FlankWitnessesAlsoJoint;
            if (w.Admission == 0 && w.R8AggregateSupport > 0) admissionZeroPriorityPositive++;
        }

        var objectives = new Dictionary<string, Dictionary<string, long>>(StringComparer.Ordinal);
        int skipped = 0, parents = 0;
        foreach (var g in ctx.Cuts.GroupBy(c => c.ParentId))
        {
            var parent = ctx.Parent(g.Key);
            var list = g.ToArray();
            int max = Articulation.MaxChain(list);
            parents++;
            int top = Math.Min(4, max);
            var r8 = Articulation.PlanAll(parent, list, top, new(top), ctx.ObservedDurationsMs);
            var dur = Articulation.PlanAll(parent, list, top, new(top, RequireObservedSegmentDurations: true), ctx.ObservedDurationsMs);
            ParentArticulationPlan?[]? flanks = null;
            if (list.Length <= 300) flanks = ctx.ArticulationEvidence.PlanByFlanks(parent, list, top, ctx.ObservedDurationsMs);
            else skipped++;
            foreach (int m in new[] { 1, 2, 4 })
            {
                if (m > top) continue;
                void Tally(string name, ParentArticulationPlan? p)
                {
                    string k = $"{name}/m{m}";
                    if (!objectives.TryGetValue(k, out var t)) objectives[k] = t = new(StringComparer.Ordinal);
                    t["population"] = t.GetValueOrDefault("population") + 1;
                    if (p is null) return;
                    var s = ctx.ArticulationEvidence.Describe(p);
                    t["found"] = t.GetValueOrDefault("found") + 1;
                    if (s.Cuts.All(c => c.JointArticulation)) t["allJoint"] = t.GetValueOrDefault("allJoint") + 1;
                    if (s.Cuts.All(c => c.BothFlanksMarginal)) t["allBothFlanks"] = t.GetValueOrDefault("allBothFlanks") + 1;
                    if (s.Cuts.All(c => c.GapInClass)) t["allGapSameLane"] = t.GetValueOrDefault("allGapSameLane") + 1;
                    if (p.Segments.All(x => x.DurationObservedInOriginals)) t["allSegmentsObservedMs"] = t.GetValueOrDefault("allSegmentsObservedMs") + 1;
                    if (s.ChainObserved) t["chain"] = t.GetValueOrDefault("chain") + 1;
                    t["supportedFlanks"] = t.GetValueOrDefault("supportedFlanks") + s.SupportedFlanks;
                    t["minSegmentMsSum"] = t.GetValueOrDefault("minSegmentMsSum") + p.Segments.Min(x => x.End - x.Start);
                    t["heldMsRemoved"] = t.GetValueOrDefault("heldMsRemoved") - p.HeldMsDelta;
                }
                Tally("r8SupportSum", r8[m]);
                Tally("r8ObservedDurations", dur[m]);
                if (flanks is not null) { Tally("flanksFirst", flanks[m]); Tally("r8SupportSum-flankPopulation", r8[m]); }
            }
        }
        return new
        {
            cuts, levels, cross, admissionWitnessRefs = admission, complementaryWitnessRefs = complementary,
            flankWitnessesAlsoJoint = flankAlsoJoint, admissionZeroPriorityPositive,
            planObjectives = objectives, parents, flankDpSkippedParents = skipped
        };
    }
}
