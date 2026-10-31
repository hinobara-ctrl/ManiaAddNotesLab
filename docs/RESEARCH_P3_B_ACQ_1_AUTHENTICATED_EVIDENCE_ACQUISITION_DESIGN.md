# P3.B.ACQ.1 — Authenticated Corrected LN–LN Evidence Acquisition

**PRERREGISTRO DOCUMENTAL ENMENDADO — READY_FOR_INDEPENDENT_DESIGN_AUDIT. Sin implementación, adquisición ni P3.B.1.**

## 1. Propósito, baseline y autoridad

Diseñar la procedencia, auditoría y entrega de evidencia corregida completa que requiere [P3.B.0](RESEARCH_P3_B_LN_RELATION_ALTERNATIVES_DESIGN.md), conservando el [projector ACQ.0 publicado](RESEARCH_P3_B_ACQUISITION_PREPARATION.md).
Baseline observado: `main == origin/main == b340ff350b4e426f2432ff1647a5f2fe5eb24cb0`, origin `https://github.com/hinobara-ctrl/ManiaAddNotesLab.git`, tracked limpio e index vacío. Seis untracked ajenos y artifacts ignorados se preservan.
[PROJECT_STATE](PROJECT_STATE.json) mantiene `LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE`, siguiente acción `NONE`, behaviorChange=false. El [tracker](../ROADMAP.md) es informativo; esta autorización solo cubre documentación.
ACQ.0 está publicado y preparado para revisión independiente: 53 tests focalizados y 1050 de regresión reportados por el humano bajo .NET 8; los 53 están incluidos en 1050. Esa evidencia no valida componentes todavía inexistentes de ACQ.2.
El receipt oficial LANE.0 sigue consumido. Este diseño no crea binding, receipt, authority-state, permiso de retry ni acceso a C11/Songs; tampoco sustituye una autorización de fuentes por un manifest técnico.

## 2. Sentinels y niveles de afirmación

| Población/unidad establecida | Valor a reconciliar en una futura adquisición, no medido aquí |
|---|---:|
| Charts científicos únicos / archivos físicos históricos | 11 / 12, un contenido duplicado |
| Objetos originales / LNs originales / anchors estructurales | 50.836 / 12.554 / 22.162 |
| Occurrences LN completas | 16.881 |
| JointUnique / JointAmongAlternatives / Contradiction / NoContext | 177 / 1.939 / 4.947 / 9.818 |
| Comparable / soporte independiente | 7.063 / 2.116 |
| Relaciones operacionales / operacional soportado | 288 / 7 |

La partición de estados suma 16.881; 177+1.939=2.116 y esos dos estados más 4.947=7.063. La adquisición futura conserva **todos** los targets, incluidos no soportados y NoContext, sin filtrar a siete supervivientes o 1.939 ambiguos.
Relaciones, objetos LN, anchors, oportunidades legacy, exposiciones target×donor, firmas distintas y placements tienen denominadores diferentes. Ni esta adquisición ni sus sentinels deciden preferencia, ranking, generación o utilidad humana.
Referencias: [P1](RESEARCH_P1_COVERAGE_ATTRIBUTION_PREREGISTRATION.md), [P2](RESEARCH_P2_COMPARABLE_CONTEXT_DESIGN.md), [mapa P1–P7](RESEARCH_POST_LANE0_QUESTION_DEPENDENCY_MAP.md), [G1.0](PHASE_G1_0_INTERIOR_RELATION_FEASIBILITY_REPORT.md), [LANE.0](PHASE_LANE_0_FEASIBILITY_REPORT.md) y [remediación future-held](PHASE_LANE_0_FUTURE_HELD_REMEDIATION_ADDENDUM.md). No se reabren sus cierres.

## 3. Inventario de fuentes realmente inspeccionadas

Solo archivos tracked relevantes, inventarios directos de las cinco familias conocidas, integrity records pequeños, manifests, headers CSV y prefijos de 2048 bytes de los dos JSON grandes. No se parsearon payloads occurrence-level completos, siguieron paths embebidos ni leyeron `.osu`.
No se afirma búsqueda exhaustiva de todo `.artifacts` ni de otros checkouts. Las fuentes siguientes existen aquí; un checkout sin ellas debe declarar esa dependencia, no regenerarlas automáticamente.

| Fuente / origen y versión | Identidad/provenance disponible | Datos y compatibilidad con ACQ.0 |
|---|---|---|
| `.artifacts/p1-coverage-observational-01/`, P1.1 offline no oficial, baseline `e8459fd…` | Integrity sin campo schema version explícito; modo `P1.1_EXISTING_EVIDENCE_ONLY`, script/inputs hashes, bridge SHA/fingerprint. Manifest de 6 archivos, M1 abajo. | CSV de máscaras/coverage; charts y conteos corregidos unidos a hechos originales. Sin objetos Lane0Holdout completos, E ni rechazados; no es entrada directa al projector. |
| `.artifacts/p2-comparable-context-observational-01/`, P2.1 offline no oficial, baseline `9355109…` | `p2.1-existing-evidence-context-atlas.1`, input hashes, bridge, controles; manifest M2 de 8 archivos. | Estados/counts corregidos y atlas; el header de contradiction_ambiguity menciona alternative_signatures/accepted_donor_identities, pero su disponibilidad está declarada ausente en P2. No convertir esas columnas de diagnóstico en conjuntos existentes. |
| `.artifacts/p3a-lane-type-alternatives-observational-01/`, local no oficial, baseline `4917ac7…` | `p3a.1-persisted-lane-type-projection.1`, input_snapshots, schema_compatibility e integrity; M3 de 12 archivos. | Alternativas de head completion D0/F1, no donors LN–LN corregidos. No transferir firmas/holdouts entre familias. |
| `.artifacts/lane0-exploratory-review-01/`, una pasada exploratoria no oficial | Wrapper sin versión propia explícita; science usa `lane-0-corrective-successor-evaluation.1`. M4 de 5 payloads, assembly SHA/referencias declarados en wrapper. | ChartId/keymode, OccurrenceId/GroupId, estados y counters corregidos. JSON 17.347.790 bytes y CSV transitions 4.658.668 bytes: schema Lane0G1Transition no guarda J/T/S completas ni E/rechazados. No es un Lane0Holdout serializado. |
| `.artifacts/g1_0/g1_0_detail.json`, G1.0 histórico shadow, no certificación corregida | 145.681.511 bytes; result schema `g1.0-interior-relation-feasibility-shadow.1` según productor; contract/snapshot/corpus históricos en prefijo. SHA de payload declarado en P1/P2: G1 abajo, no rehasheado aquí. | Original CompleteRelations/StructuralAnchors/CurrentGateAudit y fingerprint; holdouts temporales históricos no equivalentes al soporte joint espacial/temporal corregido. Estructura candidata a reutilización tras autenticación, no reemplazo de E corregido. |
| Manifest científico tracked y autoridad histórica de paths | `g1_gate_runtime_manifest.json` declara canonical SHA `AC28C73F65B7FC896E02046E9715C8A24156FBB9B200439657B6A6F0F3E81445`; autoridad histórica declara `DA86B97DA2E0309BE4C5FC035E54397846EA5B2DBA6989BDEDE4424939EDF884`. | Expectativas de identidad, no prueba de ubicación actual ni permiso de lectura. Se inspeccionaron metadatos tracked, sin seguir paths. Una futura autorización no oficial debe fijar su propio alcance exacto y preservar la duplicación física sin inventar roles PRIMARY/SECONDARY. |

SHA-256 de manifests exactos recomprobados en esta tarea (no hashes canónicos del corpus ni de implementación):

