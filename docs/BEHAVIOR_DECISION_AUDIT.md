# Behavior Decision Audit

Estado: inventario vivo; conserva la historia de Phase A y sus refinamientos posteriores.
Última actualización: 2026-10-04.
Alcance: Core, parser/writer, CLI, Web y política experimental vigente.

Esta auditoría no elimina ni modifica decisiones. Identifica números y elecciones no numéricas que pueden afectar el resultado para que futuras sustituciones sean versionadas y atribuibles.

## Principio permanente de evidencia

**WITNESS IDENTITY ≠ RELATION COUNT.** `ObservationId` identifica una muestra original independiente. Deduplicar ese ID no autoriza a borrar claims o relaciones distintas: O17 puede conservar `Duration`, `ExactRelease`, `ExactHead(H)` y `HeadToRelease(H,R)` y seguir siendo un solo witness. Tampoco se permite transformar esas relaciones directamente en weight, bonus, confidence o `MapperSupport`; primero deben representarse y validarse.

## Taxonomía de contratos

- `HARD_VALIDITY_INVARIANT`: condiciones no compensables por evidencia o estilo: lane válida, duración positiva, no overlap, tiempos/serialización `.osu` válidos y source no sobrescrito.
- `CURRENT_POLICY_CONTRACT`: semántica revisable que define `legacy-experimental.1`: evidencia original-only, no recursividad, articulación en segunda pasada, pass 1 idéntico OFF/ON y demás compromisos conductuales vigentes. Solo cambia con una nueva `BehaviorPolicyVersion`.
- `FUTURE_POLICY_CONTRACT`: semántica explícita de una policy futura, todavía no activa.

Una policy contract no es una verdad física ni de formato. Un `HARD_VALIDITY_INVARIANT` nunca puede ser compensado por un certificado, score o preferencia estilística.

