# P3.B.0 — LN–LN Relationship Alternatives

**PRERREGISTRO DOCUMENTAL PARA REVISIÓN INDEPENDIENTE. P3.B.1 NOT AUTHORIZED.**

## 1. Alcance, baseline y pregunta

Baseline: `main == origin/main == 4917ac75b2e2d8e6ee14814d334c0d584eb425c2`; árbol tracked inicialmente limpio e index vacío. P3.A.0 está publicado en ese commit. Los artifacts locales P1.1/P2.1/P3.A.1 se conservan; no son informes tracked nuevos ni recertificación oficial.
Esta tarea solo diseña investigación y refina el [tracker](../ROADMAP.md). No cambia [PROJECT_STATE](PROJECT_STATE.json), autoridad, contratos, defaults ni ciencia histórica.

> Dada una relación LN original parent–anchor–witness y su contexto independiente chart-local corregido, ¿qué alternativas exactas siguen soportadas, cómo difieren espacial y temporalmente y qué puede identificarse sin relajar elegibilidad ni inventar preferencias de selección?

Es una pregunta descriptiva. No decide qué generar, insertar, cortar o trasladar; no estudia relaciones tap-only, retriggers ni quantization. Soporte, preferencia, legalidad de placement y utilidad humana conservan autoridades diferentes.

## 2. Nueva subdivisión de P3

Esta es una refinación de planificación posterior, no una redefinición de los experimentos históricos ni autorización para ejecutarlos.

| Línea | Objeto y estado |
|---|---|
| P3.A — Head completion / lane-type alternatives | Línea observacional completada: identidad exacta `(lane, TapHead \| LongNoteHead)`, contexto, competencia, unique-correct/unique-wrong y abstención. Incluye evidencia pertinente a heads Rice–Rice; no fue exclusivamente Rice ni un modelo temporal Rice–Rice completo. |
| P3.B — LN–LN Relationship Alternatives | P3.B.0 es la tarea documental actual; P3.B.1 no autorizado y condicionado a evidencia corregida completa. |
| P3.C — Mixed Rice–LN Relationships | Futuro diseño propio: taps frente a heads LN, ocupación sostenida, releases y hechos temporales originales. Un chord mixto no demuestra la relación temporal completa. No autorizado. |
| P3.D — Cross-Family Evidence Synthesis | Comparación posterior entre A/B/C manteniendo poblaciones, denominadores y holdouts; no selector universal ni nuevo modelo de estilo. No autorizado. |

[P3.A.0](RESEARCH_P3_A_LANE_TYPE_ALTERNATIVES_DESIGN.md) conserva íntegramente su pregunta. P3.A.1 fue reportado localmente `VALID_OBSERVATIONAL_DESCRIPTION`: 40.360 targets, 322.880 target×view observations, 249.202 resoluciones F1 candidate-centric y 55 controles; dos proyecciones científicas offline byte-identical. Aquí se verifica integridad de sus salidas, no se repite su procesamiento ni se publica otro cierre histórico.
P4 conserva articulación/gaps/retriggers; P5 densidad/probabilidad/intensidad; P6 composición/validez conjunta/budgets; P7 su condición de ground truth independiente. Ver [dependencias](RESEARCH_POST_LANE0_QUESTION_DEPENDENCY_MAP.md).

## 3. Evidencia establecida y sus denominadores

Referencias: [P1.0](RESEARCH_P1_COVERAGE_ATTRIBUTION_PREREGISTRATION.md), [P2.0](RESEARCH_P2_COMPARABLE_CONTEXT_DESIGN.md), [G1.0](PHASE_G1_0_INTERIOR_RELATION_FEASIBILITY_REPORT.md), [LANE.0 histórico](PHASE_LANE_0_FEASIBILITY_REPORT.md), [corrección future-held](PHASE_LANE_0_FUTURE_HELD_REMEDIATION_ADDENDUM.md) y [decision audit](BEHAVIOR_DECISION_AUDIT.md).
La referencia de soporte actual es P2.1 y el exploratorio corregido, no los donors históricos G1.0/LANE.0. Los cierres anteriores mantienen sus conclusiones y límites.

