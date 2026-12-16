"""P5 comparison on intact-prefix Rice holdouts without random draws."""
from collections import defaultdict
from statistics import mean


METHODS = (
    "uniformGeometry", "uniform", "multiplicity", "recency",
    "previousExactUniform", "previousExactState",
)


def max_choices(metrics):
    if not metrics:
        return ()
    best = max(metrics.values())
    return tuple(sorted(lane for lane, score in metrics.items() if score == best))


def score_holdout(residual, hidden_lane, donors, contextual, geometry=None):
    """Donor counts and latest times are properties of the strict earlier prefix."""
    choices = {
        "uniform": tuple(sorted(donors)),
        "multiplicity": max_choices({lane: count for lane, (count, _) in donors.items()}),
        "recency": max_choices({lane: latest for lane, (_, latest) in donors.items()}),
        "previousExactState": max_choices(contextual),
    }
    if geometry is not None:
        if hidden_lane not in geometry or not donors.keys() <= set(geometry):
            raise ValueError("Geometric support is inconsistent with a clear original holdout")
        choices["uniformGeometry"] = geometry
        choices["previousExactUniform"] = tuple(sorted(contextual))
    return {
        "residual": residual,
        "supported": hidden_lane in donors,
        "candidates": choices["uniform"],
        "choices": choices,
        "expectedTop1": {
            method: int(hidden_lane in lanes) / len(lanes) if lanes else None
            for method, lanes in choices.items()
        },
    }


def validate_events(events, keys):
    if keys is not None and (type(keys) is not int or not 1 <= keys <= 18):
        raise ValueError("Keymode must be an integer from 1 to 18")
    if any(t <= prev for (prev, _), (t, _) in zip(events, events[1:])):
        raise ValueError("Strict chronological order required")
    if any(
        lanes is not None and (
            not lanes or tuple(sorted(set(lanes))) != tuple(lanes)
            or any(type(lane) is not int or lane < 0 or (keys is not None and lane >= keys)
                   for lane in lanes)
        )
        for _, lanes in events
    ):
        raise ValueError("Distinct sorted lane states within the keymode required")


def sweep(events, keys, requested=None):
    """Score against earlier full chords. None marks an event outside the clear domain.

    Update after evaluating all holdouts at each timestamp. The previous state
    resets across off-domain events, so context cannot bridge an LN endpoint or
    an intervening mixed event. The only query lanes are the visible residual.
    """
    donors_by_residual = defaultdict(dict)
    contextual_by_residual = defaultdict(dict)
    previous = None
    for instant, lanes in events:
        if lanes is None:
            previous = None
            continue
        lanes = tuple(lanes)
        if len(lanes) >= 2:
            for hidden in lanes:
                residual = tuple(lane for lane in lanes if lane != hidden)
                contextual_key = residual, previous
                if requested is None or requested == (instant, hidden):
                    geometry = None if keys is None else tuple(
                        lane for lane in range(keys) if lane not in residual
                    )
                    trial = score_holdout(
                        residual, hidden, donors_by_residual.get(residual, {}),
                        contextual_by_residual.get(contextual_key, {}), geometry,
                    )
                    yield instant, hidden, trial
            for extra in lanes:
                residual = tuple(lane for lane in lanes if lane != extra)
                donors = donors_by_residual[residual]
                count, _ = donors.get(extra, (0, None))
                donors[extra] = count + 1, instant
                if previous is not None:
                    contextual = contextual_by_residual[residual, previous]
                    contextual[extra] = 1 + contextual.get(extra, 0)
        previous = lanes


def reconstruct(events, target_time, hidden_lane, keys=None):
    """Evaluate one holdout. Keymode adds the geometry and context-uniform controls."""
    validate_events(events, keys)
    for _, _, trial in sweep(events, keys, requested=(target_time, hidden_lane)):
        return trial
    raise ValueError("Holdout must be an original member with a nonempty residual")


def holdouts(events, keys):
    """Offer all in-domain original lane deletions leaving a nonempty query."""
    if keys is None:
        raise ValueError("Keymode is required for a panel")
    validate_events(events, keys)
    yield from sweep(events, keys)


def summarize(trials):
    """Report expected accuracy with abstentions counted in the full denominator."""
    rows = list(trials)
    methods = tuple(method for method in METHODS if not rows or method in rows[0]["choices"])
    groups = {"all": rows}
    groups["common"] = [trial for trial in rows if all(trial["choices"].values())]
    groups["competing"] = [trial for trial in rows if len(trial["candidates"]) > 1]
    groups["commonCompeting"] = [
        trial for trial in groups["competing"] if all(trial["choices"].values())
    ]
    report = {}
    for group, targets in groups.items():
        metrics = {}
        for method in methods:
            shown = [row for row in targets if row["choices"][method]]
            scores = [row["expectedTop1"][method] for row in shown]
            metrics[method] = {
                "covered": len(shown),
                "abstained": len(targets) - len(shown),
                "ties": sum(len(row["choices"][method]) > 1 for row in shown),
                "correctAmongChoices": sum(score > 0 for score in scores),
                "conditionalExpectedTop1": mean(scores) if scores else None,
                "offeredExpectedTop1": sum(scores) / len(targets) if targets else None,
            }
        report[group] = {
            "targets": len(targets),
            "correctAmongCandidates": sum(trial["supported"] for trial in targets),
            "methods": metrics,
        }
    return report