| Decision | Location | Current behavior | Affects style? | Category | Source | Future derivation candidate? | Phase | Notes |
|---|---|---|---:|---|---|---:|---|---|
| Add chance | `AddNotesOptions.Chance` | Bernoulli por oportunidad con factores | Sí, intensidad | USER_INTENT | Usuario | No; semántica puede investigarse | J | Presupuesto es hipótesis futura |
| Seed | CLI/Web, `SeededRandom` | Reproduce stream pseudoaleatorio | Sí, variante | USER_INTENT | Usuario | No | A | Debe quedar registrada |
| Selected range | `StartMs`/`EndMs` | Filtra heads de oportunidades, no contexto | Sí, alcance | USER_INTENT | Usuario | No | A | Rango inclusivo |
| Source file immutable | writer/flujo CLI | Escribe ruta nueva | No, seguridad | HARD_VALIDITY_INVARIANT | Contrato | No | A | Nunca sobrescribir input |
| OriginalObjects evidence boundary | Core | Solo originales enseñan contexto | Sí | CURRENT_POLICY_CONTRACT | `legacy-experimental.1` | Solo con policy explícita | A | Phase A lo prueba |
| No recursive opportunities | `BuildOpportunities` | Sintéticos no crean oportunidades | Sí | CURRENT_POLICY_CONTRACT | `legacy-experimental.1` | Solo con nueva policy explícita | Future | No cambiar silenciosamente |
| No overlap | `LaneGeometryIndex` | Intervalos/taps incompatibles se rechazan | No, validez | HARD_VALIDITY_INVARIANT | Geometría | No | A | Score nunca compensa |
| Positive LN duration | parser/engine | end debe seguir al head | No, validez | HARD_VALIDITY_INVARIANT | Formato | No | A | Revalidar tras ms |
| Mania only | parser | exige `Mode:3` | No | HARD_VALIDITY_INVARIANT | Formato | No | A | Fuera de alcance otros modos |
| Supported key count | parser/engine | 1K–18K | No, contrato | CURRENT_POLICY_CONTRACT | Implementación validada | Solo con policy explícita | A | Código y tests coinciden |
| Timing point validity | parser/timeline | usa uninherited positive beat length | No | HARD_VALIDITY_INVARIANT | Formato | No | A | BPM changes integrados |
| Determinism | engine/RNG | misma entrada/opciones/seed | Sí | CURRENT_POLICY_CONTRACT | `legacy-experimental.1` | No dentro de versión | A | Timers exceptuados |
| Final writer millisecond representation | `BeatTimeline`/writer | round away from zero | Potencialmente | HARD_VALIDITY_INVARIANT | Formato `.osu` | No sin cambio de formato | A | Validar colapso final |
| Parent remains original evidence after articulation | chart/analysis | replacement solo cambia output | Sí | CURRENT_POLICY_CONTRACT | `legacy-experimental.1` | Solo con policy explícita | A | Profile ignora replacements |
| Articulation pass separation | `Apply` | segunda pasada | Sí | CURRENT_POLICY_CONTRACT | `legacy-experimental.1` | Revisable solo con policy nueva | J | Preserva pass 1 ON/OFF |
| One base opportunity per original head | `BuildOpportunities` | cada objeto original aporta una | Sí | CURRENT_POLICY_CONTRACT | `legacy-experimental.1` | Sí, solo con policy nueva | D0/J | Contrato vigente pero revisable |
| Opportunity chronological order | `BuildOpportunities` | time, kind, order | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | D/J | Afecta conflictos y RNG |
| Base before interior tie-break | sort de opportunities | enum `BaseHead` antes de interior | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | G/J | Debe versionarse |
| Uniform legal-lane selection | `PlaceTap`/`PlaceLongNote` | `rng.Next(lanes.Count)` | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | D | No asume roles del mapper |
| Candidate weighted random | `TakeWeighted` | ruleta de weights | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | C/I/J | Score futuro no definido |
| Density grace columns | options/density | 2 columnas en escala legacy/7K | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | D | Referencia relativa aún usa 7K |
| Density decay | options/density | `0.65^steps` | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | D | Reemplazar por completion evidence |
| Vertical density input | density mode | heads simultáneos o occupied legacy | Sí | MAPPER_DERIVED_CANDIDATE | Hipótesis experimental | Sí | D | Holds siguen como contexto |
| Relative vertical normalization | density | pasos equivalentes a 1/7 | Sí | MAPPER_DERIVED_CANDIDATE | Generalización manual | Sí | D | Portable, pero no mapper-derived |
| Micro density window | `HeadDensityAnalyzer` | 1 beat | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | E | Shadow segmentation primero |
| Context density radius | analyzer | ±4 beats | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | E | No reemplazar por otro fijo |
| Robust lower median context | analyzer | mediana inferior lateral | Sí | MAPPER_DERIVED_CANDIDATE | Diseño manual | Sí | E | Decisión no expuesta |
| Context baseline floor | analyzer | 1 o `KeyCount/7` | Sí | MAPPER_DERIVED_CANDIDATE | Generalización manual | Sí | E | Evita división pequeña |
| Minimum micro density | analyzer | 2 o `2K/7` | Sí | MAPPER_DERIVED_CANDIDATE | Generalización manual | Sí | E | Gate estilístico |
| Burst ratio | options/analyzer | 1.5 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | E | Rareza no implica penalización |
| Burst span sampling | analyzer | pasos enteros hasta 4 | Sí | MAPPER_DERIVED_CANDIDATE | Diseño manual | Sí | E | Reemplazar solo tras shadow |
| Burst factors | options/analyzer | 0.45/0.60/0.80/1 | Sí | MAPPER_DERIVED_CANDIDATE | Defaults manuales | Sí | E/I | No unificar prematuramente |
| Local LN context radius | `LnWindowBeats` | ±4 beats | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | E/F | Distancia no equivale a estructura |
| Source affinity | candidate builder | multiplica por 1.25 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | C | Frecuencia/testigos futuros |
| Distance decay bands | `DistanceWeight` | ceil por beat, caída 0.2 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | E/I | Contexto predictivo futuro |
| Minimum distance weight | `DistanceWeight` | piso 0.2 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | E/I | Autoriza influencia distante |
| Duration and release vote addition | candidate builder | suma ambas rutas | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | C1 HOLD | C1.1 mostró que deduplicar ayuda levemente sin twin pero degrada twins same-head en ocho familias; legacy sigue activo, no validado como fórmula general |
| Exact source-form test | `Nearly`/end equality | afinidad por duración/release source | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | C | Tolerancia participa |
| Minimum local LN duration envelope | candidate builder | descarta menor que mínimo observado | Sí | MAPPER_DERIVED_CANDIDATE | Generalización manual | Sí | C/F | Mínimo no prueba relación |
| Map-relative vocabulary authority | candidate builder | conserva endpoints/duraciones originales | Sí | MAPPER_DERIVED_CANDIDATE | Hipótesis experimental | Refinar con relations | C | Estructuralmente validado |
| Standard snap divisor table | `BeatTimeline` | 1,2,3,4,6,8,12,16 en legacy | Sí | MAPPER_DERIVED_CANDIDATE | Tabla manual A/B | Sí | Future | No es default moderno |
| Lane gap pooling | `LocalLaneGapAnalyzer` | agrega todas las lanes/tipos | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | F | Pierde roles/transición |
| Lane gap search window | gap analyzer | ±4 beats | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | F | Scope futuro |
| Lane gap cutoff | gap analyzer | solo gaps `<=1 beat` | Sí | MAPPER_DERIVED_CANDIDATE | Default interno | Sí | F | Silencio vs spacing no resuelto |
| Lane gap rounding | gap analyzer | seis decimales | Sí, potencial | OPEN_DESIGN_DECISION | Precisión/equivalencia mezcladas | Sí | F | No reclasificar sin tests |
| Lane gap support gate | gap analyzer | count >=2 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | F | Singleton requiere descripción rica |
| Smallest supported lane gap | gap analyzer | elige mínimo | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | F | No autoriza gaps mayores |
| Fixed lane gap fallback | options/gap | 0.125 beat | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | F | Backoff→SKIP futuro |
| Same gap before and after LN | geometry call | una separación simétrica | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | F | Tipar ambos lados |
| Interior minimum parent length | interior builder | 3 beats | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | G | Capacidad estructural futura |
| Interior minimum LN context | interior builder | 3 LNs | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | G | No equivale a diversidad |
| Interior minimum anchors | interior builder | 2 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | G | Relations futuras |
| Interior relative/absolute priority | interior builder | 1.5× / 8 beats | Sí | MAPPER_DERIVED_CANDIDATE | Defaults manuales | Sí | G | Actualmente prioridad descriptiva moderna |
| Max interior opportunities | interior builder | 2 por parent | Sí | MAPPER_DERIVED_CANDIDATE | Cap conservador | Sí | G/J | Reemplazar por transformaciones distintas |
| Anchor sources | interior builder | heads y releases estrictamente internos | Sí | MAPPER_DERIVED_CANDIDATE | Diseño experimental | Refinar tipos | G | Release-only no es articulation head |
| Anchor ranking | interior builder | score, separación, centro, tiempo | Sí | MAPPER_DERIVED_CANDIDATE | Desempates manuales | Sí | G/I | Decisión no numérica |
| Parent-head context fallback | interior resolver | si anchor local insuficiente, usa head parent | Sí | MAPPER_DERIVED_CANDIDATE | Backoff legacy | Sí | F/G | Debe distinguir mismatch |
| Interior release containment | candidate path | start está dentro; end no queda universalmente limitado a parent | Sí | OPEN_DESIGN_DECISION | Contrato incompleto | Sí | G | Distinguir contained/crossing |
| Articulation saturation threshold | `NonHeldColumns <= 1` default | gate agregado | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | G | Causa por original holds futura |
| Articulation requires original head | resolver | release-only anchor se rechaza | Sí | CURRENT_POLICY_CONTRACT | Semántica de repress actual | Revisable solo con relación distinta | G2 | Coherente con input físico |
| Retrigger transition definition | analyzer | LN release→next object same-lane | Sí | MAPPER_DERIVED_CANDIDATE | Diseño experimental | Sí | C/F | Tipar next tap/LN |
| Retrigger gap cutoff | analyzer | positivo y <=1 beat | Sí | MAPPER_DERIVED_CANDIDATE | Default interno | Sí | F | No hay fallback numérico actual |
| Retrigger local window | analyzer | ±4 beats | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | F | Scope futuro |
| Retrigger support gate | analyzer | count >=2 | Sí | MAPPER_DERIVED_CANDIDATE | Default manual | Sí | C/F | Singleton no equivale a certeza |
| Retrigger lane backoff | analyzer | same-lane, luego cross-lane local | Sí | MAPPER_DERIVED_CANDIDATE | Diseño experimental | Sí | F | Roles de lane aún desconocidos |
| Retrigger alternative weight | articulation resolver | total evidence + exact releases + same-lane bonus | Sí | MAPPER_DERIVED_CANDIDATE | Diseño manual | Sí | C/I | Total agregado se aplica a cada gap |
| One articulation per parent | model/resolver | dos segmentos exactos | Sí | MAPPER_DERIVED_CANDIDATE | Cap conservador | Sí | H | Requiere ParentArticulationPlan |
| Articulation weighted tie-break | resolver | ruleta de candidates | Sí | MAPPER_DERIVED_CANDIDATE | Diseño legacy | Sí | H/I/J | Plan completo futuro |
| Articulation RNG derivation | `DeriveArticulationRandom` | sub-seed salt y fallback hash | Sí, reproducibilidad | CURRENT_POLICY_CONTRACT | Contrato pass 1 | Versionar si cambia | A/J | Phase A no lo toca |
| RNG salt/hash constants | RNG | FNV-like multiplier/salts | No si stream contract fijo; sí entre versiones | IMPLEMENTATION_ONLY | Reproducibilidad | No dentro de policy version | A | Cambiar rompe snapshots |
| Binary search implementation | analysis/geometry | lower-bound ordenado | No | IMPLEMENTATION_ONLY | Rendimiento | No | A | Resultado exacto equivalente |
| Stopwatch use | engine | timers no decisionales | No | IMPLEMENTATION_ONLY | Diagnóstico | No | A | Excluidos de equality |
| Collection initial capacities | geometry/candidates | preallocation | No | IMPLEMENTATION_ONLY | Rendimiento | No | A | No cambia orden |
| CSV 0 for zero-denominator ratios | stats | retorna 0 | No en generación; sí en interpretación | OPEN_DESIGN_DECISION | Presentación legacy | Sí | A | Evidencia futura debe mostrar N/A |
| Candidate semantic identity | generación legacy | sigue sin existir identidad semántica futura | Sí | OPEN_DESIGN_DECISION | Diseño faltante | Sí | D0/J | Phase B no la resuelve |
| Diagnostic candidate identity | `DiagnosticCandidateKey` | key policy-local por oportunidad, kind, orden y tiempos | No en generación | IMPLEMENTATION_ONLY | Phase B shadow | No; es provisional | B | No cambia equality/sort/merge legacy |
| Diagnostic detail filter | CLI/Web export | `summary`, `relevant` o `all`; sin sampling | No | IMPLEMENTATION_ONLY | Operación/export | No | B | Relevant = placed + interior + no-shape; summary siempre global |
| Diagnostic version | `DecisionDiagnosticVersions` | `phase-c1-2-shadow.1` separada de profile/policy | No | IMPLEMENTATION_ONLY | Reproducibilidad | No | C1.2 | Phase B cerró en `phase-b.1`; C1 añadió weights/provenance y C1.2 observed values/relations |
| C1 shadow witness aggregation | candidate diagnostics/research | calcula una contribución por OriginalObservationId sin gobernar selection | No mientras permanezca shadow | IMPLEMENTATION_ONLY | Investigación C1 | No activa | C1 HOLD | C1.1 Outcome B: independent authority y agreement son dimensiones separadas; unique aggregation no se activa |
| Exact-head relation representation | research shadow | representa H→R con witness IDs y claims, sin score | No mientras permanezca shadow | IMPLEMENTATION_ONLY | C1.2 | No activa | C1.2 COMPLETE/A | Explica 3.771/3.771 twins y 3.103/3.103 worsened C1.1; no asigna autoridad |
| Exact chord-completion relation representation | D0 research shadow | reduced exact head state → completion lane/type con whole-group holdout | No mientras permanezca shadow | IMPLEMENTATION_ONLY | D0 | No activa | D0 COMPLETE/A | 37.080/40.360 targets soportados; 36.387 permanecen entre completions competidoras; held-before separado |
| Exact completion context views | D0.1 research shadow | ocho vistas exactas y paralelas combinan reduced state con held/vecinos/transiciones inmediatas | No mientras permanezca shadow | IMPLEMENTATION_ONLY | D0.1 | No activa | D0.1 COMPLETE/A | Resuelve miles de competencias con frontera explícita cobertura/resolución; sin ladder, score, authority ni generation |
| Exact context agreement and joint witness | D0.2 research shadow | conserva view/completion/donor identity, coverage, conflict y dos conjunction checks exactos | No mientras permanezca shadow | IMPLEMENTATION_ONLY | D0.2 | No activa | D0.2 COMPLETE/A | 22 coverage signatures, 3.666 conflicts; marginal support queda separado de observed joint context con provenance |
| Comparable-context evidence state | F1 research shadow | clasifica cada candidate como support, mismatch, no-context o ambiguous conservando hechos por vista y provenance | No mientras permanezca shadow | IMPLEMENTATION_ONLY | F1 | No activa | F1 COMPLETE/A | 249.202 resoluciones; cuatro estados explícitos, dependency no-vote y marginal separado de joint; no selecciona candidate |
| Exact typed-gap/backoff representation | F2 research shadow | tipa cuatro transitions, conserva gap `decimal` exacto y sólo consulta chart-global tras `NoComparableContext` local | No mientras permanezca shadow | IMPLEMENTATION_ONLY | F2 | No activa | F2 COMPLETE/B | 2/50.762 supports locales, 0 globales; mismatch/ambiguity abstienen; no gobierna geometry, RNG ni generation |
| Exact timing traversal and endpoint holdout | F2.1 research shadow | conserva FileExact y secuencia exacta de redlines; excluye releases compartidos como un endpoint event | No mientras permanezca shadow | IMPLEMENTATION_ONLY | F2.1 | No activa | F2.1 COMPLETE/C | La traversal es provenance, no equivalencia musical: false-split en discretización y redline redundante; no quantizer ni generation |
| Forward quantization compatibility set | F2.2 research shadow | serializa domains latentes explícitos y conserva empty/singleton/multiple bajo assumptions visibles | No mientras permanezca shadow | IMPLEMENTATION_ONLY | F2.2 | No activa | F2.2 COMPLETE/B | Formalizable sólo condicionalmente; domain mapper-derived y labels humanos ausentes; sin winner ni generation |
| Quantization domain/truth catalog | F2.3 research shadow | canoniza domain content y representa truth source→destination con source/circularity/independence explícitos | No mientras permanezca shadow | IMPLEMENTATION_ONLY | F2.3 | No activa | F2.3 COMPLETE/B | CONTINUE CONDITIONALLY sólo tras package pre-export independiente; no F2.4 ni quantizer |
| Adaptive recurrence/boundary representation | Phase E research shadow | recurrence exacta no contigua y stable-run boundaries inferidas con method/parameter identity | No mientras permanezca shadow | IMPLEMENTATION_ONLY | E | No activa | E COMPLETE/B | Recurrence y segmentation quedan B; sin Section, selector, fuzzy fallback ni generation |
| Exact recurrence failure diagnostics | E.1 research shadow | estratifica exact absence, donor multiplicity, observables y refinements contrafactuales sin cambiar identity | No mientras permanezca shadow | IMPLEMENTATION_ONLY | E.1 | No activa | E.1 COMPLETE/B | Rama recurrence PARKED; spacing/held/type no reciben authority ni entran al resolver |
| Resulting-state composition feasibility | D1.0 research shadow | audita CompletionSets conjuntos frente a members marginales sin seleccionar ni acumular candidatos | No; cierre Outcome A shadow-only | IMPLEMENTATION_ONLY | D1.0 | No activa | D1.0 COMPLETE/A | `behaviorChange=false`; un joint witness requiere la misma occurrence original; 2.913 targets marginal-only |
| Resulting-state behavioral experiment gate | D1.GATE research shadow | contrato congelado `k=1→2`, `ReducedOnly`, joint-admit, abstain-without-reroll, métricas, stopping y rollback legacy | No; cierre READY shadow-only | IMPLEMENTATION_ONLY | D1.GATE | No activa | D1.GATE COMPLETE/READY | No ejecuta A/B ni autoriza D1; hash D574631B… |
| ChordCompletion resulting-state policy | D1 behavioral A/B | gate experimental `k=1→2` para la segunda completion ya propuesta por legacy | Sí, sólo treatment explícito | FUTURE_POLICY_CONTRACT | D1 histórico | Sí, sólo versionado | D1 COMPLETE/C, PARKED | `behaviorChange=true`; hard abort por safety attribution, sin promoción; default legacy |
| Geometry safety attribution | D1.SAFETY research shadow | separa raw relation, hard violation y causa introducida con provenance obligatoria | No | IMPLEMENTATION_ONLY | D1.SAFETY | No activa | D1.SAFETY COMPLETE/C, PARKED | Un failure A/B debe ser causalmente atribuible o `Unattributable`; source/control no se cargan silenciosamente a treatment |
| Mutation-level causal provenance | SAFETY.PROV research shadow | DecisionEvent/MutationEvent con StateBefore/After, RNG y ancestry exacta | No | IMPLEMENTATION_ONLY | SAFETY.PROV | No activa | SAFETY.PROV COMPLETE/A | Behavioral causal safety claims requieren provenance capturada durante execution; final snapshots no atribuyen mutaciones y temporally after divergence != causally downstream |
| Complete interior relation representation | G1.0 research shadow | parent LN + exact interior anchor + same-occurrence LN witness + exact endpoint relation | No | IMPLEMENTATION_ONLY | G1.0 | No activa | G1.0 COMPLETE/A — RECERTIFIED | 16.881 complete relations in C11; independent accepted-set auditor reports zero real leakage and adversarial fixtures trigger every prohibition; no selector, vote or generation authority |
| Exact interior relation membership | G1.DESIGN research shadow | decide si una propuesta legacy exacta pertenece al result set original chart-local/full-chart de su query G1.0 | No | IMPLEMENTATION_ONLY | G1.DESIGN | No activa | G1.DESIGN COMPLETE/READY — RECERTIFIED | Shapes pre-geometry, no efectos; RNG-free estructural; construction provenance descriptiva; G1.GATE/G1 NOT_AUTHORIZED |
| Exact interior relation runtime admission | G1.GATE treatment research-only | tras shape/lane/geometry, commitea la misma propuesta si membership es Unique/AmongAlternatives y suprime en los demás estados | Sí, sólo treatment explícito | FUTURE_POLICY_CONTRACT | G1.GATE | Sí, sólo versionado | G1.GATE COMPLETE/NEEDS_REVIEW — NO PROMOTION | 117 ADMIT y 889 ABSTAIN; 0 RNG/reroll/replacement; 9 hard violations atribuibles activan stop |
| Canonical playable geometry authority | SAFETY.REMEDIATION.GATE treatment research-only | deriva beats de collision exclusivamente de integer milliseconds; latent queda para intent/evidence/G1 | Sí, sólo treatment explícito | FUTURE_POLICY_CONTRACT | SAFETY.REMEDIATION.GATE | Sí, sólo versionado | COMPLETE/FINAL RECERTIFICATION NEEDS_REVIEW — NO PROMOTION | Única matriz final de 224 pares; 215→0 condiciones hard; partición oficial 188 directos + 21 causalmente inalcanzables + 5 `D_CONFLICTING_OBJECT_ABSENT` preservados + 1 `C_UNRESOLVED`; 0 RNG, drift G1 o fallos de reparse; default legacy |
| Selection-set remapping forensic replay | SAFETY.SELECTION-SET-REMAPPING research-only | reproduce con el selector auténtico las primeras ocho divergencias al reducirse el legal-lane set | No | IMPLEMENTATION_ONLY | Investigación focalizada post-recertificación | No activa | COMPLETE/E_DEMONSTRATED_LOCAL_ONLY | 8/8 primeras divergencias; no prueba la cadena completa a OP-466, no reabre la matriz ni reclasifica A/B/C/D |
| OP-185→OP-466 single-intervention counterfactual | runner research aislado | sustituye una sola selección autenticada lane 2→3 en OP-185 conservando el transcript RNG | No | IMPLEMENTATION_ONLY | Investigación focalizada post-recertificación | No activa | COMPLETE/ABSENT_BOTH | Ningún brazo produjo ni comprometió el target OP-466; no demuestra irrelevancia ni causalidad exclusiva |
| OP-466 candidate-admission observation | runner research aislado | observa el roll auténtico y el punto de abstención antes de candidate/lane selection | No | IMPLEMENTATION_ONLY | Investigación focalizada post-recertificación | No activa | COMPLETE/MECHANISM_IDENTIFIED | A/B consumen `0.7305439518441185` con chance `0.5`; `ProbabilityAbstain` es el stop inmediato observado |
| OP-466 RNG transcript reconstruction | auditoría research | separa el drift previo, local y posterior sin convertir correlación temporal en causalidad | No | IMPLEMENTATION_ONLY | Investigación focalizada post-recertificación | No activa | COMPLETE/AUDIT_HANDOFF_ONLY | Desfase documentado `+8` antes, `+1` durante y `+9` después de OP-466 |
| OP-466 passive canonical lane query | observador y runner research v3 | reconstruye ambos estados padres completos y consulta geometría sin RNG, candidate construction ni commit | No | IMPLEMENTATION_ONLY | Investigación focalizada post-recertificación | No activa | COMPLETE/LANE_2_ILLEGAL_A_B | Lane 2 colisiona por endpoint inclusivo con LN sintética `34783→35009`; barrera hipotética, no causa del stop histórico ni commit contrafactual |
| Exact original-only spatial relation feasibility | LANE.0 runner research | conserva completions rice y relaciones parent/anchor/witness G1 completas con lane/delta exactos, alternativas y holdout independiente | No | IMPLEMENTATION_ONLY | LANE.0 | No activa | HISTORICAL COMPLETE/FEASIBILITY_DEMONSTRATED — GLOBAL CERTIFICATION SUSPENDED | 37.080 rice + 3.373 G1 supports históricos; 11 G1 operativos históricos; pendiente de recertificación por defecto future-held |
| Comparable local context | ventanas y conteos | equivalencia temporal aproximada | Sí | OPEN_DESIGN_DECISION | Diseño faltante | Sí | E/F | Requiere mismatch/no-context |
| Generalization policy | implícita por pooling/fallback | no está versionada como tal | Sí | OPEN_DESIGN_DECISION | Diseño faltante | Sí | F/I | Debe quedar en certificate |
| Evidence confidence | no existe | no se muestra porcentaje | Sí | OPEN_DESIGN_DECISION | Investigación | Sí | I | Phase A no inventa fórmula |
| Global ADD budget unit | no existe | Bernoulli actual | Sí | OPEN_DESIGN_DECISION | Hipótesis futura | Sí | J | Transformación/objeto/interacción |
| Shared pass budget | no existe | pass 1 y articulation separados | Sí | OPEN_DESIGN_DECISION | Incompatibilidad conocida | Sí | J | No resolver silenciosamente |
| Automatic section algorithm | no existe | contexto por ventana fija | Sí | OPEN_DESIGN_DECISION | Investigación | Sí | E | Recurrence/change-point shadow |
| Lane role equivalence | no existe | pooling/uniformidad implícitos | Sí | OPEN_DESIGN_DECISION | Investigación | Sí | D/F | No imponer manos externas |