| ID | SHA-256 |
|---|---|
| M1 | `F6BBD862B32DC50D687534224EBDAADE4DA4CC3DB013154FA6478209D7AE3C77` |
| M2 | `F4E3FD7FC4BD40A6E98148868801062496C2C926336732BA52F2A11B75EE45F2` |
| M3 | `561739D2634BA6537AAE9F689570B0782D6363A5B139950D4F7A95EC6493843A` |
| M4 | `EBDADB029D790BABA8BA3F3130B8F3024A3F9F138B5E1B72FD926DE4035DF380` |
| G1, declarado por integrity P1/P2 | `B7FD508A61DB7955BCDFA355F6C2A1D5BCAC49505EBACA7BD9921FF2A381E991` |

Los hashes de manifests protegen identidad de esas listas, no autentican por sí solos al productor ni demuestran nuevamente la integridad de sus payloads. No se repitió el hashing de los 31 payloads previamente verificados ni se midieron distribuciones.

## 4. Disponibilidad por campo y decisión de reutilización

Clases exactas: `AVAILABLE_CORRECTED` (AC), `AVAILABLE_ORIGINAL_STRUCTURAL_ONLY` (OS), `HISTORICAL_NOT_EQUIVALENT` (HN), `REQUIRES_AUTHORIZED_ACQUISITION` (RA), `NOT_IDENTIFIABLE` (NI).

| Campo necesario | Clase / fuente y límite de confianza |
|---|---|
| Chart SHA, keymode, mapping SHA↔fingerprint | AC como metadata P1/P2 y referencias exploratorias; correspondencia autenticada fuente→bytes→fingerprint: RA. Un hash recibido no es prueba independiente. |
| Target OccurrenceId y GroupId, estado y counters | AC en transiciones exploratorias; validar payload completo contra un hash anclado externamente antes de confiar en él. P1/P2 conservan resúmenes/márgenes, no cada registro fuente. |
| Parent/anchor/witness, tiempos, beats, lanes, query temporal y RelationSignature | OS en G1.0; schema/source declarados. Confirmar identidad/autenticidad y joins antes de reutilizar. |
| Query espacial completa y J/T/S exactas de cada occurrence | Componentes OS y regla BuildG1Occurrences conocida; no están completos como evidencia corregida persistida. Materializarlos es RA, no proyección de counts ni trabajo de este diseño. |
| Corrected E, accepted donor IDs, alternativas target-local y matching provenance | RA; no hay colección completa compatible en los serializers/schemas inspeccionados. Holdouts G1.0: HN. P3.A pertenece a otra familia. |
| Identidades de todos los considerados/rechazados y razones solapadas | RA; Lane0LeakageAudit solo expone agregados y E. No se obtienen restando contadores. |
| Máscara operacional/legacy y enlace a anchors | OS en CurrentGateAudit; CorrectedOperational AC en exploratorio. Reconciliar, no redefinir eligibility/ranking/cap. |
| Witness preferido, selección estilística, intención latente y utilidad generativa | NI con estas fuentes; no son objetivos de adquisición. |

**Decisión de inventario: B — fuentes parcialmente suficientes.** El soporte corregido persistido sirve de referencia/reconciliación y hay hechos estructurales reutilizables; no se encontró una fuente corregida completa apta para alimentar ACQ.0 con autenticación y trace de rechazados. Esto se deduce de schemas/productores actuales, no solo de la conclusión previa P3.B.0.
No se declara C para toda la evidencia ni A para los campos ausentes. La mínima adición necesaria es adquirir el resultado corregido in-memory y evidencia individual adicional de Audit, usando estructura existente solo si supera el gate de procedencia; de lo contrario hará falta acceso fuente separado y autorizado. La enmienda de secciones 6–7 prioriza composición read-only de métodos existentes sobre hooks.

## 5. Contrato de identidad y autenticación propuesto

Todas las identidades criptográficas son SHA-256 completos de 64 hex; nunca comparar prefijos. Conservar por separado hashes de bytes de archivos, fingerprint semántico, árbol de implementación, schemas, invocation y package. Formato válido ≠ correspondencia probada.
El [fingerprint builder](../src/ManiaAddNotesLab.Core/MapperEvidenceProfile.cs) calcula `mapper-evidence-chart-v1` desde keymode, timing positivo ordenado y objetos originales con orden/Sequence/lane/type/start/end; no es SHA de bytes `.osu`. Dos contenidos no se deduplican por título, path o fingerprint.

| Enlace obligatorio | Responsable futuro y evidencia verificable |
|---|---|
| Autorización → fuente | Humano/revisor fija fuera del productor un manifest de inputs exactos, su SHA y alcance de lectura; sin glob, fallback ni discovery. Aprobar fuente no equivale a ejecutar. |
| Fuente → SHA científico | Validador de inputs lee exclusivamente bytes autorizados, los hashea contra el manifest científico de confianza y los congela sin TOCTOU. Doble ubicación conserva dos evidencias físicas; deduplicación solo después de validar ambas. |
| SHA → fingerprint | Parser/profile builder revisados procesan **esos mismos bytes**, no otra reapertura mutable; registrar parser/builder SHA, keymode, fingerprint y evidencia de ejecución observada. Si solo se usa un censo adoptado, exigir previamente un bridge externo autenticado; si falta, STOP, no heredar su claim. |
| Fingerprint → censo original | Validar payload/schema/implementation de censo y join estructural de sección 8; conservar digest del snapshot completo, no solo del summary. Un input antiguo auténtico puede aportar estructura sin legitimar su soporte HN. |
| Censo → Lane0Occurrence | Único BuildG1Occurrences corregido, false para modo histórico; ChartId/keymode explícitos, AnchorTime/FutureHeld presentes, query extendida y J del mismo witness. Registrar implementación/versión. |
| Occurrence → Holdout/E/decisiones | Único auditor corregido revisado, bucket exacto y tiempo requerido; el Holdout completo conserva autoridad. Diagnósticos singleton adicionales reutilizan ese mismo Audit y se reconcilian sin sustituir el resultado completo; no otro matching algorithm. |
| Holdout → J/donors exportados | ACQ.0 sin cambios: Project/WriteJsonLine reciben los objetos de esa ejecución; bridge validado por el caller. El bit CorrectedAcquisitionCertified del record sigue false. |
| Exportación → package aceptado | Verificador externo a la escritura reconcilia inputs, trace, estructura, records, hashes y productor observado; completion sellado solo después. Publicar el hash de completion por canal de confianza independiente del productor. |

Antes de iniciar: manifest inmutable de inputs y expectativas, autoridad humana referenciada, código/patch/schema revisados, Git HEAD real y tracked cleanliness, dependencias/build/runtime completos y límites de recursos. El manifest técnico no es receipt ni concesión de ejecución.
Un supervisor de confianza distinto del payload científico observa build e invocación: ejecutable/assemblies realmente cargados, hashes, runtime/config/deps, argumentos permitidos, input manifest hash e identidad de invocation; no aceptar WorkingDirectory o hashes declarados por el worker como prueba de procedencia.
Después: inputs/implementaciones invariantes, exit status, trace/records completos, reconciliación y hashes de outputs; el supervisor/revisor ancla el digest final por un canal que el productor no pueda reescribir. Un hash de attestation generado y autenticado solo por el mismo worker no cierra la cadena.
Modelo de confianza explícito: aprobación de fuentes y supervisor/host fiables; no protección criptográfica contra un administrador/OS malicioso. Sin observación externa o acceso autorizado a las fuentes, un revisor solo verifica coherencia/content identity, **no** procedencia auténtica completa.
Claims separados con referencias a evidencia: formato, consistencia, identidad de contenido, puente fuente→record, productor observado, trace reconciliado y corrección científica evaluada. No un único `Verified=true`; hashes o una firma no sustituyen revisión de semántica.
La futura autorización debe distinguir una evaluación corregida G1 de referencia sobre vocabularios completos y los diagnósticos adicionales singleton de sección 7.2, con sus números de llamadas/comparaciones explícitos; cero P3.B.1. No son proyección gratuita, recertificación ni dos pasadas oficiales. Dos serializaciones offline tampoco se presentan como dos pasadas científicas.

