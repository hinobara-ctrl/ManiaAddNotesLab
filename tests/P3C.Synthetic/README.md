# P3.C.0 synthetic instrument

Run `dotnet test tests/P3C.Synthetic -c Release --logger "console;verbosity=detailed"` from the repository root. This project deliberately has no corpus reader. The independent clock is the union of original LN heads and releases. The target is the set of simultaneous tap lanes, including an explicit empty answer. A tap-only instant inside a hold has no surviving anchor.

Compare explicit phase to previous occupancy plus new heads (release blind) and to inclusive occupancy. Hold the clock and target fixed. The chart fingerprint and full endpoints support auditing only. Do not use them as features. Keep separate denominators for anchored events, explicit absences, unanchored taps, donor multiplicity and tap × LN pairs. Permuting responses within inclusive occupancy strata exercises bookkeeping. Exchangeability on real charts remains untested.

Fixtures are constructed counterexamples and controls. They cannot establish a population effect, rhythmic intent or a rule for adding notes.
