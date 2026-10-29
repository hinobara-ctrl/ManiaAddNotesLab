# P3.A.0 — Prerregistro de alternativas exactas de lane y head type

**DISEÑO DOCUMENTAL PARA REVISIÓN — P3.A.1 NOT AUTHORIZED.**

Baseline: `main == origin/main == 93551091c89cbcfbf61bfe59c2e94b3a9fbb49ba`; tracked limpio y staging vacío al entrar.
El [tracker P1–P7](../ROADMAP.md#p-series-research-tracker--p1-to-p7) orienta; [PROJECT_STATE](PROJECT_STATE.json) y autorización humana conservan su autoridad. No se abre otra fase canónica.

## 1. Pregunta y alcance

Dado un reduced head state original y contexto elegible independiente, ¿qué alternativas exactas `(lane, TapHead | LongNoteHead)` siguen soportadas, en qué difieren y cuándo discrimina el contexto sin descartar falsamente el target?
La unidad es **un member de head ocultado**. P3.A no estudia LN endpoints/duración completos, articulación, un selector ni generación.
La discriminación exacta ya se demostró en D0.1/D0.2; no repetir ese experimento como si fuera una incógnita.
Falta hacer explícita la topología lane/type de los sets por target/vista, relacionarla con retención, conflictos y abstenciones y conocer sus límites por chart.

Preguntas observacionales refutables, sin criterio de «más soporte = mejor»:

- ¿La competencia se limita a lanes para un head type fijo, o hay sets con dos tipos en una misma lane y sets mixtos? Una ausencia verificada es resultado válido.
- ¿La reducción de alternativas coincide con retención del target, unique-wrong o pérdida de comparabilidad, según cada vista ya definida?
- ¿Los acuerdos entre vistas tienen witnesses conjuntos o reutilizan donors/dependencias; qué conflictos persisten sin ganador?
- ¿Los perfiles se mantienen visibles en los once charts o el agregado oculta diferencias? No se estimará un efecto causal del keymode/composición.

## 2. Evidencia establecida y corpus

Reutilizar [D0](PHASE_D0_CHORD_COMPLETION_RECONSTRUCTION_REPORT.md), [D0.1](PHASE_D0_1_EXACT_COMPLETION_COMPETITION_CONTEXT_REPORT.md), [D0.2](PHASE_D0_2_EXACT_CONTEXT_COVERAGE_VIEW_AGREEMENT_REPORT.md), [F1](PHASE_F1_COMPARABLE_CONTEXT_RESOLVER_REPORT.md), [C1.2](PHASE_C1_2_EXACT_HEAD_RELATION_MODELING_REPORT.md), [decision audit](BEHAVIOR_DECISION_AUDIT.md) y el [mapa P1–P7](RESEARCH_POST_LANE0_QUESTION_DEPENDENCY_MAP.md).

| Referencia existente | Unidad / denominador |
|---|---|
| D0: población completa | 40.360 target completion trials, no charts ni candidates F1 |
| D0: target soportado exacto | 37.080 = 36.387 entre competidores + 693 únicos |
| D0: comparable sin target / sin reduced state comparable | 2.516 / 764 trials; partición con los dos estados soportados |
| F1: universo candidate-centric | 249.202 resoluciones: 40.360 target + 208.842 non-target; no sumar a trials |
| P1.1 / P2.1 | Análisis locales reportados `VALID_OBSERVATIONAL_DESCRIPTION`, 45/54 controles; P2 repetido offline byte-identical, no recertificación oficial |

P1/P2 mantienen [sus definiciones](RESEARCH_P1_COVERAGE_ATTRIBUTION_PREREGISTRATION.md) y [límites de contexto](RESEARCH_P2_COMPARABLE_CONTEXT_DESIGN.md).
En esta preparación se comprobaron los seis/ocho checksums de sus resultados locales; no se recalcularon distribuciones ni se modificaron artifacts.
P1 muestra cobertura legacy; P2 separa soporte, contradicción/ausencia y composición en G1. No son una población de head completions intercambiable con D0/F1.
C1.2 distingue witness identity y relaciones `H→R`: contar labels o referencias repetidas no crea muestras ni autoridad de pesos.

**Provenance declarada por el investigador:** C11 es pequeño, variado e intencional, con charts dominados por notas individuales, estructuras mixtas y algunos incorporados por abundancia LN/menos rice para investigar LN fuera del enfoque BMS AddNote original.
No clasificar todo C11 como LN-heavy, inventar thresholds ni asignar motivos de selección por chart a partir del resultado.
Conservar once identidades científicas y keymodes originales 4K/7K/10K; no omitir charts con pocas o cero LN.
Observaciones relacionadas dentro del chart no son mappers independientes. No hay muestra representativa ni validación externa de preferencias.
LN-head completion soportada no demuestra articulación elegible, legal o útil; Spring sigue siendo un chart de interés, no una concentración de cortes válidos demostrada.

## 3. Unidades e identidades congeladas

| Unidad | Definición / clave |
|---|---|
| Original simultaneous head group | Heads originales simultáneos, con IDs completos; held context queda separado. `SourceGroupId` calificado por chart. |
| Reduced head state | Estado exacto tras ocultar un member: keymode, lanes TapHead y LongNoteHead visibles; no held tails como heads. |
| Held-out completion member / trial | Un target member dentro de un grupo; clave `(chart, TargetSourceGroupId, TargetObservationId)`. Whole-group holdout, no solo borrar el member. |
| Exact completion identity | Par `(lane, HeadType)`; ambos deben coincidir. Mismo lane con TapHead/LongNoteHead diferente no es success exacto. |
| Target completion | Par original ocultado del trial; no el elegido por una vista. |
| Candidate completion | Par explícito del universo F1: unión de completions observadas D0.2 más el target. Es enumeración, no soporte conjunto. |
| Context view | Una de ocho consultas exactas D0.1; clave target×ViewId y firma persistida. |
| Eligible donor group | Otro grupo original del mismo chart aceptado bajo el holdout histórico de esa familia; sus referencias se deduplican por grupo/claim, no como votos. |
| View-local supported completion set | `CompletionSet` observado tras holdout en esa vista; pares únicos con IDs donor persistidos. No unión entre vistas. |
| F1 candidate-centric state | Certificado de una candidate×target que agrega hechos de siete vistas contextuales, con conflictos/abstenciones; no estado G1. |
| Target-level outcome | Resultado de reconstruir un target en una vista; no cantidad de candidates ni placements. |

Las identidades chart SHA, fingerprint y IDs locales son diferentes. Nunca unir IDs de charts distintos sin verificar el chart.
Puente propuesto: descriptor D0.1 `chart.sha256 ↔ result.chartFingerprint`, más keymode/objetos y metadata exacta; D0.2/F1 usan fingerprint+metadata para verificar esa asociación con las once identidades preservadas en P2.
No identificar charts por title similar. Campos `relativePath` son strings históricos de provenance, nunca instrucciones para acceder al corpus.
Dentro del chart, cruzar D0.1 trials, D0.2 certificates y F1 resolutions por la clave target; F1 añade `CandidateCompletion` y debe contener exactamente una candidate target por trial.

## 4. Alternativas: clasificación solo desde sets reales

Para cada target/vista, deduplicar exclusivamente pares lane/type del set persistido `S`. Mantener `TargetInSet`, comparabilidad y su cardinalidad por separado.

| Categoría exclusiva de topología | Condición observada |
|---|---|
| No supported completion | `S` vacío; en una vista exacta no comparable es abstención, no target incorrecto. |
| Unique exact completion | `|S|=1`; conservar si es target o wrong, sin aprobar una nota nueva. |
| Lane variation only | `|S|>1`, varias lanes y un solo head type. |
| Type variation only | `|S|>1`, una lane y ambos head types. |
| Both lane and type variation | `|S|>1`, varias lanes y ambos tipos; no implica producto cartesiano completo. |
| Not identifiable | Set/identidad no recuperable; carencia explícita de evidencia, no un set vacío inventado. |

Dentro de las cinco categorías identificables, cada target/vista aparece una vez. Si falta un campo obligatorio, no presentar una partición completa aceptada con registros omitidos.
Separar target TapHead/LongNoteHead y keymode; reportar también cardinalidades exactas de lanes/tipos, sin bins ni equivalencia cross-keymode.
La unión F1 de candidates puede usarse para navegar alternatives, pero no se presenta como un set soportado simultáneamente por una vista o witness joint.

## 5. Contexto, conflictos y abstención

Conservar las ocho vistas: `ReducedOnly`, `ReducedHeld`, `ReducedPrevious`, `ReducedPreviousTransition`, `ReducedNext`, `ReducedNextTransition`, `ReducedPrevNext`, `ReducedHeldPrevNext`.
Son consultas paralelas, no ladder ni selector. F1 excluye ReducedOnly de contexto local: usa las siete vistas con atoms adicionales.
No escoger para cada target la vista que acierta ni sumar views como votos; tampoco frequency→confidence, peso o preferencia.

Por target/vista usar cinco outcomes **exclusivos** D0.1:

1. `NoComparableExactContext`.
2. `ComparableTargetUnsupported`: set múltiple sin target.
3. `TargetSupportedStillCompeting`.
4. `TargetResolvedUnique`.
5. `UniqueWrongCompletion`: singleton sin target; no sumarlo nuevamente al segundo outcome.

Además de la partición, publicar la unión semántica «target unsupported con comparable» = outcomes 2+5, señalando que es subtotal.
Reducir cardinalidad porque desaparece comparabilidad no es discriminación útil. Reportar coverage, retención target, unique-correct, unique-wrong y competencia juntos.
Las comparaciones entre vistas con nesting mantienen denominador de targets original y los que pierden comparabilidad; no condicionar solo al subset que sobrevivió.

F1 conserva `ObservedSupport`, `LocalMismatch`, `NoComparableContext`, `AmbiguousEvidence` por candidate. Soporte view-local puede coexistir con contradicción en otra vista; no rebautizar esos estados como los de G1.
Reportar unique-view agreement, unique-view conflicts, target-versus-wrong y wrong-versus-wrong sin winner.
Donor overlap se mide por completion y par de vistas: identical, subset, partial/disjoint; disjoint IDs no demuestran independencia estadística de estilo.
Los nueve edges del grafo `ExactContextViewDependencies` expresan refinamientos/nesting, no nueve votos.
Los dos assessments joint existentes son PreviousTransition+NextTransition→ReducedPrevNext y ReducedHeld+ReducedPrevNext→ReducedHeldPrevNext.
Agreement marginal sin witness joint comparable o con joint que no soporta la completion no fabrica coocurrencia.
No usar exclusión G1 prior/future-held como sustituto del holdout D0/F1: conservar la semántica histórica específica, chart-local/whole-group y saneamiento held futuro.

## 6. Inventario de factibilidad inspeccionado

Se leyeron headers públicos e interfaces/serializadores; para cada detail local, solo **131.072 bytes iniciales y 131.072 finales**, más existencia/tamaño. Sin carga/copia completa, hashing integral ni conteo de resultados.

| Detail local existente | Bytes observados | Schema observado / alcance comprobado |
|---|---:|---|
| `.artifacts/d0-1/detail.json` | 568.710.119 | `phase-d0-1-research.1`; prefix con descriptor SHA/fingerprint y grupos; tail con target lane/type/IDs y views. |
| `.artifacts/d0-2/d0_2_detail.json` | 1.832.701.054 | `phase-d0-2-research.1`; prefix con donor occurrences; tail confirma completionSet, lane/type, donorGroupIds, views y conflict. |
| `.artifacts/f1/f1_detail.json` | 4.599.989.935 | `phase-f1-research.1`; prefix donor occurrences; tail confirma target/candidateCompletion, viewEvidence, donor refs, jointEvidence y supportingDependencies. |

La lectura acotada demuestra presencia de campos en muestras, **no integridad ni completitud de todos los charts/trials**. No se congelaron aquí hashes completos de esos tres archivos.

| Clase de disponibilidad | Campos / fuente | Conclusión para P3.A.1 |
|---|---|---|
| 1 — Summaries públicos | `d0_chart_summary.csv`: trials/tipo/soporte; `d0_1_chart_summary.csv`: outcomes por chart/vista; `d0_1_context_view_summary.csv`: tipo/estratos; D0.2 pair/joint/conflict/stratification; `f1_chart_summary.csv`, evidence/conflict/view summaries. | Reconciliación y algunos márgenes B/C/D disponibles; no sets exactos ni cruces chart×tipo×set deducibles desde totales. |
| 2 — Details locales, condicionados | D0.2 `ContextAgreementCertificate.Views[].CompletionSet`: identity+DonorGroupIds, TargetInSet, UniqueCompletion; ViewPairs/Conflict/JointContexts. D0.1 trial/Query/TargetContext da reduced state y target; F1 Resolution da candidate/context/provenance. | Estructuras suficientes en el schema para proyección offline A–D, si se verifica integridad, joins y compatibilidad. No recalcular matching. |
| 3 — Proyección/adquisición con permiso separado | Recorrido streaming acotado y proyección de esos registros persistidos; manifest/hash/schema y reconciliación completa; plan de compatibilidad histórica D0.2. | Necesita autorización futura, presupuesto de memoria y verificación previa. No se implementa aquí; ningún instrumento nuevo que regenere evidencia queda autorizado. |
| 4 — No identificable con esta evidencia | Preferencia lane/type, utilidad de una nota generada, intención temporal latente, selector óptimo o generalización externa. | No fabricar labels ni permitir ejecución conductual para rellenarlos. |

Interfaces revisadas: [ChordCompletionResearch](../src/ManiaAddNotesLab.Core/ChordCompletionResearch.cs), [ExactCompletionContextResearch](../src/ManiaAddNotesLab.Core/ExactCompletionContextResearch.cs), [ExactContextAgreementResearch](../src/ManiaAddNotesLab.Core/ExactContextAgreementResearch.cs), [ComparableContextResolverResearch](../src/ManiaAddNotesLab.Core/ComparableContextResolverResearch.cs) y [dependencies](../src/ManiaAddNotesLab.Core/ExactContextViewDependencies.cs).
Los runners inspeccionados serializan los resultados; **no se invocaron** sus métodos ni su discovery/parsing.

Dos límites concretos:

- **Compatibilidad D0.2:** el detail local es `.1`; el hardening F1 documenta `.2`, renombra el antiguo `TargetPreserved` a `TargetStillUnsupported` y amplía el audit de tres a nueve edges. No interpretar ese label antiguo como target retenido ni afirmar que `.1` tenga la certificación posterior. Antes de procesar, revisar un mapping explícito de schema/campos frente al snapshot histórico y sentinels, sin alterar bytes o reports. Si no se puede justificar, bloquear las salidas dependientes; no regenerar `.2`.
- **F1 no es un set completo por cada supporting view:** `RelevantCompletionEvidence` conserva solo la candidate cuando esa vista la soporta; para una vista contradicting conserva el set relevante completo. No tomar ese array truncado como todo S. Preferir D0.2 `CompletionSet`; una alternativa basada en todas las resolutions F1 exige demostrar universo completo y equivalencia de proyección antes de autorizarla.

## 7. Salidas mínimas propuestas P3.A.1

Todas son condicionales a evidencia íntegra; no existe autorización de ejecución por esta tabla.

| Salida | Población / unidad / denominador | Categorías, campos y checks |
|---|---|---|
| A — Lane/type alternative topology | Target×vista, ocho vistas por cada uno de 40.360 trials; además 36.387 baseline competing como estrato explícito, nunca sumado al total. | Cinco categorías identificables exclusivas por vista; target type/keymode/chart, S exacto, target presente y cardinalidades. Requires target identity + CompletionSet; no inferencia desde counts. Datos faltantes → salida condicional no ejecutable, no coverage completo inventado. |
| B — Context discrimination | Cada vista usa 40.360 targets; análisis primario 36.387 competing separado. Denominadores adicionales: comparable y baseline-target-supported, siempre explícitos. | Cinco outcomes exclusivos, coverage/N, target retenido/N y /comparable, unique-correct/N, unique-wrong/N y pérdida de contexto. Trial baseline/state y view outcome/flags/counts; cross-check contra D0/D0.1 públicos. |
| C — Conflict and provenance | Target-level agreement/conflict; candidate×target para F1; para overlap, target×par de vistas×completion. Cada unidad tiene su propio denominador. | Mantener causas F1 solapadas, target-vs-wrong como subset de conflictos y dependencies/joint facts aparte; no sumar columnas heterogéneas. Requires completion-specific donor IDs y certificate/Resolution fields; check set intersections/nesting ya persistidos, no consultas nuevas. |
| D — Per-chart alternative atlas | Once charts, keymode y target type; counts target-level y candidate-level en secciones/unidades distintas. Charts sin LN conservan TapHead trials; cero/NA explícitos. | Márgenes A/B/C recuperables por chart, tipos/topologías, available/unique-wrong/ambiguity/abstention; metadata de composición P2 en columnas separadas. No unir tasas G1 a trials D0 como el mismo denominador. Conditional donde no exista cruce persistido. |
| E — Integrity and scope | Entradas/schema/hash y contadores de reconciliación; no nueva población científica. | Registrar baseline/prerregistro, SHA↔fingerprint bridge, cardinalidades/duplicates/missing, compatibilidad aplicada y no identificables; explicit non-official/no behavioral effect. |

Los márgenes chart-level deben sumar global para la misma unidad; comparar micro y macro descriptivos declarando denominadores positivos/NA.
La observación completa por vista se conserva; no filtrar al éxito ni omitir unique-wrong para mejorar aparentes tasas.
La topología del set no determina F1 state ni viceversa: un singleton wrong sigue siendo incorrecto para el target y apoyo a esa candidate diferente.

## 8. Integridad, recursos y stops previos

P3.A.1 debe autorizar y fijar baseline publicado, paths exactos de artifacts y hashes antes de producir nuevas tablas. P3.A.0 no proporciona certificación de archivo completo.
No discovery, lectura de paths runtime/CorpusRoot ni parsing `.osu`; solo proyección de registros persistidos, original-only y sin cambiar donors/holdouts.
Preferir lectura streaming con un chart/registro acotado y sin workers paralelos; **presupuesto máximo 16 GiB** y parada segura si la estrategia no lo respeta. No cargar F1 de 4,6 GB completo en memoria.
Verificar archivos sin redirecciones/reparse/traversal, esquema y versión; checksums de P1/P2 conservados como provenance, no reemplazo del hash de D0/F1.
Resolver compatibilidad `.1`/`.2` y bridge de identidades antes de considerar factible una ejecución integral. Una proyección futura no autoriza código científico nuevo.
Exigir once SHA únicos, conjuntos de trials chart-scoped iguales, target lane/type consistentes, exactamente ocho views D0.1/D0.2 y siete contextual views F1, sin duplicates/targets perdidos.
Reconciliar 40.360 trials y la partición D0 36.387+693+2.516+764; soportes 37.080. Universo F1 249.202, de los cuales 40.360 target y 208.842 non-target.
Conservar tipos TapHead/LongNoteHead exactos, LN tails fuera de heads, whole-target-group holdout, saneamiento held futuro y aislamiento chart-local. No atribuir independencia porque grupos donor difieran.
Comprobar CompletionSet deduplicado por par, comparabilidad/target/unique consistentes y donor identities calificadas por chart; no contar varias vistas del mismo witness como muestras adicionales.
Para conflicto y joint, verificar solo relaciones persistidas y grafos con semántica compatible; no calcular nuevos donors ni reinterpretar counts como selección.
STOP ante input faltante, hash/schema no reconciliado, mapping no justificable, joins ambiguos, mismatch material de sentinels o necesidad de corpus/evaluator.
Si una salida obligatoria no puede recuperarse, reportarla bloqueada y pedir revisión del alcance; no reducir silenciosamente la población ni rellenar con datos históricos incompatibles.
Un resultado negativo o limitado es aceptable: ausencia de topologías nuevas, conflictos irresolubles o falta de datos no justifican heurísticas.

## 9. Handoff y fronteras

**Paso inmediato:** revisión independiente y publicación de P3.A.0/tracker; luego autorización separada para una P3.A.1 cuyo plan de compatibilidad/recursos y entradas estén verificados.
Los schemas y muestras indican que hay evidencia persistida suficiente en principio para alternativas/provenance; los summaries solos no bastan y no se ha certificado toda la lectura offline.
No ejecutar P3.A.1 por haber terminado documentación o pasado checks. No abrir automáticamente P3.B, P3.C, P4–P7, selección/generación o behavioral A/B.
C1 HOLD, C2 DEFERRED, D1 PARKED, G2/H NOT_AUTHORIZED y los receipts oficiales LANE.0 consumidos permanecen intactos; no retries ni recertificación implícita.
No cambiar HardValidity, defaults, RNG, pesos, similarity, probabilidades, vistas o fallback. P3.A trata evidencia, no notas aprobadas ni articulación.
En P3.A.0 no se calcularon distribuciones nuevas, se ejecutaron evaluadores ni se leyó corpus físico; solo documentación y schema/metadata acotada. Sin staging, commit ni push.