| Unidad / población | Sentinel establecido; no distribución nueva |
|---|---|
| Archivos físicos / contenidos chart únicos / objetos originales | 12 / 11 / 50.836; un contenido duplicado no constituye otro chart científico |
| LNs originales / anchors estructurales / relaciones completas | 12.554 / 22.162 / 16.881 |
| Relaciones Contained / EqualEnd / Crossing | 5.617 / 3.093 / 8.171; partición de 16.881 |
| Estados corregidos JointUnique / JointAmongAlternatives / Contradiction / NoContext | 177 / 1.939 / 4.947 / 9.818; partición de 16.881 |
| Contexto comparable / soporte independiente | 7.063 / 2.116; comparable = Unique + AmongAlternatives + Contradiction; soporte = Unique + AmongAlternatives |
| Relaciones operacionales / operacional soportado | 288 / 7; seis Kikuo y una Spring, todas 7K |
| NoContext SELF_ONLY_QUERY_BUCKET / OTHER_QUERY_MEMBERS_ALL_EXCLUDED | 2.869 / 6.949; partición observacional de 9.818, no diagnóstico de holdout defectuoso |

La población primaria P3.B incluye las 16.881 occurrences, no solo las siete supervivientes ni las 1.939 ambiguas soportadas. Los 22.162 anchors y las oportunidades legacy son otras unidades.
C11 es un corpus de desarrollo deliberadamente curado y heterogéneo, con charts seleccionados por sus LNs. La proporción LN no demuestra cobertura G1, contexto independiente ni efecto causal; no se fijan umbrales «LN-rich» ni se generaliza a osu!mania.
El exploratorio existente fue una pasada, original-only, sin RNG ni cambio conductual y `officialRecertification=false`; no prueba determinismo de dos pasadas ni promoción.

## 4. Unidades e identidad verificable

| Unidad | Identidad y distinción obligatoria |
|---|---|
| Parent LN | `(chart SHA, ParentLongNoteId)`; inicio/fin y duración propios. |
| Anchor estructural | `(chart SHA, AnchorId)`; parent, tiempo ms/beat, AnchorKind y heads/releases originales que lo soportan. Release-only no implica relación completa. |
| Witness LN original | `(chart SHA, WitnessLongNoteId)`; debe tener head en el anchor de la occurrence. No es una LN sintética propuesta. |
| Occurrence completa | `(chart SHA, OccurrenceId)` enlaza exactamente parent–anchor–witness; varias occurrences pueden compartir objeto o anchor. |
| Query corregida / target | Familia G1InteriorSpatial, chart SHA, keymode, QuerySignature y occurrence; no unir solo por nombre de canción ni por ID local. |
| Donor elegible | Occurrence original completa en el mismo bucket, tras todos los holdouts corregidos respecto del target concreto. |
| Firma temporal / espacial / joint | Hechos exactos del mismo donor; distinguir bytes canónicos de columnas de interpretación. |
| Alternativas soportadas | Set query/target-local de firmas joint distintas de donors elegibles; provenance target→firma→donor explícita. No mezclar sets de vistas. |
| Estado de soporte | Clasificación del target bajo ese set; no preference score ni autorización generativa. |
| Oportunidad operacional | Anchor seleccionado bajo máscaras legacy; distinguir eligibility, ranking, cap y relaciones asociadas. |

El SHA de contenido del chart y el fingerprint G1 son identidades distintas: conservar el bridge uno-a-uno ya validado en P1/P2 antes de unir occurrences. GroupId/EventId G1 materializan el anchor, no una identidad global.
Duración del parent ≠ duración del witness; AnchorTime ≠ WitnessEndTime. SameLane y geometría válida sobre la lane original tras holdout no demuestran validez en una lane alternativa ni preferencia estilística.

## 5. Compatibilidad exacta de queries y resultados

