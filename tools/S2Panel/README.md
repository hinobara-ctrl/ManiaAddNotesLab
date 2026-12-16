# S2 intact tap observation

Windows x64, .NET 8, PowerShell 7. Independent research executable. No map writer, audio, directory discovery, network calls or selection draws. Build from the repository root.

```powershell
dotnet build tools/S2Panel -c Release
dotnet test tests/S2Panel.Windows.Tests -c Release
pwsh -NoProfile -File tools/S2Panel/Test-SyntheticPanel.ps1 -Runtime 8.0.30
```

Use the exact installed .NET 8 patch for the fixture. The test retains its synthetic panel in a new temporary directory. Guard tests deliberately terminate short-lived worker trees with small job limits.

## Before a real run

The R3 manifest retains the two length bands. The R4 template `s2-request-r4.json`
uses `s2-tap-keymode-balanced.2`, four charts per keymode without length bands.
The separate `s2-tap-corpus-pilot.2` design requires explicit approval of 1, 2 and 2
charts in 4K, 7K and 10K. Update both author and set counts to five for that design.
Both designs require independently verified distinct difficulty authors and sets.
Both accept 100–3000 events and up to 6000 objects within the original 1 MiB file
limit. The worker budgets are unchanged. These limits are ceilings for admission.
Validate the proposed workloads with synthetic stress before authorizing a run.
Both R4 designs require SHA-256 pins for the apphost, dependency manifest and runtime
configuration in addition to the two DLLs. Freeze the inventory and order before
measuring any outcomes. Objects per second is a structural ordering proxy.
R4 still requires tap-only charts. A Rice-based chart that contains LN requires
a separate research protocol.

For R3, copy s2-request.json outside Git. Freeze consecutive independent submissions before measuring evidence. Two charts in each combination of 4K, 7K and 10K with 100–299 or 300–600 distinct head timestamps. Twelve different chart sets and authors. Record diversity, rights, design-set disjointness and the exclusion list digest separately. No replacements after locking. Record pseudonymous IDs only.

Use submissionOrderRef to pin the source, timestamp order, cutoff, tie rule and exclusion log. mapperPseudonym identifies the difficulty author, including guest authors. Record setHostPseudonym separately. Before selection freeze design-exclusions.json next to the manifest (UTF-8 JSON, up to 1 MiB). Its four nonempty string arrays chartId, chartSetId, mapperPseudonym and sha256UpperHex must cover design material and prior research contents. Include hosts in the author exclusion array and use a consistent pseudonym namespace. The tool checks the digest and intersections. The reviewer checks completeness and aliases.

Each entry needs all listed fields. Use S2-01.osu through S2-12.osu in an isolated read-only local folder. Count nonblank noncomment object rows and distinct integer third fields under [HitObjects]. Check the fourth field has tap bit 1 and no LN bit 128 or slider/spinner flags. Maximum 1500 objects and 1048576 bytes. Hash the exact files with Get-FileHash (SHA256, uppercase). Do not resave after hashing.

Accepted domain includes strict UTF-8 with optional BOM, canonical unique [General], [Difficulty], [TimingPoints], [HitObjects], Mode 3, integral CircleSize equal to keys, at least one positive beat length. Decimal offsets, negative inherited lengths and consistent simultaneous points are allowed. Inherited flag when supplied must agree with sign. Zero length, conflicting positive lengths at the same offset and unreadable timing rows fail. Timing metadata unused by the experiment is outside validation. Core parses the chart. Native observation checks distinct original taps at integer times, x in [0,511], lane floor(x K / 512), combo flags permitted. A parsed LN causes scientific exclusion. Malformed inputs, mismatched pins and inconsistent geometry abort the panel.

Pin the lowercase Git commit, SHA256 of S2Panel.dll and ManiaAddNotesLab.Core.dll, exact runtime, absolute fixed-drive sourceRootRef and a new absolute localOutputRef ending in .json outside the source tree. Confirm the apphost and all dependencies from that build. Keep both directories stable and under exclusive control. Verify rights, read-only permissions, independence, build provenance, budget and stop rules manually. Record approvalReference and status APPROVED_S2, freeze the UTF-8 JSON without BOM and obtain explicit investigator approval of its SHA256 before running. Status strings, commit metadata and declarations alone cannot establish authority. SYNTHETIC is reserved for generated fixtures.

```powershell
& tools/S2Panel/bin/Release/net8.0/S2Panel.exe $manifestPath $independentlyApprovedUppercaseSha256
```

The trusted child waits on stdin until Windows Job assignment before reading the manifest. One worker, 120 seconds per chart, 2 GiB committed job memory including descendants. Runtime bootstrap precedes assignment. Parent memory, process creation stalls, OS scheduling and external interference are outside the job guarantee. This is a resource bound for a trusted executable. The app requires an offline environment. It does not enforce network isolation or ACLs. Cumulative worker stdout and the single final report are each capped at 128 MiB. Diagnostics are drained separately. Failures and cancellation return nonzero without publishing. Ignore any abandoned .part file. Only a flushed, reread result moves to the new destination.

## Reading the output

