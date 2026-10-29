# P1.0 — Prerregistro de atribución observacional de cobertura G1

**DOCUMENTACIÓN PARA REVISIÓN — P1.1 NO AUTORIZADO.**

Baseline de preparación: `main == origin/main == d5c8d5524071c390c1424fc31ee84a31e4151832`.
Árbol tracked limpio e índice vacío al entrar; seis untracked preexistentes preservados.
Este documento no abre una fase canónica ni cambia `PROJECT_STATE.json`.

## 1. Pregunta, alcance y resultado refutable

¿Cómo se distribuye el soporte G1 independiente corregido entre las máscaras legacy de elegibilidad, ranking y capacidad, incluidos los fallos simultáneos, y qué conclusiones de cobertura y ownership permiten esos datos sin cambiar gates?

Se describirá la población estructural original completa de las familias G1 ya declaradas, sin definirla por `CurrentOpportunity`.
La existencia de soporte excluido ya está establecida; no es una hipótesis pendiente ni se optimizará una cifra.
No se estimará el efecto causal de eliminar filtros, se buscarán thresholds ni se producirán candidates o placements.
La atribución primaria es a **patrones observados**, no a una causa única del resultado.
La explicación de «un único filtro suficiente» queda limitada si las relaciones soportadas excluidas presentan múltiples fallos; quitar un fallo no implica admisión.
Un resultado dominado por solapamientos o sin ownership identificable es un resultado científico útil, no un fallo que permita cambiar el diseño.

## 2. Evidencia existente y provenance

Fuentes interpretativas: [mapa P1–P7](RESEARCH_POST_LANE0_QUESTION_DEPENDENCY_MAP.md), [audit de decisiones](BEHAVIOR_DECISION_AUDIT.md), [G1.0](PHASE_G1_0_INTERIOR_RELATION_FEASIBILITY_REPORT.md), [hardening G1.0](PHASE_G1_0_VALIDATION_HARDENING_ADDENDUM.md), [LANE.0](PHASE_LANE_0_FEASIBILITY_REPORT.md) y [reparación future-held](PHASE_LANE_0_FUTURE_HELD_REMEDIATION_ADDENDUM.md).
La autoridad vigente sigue en [PROJECT_STATE](PROJECT_STATE.json): cierre oficial successor `COMPLETE / NON_PUBLISHABLE`, sin sucesora autorizada.
Ese cierre, con cero pasadas científicas y sin retry, permanece separado del exploratorio de una pasada, no oficial.

Entradas locales fijadas por SHA-256 de bytes exactos, comprobadas durante P1.0 sin analizar distribuciones:

| Entrada existente, relativa al repositorio | SHA-256 |
|---|---|
| `.artifacts/g1_0/g1_0_detail.json` | `B7FD508A61DB7955BCDFA355F6C2A1D5BCAC49505EBACA7BD9921FF2A381E991` |
| `.artifacts/lane0-exploratory-review-01/exploratory_result.json` | `ACFBBD7A75788B96C28609A894CFD6E8376A789FC00EF35082DF9B7D401655FD` |
| `.artifacts/lane0-exploratory-review-01/exploratory_checksums.sha256` | `EBDADB029D790BABA8BA3F3130B8F3024A3F9F138B5E1B72FD926DE4035DF380` |

P1.1 verificará también los cinco artifacts cubiertos por ese checksum, dentro del mismo directorio y sin seguir rutas externas.
El detail corresponde al snapshot histórico `E70709A74CB45F880F1599F40F1A851635F0B1CBDF75C3065992C3F35269972A`, con 26 controles originales; se reutilizan sus identidades, relaciones y flags.
Sus antiguos ceros de leakage no son evidencia temporal recertificada: el hardening posterior documenta 31 controles independientes.
Solo los estados corregidos del exploratorio aportan soporte para esta investigación; no se usan sus holdouts históricos G1.0 como sustituto.
El exploratorio conserva `officialRecertification=false`, una pasada, inputs/behavior sin cambios, cero integridad/RNG según su evidencia existente; P1.0 no recertifica esas propiedades.
Los detalles locales son dependencias ignoradas, no artifacts garantizados por un checkout público.
Los CSV públicos [censo](g1_0_relation_census.csv) y [attrition](g1_0_legacy_gate_attrition.csv), tomados del baseline fijado, son sentinels históricos agregados; no reconstruyen solapamientos.
Ninguna ruta física almacenada en ellos se abrirá ni se resolverá contra C11.

