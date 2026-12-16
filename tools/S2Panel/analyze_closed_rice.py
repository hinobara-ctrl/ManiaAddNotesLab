"""Reconcile an existing clear-event Rice report and describe its competition.

This tool reads results only. It does not read charts or start an experiment.
"""
import argparse
from bisect import bisect_left
from collections import Counter, defaultdict
import hashlib
import json
from pathlib import Path
from statistics import mean, median
import sys


def require(test, context):
    if not test:
        raise ValueError(f"Reconciliation failed: {context}")


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


def ratio(num, den):
    return num / den if den else None


def summarize(records):
    categories = Counter(row["Category"] for row in records)
    evidence = [row for row in records if row["E"]]
    competing = [row for row in evidence if row["E"] > 1]
    return {
        "Queries": len(records),
        "Categories": dict(categories),
        "Competition": len(competing),
        "CompetitionWithRestriction": sum(row["E"] < row["G"] for row in competing),
        "CompetitorLaneCounts": dict(Counter(row["E"] for row in competing)),
        "CompetitorLegalLaneCounts": dict(Counter(row["G"] for row in competing)),
        "CompetitorIntactChordSizes": dict(Counter(row["Lanes"] for row in competing)),
        "AnyEvidenceMeanTV": mean(row["TV"] for row in evidence) if evidence else None,
        "CompetitionMeanTV": mean(row["TV"] for row in competing) if competing else None,
        "CompetitionMaxShareMedian": median(row["TopShare"] for row in competing) if competing else None,
        "CompetitionRecencyLeadMsMedian": median(row["RecencyLead"] for row in competing) if competing else None,
        "CompetitionFrequencyLeaderTies": sum(row["FrequencyTied"] for row in competing),
        "CompetitionRecentAmongFrequencyLeaders": sum(row["RecencyMatches"] for row in competing),
        "CompetitionWithEarlierIdentical": sum(row["Repeat"] for row in competing),
    }


def inspect_chart(chart):
    keys = chart["Keys"]
    chosen = chart["Rows"]
    valid_lanes = set(range(keys))
    chronology = [r["Time"] for r in chosen]
    require(chart["InScope"] and chart["Population"]["Domain"] == len(chosen)
            and chronology == sorted(set(chronology)), "scope or time order")
    all_times = defaultdict(list)
    chord_times = []
    used_ids = set()
    for row in chosen:
        lanes, ids = row["Lanes"], row["OriginalIds"]
        require(lanes and lanes == sorted(set(lanes)) and set(lanes) <= valid_lanes
                and len(ids) == len(lanes) and len(set(ids)) == len(ids)
                and not used_ids.intersection(ids) and all(0 <= i < chart["Objects"] for i in ids),
                "original lane state or identity")
        used_ids.update(ids)
        all_times[frozenset(lanes)].append(row["Time"])
        if len(lanes) > 1:
            chord_times.append(row["Time"])

    records = []
    total_witnesses = 0
    cause_counts = Counter()
    for row in chosen:
        t = row["Time"]
        current = frozenset(row["Lanes"])
        legal = sorted(valid_lanes - current)
        candidates = []
        for lane in legal:
            times = all_times.get(current | {lane}, ())
            count = bisect_left(times, t)
            if count:
                candidates.append((lane, count, times[count - 1]))

        e = [c[0] for c in candidates]
        counts = [c[1] for c in candidates]
        latest = [c[2] for c in candidates]
        recurrence = bisect_left(all_times[current], t)
        u = e[0] if len(e) == 1 else None
        if u is not None:
            cause = "NoneEligibleForU"
            category = "unique-forced" if len(legal) == 1 else "unique-different"
        elif not legal:
            cause, category = "SaturatedEvent", "saturated"
        elif not e:
            cause = "NoEarlierChordDonors" if bisect_left(chord_times, t) == 0 else "EmptyAlternativesDespiteDonors"
            category = "empty"
        else:
            cause = "CompetingAlternativesMultipleLegal"
            category = "multiple-equals-legal" if e == legal else "multiple-restricts-legal"
        require((row["Evidence"], row["WitnessCounts"], row["LatestWitnessTimes"],
                 row["EarlierIdentical"], row["Legal"], row["Intersection"], row["U"], row["Cause"])
                == (e, counts, latest, recurrence, legal, e, u, cause), f"row at {t}")
        witness_total = sum(counts)
        total_witnesses += witness_total
        if u is None:
            cause_counts[cause] += 1
        lead = sorted(latest, reverse=True)[:2]
        leaders = [c[0] for c in candidates if c[1] == max(counts)] if candidates else []
        records.append({"Category": category, "E": len(e), "G": len(legal), "Lanes": len(current),
                        "TV": 1 - len(e) / len(legal) if e else None, "Repeat": recurrence > 0,
                        "TopShare": ratio(max(counts), witness_total) if candidates else None,
                        "RecencyLead": lead[0] - lead[1] if len(lead) == 2 else None,
                        "FrequencyTied": len(leaders) > 1,
                        "RecencyMatches": max(candidates, key=lambda c: c[2])[0] in leaders if candidates else False})
    counter = Counter(r["Category"] for r in records)
    evidence_count = sum(r["E"] != 0 for r in records)
    unique = counter["unique-forced"] + counter["unique-different"]
    aggregate = {"Queries": len(records), "Evidence": evidence_count, "U": unique,
                 "Different": counter["unique-different"], "Forced": counter["unique-forced"],
                 "Witnesses": total_witnesses}
    require(all(chart["Metrics"][key] == value for key, value in aggregate.items()), "chart aggregate")
    return records, aggregate, cause_counts