Rows preserve original lanes, E, counts per alternative, G, intersection, strict U and cause. EarlierIdentical counts all strictly earlier occurrences of the same original tap lane set within this chart. It has no selection role. E must be a subset of G. Strict U requires exactly one alternative in E and membership in G. C would sample uniformly from G at that event, including U.

CE and CU divide nonempty E and strict U counts respectively by intact queries. CD divides possible contrasts (U with more than one legal lane) by U. ExpectedDifference averages 1 − 1/|G| across U. Undefined ratios are null. EventWeighted pools counts and eligible events. Equal chart means omit only undefined terms. Report counts by chart, keymode and cell. No draws or preference estimates.

R4 emits keymode summaries without size cells. Assignment counts include offered,
excluded and valid charts without U. Expected difference per assignment includes
zero probability of intervention for valid charts without U. It is undefined when
the group includes an exclusion. The per-event and U-conditional chart ratios keep
their original denominators.

A valid complete panel with any possible contrast establishes technical existence only in represented positive strata. With no U report insufficient coverage, with U but no contrast report no contrast. Incomplete panels are indeterminate. Integrity faults produce no report. No verdict authorizes generation.

## R5 complete Rice-based charts

`s2-request-rice.json` uses `s2-rice-clear-keymode-balanced.1` with policy
`mapper-derived.rice-intact-clear.1`. The apphost and worker supervisor are shared
with R3 and R4. The panel has four charts per keymode. Admission caps are 5,500 head
instants and 8,500 objects per chart. The file cap and worker resources stay the same.

Targets and earlier donors are original tap events when no LN is active and the
timestamp is free of LN heads and releases. Geometry uses the complete chart.
The prefix index counts exact chords with one additional lane. In this domain the
geometry must equal the complement of the occupied tap lanes and contain all
candidate lanes. Notes and their original ordinal IDs stay in the chart. Per-row
`OriginalIds` point to those ordinals. Each count can be reconstructed from
earlier in-domain rows with the target lanes plus the completion lane.
`LatestWitnessTimes` give one explicitly validated donor per alternative.

Pin `rice-protocol.md` next to the manifest and the `population` object for each
chart. It holds `RiceEvents`, `Domain`, `Interior`, `Endpoint`, `LnOnly` and
`LongNotes`. Head counts include LN heads. `LnOnly` counts unique LN head or
release instants without taps. The parent report adds domain and global CE/CU,
assignment, author and independence-stratum summaries. Unknown authors are
outside author aggregation. Use a shared pseudonym across a mapper's charts.
A partial exclusion registry with coverage `historical exact bytes only`
supports descriptive analysis in `exploratory` or `unresolved` strata.
An `independent` stratum needs confirmed authorship and a reviewed design registry.
Arrange offline execution and verify ownership of the directories.

`REVIEW_READY` is a review state of the prepared bytes. Obtain the investigator's
approval of the exact manifest SHA before supplying that SHA at the command line.
Unit tests exercise tap-only equivalence, joint witnesses, causal prefixes, original
identity, head/release and hybrid roundtrip. The Windows end-to-end fixture is
`pwsh -NoProfile -File tools/S2Panel/Test-SyntheticRicePanel.ps1 -Runtime 8.0.30`.

## Audit of a closed Rice report

`python analyze_closed_rice.py report.json execution-status.json private-analysis.json`
verifies the closed digest and reconstructs each strict-prefix witness count from
complete event states. It indexes donor timestamps independently of the live
prefix accumulator. It also checks the latest witness, legal lanes within this
clear-event domain, recurrence, strict U, abstentions and totals.

For nonempty evidence within the legal lanes, `TV = 1 - |E| / |G|` is the total
variation distance between an evidence-uniform and a geometry-uniform draw at
the fixed event. A differing realized draw can occur even at zero TV.
The report distinguishes saturation, empty evidence, singleton and competing
evidence, with and without a restriction. It includes chart, keymode and
confirmed-author summaries. Keep real input and output JSON private.

## P5 reconstructive holdouts

`p5_reconstruction.py` compares geometry-uniform, evidence-uniform, highest
multiplicity, most recent witness, prior-context-uniform and highest
multiplicity within prior context. A holdout removes one lane from an original
multi-tap chord. Witnesses are strictly earlier clear events in the same chart
with precisely the remaining lanes plus one. Prior context matches the entire
lane state at the immediately preceding canonical event. An LN endpoint or a
mixed event at that instant makes the context unavailable.

`p5_panel.py` applies these methods to every offered lane holdout in the clear
domain of complete Mania charts. It excludes active LN interiors and all LN
endpoints using the original chart. Geometry at a clear target is the
complement of the visible residual lanes. The worker requires an R7 prospective
manifest and the S2Guard startup handshake. It verifies pinned inputs and the
structural cohort counts before scoring. It writes aggregate metrics to stdout
for private capture by the guard. The historical S2 protocol remains separate.

Each keymode and chart has coverage, abstention, uniform tie expectations
conditional on answering and over all offered targets, and common-coverage
comparisons with and without evidence competition. The evaluation unit is a
held-out lane, so chords contribute more than one trial. Keep independent
evaluation charts separate from charts used to select a method. Run
`python -B -m unittest discover -s tools/S2Panel -p test_p5_reconciliation.py`.