## 3. Unidades e identidades congeladas

| Unidad | Definición y clave dentro de un chart |
|---|---|
| Relación estructural completa | Un parent LN, anchor interior exacto y witness LN original con head en ese anchor; `OccurrenceId`. |
| Anchor estructural | Parent/time/beat, con Head, Release o Head+Release; `AnchorId`; puede tener cero, una o varias relaciones completas. |
| Anchor elegible | Conjunción de los cinco flags de elegibilidad aplicables; todavía sin decidir ranking/cap. |
| Anchor rankeado | `RankPosition` entero positivo persistido, incluso si falla otra condición de elegibilidad. |
| Oportunidad interior actual | Anchor elegible, rank disponible y rank dentro del cap congelado. |
| Relación operacional | Relación completa cuyo anchor es oportunidad actual; no equivale a candidate ni placement. |
| Claim independientemente soportado | Relación en `JointUnique` o `JointAmongAlternatives` bajo el holdout corregido ya calculado. |

Todas las claves se califican con SHA científico del chart. SHA de contenido, `ChartFingerprint` G1.0 e ID local son identidades diferentes, no intercambiables.
No se multiplicarán entradas científicas por las dos ubicaciones físicas de un mismo contenido: 11 contenidos, no 12 charts científicos.
No se convertirá un release-only sin witness LN en una relación completa.

## 4. Join observacional: campos y controles

Interfaces inspeccionadas, reutilizadas como definiciones y **sin invocarlas**:
[InteriorRelationFeasibilityResearch](../src/ManiaAddNotesLab.Core/InteriorRelationFeasibilityResearch.cs), [BuildG1Occurrences](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs), [CompareG1Branches](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveEvaluationRunner.cs) y [evaluator successor](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorEvaluator.cs).

Campos mínimos de las entradas persistidas:

- Detail: `charts[].chart.sha256`; `result.chartFingerprint`, `keyCount`, `schemaVersion`, `structuralAnchors`, `completeRelations`, `currentGateAudit`; identidades superiores de contrato/snapshot/corpus.
- Relación: `occurrenceId`, `chartFingerprint`, `parentLongNoteId`, `witnessLongNoteId`, tiempos/beats de parent/anchor/witness, `anchorKind`, `relationClass`, firmas y flags de geometría/serialización original.
- Anchor: `anchorId`, `parentLongNoteId`, `anchorTime`, `anchorBeat`, `anchorKind`, `completeRelationOccurrenceIds` y provenance de witnesses Head/Release.
- Gate audit: `anchorId`, parent/time, los nueve campos de la sección 5, `completeRelationCount`, `relationClasses`, `structuralAnchorCountForParent`, `sourceContextCount`, `anchorContextCount`.
- Exploratorio: `mode`, `officialRecertification`, `scientificPasses`, identidades de inputs/manifest y `science.g1Transitions` con `chartId`, `keyCount`, `occurrenceId`, `groupId`, `correctedState`, `correctedJointSupported`, `correctedOperational`; resúmenes G1 corregidos por chart.

Join obligatorio, antes de tabular:

1. Verificar hashes/schema y que ambos conjuntos científicos contienen los mismos 11 SHA únicos; no usar nombres de carpetas como identidad.
2. Asociar cada `chart.sha256` con su `result.chartFingerprint` y keymode, comprobando unicidad y concordancia con las relaciones contenidas y transiciones.
3. Indexar relaciones y transiciones por `(SHA, OccurrenceId)`; exigir igualdad exacta de conjuntos, sin duplicates, descartes ni expansión muchos-a-muchos.
4. Invertir `StructuralAnchors.CompleteRelationOccurrenceIds`: cada relación debe pertenecer exactamente a un anchor; anchors sin relaciones quedan en el inventario de anchors.
5. Unir el anchor a una única fila `CurrentGateAudit` por `(SHA, AnchorId)`; exigir cobertura completa de los 22.162 anchors y concordancia de parent, tiempo y cantidad/clases de relaciones.
6. Exigir `transition.GroupId == AnchorId`; BuildG1Occurrences conserva ese ID también como EventId, sin que P1.1 deba recrear occurrences.
7. Exigir `transition.CorrectedOperational == gate.CurrentOpportunity` para cada relación; conservar el estado corregido y verificar su flag de soporte.

La revisión previa documentó 16.881 joins uno-a-uno, cero errores y concordancia de las 288 flags operacionales; P1.1 los verificará de nuevo antes de cualquier distribución.
No se reconstruirán donors ni consultas, y no se llamará a `Evaluate`, `EvaluateScience`, `BuildG1Occurrences` o `CompareG1Branches`.
Se hereda exactamente el soporte corregido chart-local, original-only, target/group/parent/event/release holdout y exclusiones temporales/future-held.
La categoría legacy del **target nunca cambia el universo de donors** ni el holdout; las máscaras se añaden después al resultado persistido.

## 5. Semántica fija de las máscaras

| Campo | Interpretación preregistrada |
|---|---|
| `SourceLengthPassed` | Parent ≥3 beats en esta configuración; false registra el fallo, no ilegitimidad del gate. |
| `SourceContextPassed` | Contexto original del source satisface el mínimo congelado de 3 LNs. |
| `RelativeOrAbsoluteLengthPassed` | **INACTIVE** en AnchorSupported; se espera true. No se atribuye exclusión a 1,5×/8 beats. |
| `AnchorSupportPassed` | Parent dispone de al menos 2 anchors estructurales, no de 2 claims soportados. |
| `AnchorContextPassed` | Contexto OriginalOnly del anchor satisface el mínimo de 3 LNs. |
| `RankPosition` | Entero positivo o null; preservar el valor, no sustituir null por cero ni recalcular el ranking. |
| `SelectedBeforeCap` | Conjunción de elegibilidad, según su constructor; no selección aleatoria ni garantía de rank. |
| `CurrentOpportunity` | Elegibilidad AND rank disponible AND rank ≤2, con cap congelado por parent. |
| `FirstExclusionGate` | Primer fallo en orden SourceLength → SourceContext → longitud legacy aplicable → AnchorSupport → AnchorContext → Ranking → Cap; `CurrentOpportunity` marca supervivencia. |

La máscara conserva todos los flags activos PASS/FAIL, longitud legacy INACTIVE, elegibilidad, rank disponible/no disponible y cap `WITHIN_CAP` / `OUTSIDE_CAP` / `NOT_EVALUABLE`.
Rank null implica cap `NOT_EVALUABLE`, nunca FAIL. Con rank presente pero elegibilidad false, el cap describe posición; no se declara que sea una exclusión alcanzada por un anchor elegible.
Separar esos casos de la exclusión efectiva de anchors elegibles con rank >2.
El rank se construye sobre anchors con contexto admisible y puede existir aunque el parent falle otros gates; esa correlación no se elimina ni se trata como experimento independiente.
Conservar el orden del primer fallo para reproducir el sentinel, sin adjudicarle toda la pérdida ni repartirla fraccionalmente entre gates.
No asumir que cambiar una condición conservaría ranks, separación entre anchors o cap.
Los flags se calculan en la configuración histórica AnchorSupported + OriginalOnly, ventana ±4 beats; son máscaras de esa ejecución, no universales de todos los defaults.

## 6. Métricas y salidas mínimas de P1.1

