"""Strict clear-event P5 panel. Executed under a local S2Guard job."""
from collections import defaultdict
import hashlib
import json
from pathlib import Path
import stat
import sys

from p5_reconstruction import holdouts, summarize


POLICY = "p5-clear-rice-leave-one-lane.1"
EXPERIMENT_ID = "r7-p5-clear-rice"
CAP_BYTES = 1 << 20
CAP_OBJECTS = 8500


def require(condition, message):
    if not condition:
        raise ValueError(message)


def read_pin(path, expected_sha256, cap=CAP_BYTES):
    info = path.lstat()
    require(stat.S_ISREG(info.st_mode), f"Not a regular file: {path.name}")
    require(not getattr(info, "st_file_attributes", 0) & stat.FILE_ATTRIBUTE_REPARSE_POINT,
            f"Reparse point: {path.name}")
    with path.open("rb") as stream:
        data = stream.read(cap + 1)
    require(len(data) <= cap, f"File cap exceeded: {path.name}")
    require(hashlib.sha256(data).hexdigest().upper() == expected_sha256, f"SHA mismatch: {path.name}")
    return data


def clear_events(payload, keys, object_count=None, ln_count=None, head_count=None):
    """Parse canonical Mania object rows and certify the domain before P5 scoring.

    Geometry is closed at LN endpoints for taps. LN to LN at one shared endpoint
    is admitted as original geometry but that timestamp is excluded from P5.
    """
    section = None
    mode = None
    circle_size = None
    lane_objects = [[] for _ in range(keys)]
    taps = defaultdict(set)
    heads = defaultdict(int)
    releases = defaultdict(int)
    total = long_notes = 0
    seen_object_section = False
    for raw_line in payload.decode("utf-8-sig").splitlines():
        line = raw_line.strip()
        if not line or line.startswith("//"):
            continue
        if line.startswith("[") and line.endswith("]"):
            section = line
            if section == "[HitObjects]":
                require(not seen_object_section, "Repeated HitObjects section")
                seen_object_section = True
            continue
        if section == "[General]" and line.startswith("Mode:"):
            require(mode is None, "Repeated Mode")
            mode = int(line.split(":", 1)[1])
        if section == "[Difficulty]" and line.startswith("CircleSize:"):
            require(circle_size is None, "Repeated CircleSize")
            circle_size = int(line.split(":", 1)[1])
        if section != "[HitObjects]":
            continue
        fields = line.split(",", 5)
        require(len(fields) >= 5, "Truncated object row")
        x, at, flags = int(fields[0]), int(fields[2]), int(fields[3])
        require(0 <= x < 512 and -(1 << 31) <= at < 1 << 31, "Invalid serialized object position")
        lane = x * keys // 512
        kind = flags & ~(4 | 16 | 32 | 64)
        if kind == 1:
            end = at
            taps[at].add(lane)
        elif kind == 128:
            require(len(fields) == 6, "Missing LN endpoint")
            end = int(fields[5].split(":", 1)[0])
            require(at < end < 1 << 31, "Invalid LN duration")
            heads[at] += 1
            releases[end] += 1
            long_notes += 1
        else:
            raise ValueError("Unrecognized Mania object")
        total += 1
        require(total <= CAP_OBJECTS, "Chart exceeds original object cap")
        lane_objects[lane].append((at, end))
    require(mode == 3 and circle_size == keys, "Unexpected mode or keymode")
    require(seen_object_section and total > 0, "Missing chart objects")
    require(object_count is None or object_count == total, "Unexpected original object count")
    require(ln_count is None or ln_count == long_notes, "Unexpected original LN count")
    require(head_count is None or head_count == len(taps.keys() | heads.keys()),
            "Unexpected original head count")
    for lane in lane_objects:
        lane.sort()
        for (start, end), (next_start, next_end) in zip(lane, lane[1:]):
            require(start < next_start and end <= next_start, "Original lane collision")
            require(end != next_start or next_start < next_end, "Tap at original LN release")
    events = []
    active = 0
    population = dict(clear=0, interior=0, endpoint=0, lnOnly=0)
    for instant in sorted(taps.keys() | heads.keys() | releases.keys()):
        lanes = None
        if instant not in taps:
            population["lnOnly"] += 1
        elif instant in heads or instant in releases:
            population["endpoint"] += 1
        elif active:
            population["interior"] += 1
        else:
            population["clear"] += 1
            lanes = tuple(sorted(taps[instant]))
        events.append((instant, lanes))
        active += heads.get(instant, 0) - releases.get(instant, 0)
        require(active >= 0, "Unmatched original LN release")
    require(active == 0, "Unmatched original LN head")
    return events, population


def aggregate_panel(entries, structural_pins):
    charts = []
    by_keys = defaultdict(list)
    all_trials = []
    for entry in entries:
        chart_id = entry["Id"]
        keys = entry["Keys"]
        pin = entry["File"]
        data = read_pin(Path(pin["Path"]), pin["Sha256"])
        require(len(data) == pin["Bytes"], "Incorrect byte count")
        canonical, population = clear_events(
            data, keys, entry["Objects"], entry["LongNotes"], entry["HeadEvents"]
        )
        require(population == structural_pins[pin["Sha256"]], "Population differs from structural pins")
        trials = [trial for _, _, trial in holdouts(canonical, keys)]
        charts.append({
            "chartId": chart_id, "role": entry["Role"], "keymode": keys, "population": population,
            "offeredTargetInstants": sum(lanes is not None and len(lanes) >= 2 for _, lanes in canonical),
            "offeredHoldouts": len(trials),
            "metrics": summarize(trials),
        })
        by_keys[keys].extend(trials)
        all_trials.extend(trials)
    return {
        "policy": POLICY, "byChart": charts,
        "byKeymode": {str(keys): summarize(trials) for keys, trials in sorted(by_keys.items())},
        "pooled": summarize(all_trials),
    }


def read_manifest(path, identity):
    """Validate the private, digest-frozen prospective manifest."""
    manifest = json.loads(read_pin(path, identity))
    require(manifest["Schema"] == "r7-local-observation.v1" and manifest["Id"] == EXPERIMENT_ID
            and manifest["Panel"] == "Rice",
            "Wrong manifest or protocol")
    charts = manifest["Charts"]
    require(len(charts) == 12, "Incomplete panel")
    require({c["Id"] for c in charts} == {f"S2-{i:02d}" for i in range(1, 13)},
            "Unexpected chart identities")
    require(sorted(c["Keys"] for c in charts) == [4] * 4 + [7] * 4 + [10] * 4,
            "Missing keymode stratum")
    require(len({c["File"]["Sha256"] for c in charts}) == 12, "Repeated input bytes")
    for chart in charts:
        file = Path(chart["File"]["Path"])
        require(file.is_absolute() and file.suffix.lower() == ".osu", "Wrong input type")
    return manifest


def main(manifest_path, identity):
    require(sys.stdin.buffer.read(1) == b"\x01", "Worker must be under S2Guard")
    manifest = read_manifest(manifest_path, identity)
    source = manifest["ProfileSource"]
    profile = json.loads(read_pin(Path(source["Path"]), source["Sha256"]))
    structural_pins = {chart["expectedSha256"]: chart["population"] for chart in profile["charts"]}
    report = aggregate_panel(manifest["Charts"], structural_pins)
    report["manifestSha256"] = identity
    print(json.dumps(report, separators=(",", ":"), allow_nan=False))


if __name__ == "__main__":
    main(Path(sys.argv[1]), sys.argv[2])