Definiciones inspeccionadas, sin ejecución: [InteriorRelationFeasibilityResearch](../src/ManiaAddNotesLab.Core/InteriorRelationFeasibilityResearch.cs), `BuildG1Occurrences` y `Lane0SpatialResearch` en [Lane0FeasibilityRunner](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs), y [Lane0G1Transition / corrective evaluator](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveEvaluationRunner.cs).
Sea `D` el formateo decimal canónico de esas implementaciones; conservar su precisión y representación, enum y booleano originales, sin rounding ni normalización nueva.

| Identidad | Definición existente |
|---|---|
| Query G1.0 | `K:{keys}\|PD:{D(parentDurationBeats)}\|AO:{D(anchorBeat-parentStartBeat)}\|AK:{(int)anchorKind}` |
| Temporal G1.0 = T | `R:{relation}\|D:{D(witnessEndBeat-witnessStartBeat)}\|O:{D(witnessEndBeat-parentEndBeat)}` |
| Query LANE.0 G1 | `{G1Query}\|PL:{ParentLane}`, con bucket adicional por familia/chart/keymode |
| Spatial LANE.0 = S | `WL:{WitnessLane}\|DP:{WitnessLane-ParentLane}\|SL:{SameLane}` |
| Joint LANE.0 = J | `{T}\|{S}`, en ese orden; una occurrence original completa aporta ambos componentes |

La duración desde anchor corresponde a la LN witness cuyo head está allí. Contained/EqualEnd/Crossing compara witness end beat con parent end beat mediante `<`, `==`, `>`; no aproximaciones.
AnchorId se construye como `{ParentLongNoteId}-A{AnchorTime}-B{D(AnchorBeat)}`. Conservar además los tiempos ms y beats originales, sin inferir intención latente desde ninguno.
G1.0 temporal no permite inferir alternativas de lane. Añadir parent lane cambia el bucket; no trasladar soporte entre estas queries como si fueran equivalentes.
No introducir mirror, traducción, normalización cross-keymode, similarity thresholds ni un producto cartesiano T×S. Un donor con T y otro con S no soportan J.

## 6. Holdout y estados corregidos que se preservan

`EvaluateAll` separa familia/chart/keymode/query exacta. El auditor excluye target o solapamiento de sus ObservationIds, target group, mismo parent G1, release endpoint compartido y same event.
Excluye donor con `AnchorTime >= target.AnchorTime`; también cualquier donor cuyos ObservationIds intersecten FutureHeldObservationIds del target. El builder corregido incluye identidades de relaciones en anchors simultáneos/futuros, no solo el witness inmediato.
Rechaza teaching sintético, cross-chart, composición artificial, ObservationIds duplicados e identidad incompleta/mispaired. No suprimir reglas por perder cobertura ni volver a AnchorTime nulo/future-held vacío históricos.
Los motivos se solapan: `UniqueExcluded` cuenta una vez cada donor excluido; `TemporalExclusion + FutureHeldIdentityExclusion - BothTemporalAndIdentity = UniqueFutureHeldExcluded`. `Eligible + UniqueExcluded = DonorsConsidered`, incluyendo el propio target entre los considerados.
Campos de transición persistidos describen contadores; no constituyen flags exhaustivos por pareja target/donor. La diferencia fuera de la unión temporal/identity no identifica una causa musical ni una razón exclusiva parent/release.

| Estado exclusivo del target | Definición con E = donors elegibles y A = firmas joint distintas en E |
|---|---|
| NoContext | E vacío. |
| Contradiction | E no vacío y cero donors con J del target. |
| JointUnique | Hay matching J y cardinalidad de A = 1. |
| JointAmongAlternatives | Hay matching J y cardinalidad de A > 1. |

`AmbiguousIntegrity` es fallo de integridad/STOP, no quinta población científica aceptable. «No identificable» es disponibilidad del dato, no reclasificación de uno de los cuatro estados persistidos.
Donors, exposiciones repetidas target×donor, firmas distintas y targets son denominadores diferentes; ninguna frecuencia se convierte en probabilidad o muestra independiente de mappers.

