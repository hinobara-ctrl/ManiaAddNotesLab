using System.Diagnostics;
using System.Text.Json;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.R7;

// R8 observation: aggregates only. No times, object ids, placements or file names leave the process,
// so a supervised run returns an aggregate JSON result to the private supervisor.
internal static class R8Run
{
    internal const string Identity = "r8.ln-recovery.1";

    // Prespecified contrasts, not production defaults. 3 % matches the R7 surface; 1 % is a control.
    internal static IEnumerable<R8Profile> Profiles()
    {
        foreach (var density in new[] { 1m, 3m })
            foreach (var fidelity in Enum.GetValues<R8Fidelity>())
            {
                yield return new($"{fidelity}-{density}", density, fidelity);
                yield return new($"{fidelity}-{density}-open", density, fidelity, Articulation: true);
            }
        yield return new("Membership-3-open-plansFirst", 3m, R8Fidelity.Membership, Articulation: true, Order: UnitOrder.PlansFirst);
        yield return new("GeometryOnly-3-narrower", 3m, R8Fidelity.GeometryOnly, Aggressiveness: Aggressiveness.NarrowerGapFirst);
    }

    internal static object Observe(string id, string role, ManiaChart chart)
    {
        long before = GC.GetTotalMemory(false);
        var watch = Stopwatch.StartNew();
        var phases = new Dictionary<string, long>();
        long mark = 0;
        void Lap(string name) { phases[name] = watch.ElapsedMilliseconds - mark; mark = watch.ElapsedMilliseconds; }
        var timeline = new BeatTimeline(chart.TimingPoints);
        var heads = new HeadGroupIndex(chart);
        var interiors = new InteriorRelationIndex(chart);
        var vocabulary = new RetriggerVocabulary(chart, timeline);
        Lap("indexes");
        var cuts = Articulation.EnumerateCuts(chart, vocabulary, new());
        Lap("cuts");
        int causalCuts = Articulation.StreamCuts(chart, vocabulary, new(Availability.Causal)).Count();
        Lap("causalCuts");

        // Evidence universe: historical clear Rice plus the two recovered LN queries, retrospective
        // chart-local. Causal variants are measured by reconstruction and kept separate.
        var pool = new CandidatePool(chart, fp => CandidatePool.ClearRice(chart, fp)
            .Concat(heads.Candidates(fp, LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal))
            .Concat(interiors.Candidates(fp, InteriorRepresentation.RetrospectiveExactJoint)), requirePositiveReleaseGap: true);
        var strictR7 = new CandidatePool(chart, fp => CandidatePool.ClearRice(chart, fp), requirePositiveReleaseGap: true);
        Lap("pools");