## 6. Trace de considered donors: política única y solapamientos

**Se requiere trace completo para aceptar los claims e integrity outputs P3.B.0.** Solo E autenticado podría servir a una descripción más estrecha de firmas aceptadas, pero no prueba ausencia de donors omitidos ni razones de NoContext/Contradiction. No se reduce ese alcance implícitamente; otra pregunta más estrecha necesitaría otro prerregistro.
Opción preferida condicional S: invocar [Lane0SpatialResearch.Audit](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs) sobre cada `{donor}` del vocabulario exacto que produjo el Holdout completo. Su origen se registra como `SINGLETON_AUDIT_REEVALUATION`, no como trace emitido durante el recorrido de referencia. El adapter copia resultados/counters del auditor sin decidir elegibilidad ni volver a codificar predicates.
No requiere hook ni cambio en Audit/Evaluate/EvaluateAll. La propuesta anterior de observer pasivo se conserva solo como opción H de comparación, no como necesidad automática. Cualquier fallo de diagnóstico/sink invalida la adquisición parcial; jamás modifica el Holdout de referencia para continuar.

| PairDecision propuesto, versión `p3b.pair-decision.1` | Contrato |
|---|---|
| Identidad | Invocation/policy/schema; chart SHA/keymode/family/query del target y donor, OccurrenceId de ambos, group/event/parent refs; claves chart-local completas. |
| Consideración | BucketId exacto y ordinal estable de visita en V; una fila singleton por cada elemento realmente considerado por la referencia, incluidas self y visitas rechazadas. No por combinación de todo el corpus; no fingir que es un log histórico previamente persistido. |
| Hechos usados | AnchorTime target/donor, comparación prior/equal/future, referencias ObservationIds/ReleaseEndpoint/FutureHeld y resultado/intersección de IDs con provenance. Valores originales compartidos por referencias, no copias sin identidad. |
| Flags | Counters singleton 0/1 de Target, TargetGroup, Parent, ReleaseEndpoint, SameEvent, TemporalExclusion, FutureHeldIdentityExclusion, BothTemporalAndIdentity, SyntheticTeaching, CrossChart, ArtificialComposition, DuplicateObservationIdentity, IncompleteOrMispairedIdentity; derivados de la única implementación, no un vector inferido desde agregados. |
| Bucket compatibility | FamilyMatches/KeymodeMatches/QueryMatches y si se evaluaron; caller normal agrupa antes de Audit. Cross-bucket records no visitados NO aparecen como exclusiones observadas. Pruebas de vocabulario mixto se etiquetan sintéticas. |
| Resultado | Eligible del singleton y UniqueExcluded 0/1, con cada counter original y enlace a E de referencia; ambos memberships deben coincidir. El estado/soporte científico sigue siendo el Holdout de V, no Evaluate de un singleton. |

Matiz obligatorio: Target combina `self` y un `else if` de ObservationIds solapados. Identidad target==donor distingue la rama self; solo para un no-self con Target=1 se informa overlap ejecutado. Para self, overlap es `NOT_EVALUATED_SELF_BRANCH`, no false ni otro incremento; los IDs crudos siguen disponibles. El vector de motivos **efectivamente computados por la política** queda completo, no la verdad de un predicate saltado ni causas musicales independientes.
IncompleteOrMispairedIdentity registra el predicate efectivo del auditor (CompleteIdentity, campos requeridos, IDs y tiempo), no una validación nueva de las cadenas T/S/J. Ese pairing más estricto lo comprueba el projector; no atribuir retroactivamente esa capacidad al counter del auditor.
Tiempo e IDs originales se conservan por referencias; resultado de intersección/temporalidad procede del counter singleton. No inventar IDs de intersección o hechos adicionales que Audit no devuelva: usar los arrays originales como evidencia auditables, sin otro selector ni inferencias desde su orden. Toda extensión diagnóstica adicional necesita alcance explícito.
Reconciliación por target: número de filas=DonorsConsidered; Eligible de trace=E exacto; rechazados únicos=UniqueExcluded; cada motivo coincide con su counter; temporal+identity−both=unión future-held, que puede ser menor que UniqueExcluded. Jamás sumar motivos para obtener rechazados únicos.
Malformación, referencia inexistente, flags sin hechos suficientes, trace incompleto, counter inconsistente o divergencia whole/singletons: invalidar package y STOP. El verificador reconcilia resultados de la misma política, no implementa un selector que la sustituya.

## 7. Identidades históricas y alternativa sin modificación

### 7.1. Matriz de dependencias verificadas

Archivo protegido F = `tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs`. Identidades completas, de algoritmos distintos:

- I = árbol normalizado de F: `2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9`.
- P = hash de texto normalizado de F: `76291A57A53D62EA336BAA4335FC6383533B11CAB5E62CAD6C49057FCCE911A2`.
- D = árbol de siete frozenDependencyFiles Phase 2: `D5931A815701C0FAB854B878373A8ED03F3E29BDEA17C98A428C7AF6B0F7023B`.
- H = snapshot histórico de harness v3: `1EFC2B824FAA6F0798C3FFA679FCA073939D88B2C751612C06BB75C240E96309`.

I coincide en WORKING y HEAD; P y D se recomputaron mediante lectura/hash, sin ejecutar auditor, tests ni scripts históricos. La normalización elimina BOM y convierte CRLF/CR→LF; tree hashea filas `path|fileHash` ordenadas y unidas por LF. No confundir P, I, SHA exacto de archivo o hash Git.