## Resumen

El inventario contiene **112 decisiones**: 3 `USER_INTENT`, 6 `HARD_VALIDITY_INVARIANT`, 9 `CURRENT_POLICY_CONTRACT`, 3 `FUTURE_POLICY_CONTRACT`, 49 `MAPPER_DERIVED_CANDIDATE`, 31 `IMPLEMENTATION_ONLY` y 11 `OPEN_DESIGN_DECISION`. SAFETY.REMEDIATION.GATE conserva evidencia de 0 violaciones treatment, pero su causalidad individual final queda `NEEDS_REVIEW`; LANE.0 conserva factibilidad representacional histórica con certificación global suspendida y sin gobernar el selector normal. El default continúa legacy.

Se debe actualizar al introducir cada policy version. La reclasificación distingue validez inderrotable de semántica conductual revisable; no modifica generación. Para la futura policy mapper-derived por defecto, el criterio final es `Active manually sourced style decisions = 0`. Cualquier `OPEN_DESIGN_DECISION` estilística debe resolverse o quedar inactiva, y `IMPLEMENTATION_ONLY` requiere evidencia de neutralidad estilística.
## SAFETY.CAUSAL — causalidad de HardValidity downstream

Estado: **COMPLETE — OUTCOME A / NO REMEDIATION**. La fase observacional prueba que 9/9 condiciones treatment-only G1.GATE y 200/200 condiciones control legacy comparten el mismatch `EndBeat` decimal latente frente a beat reconstruido desde milisegundos. No hay cambio de operador, stale cache ni deriva de serialización. Esto explica el mecanismo pero no autoriza cambiar placement, HardValidity, candidate construction ni defaults. G1.GATE sigue `NEEDS_REVIEW / NO PROMOTION`; G1 utility, G2 y H siguen `NOT_AUTHORIZED`.