        var planCache = new R8Composition.PlanCache(chart, cuts);
        var geometryCauses = LnFlow.GeometryCauses(pool);
        var runs = Profiles().Select(profile =>
        {
            var t0 = watch.ElapsedMilliseconds;
            var run = R8Composition.Run(pool, cuts, profile, planCache);
            var t1 = watch.ElapsedMilliseconds;
            var ledger = LnFlow.Ledger(pool, run, geometryCauses);
            var flow = LnFlow.Report(ledger);
            var t2 = watch.ElapsedMilliseconds;
            return new
            {
                profile = profile.Name, profile.DensityPercent, fidelity = profile.Fidelity.ToString(),
                profile.Articulation, order = profile.Order.ToString(), aggressiveness = profile.Aggressiveness.ToString(),
                run.AdmissibleAdditions, run.AdmissiblePlans, metrics = run.Metrics,
                planOutcomes = run.PlanTrace.GroupBy(p => p.Outcome).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal).ToDictionary(g => g.Key.ToString(), g => g.Count()),
                additionOutcomes = run.AdditionTrace.GroupBy(p => p.Outcome).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal).ToDictionary(g => g.Key.ToString(), g => g.Count()),
                flow,
                composeMs = t1 - t0, ledgerMs = t2 - t1
            };
        }).ToArray();

        Lap("profilesAndLedgers");
        var r7Comparator = R8Composition.Run(strictR7, [], new("r7-evidence-only-strict-3", 3m, R8Fidelity.StrictUnique));

        object Recon(ReconstructionSummary s) => new
        {
            s.Representation, scope = s.Scope.ToString(), s.Holdouts, s.Comparable, s.Unique, s.AmongAlternatives,
            s.NotObserved, s.NoObservedRelation, s.Unresolvable, s.MemberRateOfComparable, s.CoverageOfHoldouts
        };

        var reconstruction = new[]
        {
            heads.Reconstruct(LaneRepresentation.Exact, R8Scope.RetrospectiveChartLocal),
            heads.Reconstruct(LaneRepresentation.Exact, R8Scope.Causal),
            heads.Reconstruct(LaneRepresentation.Translated, R8Scope.RetrospectiveChartLocal),
            interiors.Reconstruct(InteriorRepresentation.RetrospectiveExactJoint),
            interiors.Reconstruct(InteriorRepresentation.RetrospectiveNoAnchorKind),
            interiors.Reconstruct(InteriorRepresentation.RetrospectiveTemporalOnly),
            interiors.Reconstruct(InteriorRepresentation.CausalCompleted),
            interiors.Reconstruct(InteriorRepresentation.RetrospectiveExactJoint, InteriorClass.Contained),
            interiors.Reconstruct(InteriorRepresentation.RetrospectiveExactJoint, InteriorClass.EqualEnd),
            interiors.Reconstruct(InteriorRepresentation.RetrospectiveExactJoint, InteriorClass.Crossing)
        }.Select(Recon).ToArray();
        Lap("reconstruction");
        var saturation = Saturation.Profile(chart);
        Lap("saturation");
        var result = new
        {
            id, role, keymode = chart.KeyCount, originals = chart.OriginalObjects.Count,
            saturation,
            retriggers = vocabulary.Summary(),
            pool = new
            {
                legal = pool.Candidates.Length, rejected = pool.Rejected.Length, pool.OriginalZeroGapContacts,
                byFamily = pool.Candidates.GroupBy(c => c.Family).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal).ToDictionary(g => g.Key.ToString(), g => g.Count()),
                headGroupCited = pool.Candidates.Count(c => c.Citations.Any(x => x.Family == Relation.LnHeadGroup)),
                interiorCited = pool.Candidates.Count(c => c.Citations.Any(x => x.Contract.StartsWith("r8.interior", StringComparison.Ordinal))),
                rejectedCitedLn = pool.Rejected.Count(r => r.Shape.Release.HasValue && r.Citations.Length > 0)
            },
            reconstruction,
            interiorOccurrences = interiors.Occurrences.GroupBy(o => o.Class).OrderBy(g => g.Key.ToString(), StringComparer.Ordinal).ToDictionary(g => g.Key.ToString(), g => g.Count()),
            articulation = new
            {
                cuts = cuts.Length, causalCuts,
                parentsWithCuts = cuts.Select(c => c.ParentId).Distinct().Count(),
                lnToLnSameLane = cuts.Count(c => c.HasSameLaneLnToLnGap),
                lnToLn = cuts.Count(c => c.HasLnToLnGap),
                legacyNonHeldAtMostOne = cuts.Count(c => c.NonHeldColumns <= 1),
                legacyWindowSupported = cuts.Count(c => c.LegacyWindowSupported),
                legacyBoth = cuts.Count(c => c.NonHeldColumns <= 1 && c.LegacyWindowSupported),
                maxChainPerParent = cuts.GroupBy(c => c.ParentId).Select(g => Articulation.MaxChain(g))
                    .GroupBy(x => Math.Min(x, 8)).OrderBy(g => g.Key).ToDictionary(g => g.Key == 8 ? "8+" : g.Key.ToString(), g => g.Count())
            },
            r7EvidenceOnlyStrict = new { r7Comparator.Metrics.NetObjects, r7Comparator.Metrics.AddedLongNotes },
            runs,
            phasesMs = phases,
            wallMs = watch.ElapsedMilliseconds,
            managedBytesBefore = before,
            managedBytesAfter = GC.GetTotalMemory(false)
        };
        return result;
    }

    // Synthetic stress chart for resource budgets only (no science): random valid lanes.
    internal static ManiaChart Stress(int keys, int perLane, int seed)
    {
        var rng = new Random(seed);
        var objects = new List<ManiaObject>();
        for (int lane = 0; lane < keys; lane++)
        {
            int t = rng.Next(0, 8) * 125;
            for (int i = 0; i < perLane; i++)
            {
                if (rng.Next(3) > 0)
                {
                    int end = t + 125 * rng.Next(1, 16);
                    objects.Add(ManiaObject.Ln(lane, t, end));
                    t = end + 125 * rng.Next(1, 4);
                }
                else
                {
                    objects.Add(ManiaObject.Tap(lane, t));
                    t += 125 * rng.Next(1, 4);
                }
            }
        }
        return new()
        {
            KeyCount = keys, Lines = [], TimingPoints = [new(0, 500), new(60000, 375)],
            OriginalObjects = objects.OrderBy(x => x.StartTime).ThenBy(x => x.Lane).Select((x, i) => x with { Sequence = i }).ToArray()
        };
    }

    internal static ManiaChart Fixture()
    {
        var objects = new List<ManiaObject>();
        for (int part = 0; part < 16; part++)
        {
            int o = 4000 * part;
            objects.Add(ManiaObject.Ln(0, o, o + 2000));
            // Parts 12..15 lack the interior witness: they are the targets of the interior query.
            if (part < 12)
                objects.Add((part % 3) switch
            {
                0 => ManiaObject.Ln(1, o + 500, o + 1250),
                1 => ManiaObject.Ln(1, o + 500, o + 2000),
                _ => ManiaObject.Ln(1, o + 500, o + 2500)
            });
            objects.Add(ManiaObject.Tap(3, o + 500));
            objects.Add(ManiaObject.Tap(2, o + 1000));
            objects.Add(ManiaObject.Tap(2, o + 3250));
            objects.Add(ManiaObject.Ln(4, o + 3000, o + 3500));
            if (part % 2 == 0)
                objects.Add(ManiaObject.Ln(5, o + 3000, o + 3500));
            objects.Add(ManiaObject.Ln(6, o + 0, o + 1500));
            objects.Add(ManiaObject.Ln(6, o + 1750, o + 2750));
        }
        for (int lane = 0; lane < 7; lane++)
            objects.Add(ManiaObject.Ln(lane, 64000, 66000));
        return new()
        {
            KeyCount = 7, Lines = [], TimingPoints = [new(0, 500)],
            OriginalObjects = objects.OrderBy(x => x.StartTime).ThenBy(x => x.Lane).Select((x, i) => x with { Sequence = i }).ToArray()
        };
    }
}
