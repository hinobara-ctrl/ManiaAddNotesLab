# R7 experimental additive engine

This tool evaluates additions in memory. It reuses the original chart model, beat timeline, serialized geometry and original-only evidence instruments. The production CLI, web entry point and legacy defaults do not call it.

Run the redistributable synthetic fixture with

```sh
dotnet run --project tools/R7AddNotes -c Release -- --fixture
dotnet test tests/R7AddNotes.Tests -c Release
```

The fixture exercises the same candidate pool and composer used by the research tool. Geometry candidates use original head times for taps and adjoining original clock boundaries for LN proposals. Evidence adapters can cite a whole, exact transfer at a chart-local anchor. A geometric LN without an interior parent and a tap proposal on an LN clock are explicit categories outside the corresponding supported queries. Clear Rice evidence is a prior exact chord completion. The pool binds claims to original chart identity, never scans committed additions for donors and does not decompose a larger witnessed chord into one-tap deltas.

- Density requests a percentage of the original object count, rounded down. It reports the compatible placements and the deficit.
- Aggressiveness experiments order by the nearest same-lane original object's gap. They measure placement gap ranks and occupancy separately. They do not assign human difficulty.
- Fidelity can require joint evidence, prefer it, or ignore evidence while ranking. A genuinely observed no-addition is preserved separately from missing evidence. All profiles use the same geometry predicates.
- Composition checks each proposed object against current geometry. Batches stage into a separate index and publish together after all candidates pass. An exact capacity oracle is available for small fixtures. Individual evidence does not establish a whole-transformation witness.

Output contains the normalized added placement set and a trajectory fingerprint that includes insertion provenance. The synthetic object previews are JSON research records. Each real run additionally needs its own approved scope, pinned inputs, resource limits and a supervised prospective manifest. The repository contains no authorized real input or manifest.