| Guard/contrato y fuente de expectativa | F / identidad esperada | Qué bytes comprueba realmente | Efecto si F cambia / preservación futura |
|---|---|---|---|
| [Counter Closure v3](lane_0_future_held_counter_closure_contract.json), [Program](../tools/DocConsistency/Program.cs):1674–1750 y [DocumentationStateGuard](../tools/DocConsistency/DocumentationStateGuard.cs):254–279 | RepairImplementationFiles={F}, I; contrato/state mantienen I y H. | DocConsistency recalcula I desde árbol **actual** y lo compara con constante, contrato y state. H se compara como snapshot declarado, no contra harness actual. | Cambio semántico o hook altera I y falla guard. S conserva F/I y no necesita migración; no refrescar contrato ni state. |
| [Successor Phase 2](lane_0_corrective_successor_execution_preparation_contract.json), Program:2065–2245 | FrozenDependencyFiles incluye F; contrato canónico `11F55A6770BA78F008A6690C88561C714CAF45BA15B96E472C0C80B219C4D5B6`, dependencia D. | Recalcula árbol de siete dependencias desde working tree y exige D, además de hashes separados science/harness/package. No es solo una referencia informativa. | F cambiado altera D y falla DocConsistency incluso si Counter Closure no existiera. S conserva todos los archivos del grupo. |
| [Runtime observer](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorIsolatedLauncher.cs):461–518 y [preparation](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorExecutionPreparation.cs):127–141 | Misma lista de dependencias, D del contrato Phase 2. | Observer hashea archivos del root observado; preparation rechaza mismatch en contexto runtime. Comprobación de código existente, ruta oficial **no invocada**. | Hook cambiaría identidad runtime/dependency. No reutilizar esta ruta/autoridad para adquirir; conservar dependencia y reutilizar solo semántica científica. |
| [IndependentLane0IdentityVerifier.ps1](../tools/IndependentLane0IdentityVerifier.ps1):53–105, con contrato v3 | I y H del contrato; también reusedDependencies por hash. | Hashea WORKING; calcula/reporta también blobs HEAD. **El exit de identidad compara WORKING**, no exige igualdad HEAD ni tracked cleanliness; HEAD es diagnóstico. | F cambiado en working falla I; si cambia solo commit y se restaura working, ese script por sí solo no autentica HEAD. Future caller debe observar HEAD/cleanliness aparte. No modificar script ni omitir sus resultados. |
| [Evaluator design](lane_0_corrective_evaluator_design_contract.json) y [Verify…Design](../tools/VerifyLane0CorrectiveEvaluatorDesign.ps1) | Instrument I declarado; `frozenDependencyHashes[F]`=P. | Script compara frozenDependencyHashes con hashes normalizados **working**. Declaración de instrumento y actual hash de dependencia son claims distintos. | F cambiado falla ese chequeo al ejecutarlo. Conservar F/P y no afirmar PASS de un script no ejecutado. |
| [Evaluator hardening](lane_0_corrective_evaluator_hardening_contract.json), [Verify…Hardening](../tools/VerifyLane0CorrectiveEvaluatorHardening.ps1) | I como referencia del instrumento; parent design/implementation/harness congelados. | Sus referencias parent se verifican vía blobs de `parentPublishedHead=d005534fc9b27827ebd3951368c3eb5eb714ee87`; no recalcula cada referencia parent desde working. Sí valida su propio sucesor working. | No clasificar I parent como un guard vivo adicional de F. Un commit nuevo no reescribe esos blobs históricos; preservarlos y mantener separado el contexto del script. |
| [Execution hardening](lane_0_corrective_execution_hardening_contract.json), [Verify…ExecutionPreparation](../tools/VerifyLane0CorrectiveExecutionPreparation.ps1): frozenFiles | RuntimeScientificFiles/frozenFiles incluyen F; expectativa es blob F del `baselinePublishedHead` contractual, no otro hash arbitrario. | Script compara working normalizado con ese commit; otros componentes hacen sus propios checks. No se ejecutó, tampoco sus consultas a binding. | F cambiado rompe igualdad respecto de baseline al usar ese verificador. Mantener F; no reutilizar autoridad histórica ni cambiar baseline para hacerlo pasar. |
| [Future-held hardening](lane_0_future_held_hardening_contract.json) y [preregistro correctivo](lane_0_corrective_evaluation_preregistration_contract.json) | F en listas; hardening anterior declara `63F8897F39370D41260CEF962E20F82D288F502EA0AEE8AB82C3C1088F92B82E`, preregistro posterior I. | Contratos históricos/identidades declaradas; no implica que cada snapshot viejo se compare hoy contra F vivo. Program conserva esos cierres y Counter Closure/Phase 2 ejercen las comparaciones actuales descritas arriba. | No exigir que F actual coincida simultáneamente con todas las versiones históricas. No modificar declaraciones ni renovar hashes. |
| Tests/csprojs y reports encontrados por búsqueda de F/I/P | Tests enlazan F o prueban drift de identidad; reports citan snapshots y ciencia. | Compilación/referencias/tests, no automáticamente guards independientes de bytes actuales. `DocumentationStateGuardTests.HistoricalRepairImplementationDriftRemainsDetectable` prueba el guard con fixtures; no se ejecutó aquí. | Cambiar F recompilaría lógica compartida; no se presume éxito/fracaso de tests sin correrlos. S reutiliza el mismo código sin cambios. |

Detalle del verificador independiente: su harness WORKING y HEAD hoy da `916907B06A1C8C10C9A7381CA58CDE7A56597C804ED10192CF5A5E106E8B9544`, distinto de H, por evolución posterior del harness que incluye DocConsistency/csproj. Es una discrepancia histórica ya presente, no causada por esta enmienda; con su lógica actual esa comparación no sería PASS en este checkout. Se inspeccionó el script y se calcularon identidades, **no se ejecutó ni se declara PASS global del script**. No alterar H, bypass ni confundirlo con la protección viva I que sí coincide. Cualquier reproducción completa del harness histórico requiere contexto/ref aprobado y reporte propio, no una reparación silenciosa de esta tarea.

### 7.2. Singleton Audit: prueba de descomposición a nivel de fuente

Candidato S, todavía no implementado/ejecutado: `Audit(target, new[] { donor }, requireTemporalIntegrity: true)` para cada visita del vocabulario V de referencia. Tipo/API ya existen; no nueva regla de exclusión.
Inspección de Audit, F:51–105: targetIds/releaseIds/futureIds se construyen una vez por llamada y solo se consultan; dentro de foreach, violations y temporal/identity son locales al donor. Los demás cambios son counters incrementales y Append a Eligible, nunca se leen para decidir un donor posterior.
No hay normalización de grupo, deduplicación global, dependencia de orden en los predicates ni estado cross-donor. `Distinct` afecta únicamente los IDs del donor actual. La elegibilidad depende del target fijo, donor actual y requireTemporalIntegrity; no de la cardinalidad de V.
Por eso, para entradas válidas/inmutables y ejecución completa sin excepción/overflow, cada visita aporta un vector de counters y una decisión aditivos. Esto es **argumento estático desde el código**, no evidencia de tests nuevos ni benchmark ni certificación C11.

V debe materializarse/congelarse una sola vez por bucket, con los mismos objetos y orden para referencia y diagnósticos; un IEnumerable con efectos laterales o que produzca valores distintos en otra enumeración queda fuera de la prueba. No reabrir fuentes ni modificar arrays entre recorridos.
Sea A=Audit(t,V,true), y A_i=Audit(t,[d_i],true), manteniendo V como **secuencia con multiplicidad**. Prerregistrar:

- A.DonorsConsidered=|V|=Σ A_i.DonorsConsidered; cada singleton considera exactamente uno.
- Para cada counter base, A.counter=Σ A_i.counter; Derived IntegrityFailures y UniqueFutureHeldExcluded se reconcilian mediante sus mismas fórmulas, con suma ancha validada para evitar overflow en el adapter.
- A.UniqueExcluded=Σ A_i.UniqueExcluded=número de visitas rechazadas; motivos solapados no se suman como visitas. BothTemporalAndIdentity conserva la intersección por visita.
- A.Eligible es la concatenación ordenada de los A_i.Eligible, conservando **los mismos objetos/campos y multiplicidad**, no un set que borre duplicados. Cada A_i tiene cero o un donor.
- V debe ser el bucket exacto `(Family,ChartId,KeyCount,QuerySignature)` que usa EvaluateAll; ordenar como la referencia por OccurrenceId ordinal. Donors fuera de V son **NOT_CONSIDERED_OTHER_BUCKET**, no rechazados observados.
- En adquisición, A se toma de `holdout.Leakage` del **Evaluate(t,V,true)** existente; no se repite un whole Audit innecesario. Se conserva sin cambios el Holdout de V y se exige igualdad del resumen singleton con A; nunca se reemplaza/repara con el resumen.

No usar Evaluate(t,[donor]) para estados individuales: Contradiction/NoContext/JointUnique/JointAmongAlternatives, matching y alternatives siguen siendo del Holdout completo, construido por el evaluator existente. ACQ.0 recibe ese mismo Holdout y E original.
Counters de singleton dan la totalidad de motivos computados por Audit para esa pareja, incluidas razones solapadas; no son causalidad musical ni predicates extra que Audit no ejecutó. Target self/overlap sigue la convención explícita de sección 6, y mispairing T/S/J lo valida ACQ.0, no un counter nuevo.
Duplicado de donor en V: se visita/cuenta dos veces tanto en A como en los A_i; el adapter no lo elimina. Una referencia científica duplicada invalida después el package/projector según su contrato, conservando diagnóstico. Occurrences distintas con el mismo J son soporte repetido legítimo, no duplicados de identidad.
Null/default/malformed data pueden lanzar excepciones en la referencia o después de un prefijo singleton: un prefix válido no equivale a A completo y no puede sellarse. Si la referencia devuelve AmbiguousIntegrity o cualquier comparación discrepa, STOP; no publicar un estado aceptado. No se promete igualdad de tiempos de fallo o asignaciones entre llamadas.

