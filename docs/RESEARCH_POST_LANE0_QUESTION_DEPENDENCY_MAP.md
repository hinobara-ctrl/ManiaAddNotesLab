# Post-LANE.0 — prioridades y dependencias de investigación

**PROPUESTA PARA REVISIÓN INDEPENDIENTE — SIN NUEVA FASE ACTIVA NI AUTORIZACIÓN CIENTÍFICA O CONDUCTUAL.**

## 1. Evidencia de partida y límites

Baseline documental: `main == origin/main == ee49140701f94fd35813ac7159aec2d78dde63dc`, runner exploratorio publicado. La creación inicial del mapa partió de un árbol tracked limpio; esta refinación conserva el mapa nuevo y los enlaces pendientes en ROADMAP/índice, con staging vacío. Se consultaron fuentes tracked y resultados locales ya existentes, sin leer C11, bindings, receipts o authority-state ni ejecutar evaluadores.

Provenance exploratoria: `.artifacts/lane0-exploratory-review-01`, seis artifacts; se recomprobaron los cinco archivos cubiertos por `exploratory_checksums.sha256`. SHA-256 de `exploratory_result.json`: `ACFBBD7A75788B96C28609A894CFD6E8376A789FC00EF35082DF9B7D401655FD`. La revisión anterior cruzó los CSV con JSON: 22 filas chart/familia, 16.881 transiciones y 11 casos operacionales, sin discrepancias. No se reejecutó ciencia para redactar este mapa.

| Medida / unidad | Histórico → corregido en el resultado exploratorio |
|---|---|
| Evidencia física registrada / contenidos únicos / objetos únicos | 12 / 11 / 50.836 |
| RICE: occurrences / soporte independiente | 40.360 / 37.080, sin cambios |
| G1: relaciones estructurales completas | 16.881, sin cambios |
| G1: contexto comparable / soporte conjunto independiente | 9.540 → 7.063 / 3.373 → 2.116 |
| G1: relaciones operacionales / soporte operacional | 288 → 288 / 11 → 7 |
| Pérdidas de soporte | 731 AmongAlternatives→Contradiction; 457 AmongAlternatives→NoContext; 69 Unique→NoContext; total 1.257 |
| Resolución conservando soporte | 54 AmongAlternatives→Unique; ninguna nueva ganancia de soporte |
| Supervivientes operacionales | 6 Kikuo + 1 Spring; todos 7K; un matching donor por objetivo |
| Clasificación / controles registrados | FEASIBILITY_DEMONSTRATED; cero integridad/RNG; inputs intactos, behavior sin cambios |

Es **una pasada EXPLORATORY_NON_OFFICIAL**, `officialRecertification=false`: no restituye certificación global, no prueba determinismo de dos pasadas, utilidad, selección ni placements. C11 es desarrollo y no un corpus externo de generalización. D1/D2 conservan provenance PRIMARY/SECONDARY no establecida. Los resultados observados no resuelven intención temporal latente ni calidad humana.

Fuentes rectoras: [Behavior Decision Audit](BEHAVIOR_DECISION_AUDIT.md), [roadmap técnico](MAPPER_DERIVED_IMPLEMENTATION_ROADMAP.md) y [visión futura](FUTURE_MAPPER_DERIVED_ALGORITHM_PLAN.md). La visión persigue evidencia derivada del mapa, no sustituir constantes por otras «mejores»; ninguna fórmula imaginada en ella constituye una conclusión experimental.

## 2. Linaje: resultados conservados, no fases reabiertas

Los estados siguientes son cierres históricos; que una preparación diga READY no le concede autoridad vigente. `PROJECT_STATE.json` conserva como fase canónica el cierre oficial successor `COMPLETE / NON_PUBLISHABLE`, sin siguiente fase autorizada.