Sentinels establecidos, no objetivos de optimización:

| Medida | Valor / unidad |
|---|---|
| Charts científicos / archivos físicos registrados / objetos únicos | 11 / 12 / 50.836; provenance existente, sin inspección física nueva |
| Anchors / filas de gate audit | 22.162 / 22.162 |
| Relaciones completas / transiciones G1 | 16.881 / 16.881 |
| Oportunidades interiores / relaciones operacionales | 298 anchors / 288 relaciones |
| Soporte corregido total / operacional / no operacional | 2.116 / 7 / 2.109 relaciones |
| Relaciones por duración del parent: <3, [3,4), [4,8), ≥8 beats | 15.726 / 555 / 563 / 37; cortes históricos, sin tuning |
| Relación Contained / EqualEnd / Crossing | 5.617 / 3.093 / 8.171; clases estructurales, no ranking de utilidad |

Los estados exclusivos de relación son `JointUnique`, `JointAmongAlternatives`, `Contradiction`, `NoContext`; `AmbiguousIntegrity` u otro estado invalida la tabulación aceptada.
Soporte es la suma de los dos primeros. No sumar nuevamente «ambigüedad soportada» como quinta población.
`Contradiction` es contexto comparable sin matching joint, no un rename automático de `LocalMismatch` F1.

| Salida futura | Denominador, exclusividad y contenido |
|---|---|
| A — `population_reconciliation.csv` | Totales globales y por SHA/keymode, unidad explícita anchor o relación. Cada chart particiona su unidad; total global es un resumen, no otra población sumable. Reconciliar elegibles, rankeados, oportunidades y los cuatro estados/soporte. |
| B — `gate_mask_coverage.csv` | Para cada flag activo y PASS/FAIL, relaciones distintas y cuatro estados; soporte y tasa sobre relaciones de esa fila, con denominador explícito. PASS/FAIL son exclusivos dentro de cada gate; las filas de gates diferentes **se solapan y no se suman**. Registrar inactividad, elegibilidad y rank/cap como categorías separadas. |
| C — `overlapping_exclusions.csv` | Una clave exacta por combinación de todos los flags, elegibilidad, disponibilidad de rank y cap; cada relación aparece una vez. Celdas exclusivas que suman 16.881; incluir la combinación sin fallos. Reportar estados, soporte y operacionalidad, sin asignar causas únicas. |
| D — `coverage_strata.csv` | SHA, keymode, clase de relación y banda de duración original, cruzados con la combinación exacta de C y los cuatro estados. Partición exclusiva de relaciones; subtotales/márgenes identificados para impedir doble suma. Conteos enteros y soporte/denominador, sin pesos ni promedio no declarado entre charts. |
| E — `integrity_scope.json` | Inventario/hash de entradas, baseline, schemas/snapshots, contadores de joins, controles/sentinels esperados y observados, límites y outcome `VALID_OBSERVATIONAL_DESCRIPTION` o `BLOCKED_EVIDENCE_MISMATCH`. No cuenta una nueva población. |

Las tablas de soporte siempre usan relaciones, no anchors. A conserva anchors sin relación y no les inventa estado de soporte.
La banda usa `ParentEndBeat - ParentStartBeat` decimal persistido, sin snap, tolerancia, redondeo ms→beats ni nueva lectura del mapa.
Si un estrato no es recuperable de la evidencia fijada, registrar el campo faltante y detener su tabla obligatoria; no sustituirlo por proxies.
Los cruces globales y por chart deben reconciliar los mismos conjuntos; no añadir una segunda copia física como réplica estadística.
Un checksum final de las cinco salidas permitiría revisar sus bytes; no requiere librerías de visualización ni un framework de reporting.

## 7. Controles de integridad y condiciones de parada

P1.1 comprobará antes de producir distribuciones aceptadas:

- Evidencia requerida presente con los hashes fijados; checksums sin archivos externos, repetidos o faltantes; schema/provenance compatibles.
- Igualdad de conjuntos SHA y keymodes 4K/7K/10K; fingerprints e IDs locales sin colisiones de join entre charts.
- Cero relaciones/transiciones duplicadas o sin pareja; cero anchors/gates ambiguos; conjuntos y cardinalidades completos.
- Concordancia de estado/soporte, operacionalidad, elegibilidad derivada, rank/cap y primer fallo según código; longitud legacy inactiva siempre true.
- Reconciliación de todos los sentinels anteriores y de los CSV públicos del baseline; attrition ordenado no se usará como máscara completa.
- Sentinel histórico de anchors primero excluidos: SourceLength 20.076; SourceContext 185; AnchorSupport 8; AnchorContext 0; Cap 1.595; oportunidades 298.
- Evidencia original-only y ausencia de mezcla con objetos sintéticos; no tratar flags/ceros antiguos de holdout como soporte temporal corregido.
- Integridad exploratoria declarada sin fallos; ninguna ruta que requiera reconstruir evidencia, leer C11 o ejecutar ciencia.

Ante evidencia ausente, hash/identidad no reconciliable, pérdida/duplicación de relaciones, discrepancia de 16.881, soporte/operacionalidad divergente o semántica de máscara no interpretable: **STOP y documentar la discrepancia**.
Una explicación propuesta no autoriza corregir datos, cambiar sentinels, relajar la definición o continuar silenciosamente; se requiere revisión humana antes de reanudar.
Si hiciera falta C11, un evaluator u otra autoridad: STOP; no buscar otra carpeta ni regenerar artifacts.
Un archivo de diagnóstico incompleto nunca se presentará como distribución científica aceptada.

## 8. Interpretación y ownership

Las combinaciones exactas permiten describir dónde queda el soporte ya conocido; las incidencias marginales no identifican efecto causal ni pérdidas aditivas por gate.
Window, duración/contexto y mínimo de anchors conservan `LEGACY_UNRESOLVED`; cap=2 conserva su clasificación provisional `INTENSITY_OR_CAPACITY_CANDIDATE`, sin recomendar un valor.
Relacionar cualquier hipótesis estilística con el audit y la evidencia; si no puede justificarse ownership, declararlo no identificado.
Original-only, holdout, provenance y restricciones estructurales declaradas no se relajan para aumentar cobertura; HardValidity no se compensa con soporte.
Los 2.109 supports excluidos no son 2.109 oportunidades generativas válidas, notas nuevas ni utilidad humana demostrada.
No hay inferencia poblacional externa, selección aprendida, certificación conductual, promoción o determinismo de dos pasadas; C11 es desarrollo.
Los siete supervivientes siguen siendo una subpregunta P3, no el universo ni una muestra representativa de P1.

## 9. Frontera de ejecución propuesta y autorización restante

P1.1 requerirá autorización humana separada tras revisar este documento y fijar baseline, entradas y un destino nuevo fuera de corpus/autoridad protegida.
Su alcance propuesto es leer únicamente los artifacts existentes nombrados y los sentinels públicos, validar el join y tabular A–E sin ejecutar algoritmos científicos ni cambiar donors.
Un cálculo acotado sobre JSON/CSV persistidos sería suficiente; este documento no autoriza implementarlo ni crea otro analyzer/framework.
No accederá a CorpusRoot, Songs, bindings, receipts, authority-state o ExecutionRoot; tampoco invocará rutas oficiales/exploratorias, engine, RNG o parsing de `.osu`.
No modificará inputs ni contratos, defaults, policy, conclusiones históricas o `PROJECT_STATE.json`.
Falta ejecutar, bajo esa autorización futura, la validación completa de los artifacts y la tabulación/revisión de ownership; P1.0 solo inspeccionó definiciones y comprobó hashes de tres entradas existentes.
No se calculó ninguna distribución nueva de soporte por gates durante P1.0. Sin staging, commit ni push; detenerse para revisión independiente.
