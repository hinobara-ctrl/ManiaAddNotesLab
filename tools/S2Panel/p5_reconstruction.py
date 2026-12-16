"""Synthetic P5 comparison on an intact-prefix Rice holdout.

Each method has the same target and earlier eligible donors. No scores are
combined, and tied choices are evaluated by exact uniform expectation.
"""
from collections import defaultdict
from statistics import mean


def reconstruct(events, target_time, hidden_lane):
    """Events are sorted pairs (time, sorted intact lanes) in a tap-only fixture."""
    if any(t <= prev for (prev, _), (t, _) in zip(events, events[1:])):
        raise ValueError("Strict chronological order required")
    if any(not lanes or tuple(sorted(set(lanes))) != tuple(lanes) for _, lanes in events):
        raise ValueError("Distinct sorted lane states required")
    target = next(i for i, (time, _) in enumerate(events) if time == target_time)
    if hidden_lane not in events[target][1]:
        raise ValueError("Holdout must be an original member")
    residual = set(events[target][1]) - {hidden_lane}
    if not residual:
        raise ValueError("Residual query must remain anchored")
    previous_state = tuple(events[target - 1][1]) if target else None
    donors = defaultdict(list)
    contextual = defaultdict(list)
    for i, (time, lanes) in enumerate(events[:target]):
        full = set(lanes)
        remainder = full - residual
        if len(full) != len(residual) + 1 or not residual <= full or len(remainder) != 1:
            continue
        extra = next(iter(remainder))
        donors[extra].append(time)
        if i and tuple(events[i - 1][1]) == previous_state:
            contextual[extra].append(time)

    def max_choices(metrics):
        if not metrics:
            return ()
        best = max(metrics.values())
        return tuple(sorted(lane for lane, score in metrics.items() if score == best))

    choices = {
        "uniform": tuple(sorted(donors)),
        "multiplicity": max_choices({lane: len(times) for lane, times in donors.items()}),
        "recency": max_choices({lane: times[-1] for lane, times in donors.items()}),
        "previousExactState": max_choices({lane: len(times) for lane, times in contextual.items()}),
    }
    return {"residual": tuple(sorted(residual)), "supported": hidden_lane in donors,
            "candidates": tuple(sorted(donors)), "choices": choices,
            "expectedTop1": {method: (int(hidden_lane in lanes) / len(lanes) if lanes else None)
                             for method, lanes in choices.items()}}


def summarize(trials):
    """Keep full and common exposures separate to surface selective abstention."""
    groups = {"all": list(trials)}
    groups["competing"] = [trial for trial in groups["all"] if len(trial["candidates"]) > 1]
    groups["commonCompeting"] = [trial for trial in groups["competing"]
                                 if all(trial["choices"].values())]
    report = {}
    for group, rows in groups.items():
        methods = {}
        for method in ("uniform", "multiplicity", "recency", "previousExactState"):
            shown = [row for row in rows if row["choices"][method]]
            methods[method] = {
                "covered": len(shown),
                "abstained": len(rows) - len(shown),
                "ties": sum(len(row["choices"][method]) > 1 for row in shown),
                "conditionalExpectedTop1": mean(row["expectedTop1"][method] for row in shown) if shown else None,
            }
        report[group] = {"targets": len(rows), "correctAmongCandidates": sum(r["supported"] for r in rows),
                         "methods": methods}
    return report