| Fase / fuente histórica | Estado real y consecuencia para el mapa |
|---|---|
| [A](PHASE_A_EVIDENCE_INFRASTRUCTURE_REPORT.md), [B](PHASE_B_CERTIFICATES_AND_FAILURES_REPORT.md) | Ambas COMPLETE: perfil original-only y certificados/causas shadow; infraestructura común, sin selección aprendida. |
| [C1](PHASE_C1_LN_WITNESS_DEDUP_REPORT.md) | HOLD / HYPOTHESIS_REFRAMED: deduplicar witnesses no justificó un nuevo peso. |
| [C1.1](PHASE_C1_1_WITNESS_AGREEMENT_VALIDATION_REPORT.md), [C1.2](PHASE_C1_2_EXACT_HEAD_RELATION_MODELING_REPORT.md) | COMPLETE/B y COMPLETE/A respectivamente: agreement y relación H→R distintos de identidad del witness. C2 sigue DEFERRED. → P3/P4. |
| [D0](PHASE_D0_CHORD_COMPLETION_RECONSTRUCTION_REPORT.md), [D0.1](PHASE_D0_1_EXACT_COMPLETION_COMPETITION_CONTEXT_REPORT.md), [D0.2](PHASE_D0_2_EXACT_CONTEXT_COVERAGE_VIEW_AGREEMENT_REPORT.md) | Cada una COMPLETE/A: completions, vistas, cobertura/conflicto y joint witness representables; sin winner. → P1/P2/P3. |
| [E](PHASE_E_ADAPTIVE_CONTEXT_PROTOTYPES_REPORT.md), [E.1](PHASE_E_1_EXACT_RECURRENCE_FAILURE_STRATIFICATION_REPORT.md) | Ambas COMPLETE/B; recurrence PARKED. Segmentación sensible a parámetros; 99,513% del NoContext E.1 fue ausencia exacta de pares vecinos. No valida Section ni fuzzy fallback. → P2/P5. |
| [F1](PHASE_F1_COMPARABLE_CONTEXT_RESOLVER_REPORT.md) | COMPLETE/A: support, mismatch, no-context y ambiguity candidate-centric, sin autoridad de selección. → P2/P3. |
| [F2](PHASE_F2_TYPED_GAPS_EVIDENCE_BACKOFF_REPORT.md) | COMPLETE/B, SHADOW ONLY: 2/50.762 supports locales y cero global; backoff tipado auditable, sin A/B conductual. → P4. |
| [F2.1](PHASE_F2_1_EXACT_GAP_TIMING_IDENTITY_REPORT.md) | COMPLETE/C, SHADOW ONLY: equivalencia nominal general no identificable desde el archivo; su encabezado de diseño IN PROGRESS no reemplaza el cierre final. → P7. |
| [F2.2](PHASE_F2_2_QUANTIZATION_INFERENCE_FEASIBILITY_REPORT.md), [F2.3](PHASE_F2_3_QUANTIZATION_DOMAIN_GROUND_TRUTH_REPORT.md) | Ambas COMPLETE/B; domains/ground-truth methodology condicional. F2.ACQ BLOCKED por falta de package mapper-authored pre-export independiente. → P7 condicionado. |
| [D1.0](PHASE_D1_0_RESULTING_STATE_COMPOSITION_FEASIBILITY_REPORT.md), [D1.GATE](PHASE_D1_GATE_BEHAVIORAL_EXPERIMENT_GATE_REPORT.md) | COMPLETE/A y COMPLETE/READY respectivamente: representación conjunta k=2 y contrato de experimento; marginal no implica joint. → P6, sin extrapolar k≥3. |
| [D1](PHASE_D1_RESULTING_STATE_AB_REPORT.md), [D1.SAFETY](PHASE_D1_SAFETY_ATTRIBUTABLE_GEOMETRY_REPORT.md) | Ambas COMPLETE/C/PARKED; D1 fue A/B conductual sin promoción y con hard abort; D1.SAFETY no estableció atribución desde snapshots finales. No rehabilitadas aquí. |
| [SAFETY.PROV](PHASE_SAFETY_PROV_MUTATION_LEVEL_PROVENANCE_REPORT.md) | COMPLETE/A/SHADOW: provenance de decisiones/mutaciones; requisito transversal de atribución, no permiso conductual. |
| [G1.0](PHASE_G1_0_INTERIOR_RELATION_FEASIBILITY_REPORT.md), [G1.DESIGN](PHASE_G1_DESIGN_INTERIOR_RELATION_ADMISSION.md) | COMPLETE/A y COMPLETE/READY, ambas recertificadas en su scope: census y membership. 133/4.226 son memberships de shapes enumeradas pre-geometry, no placements. → P1/P3. |
| [G1.GATE](PHASE_G1_GATE_INTERIOR_RELATION_ADMISSION_RUNTIME.md) | COMPLETE/NEEDS_REVIEW/NO PROMOTION: 1.006 propuestas, 117 commits y 889 abstenciones; nueve violaciones hard atribuibles activaron stop. No mide utilidad. |
| [SAFETY.CAUSAL](PHASE_SAFETY_CAUSAL_DOWNSTREAM_HARD_VALIDITY.md), [SAFETY.REMEDIATION.DESIGN](PHASE_SAFETY_REMEDIATION_DESIGN.md) | COMPLETE/A/CAUSE_FOUND y COMPLETE/READY_FOR_SEPARATE_REMEDIATION_GATE: diferencia latent-beat versus ms canónico; diseño de autoridad geométrica separado. |
| [SAFETY.REMEDIATION.GATE](PHASE_SAFETY_REMEDIATION_GATE_FINAL_RECERTIFICATION.md) y [forensia posterior](PHASE_SAFETY_REMEDIATION_GATE_FORENSIC_ATTRIBUTION.md) | COMPLETE/NEEDS_REVIEW/NO PROMOTION. Resultado consolidado `188 A + 21 B + 5 D + 1 C_UNRESOLVED`; cero condiciones hard treatment no certifica toda causalidad. |
| [Selection-set remapping](PHASE_SAFETY_SELECTION_SET_REMAPPING_GATE.md), [OP185→OP466](PHASE_SAFETY_OP185_OP466_COUNTERFACTUAL_GATE.md) | COMPLETE/E_DEMONSTRATED LOCAL ONLY y COMPLETE/ABSENT_BOTH: mecanismo local y contrafactual acotado; sin reclasificación global. |
| [OP466 admission](PHASE_SAFETY_OP466_CANDIDATE_ADMISSION_FORENSICS.md), [RNG handoff](PHASE_SAFETY_OP466_RNG_GEOMETRY_AUDIT_HANDOFF.md), [geometría](PHASE_SAFETY_OP466_GEOMETRY_OBSERVATION.md) | COMPLETE/MECHANISM_IDENTIFIED, COMPLETE/AUDIT-HANDOFF y COMPLETE/LANE_2_ILLEGAL A/B respectivamente. Stop real en probabilidad; barrera geométrica hipotética posterior, sin cerrar C_UNRESOLVED. |
| [LANE.0](PHASE_LANE_0_FEASIBILITY_REPORT.md) | COMPLETE/FEASIBILITY_DEMONSTRATED histórico; certificación global SUSPENDED/PENDING_RECERTIFICATION. → P1/P3; no selector. |
| [Remediación future-held](PHASE_LANE_0_FUTURE_HELD_REMEDIATION_ADDENDUM.md), [hardening](PHASE_LANE_0_FUTURE_HELD_HARDENING.md) | COMPLETE/READY_FOR_CORRECTIVE_EVALUATION y COMPLETE/READY_FOR_PUBLICATION_REVIEW: reparación del instrumento, no de defaults. |
| [Core correctivo](PHASE_LANE_0_CORRECTIVE_EVALUATOR_DESIGN.md), [hardening del core](PHASE_LANE_0_CORRECTIVE_EVALUATOR_HARDENING.md), [audit del core](PHASE_LANE_0_CORRECTIVE_EVALUATOR_POST_PUBLICATION_AUDIT.md) | Core implementado/validado sintéticamente, ejecución bloqueada en esos cierres; audit POST-PUBLICATION CLEAN, F01–F04 cerrados. Son hitos instrumentales, no nueva evidencia C11. |
| [Forensia post-attempt](PHASE_LANE_0_CORRECTIVE_POST_ATTEMPT_FORENSIC_ADDENDUM.md) | COMPLETE/POST_ATTEMPT_FORENSIC_DOCUMENTED: primer intento correctivo CONSUMED/INVALID/NOT_PUBLISHABLE/NO_RETRY. |
| [Successor Phase 1](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_PREREGISTRATION.md), [audit 1](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_PHASE1_AUDIT.md), [Phase 2](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_EXECUTION_PREPARATION.md), [audit 2](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_PHASE2_AUDIT.md) | Todas COMPLETE: READY_FOR_HUMAN_REVIEW, AUDIT_CLEAN_WITH_NON_BLOCKING_OBSERVATIONS, READY_FOR_INDEPENDENT_EXECUTION_AUDIT y AUDIT_CLEAN_WITH_NON_BLOCKING_OBSERVATIONS respectivamente. Referencia Spring corregida, no reevaluación científica implícita. |
| [Prerregistro de integración](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_PREREGISTRATION.md), [audit](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_PREREGISTRATION_AUDIT.md), [implementación](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_IMPLEMENTATION.md), [remediación](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_AUDIT_REMEDIATION.md) | Todas COMPLETE: READY_FOR_HUMAN_REVIEW, AUDIT_CLEAN_WITH_NON_BLOCKING_OBSERVATIONS, READY_FOR_INDEPENDENT_INTEGRATION_AUDIT y READY_FOR_INDEPENDENT_REMEDIATION_AUDIT respectivamente. Infraestructura de autoridad, no utilidad científica. |
| [Prebinding hardening](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_PREBINDING_HARDENING.md), [prebinding remediation](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_PREBINDING_AUDIT_REMEDIATION.md) | Ambas COMPLETE: READY_FOR_INDEPENDENT_PREBINDING_AUDIT y READY_FOR_INDEPENDENT_PREBINDING_REAUDIT respectivamente. |
| [Authority boundary](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_FINAL_AUTHORITY_BOUNDARY_REMEDIATION.md), [atomicidad](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_PREBINDING_ATOMICITY_PROVENANCE_REMEDIATION.md), [portabilidad](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_INTEGRATION_HISTORICAL_VALIDATION_PORTABILITY_REMEDIATION.md) | Cada una COMPLETE/READY_FOR_FINAL_INDEPENDENT_PREBINDING_REAUDIT, dentro de su cierre histórico. |
| [Cierre oficial successor](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_OFFICIAL_EXECUTION_CLOSURE.md) | COMPLETE/NON_PUBLISHABLE; receipt consumido, layout mismatch, cero pasadas científicas y NO RETRY. El exploratorio no lo reemplaza. |
| Exploratorio corregido existente | FEASIBILITY_DEMONSTRATED, no oficial, una pasada; no es nueva fase canónica. G1/G2/H siguen FUTURE/NOT_AUTHORIZED; I/J/K son propuestas del roadmap, no implementaciones activas. |