## SAFETY.REMEDIATION.DESIGN — autoridad canónica de geometría

Estado: **COMPLETE — READY_FOR_SEPARATE_REMEDIATION_GATE / NO IMPLEMENTATION**. La decisión de diseño separa `candidate-intent/latent evidence` de `playable geometry`: integer milliseconds son la coordenada durable y el beat reconstruido desde esos enteros es la única autoridad beat-space para collision. El diseño preferido es un modelo jugable canónico compartido por placement y HardValidity; los campos exactos de G1 no se canonicalizan.

El shadow sobre 307.167 proposals conservó output/RNG del generador y midió 215 accepts legacy que una autoridad canónica rechazaría: los 209 conocidos más 6 treatment adicionales, todos `TapOnHeldLongNote`. Es una medición directa, no una estimación de output o densidad final. No existe toggle productivo ni gate de remediación autorizado.

## SAFETY.REMEDIATION.GATE — decisión experimental certificada

Estado: **COMPLETE — FINAL RECERTIFICATION NEEDS_REVIEW / NO PROMOTION**. El overload research integra `safety-remediation-canonical-playable.1`: placement consulta beats reconstruidos desde integer milliseconds, mientras latent values conservan intención, provenance e identidad G1. Es un cambio conductual únicamente cuando el runner suministra la configuración congelada; normal CLI/Web sigue en `legacy-experimental.1`.

