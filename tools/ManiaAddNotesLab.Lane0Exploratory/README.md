# LANE.0 exploratory tool

EXPLORATORY / NON-OFFICIAL. No official recertification, binding, receipt, authority-state,
one-shot or promotion is produced. Preparation and synthetic validation do not authorize real C11 science.

This separate executable links existing research source files unchanged, following the research
test projects' approach. It calls `Lane0CorrectiveSuccessorEvaluationRunner.EvaluateScience`
directly once. The existing Phase 2 file is linked for its interface/result/context types; its
execution/receipt methods are not called. No historical/official CLI is used. This project is
deliberately not added to the solution or the living-state machine.

The twelve literal paths in `ExploratoryInputs.Inventory` come from the human-authorized physical
inventory. Expected SHA/family/keymode/object counts come from the trusted frozen manifest and
`LoadFrozenPathAuthority`, not filename inference. Every file is independently read, hashed,
parsed and checked before the eleven unique SHA-sorted inputs can reach science. Missing,
changed, unavailable or reparsed paths fail; no scanning, fallback or synchronization is used.
Unlisted files are neither enumerated nor claimed absent. D1 is the root DESTINY file; D2 is the
nested DESTINY file. Both retain candidates LOCATION_07/08 and explicitly unestablished historical
PRIMARY/SECONDARY provenance. No historical role is inferred from directory spelling.

`--self-test` uses temporary synthetic files and real SHA/parse operations, including a tiny
invocation of the unchanged evaluator. Synthetic science is expected to return INVALID because
the tiny charts cannot reproduce the frozen historical snapshot. Synthetic plans cannot be
supplied through the real-run CLI. No VSTest is involved.

From the repository root, offline build (no external package sources needed):

```powershell
$tool = Join-Path (Get-Location).Path 'tools\ManiaAddNotesLab.Lane0Exploratory'
& 'C:\Program Files\dotnet\dotnet.exe' build "$tool\ManiaAddNotesLab.Lane0Exploratory.csproj" -c Release -m:1 --source $tool -p:NuGetAudit=false
& 'C:\Program Files\dotnet\dotnet.exe' "$tool\bin\Release\net8.0\ManiaAddNotesLab.Lane0Exploratory.dll" --self-test --repository-root (Get-Location).Path
```

Proposed command **only after separate human authorization for real exploratory C11 science**:

```powershell
$repo = (Get-Location).Path
$env:DOTNET_GCHeapHardLimit = '0x400000000'
$env:DOTNET_GCConserveMemory = '9'
& 'C:\Program Files\dotnet\dotnet.exe' "$repo\tools\ManiaAddNotesLab.Lane0Exploratory\bin\Release\net8.0\ManiaAddNotesLab.Lane0Exploratory.dll" --run-exploratory --repository-root $repo --corpus-root '<ABSOLUTE_C11_CORPUS_ROOT>' --output "$repo\.artifacts\lane0-exploratory-review-01"
```

The output directory must not exist and must be lexically disjoint/nonnested with the corpus.
Input failures occur before science and before output creation. Scientific INVALID is retained
honestly as an exploratory result, not repaired or reclassified. Outputs: `EXPLORATORY_README.txt`,
`exploratory_result.json`, three `exploratory_*.csv` files serialized by the existing scientific
serializer, and `exploratory_checksums.sha256`. The result preserves the raw scientific outcome,
integrity failures, RNG/input-invariance findings, exact per-file evidence and an explicit
`officialRecertification=false`. The checksums provide integrity, not an independent semantic
audit. This is one pass, not a two-pass determinism or official provenance certification.

Exit codes: 0 = exploratory result without INVALID/non-interference failure; 1 = input/tool failure;
2 = scientific INVALID or RNG/input/behavior failure (results retained). Reparse checks are lexical
and metadata-based; no protection against hostile OS/admin or privileged race attacks is claimed.
The tool's managed GC heap is capped at 16 GiB; this is not a total Windows-process memory guarantee.