## 3. Denominadores y autoridad: dónde sigue entrando legacy

La cadena conceptual es `OriginalObjects → relaciones observadas → eligibility → ranking/cap → oportunidades → admisión probabilística → candidates/shapes → lanes legales/selección → gates research → commits`. Articulación es una segunda pasada. No todas las decisiones ocurren después de consultar evidencia: el Bernoulli puede detener el flujo antes de construir candidate, como documenta OP-466.

El censo de relaciones es una vista research paralela: no se afirma que el engine legacy lo consulte antes de formar oportunidades. Las poblaciones 298/288 corresponden a la configuración research congelada con interiores habilitados, no a cualquier ejecución del default.

- **Relación estructural:** occurrence parent/anchor/witness o reduced-state/completion original. Describe un hecho y una pregunta reconstructiva.
- **Anchor estructural:** unidad parent/time/beat con sus witnesses; puede enlazar cero, una o varias relaciones completas.
- **Anchor elegible:** unidad parent/anchor tras las condiciones de elegibilidad; todavía puede perder por ranking/cap.
- **Anchor rankeado:** posee una posición en el ranking calculado; no implica que haya pasado todos los demás gates ni que esté dentro del cap. Un rank ausente no equivale a rank cero observado.
- **Oportunidad actual:** anchor retenido para intentar generación. G1.0 registró históricamente 298; puede tener cero, una o varias relaciones completas asociadas.
- **Relación operacional:** occurrence estructural cuyo anchor está entre las oportunidades actuales; 288 en LANE.0. No significa 288 candidates o placements.
- **Claim soportado:** resultado exacto con witness independiente bajo el holdout declarado. Los 2.116 y siete corregidos cuentan relaciones, no notas añadidas.
- **Candidate/shape y propuesta:** forma enumerada o propuesta concreta seleccionada; los 4.226 shapes y 133 memberships DESIGN no comparten denominador con los 1.006 proposals GATE.
- **Placement:** commit real en el estado mutable, con geometría y serialización. Ningún placement fue producido por el exploratorio.