def analyze(report):
    require(report["Identity"] == "mapper-derived.rice-intact-clear.1", "policy identity")
    require(report["Offered"] == report["Valid"] == len(report["Charts"])
            and report["Excluded"] == 0, "panel completeness")
    charts = {}
    keys = defaultdict(list)
    authors = defaultdict(list)
    all_records = []
    aggregate = Counter()
    causes = Counter()
    for chart in report["Charts"]:
        rows, counts, abstentions = inspect_chart(chart)
        chart_id = chart["Id"]
        require(chart_id not in charts, "duplicate chart")
        charts[chart_id] = summarize(rows)
        keys[chart["Keys"]].extend(rows)
        all_records.extend(rows)
        aggregate.update(counts)
        causes.update(abstentions)
    total = report["Overall"]["DomainSummary"]
    require(all(total["EventWeighted"][k] == v for k, v in aggregate.items())
            and causes == total["Abstentions"], "panel totals")
    assigned = set()
    for role in report["Authors"]:
        chart_id = role["Chart"]
        require(chart_id in charts and chart_id not in assigned, "author mapping")
        assigned.add(chart_id)
        if role["AuthorStatus"] == "confirmed":
            competing = charts[chart_id]["Competition"]
            authors[role["Author"]].append(ratio(charts[chart_id]["CompetitionWithRestriction"], competing))
    require(len(assigned) == len(charts), "incomplete author mapping")
    author_means = [mean(v for v in values if v is not None) for values in authors.values()
                    if any(v is not None for v in values)]
    return {"Reconciled": dict(aggregate), "Abstentions": dict(causes), "Panel": summarize(all_records),
            "ByKeymode": {k: summarize(rows) for k, rows in sorted(keys.items())}, "ByChart": charts,
            "AuthorEqualMeanCompetitionRestriction": mean(author_means) if author_means else None,
            "AuthorsWithCompetition": len(author_means)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", type=Path)
    parser.add_argument("status", type=Path, help="Existing successful execution status with output SHA")
    parser.add_argument("output", type=Path, help="New private JSON file")
    args = parser.parse_args()
    status = json.loads(args.status.read_text(encoding="utf-8-sig"))
    raw = args.report.read_bytes()
    report = json.loads(raw)
    require(status["exitCode"] == 0 and status["outputSha256"] == digest(raw)
            and status["manifestSha256"] == report["Manifest"], "pinned closed report")
    result = analyze(report)
    with args.output.open("x", encoding="utf-8") as output:
        json.dump(result, output, indent=2)
        output.write("\n")
    print(json.dumps({k: v for k, v in result.items() if k != "ByChart"}, separators=(",", ":")))


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError) as error:
        sys.exit(str(error))