La única matriz final de 224 pares produjo 215 condiciones HardValidity en control y cero en treatment. La partición oficial es 188 rechazos directos, 21 propuestas causalmente inalcanzables, 5 casos `D_CONFLICTING_OBJECT_ABSENT` preservados por evidencia focal independiente y 1 `C_UNRESOLVED`. El reparto anterior `188 + 22 + 5` se conserva como resultado histórico del hardening, no como cierre vigente. El gate consumió 0 RNG y no cambió HardValidity, serializer, candidate construction ni G1 evidence. El resultado `NEEDS_REVIEW` no concede promoción, default ni autoridad a una sucesora.

## Investigaciones focalizadas posteriores — selection remapping y OP-466

Estado: **COMPLETE — RESEARCH ONLY / NO RECLASSIFICATION / NO PROMOTION**. SELECTION-SET-REMAPPING reprodujo el mecanismo local de 8/8 primeras divergencias, pero no aisló una cadena completa hasta OP-466. El contrafactual único OP-185→OP-466 obtuvo `ABSENT_BOTH`; la observación de admisión ubicó el stop inmediato en `ProbabilityAbstain`; la auditoría RNG separó correctamente `+8/+1/+9`; y la observación geométrica v3 demostró que lane 2 era ilegal en ambos padres exactos por una LN sintética cuyo endpoint coincide con 35009 ms.