Clasificación: **PREFERRED_IF_EQUIVALENCE_AND_RESOURCES_PASS**. Resuelve el bloqueo de bytes para la opción preferida, no demuestra aún equivalencia empírica/practicidad. El hook H permanece bloqueado por I/D; no se necesita migrarlo para probar S.

## 8. Puente estructural parent–anchor–witness

Fuente: [InteriorRelationFeasibilityResearch](../src/ManiaAddNotesLab.Core/InteriorRelationFeasibilityResearch.cs), CompleteRelations/StructuralAnchors/CurrentGateAudit; semántica de IDs y fingerprint del profile builder. No usar InteriorRelationHoldout histórico para atribuir soporte nuevo.

| Join / campo | Regla de asociación y validación futura |
|---|---|
| Chart | SHA científico verificado ↔ fingerprint G1 ↔ keymode; no filename/title como clave. Mantener índice original de objetos/Sequence, sin reorder que cambie fingerprint. |
| Occurrence | `(chartSHA, OccurrenceId)` único enlaza censo y Lane0Occurrence; todas las occurrences del censo deben tener un target proyectado. |
| Parent y witness | ParentLongNoteId/WitnessLongNoteId explícitos del censo hacia originales tipados LN en ese chart; nunca deducir witness por posición en ObservationIds. |
| Anchor | AnchorId existente, parent, AnchorTime/AnchorBeat, AnchorKind y HeadWitnessIds/ReleaseWitnessIds; GroupId/EventId G1 referencian ese anchor. Witness head en el anchor; release-only no inventa un hijo LN. |
| Duración/endpoints | ParentStartTime/EndTime, ParentStartBeat/EndBeat; witness start=AnchorTime/AnchorBeat porque el censo exige su head allí; validar contra el objeto original si se adopta ese enlace. WitnessEndTime/Beat explícitos. |
| Relación/espacio | RelationClass, ParentLane, WitnessLane, SameLane, DurationFromAnchorBeats y OffsetFromParentEndBeats del censo. T conserva clase/duración/end offset; S conserva lane/delta/same-lane; J pertenece al mismo witness. |
| Operacional | CurrentGateAudit→AnchorId y CorrectedOperational existente como margen de reconciliación, no filtro del universo ni cambio de legacy masks. |

Conservar beats decimales exactos y ms enteros como hechos distintos; no quantization, rounding, mirror ni pooling cross-keymode. No reconstruir extremos ms solo desde strings de beats.
Validar claves únicas, cobertura total, igualdad de fingerprints/keymodes y campos compartidos; orphan, duplicate, ambiguous join, parent/witness no LN, anchor head ausente o endpoint inconsistente: STOP. Varias occurrences legítimas pueden compartir un original/anchor; no deduplicarlas como si fueran el mismo claim.
Si se usa censo persistido auténtico, recomputar solo su enlace/validaciones aprobadas; producir queries/donors nuevos con lógica corregida requiere autorización de evaluación. Si falta autenticación de estructura original, no se salva con un hash de la exportación.

## 9. Flujo y package mínimo propuesto

Autorización externa + manifest anclado → validar/snapshot inputs autorizados → autenticar SHA/fingerprint/censo → BuildG1Occurrences corregido → bucket V exacto → Evaluate(t,V,true) de referencia → Audit(t,[d],true) por cada visita de V → reconciliar A_i con Holdout.Leakage → ACQ.0 sobre el Holdout original → verificación y completion sellado.
No llamar EvaluateScience completo del successor para esta tarea G1: además ejecuta RICE y la rama histórica. El caller futuro reutiliza únicamente los métodos G1 corregidos que ese código comparte; no llama rutas oficiales ni utiliza reproduceHistoricalDefect=true.

Cinco archivos lógicos versionados, todos **propuestos, no creados**:

| Archivo propuesto | Owner / schema y contenido mínimo |
|---|---|
| `source_manifest.json` | Aprobador + supervisor; `p3b.auth-acq-source.1`: inputs exactos, SHA de bytes y referencias externas, bridge, schemas/código/build/runtime/invocation observados, expectativas y límites. Inmutable y aprobado antes de ciencia; sin permiso implícito ni autoautenticación. |
| `structure.jsonl` | Caller original-only; `p3b.auth-acq-structure.1`: chart/header, anchors, parent/witness/occurrence y legacy masks con claves y datos de sección 8, source/census digest refs. Evidencia original separada de soporte. Cuando se necesite recalcular fingerprint, referenciar un snapshot original completo autorizado; este censo parcial no sustituye todos los objetos/timings del fingerprint. |
| `targets.jsonl` | Projector ACQ.0 sin cambios; `p3b.ln-alternative-acquisition.1`: un TargetAcquisitionRecord por relación, donors y J con referencias. Cubre B/C del package lógico sin otra copia separada de alternativas. Bit de certificación false preservado. |
| `pairs.jsonl` | Adapter S condicional; `p3b.pair-decision.1`, origen `SINGLETON_AUDIT_REEVALUATION`: cada visita de V con counters/decisión retornados por Audit singleton, refs y ordinal de visita. Completo obligatorio, reconciliado con la referencia, no log fingido del primer recorrido. |
| `completion.json` | Verificador + supervisor/revisor externo; `p3b.auth-acq-completion.1`: estado COMPLETE/INVALID, hashes y tamaños exactos de los otros cuatro archivos, schemas, invocation, reconciliaciones/recursos y claims de autenticación separados. No contiene su propio hash. |

Source manifest exige SHA completos de parser, fingerprint builder, censo, builder/auditor corregidos intactos y projector, más nueva identidad del adapter, assemblies realmente usados, dependencias, compile flags y snapshot de inputs. Schema version identifica formato; SHA de código identifica implementación: ninguno sustituye al otro. Declarar modelo de llamadas de sección 11 y autorización expresa de diagnósticos S.
Encoding propuesto UTF-8 sin BOM, LF, campos definidos por schema y claves de mapas ordenadas ordinalmente; sin campos desconocidos, duplicados o timestamps variables en records científicos. Hash siempre de bytes exactos: sin canonicalizar ni normalizar el contenido original.
Serialización de metadata queda congelada mediante serializer/schema revisados; decimales estructurales en representación exacta invariante del productor, sin pérdida de escala/valor ni conversión a double; signatures originales opacas. Para manifiestos externos basta hashear esos bytes exactos aprobados, no inventar un algoritmo canónico intercambiable con contratos históricos.
Package identity = SHA exacto de completion, anclado externamente después; completion hashea los cuatro payloads, que referencian el source manifest. DAG sin identidad autorreferente. Los hashes garantizan content identity; autenticación requiere además la observación/raíz de confianza de sección 5.

## 10. Determinismo y escritura fail-closed

Orden futuro: SHA científico ordinal completo → keymode → familia/query exacta ordinal → OccurrenceId target ordinal → donor OccurrenceId ordinal → J y referencias ordinales. Deduplicar científicos solo por SHA validado, preservando evidencias de las dos ubicaciones físicas; no alterar strings o arrays originales para forzar equivalencia.
Cada entrada de stream se escribe una vez; duplicate target key, donor ref repetida, target faltante o fila pairs faltante invalidan todo el package. No fusionar targets ni aceptar totals de archivos parciales.
Output root nuevo, no existente, explícitamente autorizado y fuera de corpus/autoridad/protected outputs; creación exclusiva y prohibición de overwrite. Staging de investigación `.partial` en el mismo volumen, nombres de invocation frescos; nunca limpiar/reusar para aparentar una ejecución nueva.
Cerrar/flush de streams, comprobar lectura completa/framing/hashes/joins/totales antes de producir completion con CreateNew; flush durable cuando el filesystem lo soporte y rename sin reemplazo solo después. Exigir filesystem local con semántica revisada, sin depender de rename cross-volume o sincronización cloud.
Una caída puede dejar staging o incluso payloads movidos: aceptación exige inventario exacto, completion completo y hash externo anclado, no existencia del directorio ni una propiedad Completed aislada. Sin garantías absolutas de atomicidad ante power loss: verificar por readback; cualquier duda conserva estado incompleto y rechaza aceptación.
IO error, sink exception o agotamiento de recursos: preservar evidencia parcial como inválida, no generar seal válido ni reintentar ciencia automáticamente. No cambia el estado consumido de ninguna ejecución oficial: es otro contexto no oficial con autorización independiente, no un receipt alternativo.
Una repetición offline de serialización podría autorizarse sobre evidencia ya autenticada para comparar bytes; no es otra pasada científica ni permiso para volver a consultar el corpus.