Por diferencia de conjuntos, 2.109 de los 2.116 supports corregidos están fuera de las 288 relaciones operacionales. Su existencia ya está establecida: P1 debe atribuir la pérdida de cobertura a las máscaras y sus solapamientos, no redescubrir que existe soporte excluido. **No son 2.109 oportunidades generativas válidas perdidas.** La validez del witness observado al hacer holdout no garantiza la de cualquier transformación nueva sobre otro estado.

| Decisiones heredadas verificadas | Ubicación / efecto | Prioridad |
|---|---|---|
| Parent ≥3 beats; contexto ≥3 LNs; ≥2 anchors; ventana ±4 beats; máximo 2 interiores | `AddNotesEngine.BuildInteriorOpportunities`/`ResolveOriginalInteriorContext`; reducen el universo operativo. G1.DESIGN/GATE heredaron esos filtros. | P1/P2; cap también P5/P6 |
| Ranking score, separación respecto de seleccionados, cercanía al centro y tiempo; fallback al head del parent | Mismos métodos: elecciones categóricas y desempates previos al candidate, no preferencias demostradas del mapper. | P1/P2/P3 |
| Ratio 1,5× y umbral absoluto 8 beats | Gates de modo Legacy; no gates activos en AnchorSupported. No atribuirles la exclusión moderna. | P1, como compatibilidad histórica |
| Source affinity 1,25; distance decay 0,2 y piso 0,2; suma de votos Duration/ExactRelease; minimum-duration envelope | `BuildOriginalLnContext`/`BuildReleaseCandidates` y audit: afectan construcción/weights. C1 HOLD impide sustituir la suma por otra autoridad sin prueba. | P2/P3/P4 |
| Lane uniforme entre legales; ruleta ponderada de shapes; orden cronológico y base antes de interior | `PlaceTap`/`PlaceLongNote`, `TakeWeighted`, `BuildOpportunities`: autoridad de decisión y trayectoria RNG, no inferencia de roles de lane. | P3/P5/P6 |
| Gap ≤1 beat, soporte ≥2, mínimo soportado, fallback 0,125; pooling y separación simétrica | Analizadores gap/retrigger y audit: defaults y scopes revisables, distintos de no-overlap físico. | P4 |
| Articulación por saturación ≤1 columna no-held; original head requerido; un corte por parent y selección ponderada | `Model`/resolver: threshold/cap son elecciones; head/release y semántica de repress deben distinguirse. | P4/P6 |
| Grace 2 columnas, decay 0,65; referencia relativa 7K; ventanas 1/4 beats; burst 1,5 y factores 0,45/0,60/0,80 | Densidad y effectiveChance; pueden ocultar un candidate antes de evidencia. AddChance es intención del usuario; Bernoulli es su semántica actual, no una ley del mapa. | P5/P6 |