Estos resultados son complementarios y no intercambiables. El roll explica por qué el candidato histórico no se construyó; la consulta geométrica describe una barrera que habría existido después de cruzar ese roll. Ninguna investigación repitió la matriz de 224 pares, cambió el clasificador causal congelado ni autorizó selector, policy, default o sucesora.

## LANE.0 — factibilidad de relaciones espaciales original-only

Estado histórico en `12ee879`: **COMPLETE — FEASIBILITY_DEMONSTRATED / SHADOW ONLY / NO SUCCESSOR AUTHORIZED**. Estado vigente: **SUSPENDED / PENDING_RECERTIFICATION**. El preregistro separa universos estructural, reconstruible y operativo. Rice conserva target lane/type como completion conjunta; G1 conserva temporal relation, witness lane, delta exacto y same-lane dentro de la misma occurrence parent/anchor/witness. Whole-group y whole-parent holdout evitan validación constructiva circular.

El corpus produjo 37.080/40.360 supports rice y 3.373/16.881 supports G1 espaciales; sólo 11 G1 soportados alcanzan el universo operativo vigente. Los 758 rice y 1.436 G1 marginal-only no se reclasifican como joint. Cero integrity failures, RNG o conducta. Mirror, translation, normalización, winner, frecuencia, score y selector permanecen decisiones abiertas/no implementadas.