## 11. Recursos: cantidades medibles y desconocidos

Límite futuro total: **16 GiB**, incluyendo evaluación, snapshot/parseo, index future-held, proyección, trace, buffers, verificador y otros procesos del job. Sequential charts y buckets; sin grafo de pairs del corpus completo en memoria.
Sea n_b el número de occurrences del bucket exacto b: el recorrido actual considera n_b donors para cada uno de n_b targets, incluido self; pairs P=Σ_b n_b². Es modelo del loop, no conteo medido aquí. Aceptados E_t ≤ n_b; A_t=J distintas ≤ E_t.
Con S y referencia streaming, N=Σ_b n_b llamadas Evaluate de vocabulario completo realizan P comparaciones Audit; se añaden **P llamadas Audit singleton y otras P comparaciones**: 2P comparaciones de esos recorridos, no 2× tiempo demostrado ni dos pasadas oficiales. El censo y otras validaciones upstream tienen sus costes adicionales propios, que también deben registrarse.
Cada singleton reconstruye tres sets del target y builders/records/arrays; setup adicional proporcional a Σ_t n_b(t)×(ObservationIds_t + ReleaseIds_t + FutureHeldIds_t), además de predicates por donor, GC y escritura. Si FutureHeld crece, ese factor puede dominar; igualdad de orden P no demuestra viabilidad práctica ni coste casi constante.
Medir separadamente CPU wall/process time, bytes allocated, GC counts/pausas, peak aggregate working set y volumen de disco; no hay benchmarks aquí. No introducir cachés, nueva auditoría ni optimizaciones del auditor para ocultar coste sin aprobación y equivalencia propia.

| Cantidad | Modelo / adquisición de medida, hoy desconocida |
|---|---|
| Máximo bucket y pairs | max n_b y P, por chart y total; contar bajo una futura medición expresamente autorizada del censo, sin analizar alternativas. No inferir desde N=16.881. |
| Working set del chart | M_input + M_censo + M_occurrences + M_futureHeld + M_bucket + M_target + M_buffers + M_verifier + runtime. Medir picos reales del conjunto de procesos. |
| Future-held | Builder actual materializa conjuntos acumulativos por anchor y arrays de IDs; considerar Σ_anchor cardinalidad H_anchor, no asumir coste lineal ni que liberar un bucket libera el índice del chart. Censo existente puede contener también holdouts históricos voluminosos. |
| Memoria por target | Holdout completo H_t, orden/copias/referencias de E_t/J, un resultado singleton y sus sets temporales, sumador de counters y buffers. Mantener una pareja a la vez, no lista de P resultados; GC y tamaño de sets pueden elevar el pico. |
| Output size | Σ_t bytes TargetAcquisitionRecord + P×bytes medios/pico PairDecision + structure/manifests. Projector repite datos de donors entre targets; no rediseñarlo para ocultar ese coste. |
| Disco temporal | Inputs inmutables/snapshots autorizados + staging completo + índices temporales acotados/verificación + margen aprobado; considerar coexistencia con final si la operación no es rename puro. No cifras inventadas. |

Producir trace en streaming y verificar target/bucket incrementalmente, usando índices de disco cuando haga falta; no cargar simultáneamente JSON históricos multigigabyte. El input de censo podría leerse por chart con streaming solo tras autorización de lectura/autenticación.
Reutilizar Evaluate sobre V para un target cada vez: EvaluateAll materializa Holdouts/Eligible de toda su entrada y puede retener más memoria. Igualdad con EvaluateAll bajo la misma partición/orden se exige en fixtures; no sustituir política ni descartar miembros para que quepa. Liberar H_t/record/diagnósticos al cerrar target cuando sea seguro.
La capacidad de evaluar un chart completo dentro del límite es **no demostrada**. Si la combinación de censo/BuildG1FutureHeldIndex no cabe, STOP y nueva propuesta de recursos/equivalencia; no optimizar semántica, ampliar RAM o cambiar política automáticamente.
Antes de ciencia real aprobar una medición acotada de cardinalidades/tamaños/procesos y disk capacity sobre inputs exactos; no se ejecuta ahora. Abort guards: memoria total >16 GiB, disco insuficiente, schema incompatible, provenance faltante, drift de identidad o conteos inválidos.

## 12. Matriz de integridad y controles futuros

Todos los controles siguientes son **prerregistrados, no implementados ni ejecutados en ACQ.1**. S=fixtures sintéticas para futura ACQ.2; R=verificación adicional de adquisición real separadamente autorizada. Un PASS sintético no cierra R.

| ID | Control / condición de rechazo o reconciliación | Alcance futuro |
|---|---|---|
| I01 | 11 SHA científicos únicos; evidencias físicas duplicadas se validan independientemente y no duplican ciencia. Repeated content bajo dos paths no produce dos charts. | S+R |
| I02 | 16.881 targets con claves únicas y joins completos; duplicate/missing target, orphan/ambiguous parent/anchor/witness bloquean. | S+R |
| I03 | Partición 177/1.939/4.947/9.818; soporte 2.116, comparable 7.063; márgenes 288/7 y estructura 12.554/22.162. Mismatch detiene, no se redefine población. | S; sentinels exactos R |
| I04 | False SHA/fingerprint bridge o manifest fuente ausente: hashes autoaportados no autentican. Producer observado distinto del aprobado, aunque self-consistent: rechazar. | S con procesos/bytes ficticios; autenticación real R |
| I05 | T de A + S de B jamás crea J; J alternativas = J distintas en E; matching≤E y references particionan E exactamente. | S+R |
| I06 | Reordenar input, buckets o E no cambia bytes científicos cuando el caller aplica el orden congelado; mismo donor no se duplica por orden distinto. | S; eventual proyección offline R solo con permiso |
| I07 | NoContext (E=0) distinto de Contradiction (E>0 sin target J); states/flags/counts incoherentes o AmbiguousIntegrity bloquean. | S+R |
| I08 | Target/self/observation/group/parent/release/event y flags solapados; self+overlap cuenta Target una vez. Temporal igual/futura y future-held identity con donor anterior permanecen excluidos. | S+R |
| I09 | Synthetic teaching, composición artificial, cross-chart, observation duplicate e incompletitud/mispairing no aceptados. Family/keymode/query mismatch distingue bucket no visitado de vocabulario mixto sintético. | S+R |
| I10 | Referencia whole-vocabulary frente a composición de singleton Audit: E/multiplicidad/orden y todos los counters idénticos; Holdout/soporte original intacto. Sink no selecciona/repara. Cualquier drift bloquea S; hook solo se reconsidera bajo aprobación posterior. | S obligatorio antes de R |
| I11 | Pair flags corruptos, rows faltantes/duplicadas, hechos no referenciables, counters o unión/intersección inconsistentes: invalidar package. | S+R |
| I12 | Partial JSONL, null/corrupt record, sink/stream failure o completion truncado no adquieren estado aceptado; full inventory/framing/hashes requeridos. | S+R |
| I13 | Schema desconocido, campos duplicados, salida/inputs modificados después del seal o trusted digest ajeno: rechazo. | S+R |
| I14 | Resource guard con memoria/disco ficticios agotados: STOP sin seal válido ni retry; medir memoria/disco reales antes y durante R, sin umbral elevado automáticamente. | S+R |