Los nombres y valores describen defaults auditados, no parámetros nuevos recomendados. Véanse [Model.cs](../src/ManiaAddNotesLab.Core/Model.cs), [AddNotesEngine.cs](../src/ManiaAddNotesLab.Core/AddNotesEngine.cs) y [ChartAnalysis.cs](../src/ManiaAddNotesLab.Core/ChartAnalysis.cs). La selección legacy no invalida los cierres acotados: limita qué universo podían estudiar.

Tres fronteras no deben confundirse:

| Frontera | Interpretación científica |
|---|---|
| Filtro pre-evidencia de la pregunta investigada | Excluir por duración/contexto/cap antes de investigar soporte sesga el universo consultado. No significa que el perfil A haya borrado los originales: sesga qué claims llegan a probarse. Debe exponerse como máscara, no como definición de todas las oportunidades posibles. |
| Autoridad de decisión después de evidencia | Convertir membership, frequency o agreement en peso, elección de lane/shape, cantidad o permiso de placement exige hipótesis propia y validación. `ObservedAmongAlternatives` no equivale a winner ni a igual probabilidad. |
| Boundary metodológica legítima | Original-only, chart-local, familias de relación explícitas, holdout de target/grupo/parent, tiempo/future-held, integridad y ausencia de synthetic teaching previenen claims inválidos. Comparación exacta, k=2 o corpus C11 pueden ser dominios preregistrados, no defaults de estilo. Sus límites se declaran; no se relajan para aumentar coverage. |

HardValidity/serialización son restricciones no compensables por soporte; límites de memoria, seeds de replicación y criterios congelados de factibilidad tampoco son knobs estilísticos. La igualdad de coordenadas físicas no demuestra igualdad de intención latente.

## 4. Prioridades propuestas: pregunta falsable y evidencia necesaria

Las P son prioridades de investigación, no fases autorizadas ni reemplazos de los outcomes A/B/C. Reutilizar A/B y los instrumentos existentes antes de construir nuevas taxonomías o frameworks.

