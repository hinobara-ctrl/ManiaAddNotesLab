# Intact tap evidence and synthetic safety

Experimental identity `mapper-derived.tap-intact.1`. This research branch adds an observation instrument and a test-only single-intervention harness. The product continues to use `legacy-experimental.1`. There is no new engine option, map discovery, authority change or behavioral evaluation.

## Reproduce

From the repository root with the .NET 8 runtime and a compatible SDK, run

```sh
dotnet test tests/ManiaAddNotesLab.Tests -c Release --filter "FullyQualifiedName~Tap"
```

The focused tests construct synthetic charts. No external panel, user files or prior research outputs are required. Count this subset once in the full test suite.

## What is measured

1. Use an intact original tap event. Each witness comes from an earlier event in the same original chart with the exact target lane set plus one tap. The D0 relation carries all original member IDs, visible IDs and completion ID. Repeated witnesses increase multiplicity but never the number of distinct alternatives. The chart fingerprint tracks provenance and changes on append. Decisions for the existing prefix must survive admissible future events.
2. `TapHeadShadow.Inspect` operates on whole tap-only charts. It rejects previous additions, replacements, contaminated originals, invalid lanes and duplicate heads. Signed integer formatting is invariant within the synchronous query. Historical parsing and D0 are unchanged.
3. `TapSafety.Review` validates intact IDs and joint witness provenance, then uses `LaneGeometryIndex` at the observed millisecond projected by the existing timeline. For taps, same-lane simultaneous heads are illegal. The engine imposes no positive tap gap beyond this collision rule. LN spacing and articulation rules are outside this domain. With exact distinct tap sets all evidence lanes must be free under this contract. Extra blocked lanes are synthetic negative controls.
4. Keep evidence E, legal lanes G and their intersection. Strict U requires exactly one evidence lane before filtering and that lane must be legal. The potential paired control C uses all G at that event. Report a forced match if only U is available. A larger pool permits contrast but can still give a match. The instrument draws nothing.
5. `TapObservation.Measure` takes supplied bytes, independent expected SHA-256 (uppercase), size, K, object and event counts, a closed range and cancellation. The historical parser is permissive. Guards cover the tested envelope and retained tap fields, without certifying every source field. Reject malformed or mismatched inputs. Track LN exclusions separately. Donors before the range remain available. Count whole-chart shadow queries separately from in-range rows. Saturation takes precedence in the abstention breakdown. Aggregate only a frozen set of unique charts. An integrity failure stops inference. Caller-side provenance, permission, panel separation, process limits and durable output checks are prerequisites for any external run.

## Boundaries and attribution

The independent Claude Code audit contributed prefix tests with shifted indices and negative-time identity controls. Antigravity supplied the observation rows, aggregations, callback and synthetic tests. Codex integrated the byte checks, canonical safety, strict admission and independent reference tests. The original independent audits and performance probes remain local. The branch retains the historical D0 implementation, including redundant reconstruction trials. Witness references can grow quadratically. No large-chart performance claim follows.

The test-only paired draws use separate seeds for event, admission and control. The admission probability q applies to one intervention at most. An empty domain consumes no draws. No failed proposal is retried. Serialization is checked in memory against the legacy writer baseline, including its metadata conventions, original object lineage and the exact additional tap. Cancellation or failure yields no proof or map file. No musical utility, temporal intent, human preference or multi-note safety is inferred. LN, mixed relations, articulation and composition remain separate research questions.