Validator no debe sustituir la decisión original por una regla nueva: reconcilia trace, datos y límites y rechaza inconsistencias. Una repetición de Audit sobre datos reales para verificar semántica sería evaluación adicional que necesita autorización y contabilización explícitas, no un detalle oculto del verificador.

Obligaciones de equivalencia para futura ACQ.2; reutilizar fixtures de [Lane0FeasibilityTests](../tests/ManiaAddNotesLab.Tests/Lane0FeasibilityTests.cs) y [tests ACQ.0](../tests/ManiaAddNotesLab.Tests/P3BLnAlternativeAcquisitionTests.cs), sin debilitarlos ni otro framework. Las pruebas nuevas de descomposición **no existen ni se ejecutaron** en esta enmienda.

| Control/invariante | Referencia existente | Método futuro / evidencia esperada | Falla y dependencia real |
|---|---|---|---|
| E01 — whole vs singletons, empty y múltiples vocabularios | Audit y Evaluate sobre V; EvaluateAll para mismo bucket ordenado. | Generar fixtures bounded, sumar cada counter A_i y concatenar E_i con multiplicidad; igualdad exacta de fields/objetos, Holdout original y proyección. | Cualquier drift o overflow invalida S. Solo sintético; no requiere C11. |
| E02 — razones individuales/solapadas | Audit; EveryPreregisteredLeakageControlIsInducibleAndDetected. | Inducir cada motivo y combinaciones en donors fabricados; A_i 0/1 y sumas/UniqueExcluded/union iguales a A. | Motivo ausente, inventado o doble conteo: FAIL. Sintético. |
| E03 — self y observation overlap | Audit:66–67 y fixtures S06–S10 ACQ.0. | Self y no-self solapado, ambos con otras razones; Target incrementa una vez, branch overlap de self no se declara evaluada. | Inferir dos increments o false overlap desde branch no ejecutada: FAIL. Sintético. |
| E04 — group/parent/release/event | WholeGroupAndParentHoldoutExcludeConstructiveEvidence; Audit. | Reutilizar fixtures de cada caso y combinaciones; comparar flags singleton y referencia, sin cambiar membership. | Admitir indebidamente, omitir motivo o drift de suma: FAIL. Sintético. |
| E05 — tiempo igual/futuro y future-held anterior | CorrectedG1PipelineKeepsPriorDonorAndRejectsSameOrLaterAnchor y S09/S10. | Donor prior independiente, prior con overlap, equal/future y ambas dimensiones; temporal/identity/both/union exactos. | Omitir prior-overlap o confundir unión con exclusión total: FAIL. Sintético. |
| E06 — sintético/composición/duplicate observation/incomplete | Audit y S11–S13; Project para pairing T/S/J. | Fabricar cada corrupción y solapamientos; misma integridad/exception boundary aceptable, ningún seal científico. | Convertir AmbiguousIntegrity en estado aceptado o atribuir al counter un pairing que no comprueba: FAIL. Sintético. |
| E07 — bucket family/chart/keymode/query | EvaluateAll GroupBy y S12. | Población multibucket ficticia; V exacto, cero pair records para otros buckets; vocabulario mixto directo solo como bad control etiquetado. | Contar NOT_CONSIDERED como rechazo real o transferir soporte: FAIL. Sintético. |
| E08 — multiplicidad y J repetida | Audit, S13 y AlternativeReferencesExactlyPartitionEligibleDonorsWithoutLosingRepeatedSupport. | Repetir visita del mismo donor: no dedupe en comparación y rechazo posterior de referencia duplicada; dos occurrences distintas mismo J conservan dos supports. | Inflar firmas o borrar visitas: FAIL. Sintético. |
| E09 — los cuatro estados y trap marginal | Evaluate; ExactJointSupportPreservesAlternativesAndMarginals, MarginalFragmentsNeverBecomeJointSupport y S14. | Conservar estado/flags de H de V; registrar A_i sin reclasificar desde Evaluate singleton. | NoContext↔Contradiction o Unique↔Among incorrectos/artificial J: FAIL. Sintético. |
| E10 — pair missing/corrupt y salida interrumpida | Audit/holdout como oracle, WriteJsonLine; fixtures de corrupción ACQ.0. | Borrar/duplicar/alterar pair rows, exception/null tras prefijo y stream/sink defectuoso; comparación falla y completion no aceptable. | Publicar prefijo o ignorar discrepancia: FAIL. Sintético; crash/durabilidad del filesystem real exige gate posterior. |
| E11 — determinismo/no mutación/no RNG | Audit/Evaluate intactos; S15/S16 y corpus sintético existing G1 RNG-free. | Permutar inputs, ordenar V como referencia, comparar bytes científicos; snapshots target/donors/H y contadores RNG intactos. | Drift, mutation o RNG no cero: FAIL. Sintético; no prueba determinismo humano real. |
| E12 — memoria/CPU/disco | Misma Audit usada por ambos recorridos; guards de recursos del futuro caller. | Escalar fixtures dentro de 16 GiB, registrar setup/allocations/GC/time/peaks y fallos simulados; no seal ante límites. | Exceso, retry o límite aumentado: FAIL. Calibración sintética no basta: capacidad C11 queda UNKNOWN hasta medición R autorizada. |

## 13. Alternativas y selección reuse-first

B sigue significando composición research-only de estructuras originales autenticadas, builder corregido y Evaluate(t,V,true) existente. La elección es cómo completar sus diagnósticos individuales; el anterior B+C no demuestra que un hook sea necesario.

| Opción | Reuso / identidad / evidencia / equivalencia | Coste y complejidad / mantenimiento / determinismo | Autoridad, auditoría y fallo |
|---|---|---|---|
| A — corrected persisted completo | Máximo reuso, cero source change; sería preferible si realmente existieran J/E/pairs íntegros autenticados. Los artifacts hoy inspeccionados son parciales; HN no equivale a corrected. | Lectura/verificación bounded; menor trabajo de matching. Schemas/orden/hashes congelados; mantenimiento bajo. Tamaños reales dependen del artifact, no asumidos. | Requiere fuente compatible y ancla externa, autorización de lectura/acquisition. Rechazar campos ausentes/corruptos, sin reconstruir desde counts. No seleccionado hoy como suficiente. |
| S — singleton Audit existente | **B+S preferido condicionalmente.** Auditor único intacto, I/P/D intactos; counters/pairs de la misma política, con A de H de V autoritativo. Argumento de descomposición de sección 7.2; falta evidencia sintética y coste. | P llamadas adicionales, sets/setup/GC por pair, posible CPU dominante; memoria bounded por target/pair, no demostrada en C11. Adapter pequeño, menor mantenimiento y sin lógica científica duplicada. Orden explicitable, no timestamps variables. | Autenticar código/input y autorizar referencia + diagnósticos adicionales. Auditabilidad vía A_i completos y reconciliados; cualquier divergencia/exception/pair faltante/resource fail invalida. Ninguna migración de guard o identidad histórica. |
| H — hook pasivo en F histórico | Reuso semántico en mismo loop y menos trabajo repetido posible, pero **modifica F y viola guards I/D/P**. No permitido como simple adapter; no crear segunda política para evitarlo. | O(P) trace con menos setup repetido potencial, sin benchmark. Cambios de archivo protegido y payload/observer; mantenimiento/equivalencia on/off mayores. Orden/errores sink deben congelarse. | Requiere aprobación separada de frontera successor/guards; no renovar hashes históricos. No seleccionado mientras S sea defendible. Si se modificara F, fallan las comparaciones vivas de tabla 7.1. |
| V — successor observacional separado | Solo fallback si S no satisface evidencia/recursos. Mantener F original en su path e identidad; variante nueva derivada mecánicamente del source aprobado, no algoritmo manual alternativo. Su equivalencia no se presume. | Transformación/generador y output versionados, costo de auditoría/build/mantenimiento mayor; podría ahorrar setup repetido, todavía desconocido. Determinismo exige generación byte-identical. | Nueva cadena de identidad y tests propios, aprobación futura distinta; no heredar I como identidad de variante. Falla generación fuera de whitelist, drift semántico, source/transform/output distinto o pérdida de provenance. No generado/implementado aquí. |