| Prioridad / dependencia | Pregunta falsable | Evidencia requerida y maquinaria reutilizable |
|---|---|---|
| **P1 — Cobertura de relaciones originales frente a oportunidades legacy**. Base A/B, D0, G1.0, LANE.0 corregido. | ¿Cómo se distribuyen las relaciones independientemente soportadas entre eligibility, ranking y capacidad, y qué exclusiones provienen de decisiones estilísticas heredadas frente a restricciones estructurales o metodológicas legítimas? | Atribución observacional con los censos existentes, soporte corregido, todas las máscaras y sus combinaciones; unidades y joins explícitos. Reutilizar `InteriorCurrentGateAudit` y las transiciones LANE.0 antes de proponer instrumentación. Ni una duración mínima nueva ni eliminación automática de gates. |
| **P2 — Inferencia de contexto comparable**. Depende del universo y exclusiones visibles de P1. | ¿Qué observables distinguen soporte, mismatch y ausencia sin escoger la vista por su éxito en el target? ¿La mejora sobre baseline sobrevive holdouts y controles negativos? | Vistas D0.1/D0.2, estados F1, provenance de witnesses y análisis coverage/resolución/dependencia. E/E.1 aportan límites, no Section validada. No sumar vistas como votos ni backoff desde mismatch. |
| **P3 — Alternativas espaciales y de shape; luego selección**. Depende de P1/P2. | ¿El contexto conjunto reduce alternativas de lane/type/endpoint frente a marginales sin perder falsamente el target? ¿Hay evidencia para distinguir alternativas aún soportadas? | D0 completions, C1.2 H→R, G1.0 relaciones, G1.DESIGN membership y LANE.0 joint/temporal/spatial. Registrar conjuntos y abstención primero; cualquier ranking/selector requiere un ensayo separado, sin frequency→probability ni reactivar C1. |
| **P4 — LN gaps, retriggers y articulación**. Depende de P1/P2, representaciones P3 y constraints de safety. | ¿Una transición original tipada respalda el gap/repress en ese contexto y ambos lados de la transformación? ¿Se preserva el estado completo tras un corte? | `SameLaneTransitions`, `RetriggerObservations`, F2 backoff/endpoint hygiene, certificados B y geometría canónica. Distinguir release-only de head y bloqueo por originales de sintéticos. C2 deferred y G2/H no autorizados siguen así; no rellenar no-context con 0,125. |
| **P5 — Densidad y probabilidad**. Depende de P1/P2 y alternatives/dispositions de P3/P4. | ¿La probabilidad/intensidad solicitada puede expresarse sin que ventanas, decay o gracia manual decidan estilo? ¿Las frecuencias describen exposición o preferencia? | Counts por oportunidad elegible, familia y contexto; controles de coverage, intensidad realizada, conflictos y abstenciones. E/E.1 y audit son baselines; no retocar 0,65 o reemplazar ±4 por otra ventana fija ni calibrar una probabilidad de «aprobación del mapper» sin labels. |
| **P6 — Composición e intensidad**. Depende de P3/P4/P5 y atribución de safety. | ¿Las transformaciones individualmente soportadas coexisten como estado conjunto original observado? ¿Qué unidad de ADD evita contar conflictos y duplicados como capacidad? | D1.0 `CompletionSet`/same-occurrence joint, B y SAFETY.PROV; hipótesis de presupuesto J y planes H por separado. k=2 no extrapola k≥3; marginales no fabrican un conjunto ni safety implica naturalidad. D1/C/PARKED permanece cerrado. |
| **P7 — Quantization temporal**. Condicionada a ground truth externo independiente; puede investigarse en paralelo solo si llega ese recurso. | ¿Un domain mapper-derived distingue intenciones que exportan al mismo timestamp sin circularidad ni falsos merges/splits? | Forward serializer F2.2, catalogs/truth source→destination F2.3 y package pre-export F2.ACQ autorizado. El `.osu` exportado no etiqueta su propia intención; una epsilon/snap-table no sustituye labels. No es prerrequisito para observar hechos ms exactos en P1–P6. |

Dependencias mínimas: `P1 → P2 → P3`; `P1/P2 + P3 → P4`; `P1/P2 + alternativas P3/P4 → P5`; `P3/P4/P5 + safety → P6`. P7 conserva su gate externo. Esto ordena preguntas, no impide investigación descriptiva acotada en paralelo tras autorización humana.

**Nueva refinación de planificación P3 (P3.B.0):** conserva las observaciones y conclusiones anteriores; no presupone que esta subdivisión existiera durante los cierres históricos. P3.A mantiene [head completion exacta lane/TapHead/LongNoteHead](RESEARCH_P3_A_LANE_TYPE_ALTERNATIVES_DESIGN.md), pertinente a estructura de heads Rice–Rice, sin ser un modelo completo Rice-only. [P3.B — LN–LN Relationship Alternatives](RESEARCH_P3_B_LN_RELATION_ALTERNATIVES_DESIGN.md) diseña relaciones completas espaciales/temporales; P3.B.1 no está autorizado y faltan firmas joint/donors corregidos completos. P3.C pasa a **Mixed Rice–LN Relationships** (heads, ocupación, releases y relaciones temporales como preguntas); P3.D se propone como **Cross-Family Evidence Synthesis** entre A/B/C, conservando poblaciones y holdouts, sin selector universal. C/D requieren diseño y autorización propios. Se preservan `P1 → P2 → P3`, las dependencias/safety de P4–P6 y el gate P7 de evidencia temporal externa etiquetada independiente.