## 7. Inventario de factibilidad: metadatos y schemas existentes

Inspección acotada: manifests, pequeños integrity records, encabezados CSV y fragmentos de schema; no censo nuevo, parseo completo de details, regeneración de firmas ni lectura `.osu`.
Los cuatro directorios siguientes existen localmente; su presencia no se presume en otros checkouts. Las identidades siguientes son SHA-256 de manifests de salidas, no identidades del engine ni del corpus.

| Fuente local | Evidencia inspeccionada y compatibilidad |
|---|---|
| `.artifacts/p1-coverage-observational-01/` | 6 salidas verificadas contra manifest `F6BBD862B32DC50D687534224EBDAADE4DA4CC3DB013154FA6478209D7AE3C77`; bridge chart/occurrence/anchor y máscaras documentadas. |
| `.artifacts/p2-comparable-context-observational-01/` | 8 salidas verificadas; manifest `F4E3FD7FC4BD40A6E98148868801062496C2C926336732BA52F2A11B75EE45F2`. P2.1 reporta 54 controles y estados corregidos compatibles, sin full alternatives. |
| `.artifacts/lane0-exploratory-review-01/` | JSON y headers de transiciones/casos/chart summaries presentes. Schema corregido compatible según P1/P2; una pasada no oficial. Transiciones: estados, IDs de target/grupo y conteos; no accepted donor IDs ni firmas completas. |
| `.artifacts/g1_0/g1_0_detail.json` | Presente (145.681.511 bytes); schema original de anchors, CompleteRelations, CurrentGateAudit y holdouts históricos. Hechos originales aprovechables vía bridge revisado; soporte/donors históricos no equivalentes al corregido. |

P3.A.1 también se conserva: manifest `561739D2634BA6537AAE9F689570B0782D6363A5B139950D4F7A95EC6493843A`, 12 archivos cubiertos verificados. Sus sets de head completion no son sets G1 corregidos. No se procesaron sus grandes inputs.
Clases de disponibilidad: **1** persistido P2 corregido; **2** otro artifact corregido compatible; **3** solo evidencia histórica no equivalente para soporte; **4** requiere nueva evaluación/instrumentación/proyección autorizada; **5** no identificable con esta evidencia.

| Campo necesario | Clase y límite exacto |
|---|---|
| Chart SHA, keymode, target OccurrenceId y GroupId | 1/2; bridge SHA↔fingerprint validado en P1/P2, IDs locales originales en 3. |
| Parent, anchor, witness, tiempos y componentes temporales/espaciales originales | 3; CompleteRelations/StructuralAnchors los contienen. Son hechos del target, no provenance de soporte corregido. |
| Query corregida completa / joint exacta del target | No serializadas íntegramente en transiciones: 3 aporta QuerySignature temporal, RelationSignature y lanes; 4 para materializar su extensión exacta revisada. No se regeneran aquí. |
| Full competing joint signatures por target y su cardinalidad | 4; estado AmongAlternatives solo prueba pluralidad, no componentes ni número exacto. |
| Accepted donor occurrence IDs y target→firma→donor | 4; no presentes en salidas corregidas inspeccionadas. IDs de holdouts G1.0 (3) no los sustituyen. |
| Estados, matching/eligible/considered y exclusiones agregadas corregidas | 1/2 según salida; JSON Lane0G1Transition conserva Eligible/DonorsConsidered, CSV no todas esas columnas; P2 documenta reconciliación. |
| Flags completos por pareja target/donor y componentes de alternativas aceptadas | 4; no inferibles de contadores solapados. |
| Máscaras operacionales y enlaces anchor | CorrectedOperational en 2; CurrentGateAudit/anchors en 3 y bridge P1/P2. No reinterpretar SelectedBeforeCap como independencia o causa única. |
| Preferencia, mejor lane, naturalidad, intención temporal y generalización externa | 5; ni nueva exportación de donors ni counts resolverían estas preguntas. |