## LANE.0.REMEDIATION — future-held instrumental

Estado: **COMPLETE — READY_FOR_CORRECTIVE_EVALUATION / STEP 2 NOT AUTHORIZED**. La revisión comprobó que el builder G1 de LANE.0 omitía `AnchorTime` y dejaba vacía la provenance future-held, por lo que su control manual no certificaba el flujo oficial. La reparación restaura la frontera histórica prior-only `donor.AnchorTime < target.AnchorTime` y un control independiente por identities originales completas.

No se cambió ninguna decisión conductual. Las cifras LANE.0 permanecen históricas, pero su certificación global queda pendiente de recertificación. El contrato correctivo congela outcomes con `INVALID` para fallos de integridad, controles, preregistro, determinismo, RNG o no interferencia. C11 y los 11 casos operativos G1 sólo podrán consultarse después de publicación y autorización expresa.

## LANE.0.HARDENING — guards pre-recertificación

Estado: **COMPLETE — READY_FOR_PUBLICATION_REVIEW / STEP 2 NOT AUTHORIZED**. El auditor conserva motivos temporal e identitario como diagnósticos ortogonales, exige integridad de `AnchorTime` y mantiene la partición única de donors. Un índice chart-local de relaciones completas produce exactamente los mismos future-held IDs que la referencia naive sin repetir materialización por occurrence.

La ruta correctiva v2 verifica hash canónico, identidad de implementación, harness, dependencias, binding de publicación, HEAD, autorización y manifest antes de cualquier acceso al corpus. Falta de insumo indispensable queda `BLOCKED`; drift de identidad queda `INVALID`. Las plantillas de comparación permanecen vacías y C11 no fue consultado. La certificación global sigue **SUSPENDED / PENDING_RECERTIFICATION**; el Paso 2 correctivo C11 está **NO AUTORIZADO**.

El successor `f303726` fue publicado con un corrective evaluator research-only, in-memory, RNG-free y no mutante. La auditoría post-publicación cerró F01-F04: inputs científicos obligatorios, contradicciones históricas `INVALID`, snapshot RICE externo y rechazo de destinos no vacíos. No existe call site desde CLI, Web o producción, ni corpus adapter, binding o autorización C11. Esta publicación no modificó ninguna decisión conductual: `legacy-experimental.1` permanece intacta y LANE.0 continúa pendiente de recertificación científica.

## LANE.0.CORRECTIVE_POST_ATTEMPT_FORENSICS — cierre histórico

Estado: **COMPLETE — POST_ATTEMPT_FORENSIC_DOCUMENTED / NO_SUCCESSOR_AUTHORIZED**. Después del cierre histórico anterior se publicó la ruta de ejecución y se consumió su única autoridad oficial. El evaluador terminó `INVALID / NOT PUBLISHABLE`; `SCI-01` documenta una referencia histórica Spring incorrecta como causa suficiente no exclusiva. No existe retry, promoción ni cambio de defaults. F03×F07 sigue cerrado y cualquier successor permanece no diseñado, no preregistrado y no autorizado.

## LANE.0.CORRECTIVE_SUCCESSOR.PREREGISTRATION — cierre publicado

Estado: **COMPLETE — READY_FOR_HUMAN_REVIEW / NO_C11_AUTHORIZATION**. Phase 1 crea únicamente un preregistro y validator estático successor-specific. La referencia B histórica permanece intacta; la nueva configuración usa A y conserva `9+2`, pregunta, thresholds, RICE, G1 y future-held. No hay binding, receipt, corpus adapter, ejecución, RNG, cambio conductual ni promoción.

## LANE.0.CORRECTIVE_SUCCESSOR.PHASE1_AUDIT — cierre publicado