## 5. Primera tarea propuesta: atribuir pérdida de cobertura sin alterar el universo

**Propuesta P1, todavía no autorizada:** explicar dónde y con qué solapamientos el pipeline actual excluye soporte original ya establecido, sin buscar el «mejor» mínimo de parent. La unidad primaria LN es la occurrence parent/anchor/witness; anchor, elegibilidad, ranking, oportunidad y relación operacional conservan unidades diferentes. No relanzar fases históricas, recrear el censo ni modificar sus criterios.

Procedimiento a preregistrar antes de nuevos datos:

1. Establecer la población estructural original desde el censo existente, sin filtrar por `CurrentOpportunity`. Retener anchors sin relación completa y Head/Release/Head+Release como estratos; no fabricar un child LN para un release-only. D0 conserva el universo RICE separado. «Todas» se limita a las familias observacionales declaradas.
2. Asociar el soporte independiente corregido ya calculado a esa población. Mantener exactamente el mismo holdout target/grupo/parent, tiempo/future-held y chart-local para todos los targets; **no restringir ni cambiar los donors por la máscara legacy del target**. Si un artifact necesario falta o no corresponde, registrar la dependencia, no fabricar soporte.
3. Unir después las máscaras legacy por identidad estable. Retener cada flag aplicable, rank nullable, elegibilidad pre-cap y estado operacional; informar combinaciones de fallos además de `FirstExclusionGate`. Este último solo expresa orden: deshabilitar su primer fallo no implica admisión, y cambiar un gate podría además recalcular ranking/cap. Para un rank no disponible, cap es no evaluable, no un fallo medido.
4. Reportar por máscara y combinaciones los estados `JointUnique`, `JointAmongAlternatives`, `Contradiction` y `NoContext`, con integridad aparte. El soporte incluye los dos primeros; ambiguity conjunta puede coexistir con soporte, por lo que no se suman como categorías disjuntas. `Contradiction` describe contexto comparable sin matching joint; no se renombra automáticamente como `LocalMismatch` F1. Conservar todos los denominadores por chart/familia/keymode.
5. Clasificar las decisiones según el audit, separando estilo heredado/`LEGACY_UNRESOLVED`, capacidad y fronteras estructurales/metodológicas. No declarar un gate ilegítimo solo porque excluye una relación soportada. No convertir duración, Contained/EqualEnd/Crossing o ganancia de coverage en permiso generativo. Cualquier instrumentación futura requeriría justificar primero una carencia concreta; no ejecutar el engine para obtener datos que ya están persistidos.

La salida futura sería una atribución observacional de cobertura, **no candidates nuevos ni placements ni efecto causal de quitar gates**. Un resultado limitante significativo sería que la exclusión esté dominada por combinaciones inseparables, que no pueda atribuirse a un único gate o que la evidencia no resuelva su ownership estilístico. Eso rechazaría la explicación de «un filtro individual suficiente» o limitaría la conclusión; no se ajustarían thresholds para evitarlo. La existencia conocida de 2.109 supports fuera del subconjunto no es una hipótesis pendiente. Transferirlos a oportunidades nuevas seguiría exigiendo reduced state, contexto comparable, validez del estado resultante y evidencia de utilidad.

G1.0 ya registró 22.162 anchors, 16.881 relaciones y 298 oportunidades actuales, con attrition por gates legacy; P1 debe **extender/combinar ese audit existente con soporte corregido y separación de unidades**, no construir otro census o sustituir el defecto reparado. Los 15.726 vínculos completos históricos en parents <3 beats justifican estudiar ese estrato, no bajar el default a un número elegido después.

### Qué interfaces y artifacts ya permiten reutilizar

En [InteriorRelationFeasibilityResearch.cs](../src/ManiaAddNotesLab.Core/InteriorRelationFeasibilityResearch.cs), `StructuralAnchors.CompleteRelationOccurrenceIds` enlaza cada anchor con sus relaciones. `InteriorCurrentGateAudit.AnchorId` usa la misma clave; contiene `SourceLengthPassed`, `SourceContextPassed`, `RelativeOrAbsoluteLengthPassed`, `AnchorSupportPassed`, `AnchorContextPassed`, `RankPosition`, `SelectedBeforeCap` y `CurrentOpportunity`. En su constructor, **`SelectedBeforeCap` recibe la conjunción de elegibilidad**, no una selección RNG. Ranking y cap deben analizarse adicionalmente; `RelativeOrAbsoluteLengthPassed=true` en AnchorSupported indica un gate inactivo, no prueba de relevancia del umbral legacy.