**Factibilidad: P3.B.1 completo NO es ejecutable como mera proyección offline de los artifacts corregidos inspeccionados.** Son suficientes para estados/denominadores y estructura original, insuficientes para alternativas/provenance corregida. No asumir otro artifact compatible no inspeccionado.
Reconstruir y filtrar donors desde el censo sería nueva evaluación de evidencia, aunque no leyera `.osu`; necesita autorización separada. No fabricar campos desde counts ni sustituirlos por holdouts antiguos.

## 8. Preguntas falsables y clasificación propuesta

- **Espacial:** ¿existen J elegibles con T idéntica y S diferente? Conservar witness lane absoluta, delta parent–witness y SameLane exactos; no equivaler representaciones absolutas y relativas.
- **Temporal/endpoint:** ¿existen J con S idéntica y T diferente? Separar duración witness, end offset y clase; release ms absoluto se conserva como hecho/provenance, no nuevo campo de matching entre tiempos absolutos distintos.
- **Joint:** para cada pareja target–alternativa clasificar exclusivamente identidad exacta, solo espacial, solo temporal o ambas diferencias, comparando T y S reales del mismo donor. Ninguna pareja se compone de marginales.
- **Topología del set:** presencia de esas diferencias puede solaparse dentro de un target; cardinalidades T/S/J separadas. No asignar una sola causa a un set con varias clases de diferencia.
- **Contexto:** ¿qué alternativas sobreviven todos los holdouts corregidos? Contradiction y NoContext se preservan, sin ampliar eligibility ni convertir exclusiones en defectos.
- **Chart/composición:** ¿cómo varían estructura y alternativas identificables entre los once charts? Atlas descriptivo con cero/NA; no estimación causal de proporción LN ni elección de chart ganador.

Una hipótesis de diferencia espacial se refuta si ningún par elegible la presenta; no se acepta desde AmongAlternatives agregado. Ausencia del campo requerido produce «no identificable», no una respuesta negativa artificial.

## 9. P3.B.1: salidas mínimas condicionadas a evidencia

En todas las tablas usar chart SHA, keymode, occurrence y query exacta; agregar solo con denominador explícito. NA significa dato no identificable o denominador cero, nunca cero soporte inferido.

| Salida | Unidad, población y denominador | IDs/campos; exclusividad; reconciliación y límite |
|---|---|---|
| A — LN alternative topology | Target×J aceptada, todas las relaciones; denominadores targets 16.881, targets identificables y J target-local distintos, separados. | Target/query/J/T/S, donor IDs; clases por pareja exclusivas, flags por set solapados. Set deduplicado = firmas de E; matching J reproduce estado. No selector ni lane legal inferida. |
| B — Corrected eligibility and support | Una fila por target; N relaciones del estrato, comparable y soporte explícitos, exposiciones consideradas/eligible en columnas distintas. | Estado, masks, anchor, conteos y flags por pareja adquiridos; cuatro estados exclusivos, razones solapadas. E+excluidos=considerados, matching≤E; reproducir P2, sin causas musicales inferidas. |
| C — LN relationship/endpoint structure | Occurrences originales y pares target×J en secciones separadas; N de cada sección/estrato, nunca objetos como denominador de relaciones. | Parent/witness IDs, beats/ms, T/S/J, clase y end offset; clases estructurales exclusivas, diferencias de componentes solapables. Sumar clases=16.881; contraste de extremos exacto, sin ground truth latente. |
| D — Per-chart LN atlas | Once chart SHA únicos, 4K/7K/10K; objetos, LNs, anchors, relaciones, estados y alternativas con sus propios denominadores. | Todos los charts y cero/NA explícitos, masks/operacional como márgenes. Márgenes recuperan A/B/C sin sumar doble vistas o donors. Composición descriptiva, no causal ni representativa global. |
| E — Integrity/provenance | Inventario de fuentes y joins, no nueva población científica. | Hash completo/schema/versión por fuente, bridge, target→J→donor y exclusiones; checks solapables. Unicidad, joins sin pérdidas, sentinels, controles y checksums deterministas. No evaluar preferencia/placement. |