**Decisión: PREFERRED_IF_EQUIVALENCE_AND_RESOURCES_PASS para B+S.** La ausencia de modificación del auditor resuelve el bloqueo obligatorio de migración para esta opción. Equivalencia empírica, autenticación y coste siguen como gates reales; no son resultados probados por esta enmienda.
Si S falla, no migrar automáticamente a H/V ni relajar trace. Explicar el fallo y solicitar nueva revisión de una alternativa más invasiva; un menor coste no justifica modificar identidades congeladas. Si aparece A completo, revisar schemas/provenance/compatibilidad antes de reducir evaluación.
Para V, cadena futura requerida: I histórico → bytes de referencia P/ref Git inmutable aprobado → transformación declarada con versión/SHA y diff limitado a observación/hosting → output generado con SHA nuevo → assembly/runtime nuevos → evidencia independiente de equivalencia → acquisition no oficial. Source histórico, contratos y guards permanecen intactos.
Si se considerase code generation, la entrada exacta y el generador/transform serían inputs autenticados; regeneración independiente debe producir bytes idénticos, con output/diff completo revisable y whitelist que rechace modificaciones de predicates/counters/membership. No dejar generado mutable sin revisión ni asumir que generación es más segura. Identidades de input, transform y output separadas; ninguna variante se registra como I.
V conservando F no exige cambiar guards históricos por definición: añadiría verificación **nueva** de su propio source/build/transform. Si una propuesta de hosting pretendiera alterar F, listas históricas o significado de un guard, debe pedir autorización específica antes de continuar. No se selecciona ni se produce código generado en esta tarea.

## 14. Handoff acotado para una futura ACQ.2

No concede implementación. La futura ACQ.2 debe empezar por comprobar S con fixtures, antes de construir diagnóstico completo o contemplar hooks. Reutilizar infraestructura original intacta, sin migración histórica para la opción preferida.

| Componente propuesto | API/responsabilidad y archivos candidatos, no creados |
|---|---|
| Provenance/input gate | `P3BAcquisitionProvenance.Validate(observedRuntime, approvedSourceManifest, inputEvidence)` → claims separados y bridge, nunca bool autoautenticado. Nuevo helper interno en tools/ManiaAddNotesLab.Experiments. Sin paths arbitrarios/discovery ni CLI pública en preparación. |
| Singleton adapter | `P3BPairAuditAdapter.TraceAndReconcile(target, exactV, authoritativeHoldout, sink)` usa Audit singleton existente, copia A_i a PairDecision y exige igualdad con H.Leakage. No recibe función de selección, no cambia H/E ni aplica predicates nuevos; una visita/record en streaming con ordinal. No agregar observer a F. |
| Caller/packager | `AcquireAuthenticatedG1(approvedInputs, observedContext, freshOutput, resourceBudget)` sobre fuentes originales autenticadas, y `ValidateAndSeal(stagedPackage, trustedExpectations)` por verificador separado. Writer usa ACQ.0 existente; no activa engine, official runner o ciencia en un build/test. |
| Struct bridge | Helper chart-local para unir CompleteRelations/StructuralAnchors/CurrentGateAudit con originales y target IDs; tipos/schema congelados en secciones 8–9. No usar holdouts históricos como soporte. |
| Tests sintéticos | Primero E01–E12 de descomposición, reusando Lane0FeasibilityTests/ACQ.0; después I01–I14, bridge falso, procesos ficticios observados, streams corruptos y recursos simulados. Mínimo enlace csproj solo si se precisa. Ningún fixture humano. |
| Documentación | Reporte futuro de implementación/equivalencia con cambios exactos, hashes/código/schema y comandos ejecutados; no modificar P3.B.0 ni ACQ.0 para convertir limitaciones en resultados. |

Posibles archivos nuevos mínimos: `P3BAuthenticatedAcquisition.cs`, `P3BPairAuditAdapter.cs` (incluye PairDecision pequeño), `P3BAuthenticatedAcquisitionTests.cs`; agrupar helpers cuando sea suficiente, sin framework externo ni dependencias nuevas. La primera entrega futura puede limitarse a tests de equivalencia y medición sintética de S. Cualquier hook/source transformation/edición de guard requiere otra autorización; no forma parte de ACQ.2 por defecto.
Permanecen sin cambios projector ACQ.0 y sus tests, engine/defaults, scientific thresholds, fuentes/corpus, snapshots/contratos históricos, PROJECT_STATE y toda infraestructura oficial. Un cambio de hosting/guard no debe presentarse como cambio de semántica científica ni aprobarse informalmente.
Comandos propuestos para ACQ.2, **no ejecutados aquí**: build Release `--no-restore`; tests focalizados nuevos bajo .NET 8 y luego regresión pertinente, external Windows si testhost IPC falla; DocConsistency y diff-check. No contar los 1050 históricos como validación de código nuevo.
Aceptación: I/P/D intactos y guards/contextos preservados, equivalencia whole/singletons demostrada, invariantes/trace completos, package incompleto nunca aceptado, procedencia no autoatestada, setup/GC/CPU/memoria medidos sintéticamente y publicación/revisión independiente de código. No implica resource validation C11 ni permiso de adquisición.
STOP de ACQ.2: divergencia A vs ΣA_i/E concatenada, necesidad de hook/archivo protegido, otro archivo fuera del scope, recursos impracticables, fuente/schema no verificable o controles fallidos. Registrar NEEDS_REVIEW/BLOCKED según causa, conservar evidencia y solicitar scope separado; no copiar política, quitar diagnósticos o desactivar validación para seguir.

## 15. Autorizaciones y disposición

| Permiso | Estado y frontera |
|---|---|
| 1 — ACQ.1 | Solo este diseño documental y checks de documentación; autorizado ahora. |
| 2 — ACQ.2 | Composición read-only y tests sintéticos futuros de S; **no autorizado**. Debe demostrar equivalencia y viabilidad antes de ampliar implementación. H/V requieren aprobación separada si S no sirve. |
| 3 — Adquisición real | No oficial, requiere autorización humana separada con inputs exactos, código/schema publicados/revisados, autenticación, trace, recursos/disco y número de pasadas explícitos. **No autorizada**. |
| 4 — P3.B.1 | Análisis de alternativas solo tras adquisición íntegra/revisada y otra autorización expresa. **No autorizado**. |

**Disposición enmendada: READY_FOR_INDEPENDENT_DESIGN_AUDIT.** Hay una estrategia preferida condicional defendible y una matriz de dependencias verificada: B+S reutiliza el auditor intacto sin migración. La descomposición está razonada desde source, **no demostrada todavía mediante tests nuevos**, y su coste práctico permanece abierto. H continúa bloqueado; no se omiten sus restricciones ni se promete que S pasará los gates.
El NEEDS_REVIEW previo reflejaba la premisa de instrumentación necesaria; esta enmienda la sustituye por el experimento sintético menos invasivo, sin alterar hechos históricos o el outcome ACQ.0. Readiness documental no significa implementación autorizada, equivalencia establecida, acquisition-ready, C11-certified, recertificación o behavior-ready.
Siguiente acción humana: revisión independiente y publicación manual de esta enmienda; después decidir autorización separada de ACQ.2 empezando por equivalencia/recursos de S. No cambiar guards, generar código o avanzar a H/V automáticamente. Sin staging/commit/push por Codex; detener aquí, sin adquisición ni análisis automático.