Estado: **COMPLETE — AUDIT_CLEAN_WITH_NON_BLOCKING_OBSERVATIONS / NO_C11_AUTHORIZATION**. Phase 1 fue publicada en `6a7c44d` y auditada sin defecto científico. Phase 2 no ha comenzado: debe acoplar el validator a `VerifiedFrozenC11Manifest` antes de cualquier autoridad y permanece `NOT_AUTHORIZED`. No existe binding, receipt, C11, RNG, conducta ni cambio de defaults.

## LANE.0.CORRECTIVE_SUCCESSOR.EXECUTION_PREPARATION — cierre histórico

Estado: **COMPLETE — READY_FOR_INDEPENDENT_EXECUTION_AUDIT / NO_C11_AUTHORIZATION**. La preparación successor cierra `VERIFIED_MANIFEST_OBJECT_COUPLING`, separa su ruta del evaluator consumido, congela A+segundo chart/`9+2`, exige dos paquetes byte-idénticos y prueba one-shot/concurrencia sólo en temp. No se creó binding ni receipt canónico, no se accedió C11, no hubo resultado científico ni cambio de comportamiento/RNG/default. Publicación y auditoría siguen sin constituir autorización.

## LANE.0.CORRECTIVE_SUCCESSOR.PHASE2_AUDIT — cierre histórico

Estado: **COMPLETE — AUDIT_CLEAN_WITH_NON_BLOCKING_OBSERVATIONS / NO_C11_AUTHORIZATION**. La auditoría independiente confirmó R2-01…R2-08 e identidades congeladas sin alterar el outcome histórico de Phase 2. El package verifier actual es suficiente para determinismo in-process; un verificador semántico profundo es `REQUIRED_BEFORE_BINDING`. La integración, el adapter oficial, el internal research runner y el isolated execution launcher permanecen `NOT_STARTED / NOT_AUTHORIZED`. Auditoría, binding, autorización humana y ejecución son eventos distintos; no existe binding, receipt, C11 ni resultado científico real.

## LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREREGISTRATION — cierre histórico

Estado: **COMPLETE — READY_FOR_HUMAN_REVIEW / NO_C11_AUTHORIZATION**. El diseño futuro de adapter, runner interno, launcher aislado y verificador semántico profundo está preregistrado con identidades aún `NOT_YET_IMPLEMENTED`, orden de autoridad exacto y stop conditions explícitas. Esto no implementa integración, no cambia engine, clasificador, RNG, defaults ni HardValidity, y no emite binding o receipt. La ejecución C11 continúa `NOT_STARTED / NOT_AUTHORIZED`.

## LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREREGISTRATION_AUDIT — cierre histórico

Estado: **COMPLETE — AUDIT_CLEAN_WITH_NON_BLOCKING_OBSERVATIONS / NO_C11_AUTHORIZATION**. La auditoría independiente de `9986e156` confirmó sin blocker la identidad canónica, freeze Phase 2, duplicado exacto, coupling del manifest, linaje contractual y orden de autoridad. El rechazo histórico es comportamiento esperado de un test que pasa y el aislamiento se limita al alcance canónico/léxico declarado. Auditoría, binding, autorización, receipt y ejecución permanecen distintos; integración continúa `NOT_STARTED / NOT_AUTHORIZED`.

## LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_IMPLEMENTATION — cierre histórico

Estado: **COMPLETE — READY_FOR_INDEPENDENT_INTEGRATION_AUDIT / NO_C11_AUTHORIZATION**. Las cuatro superficies internas preregistradas están implementadas con identidades finitas, orden de autoridad 1–21, opacidad pre-receipt y verificación semántica independiente. No cambia engine, HardValidity, selección, RNG, defaults ni producto. No existe binding, receipt real, acceso C11 ni ejecución; el siguiente paso requiere revisión y publicación humana.

## LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_AUDIT_REMEDIATION — cierre histórico

Estado: **COMPLETE — READY_FOR_INDEPENDENT_REMEDIATION_AUDIT**. R1–R4 corrigen únicamente autoridad/provenance, membresía exacta del corpus, verificación semántica y origen real del worker aislado. La inspección excepcional C11 se limitó al inventario read-only de 12 paths congelados; no hubo evaluación científica, RNG, binding, receipt real ni one-shot. Engine, clasificador causal, HardValidity, defaults y producto permanecen invariantes.

## LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION_PREBINDING_HARDENING — cierre histórico

Estado: **COMPLETE — READY_FOR_INDEPENDENT_PREBINDING_AUDIT**. X1–X4 fijan una única AuthorizationRoot, binding/receipt no redirigibles, staging y final artifacts bajo ExecutionRoot, finalización dentro del worker aislado y provenance pre/post receipt. El acceso C11 histórico fue sólo `READ_ONLY_EXPLICIT_PATH_INVENTORY_ONLY`; esta fase no accedió C11 y nunca ejecutó evaluación científica successor. Binding, receipt real y ejecución real siguen ausentes. No cambia engine, clasificador, HardValidity, RNG, defaults o producto.

## LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE — cierre documental

Estado: **COMPLETE — NON_PUBLISHABLE / DURABLE ONE-SHOT CONSUMED / NO RETRY**. La ejecución oficial verificó durablemente su receipt y alcanzó interpretación post-receipt de CorpusRoot, pero la admisión C11 exact-path falló porque la autoridad congelada conserva el layout encapsulado anterior y el corpus físico usa un layout aplanado. No comenzó ninguna pasada científica. Este cierre no cambia conducta ni autoriza remediación, successor o promoción.