No producir estas nuevas distribuciones en P3.B.0. Toda tabla futura debe indicar qué parte es repetición de estados persistidos, qué es adquisición nueva y qué queda no identificable.

## 10. Adquisición mínima futura y gate

Primero revisar cualquier artifact corregido adicional que aporte realmente E y firmas completas, con autorización y compatibilidad explícitas; no presumir su existencia.
Si no existe, la alternativa mínima es una exportación research-only separadamente autorizada de occurrences corregidas y de `Lane0Holdout.Leakage.Eligible`, ya disponibles durante `Lane0SpatialResearch`, sin reescribir algoritmos ni relajar holdouts.
Debe conservar por target la query/J/T/S originales y, por donor considerado, identidad completa, firmas de la misma occurrence, tiempos/observation IDs y flags de exclusión; así se puede auditar E y derivar A sin parejas artificiales.
Reutilizar builder/corrective evaluator existentes bajo una tarea de adquisición propia. Un censo persistido compatible podría evitar acceso físico; si no basta, cualquier cambio instrumental o acceso C11 requiere otra autorización y gate independiente. Nada de ello se implementa aquí.
La adquisición sería no oficial, read-only/original-only y RNG-free, sin placements ni cambio conductual. No reutilizar rutas oficiales ni receipts consumidos ni crear binding/authority-state.

Antes de P3.B.1 exigir conjuntamente:

1. Publicación y revisión independiente de P3.B.0; autorización humana específica de ejecución, independiente de este diseño.
2. Freeze de fuentes completas, schemas, SHA de inputs e implementación instrumental, separados de contratos/identidad del corpus; preservar snapshots históricos.
3. Prueba de equivalencia de semántica corregida y joins chart-local uno-a-uno; full J y accepted donor IDs disponibles, o adquisición aprobada y completada bajo su propio gate.
4. Sentinels de sección 3, estados P2, bridge de once charts, cero pérdidas/duplicados/joins huérfanos y cero integrity failures; no cambiar clasificación durante el análisis.
5. Controles sintéticos previos: marginal T en donor A y S en B no crean J; componentes mispaired/incompletos se rechazan; G1 temporal solo no prueba S; mezclar chart/keymode/query falla.
6. Controles target/group/parent/release/same-event, AnchorTime igual/futuro, future-held identity aun con donor anterior, sintético y ObservationIds duplicados; intersecciones no se suman como excluidos únicos.
7. Control de Contradiction frente a NoContext, doble occurrence de un witness sin inflar muestras, identificación exacta y ausencia de filtros a solo siete supervivientes. Cambiar orden de inputs no altera salidas científicas.
8. Recursos: streaming por chart/bucket, sin payloads históricos grandes simultáneos, ejecución secuencial y memoria total de trabajo ≤16 GiB; STOP si no puede respetarse, sin elevar límite automáticamente.
9. Provenance, conteos y checksums de outputs deterministas; repetir solo la proyección offline si se autoriza, sin atribuirle dos pasadas del evaluador. Revisión independiente antes de aceptar resultados.

Fallo de integridad, schema incompatible, datos faltantes o recursos insuficientes: STOP y descripción honesta del bloqueo; sin fallback, aproximación ni cambio de criterios para conseguir soporte.

## 11. Handoff y autorización

Siguiente acción: revisión independiente y eventual publicación del diseño/tracker. P3.B.1 sigue **NOT AUTHORIZED**; requiere evidencia completa corregida y autorización separada, no una promesa de ejecución offline inmediata.
Después se proponen P3.C.0 y P3.D con diseños propios. P4–P6 conservan dependencias/safety y P7 su gate externo; ninguna flecha autoriza una fase.
Este documento no abre una fase canónica, no reabre cierres históricos y no modifica corpus, evaluator, generator, política, contratos ni autoridad. No constituye recertificación o promoción.
