import copy
import unittest

from analyze_closed_rice import inspect_chart
from p5_panel import clear_events
from p5_reconstruction import holdouts, reconstruct, summarize


class ClosedRiceAudit(unittest.TestCase):
    @staticmethod
    def fixture():
        states = [(0, 1), (0, 2), (0,), (0,), (0, 1, 2, 3), (0, 1, 2)]
        legal = [[2, 3], [1, 3], [1, 2, 3], [1, 2, 3], [], [3]]
        ev = [[], [], [1, 2], [1, 2], [], [3]]
        counts = [[], [], [1, 1], [1, 1], [], [1]]
        latest = [[], [], [100, 200], [100, 200], [], [500]]
        causes = ["NoEarlierChordDonors", "EmptyAlternativesDespiteDonors",
                  "CompetingAlternativesMultipleLegal", "CompetingAlternativesMultipleLegal",
                  "SaturatedEvent", "NoneEligibleForU"]
        rows, position = [], 0
        for i, state in enumerate(states):
            ids = list(range(position, position+len(state)))
            position += len(state)
            rows.append(dict(Time=100*(i+1), Lanes=list(state), OriginalIds=ids,
                             Legal=legal[i], Evidence=ev[i], Intersection=ev[i],
                             WitnessCounts=counts[i], LatestWitnessTimes=latest[i],
                             EarlierIdentical=int(i==3), U=3 if i==5 else None, Cause=causes[i]))
        return dict(Keys=4, InScope=True, Population=dict(Domain=6), Objects=position, Rows=rows,
                    Metrics=dict(Queries=6,Evidence=3,U=1,Different=0,Forced=1,Witnesses=5))

    def test_witness_multiplicities_and_time_strictness(self):
        rows, metrics, causes = inspect_chart(self.fixture())
        self.assertEqual(metrics["Witnesses"],5)
        self.assertAlmostEqual(rows[2]["TV"],1/3)
        self.assertTrue(rows[2]["FrequencyTied"])
        self.assertFalse(rows[2]["Repeat"])
        self.assertTrue(rows[3]["Repeat"])
        self.assertEqual(rows[-1]["Category"],"unique-forced")
        self.assertEqual(sum(causes.values()),5)

    def test_rejects_false_counts_and_latest_witness(self):
        fixture = self.fixture()
        for key,value in [("WitnessCounts",[2,1]),("LatestWitnessTimes",[300,200]),
                          ("EarlierIdentical",1),("Legal",[1,2,3,0]),("OriginalIds",[0])]:
            with self.subTest(key=key):
                chart = copy.deepcopy(fixture)
                chart["Rows"][2][key] = value
                with self.assertRaises(ValueError):
                    inspect_chart(chart)


class P5Holdout(unittest.TestCase):
    def setUp(self):
        self.prefix = [(10,(4,)),(20,(0,1)),(25,(4,)),(30,(0,1)),
                       (40,(3,)),(50,(0,2)),(55,(4,))]

    def test_frequency_recency_and_context_are_separate_hypotheses(self):
        trial = reconstruct(self.prefix + [(60,(0,2))],60,2)
        self.assertTrue(trial["supported"])
        self.assertEqual(trial["choices"],dict(uniform=(1,2),multiplicity=(1,),recency=(2,),previousExactState=(1,)))
        self.assertEqual(trial["expectedTop1"], dict(uniform=.5,multiplicity=0,recency=1,previousExactState=0))

    def test_hidden_lane_and_suffix_do_not_change_choices(self):
        original = reconstruct(self.prefix + [(60,(0,2)),(70,(0,2))],60,2)
        altered = reconstruct(self.prefix + [(60,(0,1)),(70,(0,3))],60,1)
        self.assertEqual(original["choices"],altered["choices"])
        self.assertNotEqual(original["expectedTop1"],altered["expectedTop1"])

    def test_context_can_abstain_without_changing_other_coverage(self):
        exposed = reconstruct(self.prefix + [(60,(0,2))],60,2)
        unsupported_context = reconstruct(self.prefix + [(58,(2,4)),(60,(0,2))],60,2)
        summary = summarize([exposed, unsupported_context])
        self.assertEqual(summary["competing"]["methods"]["uniform"]["covered"],2)
        self.assertEqual(summary["competing"]["methods"]["previousExactState"]["abstained"],1)
        self.assertEqual(summary["commonCompeting"]["targets"],1)

    def test_geometry_context_uniform_and_full_denominator(self):
        events = [(1,(3,)),(2,(0,1)),(3,(3,)),(4,(0,1)),(5,(3,)),(6,(0,2)),(7,(3,)),(8,(0,2))]
        trial = reconstruct(events,8,2,keys=4)
        self.assertEqual(trial["choices"]["uniformGeometry"],(1,2,3))
        self.assertEqual(trial["choices"]["previousExactUniform"],(1,2))
        self.assertEqual(trial["choices"]["previousExactState"],(1,))
        missing_context = reconstruct(events[:-2] + [(7,None),(8,(0,2))],8,2,keys=4)
        summary = summarize([trial, missing_context])["all"]["methods"]["previousExactUniform"]
        self.assertEqual(summary["conditionalExpectedTop1"],.5)
        self.assertEqual(summary["offeredExpectedTop1"],.25)
        self.assertEqual(summary["abstained"],1)

    def test_panel_sweep_against_independent_prefix_search(self):
        events = [(10,(1,2,3)),(20,(0,3)),(30,(1,2,3)),(35,None),
                  (40,(0,1,2)),(50,(0,3)),(60,(1,2,3)),(70,(0,1,2))]
        for instant, hidden, trial in holdouts(events, keys=4):
            prefix = [(at, lanes) for at, lanes in events if at < instant]
            residual = set(trial["residual"])
            target_previous = prefix[-1][1] if prefix else None
            witness = []
            for index, (at, lanes) in enumerate(prefix):
                if lanes is None or len(lanes) != len(residual)+1 or not residual.issubset(lanes):
                    continue
                extra, = set(lanes)-residual
                donor_previous = prefix[index-1][1] if index else None
                witness.append((extra, donor_previous))
            self.assertEqual(trial["candidates"],tuple(sorted({extra for extra, _ in witness})))
            self.assertEqual(trial["choices"]["previousExactUniform"],tuple(sorted({
                extra for extra, previous in witness if previous is not None and previous == target_previous
            })))
            self.assertIn(hidden, trial["choices"]["uniformGeometry"])

    def test_full_chart_endpoints_and_interiors_excluded(self):
        start = "osu file format v14\n[General]\nMode: 3\n[Difficulty]\nCircleSize: 4\n[HitObjects]\n"
        rows = "64,192,100,128,0,300:0:0:0:0:\n192,192,100,1,0\n192,192,200,1,0\n"
        rows += "192,192,300,1,0\n64,192,400,1,0\n192,192,400,1,0\n"
        events, population = clear_events((start+rows).encode(), keys=4)
        self.assertEqual(events,[(100,None),(200,None),(300,None),(400,(0,1))])
        self.assertEqual(population,dict(clear=1,interior=1,endpoint=2,lnOnly=0))
        with self.assertRaisesRegex(ValueError,"Tap at original LN release"):
            clear_events((start+rows+"64,192,300,1,0\n").encode(), keys=4)