[Lane0FeasibilityRunner.BuildG1Occurrences](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs) conserva `OccurrenceId` y pone ese `AnchorId` en `GroupId`/`EventId`. [Lane0CorrectiveEvaluationRunner.CompareG1Branches](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveEvaluationRunner.cs) verifica igualdad de occurrences y conserva estados/support/operational en `Lane0G1Transition`; [el evaluator successor](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorEvaluator.cs) deriva operacionalidad desde `CurrentGateAudit.CurrentOpportunity`. La cadena es relación → occurrence → anchor → gate. Los IDs son chart-local: el join se ancla en el SHA científico y en su asociación al `ChartFingerprint`, nunca en un `GroupId` aislado entre charts.

Se verificó esa unión **solo leyendo artifacts existentes**: `.artifacts/g1_0/g1_0_detail.json` contiene 11 charts, 22.162 structural anchors y 22.162 filas gate audit. Las 16.881 occurrences se unieron uno-a-uno a las transiciones exploratorias por `(chart.sha256, OccurrenceId)`, sus `GroupId` coinciden con el anchor asociado, y las flags operacionales concuerdan en las 288 relaciones; hay 298 oportunidades. No hubo errores de identidad en este cruce. No se calcularon aquí conteos de soporte por combinaciones de gates.

El detail es histórico, snapshot `E70709A74CB45F880F1599F40F1A851635F0B1CBDF75C3065992C3F35269972A`, con 26 entradas syntheticGate; **no se presenta como el hardening de 31 controles ni se confía en sus antiguos ceros de leakage**. Se reutilizan sus IDs/flags y el soporte corregido del exploratorio. El [addendum de hardening G1.0](PHASE_G1_0_VALIDATION_HARDENING_ADDENDUM.md) conserva por separado el auditor independiente y su recertificación.

Con estos datos, la tabulación observacional propuesta no requiere otra lectura C11 ni otro censo/evaluator: los flags están en el detail y los estados corregidos en el resultado exploratorio. Los CSV públicos `g1_0_legacy_gate_attrition.csv`/`g1_0_relation_census.csv` sirven de sentinels agregados, pero solos no reconstruyen solapamientos. Las transiciones exploratorias solas no contienen todos los flags gate, parent duration ni fingerprints. Faltan como trabajo futuro autorizado la tabulación por máscaras y su revisión de ownership; no un nuevo campo esencial para este join. Alternativas completas/donor IDs para P3 y cualquier contrafactual de quitar gates requerirían evidencia adicional. Si el detail no acompaña otro checkout, declarar esa dependencia local y no prometer un join reproducido allí; cualquier eventual regeneración necesita autorización separada.

## 6. Subpregunta P3: los siete supervivientes

La auditoría focalizada de alternativas de los siete casos operacionales sigue siendo útil, pero **no es la siguiente fase principal**. Es un subestudio condicionado por la selección legacy y por haber sobrevivido; no representa las 16.881 relaciones ni permite medir la tasa global de oportunidades.

Pregunta acotada: ¿las alternativas de los seis `JointAmongAlternatives` difieren en lane, en forma temporal o en ambas? Descomponer joint signatures y witnesses para comparar alternatives espaciales frente a temporal-only; el séptimo `JointUnique` sirve como contraste y los cuatro casos perdidos como negativos de contexto. No asumir que ambiguity conjunta implica ambiguity espacial. Los artifacts actuales dan conteos, no todas las alternativas ni donor IDs: no se afirma que esta pregunta ya esté respondida.

La validación de un selector requeriría después targets y alternativas no seleccionados por su éxito, controles de falsas preferencias, abstenciones y datos independientes. Los siete por sí solos no justifican weights, normalización cross-key, ocupación hasta llenar columnas ni promoción.

## 7. Gate de revisión y alcance de este cambio

Se propone priorizar P1, luego resolver comparabilidad P2 y alternatives P3 antes de selección, densidad o composición. No se autoriza implementar ni ejecutar P1 bajo este documento. Toda eventual conducta exige versión separada, invariantes, rollback, atribución y utilidad humana; la deuda SAFETY/NEEDS_REVIEW no se borra por factibilidad representacional.

El cambio documental pendiente contiene este mapa, un enlace breve en ROADMAP e índice y un `AGENTS.md` raíz de convenciones durables. Esta refinación preserva los dos enlaces previos. Reports históricos, contratos, defaults y `PROJECT_STATE.json` permanecen intactos. No se ejecutó ciencia, no se accedió C11/Songs/ExecutionRoot ni autoridad protegida y no se generó nueva evidencia científica. Revisión independiente antes de publicación; sin staging, commit ni push.
