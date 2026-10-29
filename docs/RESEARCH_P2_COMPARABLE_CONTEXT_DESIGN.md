# P2.0 — Diseño acotado de investigación de contexto comparable

**PROPUESTA PARA REVISIÓN — DOCUMENTACIÓN SOLAMENTE — P2.1 NO AUTORIZADO.**

Baseline: `main == origin/main == e8459fdae540a0a2fd1fa5b782616d7e29ed6bcc`.
Entrada tracked limpia, staging vacío; seis untracked previos y todos los artifacts P1.1 preservados.
No se modifica la fase canónica, el cierre oficial LANE.0 successor ni la agenda P1–P7.

## 1. Pregunta y objetivos refutables

¿Qué distingue contexto comparable, soporte independiente, contradicción, ambigüedad y ausencia bajo original-only, chart-local y holdout corregido, y cuán sensibles son sus distribuciones observadas a la composición de C11 deliberadamente enriquecida en LN?

La primera tarea es describir qué permiten afirmar las evidencias existentes, no añadir vistas o buscar la que maximice el soporte del target.
Se proponen dos contrastes descriptivos para fijar antes de autorizar P2.1:

- **A — Disponibilidad:** la explicación «todo NoContext G1 es ausencia de otro miembro del mismo bucket exacto» se refuta si hay targets NoContext con otros miembros del bucket, todos excluidos por la higiene corregida. No se presupone cuál grupo predomina ni se traslada la explicación E.1.
- **B — Composición:** la explicación «el agregado describe por igual cada chart» se contrasta publicando diferencias de proporciones entre charts y la sensibilidad del agregado al omitir cada chart por turno. Igualdad de proporciones es un resultado limitante válido; heterogeneidad no demuestra un efecto causal de densidad LN.

La cantidad de soporte no será criterio de éxito. Una descripción íntegra que deje sin identificar conflicto, ownership o generalización es aceptable.
La separación de estados es una definición/control, no por sí sola una hipótesis empírica nueva.

## 2. Selección del corpus y límites de generalización

**Provenance declarada por el investigador:** C11 es pequeño e intencional; algunos charts se eligieron por estructuras LN extensas o densas, motivando investigación de LN y articulación.
No se verificó aquí esa selección ni una clasificación por chart. Spring of Dreams es un ejemplo propuesto, no una concentración demostrada de densidad o articulación.
No se dispone de un grupo de control no enriquecido definido para esta comparación, selección aleatoria ni etiqueta independiente de preferencias del mapper.
La sensibilidad dentro de C11 no estima el sesgo externo ni cómo se comportaría un corpus representativo.

Mantener separados: abundancia de LN originales; exposición de relaciones G1 parent/anchor/witness; elegibilidad de articulación; legalidad geométrica del corte; soporte independiente de articulación; utilidad estilística humana.
Ninguna de esas cantidades sustituye a otra. Un parent con muchas relaciones o soporte G1 no es una oportunidad de articulación validada.
Las relaciones comparten parents, anchors y donors dentro del chart: no son muestras independientes de estilos o mappers.
Once charts/familias y los keymodes 4K/7K/10K no autorizan afirmaciones sobre preferencias generales de osu!mania ni un efecto causal del keymode.
El duplicado físico no agrega una réplica científica. Tamaño de chart, keymode, familia y composición LN pueden estar confundidos.

## 3. Evidencia de partida, sin reabrir P1

[P1.0](RESEARCH_P1_COVERAGE_ATTRIBUTION_PREREGISTRATION.md) fija unidades, máscaras, sentinels y joins. P1.1 conserva `VALID_OBSERVATIONAL_DESCRIPTION` en `.artifacts/p1-coverage-observational-01/`.
En P2.0 se verificaron sus seis checksums existentes, sin regenerar resultados. SHA-256 del manifest `output_checksums.sha256`: `F6BBD862B32DC50D687534224EBDAADE4DA4CC3DB013154FA6478209D7AE3C77`.
SHA-256 de `integrity_scope.json`: `B478240409A1F361DFEFCD6B57A1CBB802A36FC9767B9994F11249DB69698387`.

| Evidencia ya establecida | Unidad / total |
|---|---|
| Estructura G1 | 22.162 anchors; 16.881 relaciones completas originales |
| Comparable corregido | 7.063 relaciones, con al menos un donor elegible |
| Soporte corregido | 2.116 relaciones: 177 JointUnique y 1.939 JointAmongAlternatives |
| Contradiction / NoContext | 4.947 / 9.818 relaciones |
| Operacional | 298 oportunidades/anchors; 288 relaciones; siete relaciones soportadas |
| Soporte excluido del subconjunto operacional | 2.109 relaciones; 2.080 coinciden con fallo de duración, con solapamientos P1 preservados |

Las cifras son referencias existentes, no nuevas distribuciones P2. La asociación con duración no autoriza bajar el mínimo de tres beats ni demuestra placements perdidos.
El resultado exploratorio corregido es una pasada **no oficial**, sin recertificación ni determinismo de dos pasadas. No sustituye el cierre oficial successor consumido/NON_PUBLISHABLE.
El detail histórico G1.0 se reutiliza para estructura/identidades; sus antiguos ceros de leakage no sustituyen la higiene temporal corregida posterior.

## 4. Estados y no equivalencias

| Sistema / unidad | Semántica real y frontera |
|---|---|
| F1: candidate concreta `{lane,type}` dentro de un target D0 | `NoComparableContext`: ninguna de las siete vistas contextuales tiene donors. `ReducedOnly` es vocabulario/baseline y no cuenta como contexto local. |
| F1: misma candidate | `LocalMismatch`: existe alguna vista comparable, ninguna soporta exactamente esa candidate. No declara correcta otra completion. |
| F1: misma candidate | `ObservedSupport`: soporte contextual sin los conflictos/ambigüedades definidos por F1. `AmbiguousEvidence`: hay soporte pero también mismatch, conflicto unique relevante o acuerdo marginal sin confirmación joint. Los hechos view-local se conservan. |
| G1/LANE.0: relación joint held-out | `NoContext`: cero donors elegibles para su query exacta; `Contradiction`: donors comparables pero cero matching joint. No se distingue aquí wrong-unique frente a múltiples alternativas wrong. |
| G1/LANE.0: misma relación | `JointUnique`: matching joint presente y una única firma joint entre donors elegibles. `JointAmongAlternatives`: matching joint presente entre varias firmas. Ambos son soporte independiente; ambigüedad soportada no es quinta población ni error. |

F1 `LocalMismatch` **no equivale** automáticamente a G1 `Contradiction`; F1 `ObservedSupport` tampoco equivale a toda relación G1 soportada.
F1 agrega hechos de varias vistas sobre completions de head; G1 consulta una relación temporal+espacial exacta y distingue diversidad joint dentro de esa query.
No hay un mapping validado entre ambos universos. No sumar sus counts ni concatenarlos como labels equivalentes.
`AmbiguousIntegrity` es fallo de integridad, no ambigüedad científica aceptable.
Query G1: identidad temporal exacta de keymode, duración parent, offset del anchor y AnchorKind, más lane del parent; no proximidad, ventana nueva ni vecinos D0 inferidos.
El soporte mantiene los mismos donors/holdouts corregidos para todos los estratos. Frecuencia de donors no significa preferencia, confianza, probabilidad ni independencia estadística.

## 5. Reutilización y límites de los instrumentos

| Evidencia / interfaz existente | Qué responde y qué no |
|---|---|
| [D0.1](PHASE_D0_1_EXACT_COMPLETION_COMPETITION_CONTEXT_REPORT.md) | Ocho vistas exactas paralelas, resolución y frontera de cobertura en 40.360 head trials/36.387 competencias primarias. No elegir la vista que acierta por target ni importar sus vistas como query G1. |
| [D0.2](PHASE_D0_2_EXACT_CONTEXT_COVERAGE_VIEW_AGREEMENT_REPORT.md) | Coverage signatures, conflictos, nesting/overlap de donors y witness joint; agreement marginal no prueba coocurrencia. Los aggregates permiten revisar ese hallazgo en su población, no recuperar donors G1. |
| [F1](PHASE_F1_COMPARABLE_CONTEXT_RESOLVER_REPORT.md), [ComparableContextResolverResearch](../src/ManiaAddNotesLab.Core/ComparableContextResolverResearch.cs) | Certificados candidate-centric y provenance por vista; 249.202 candidates, con 40.360 targets separados. Reusar definiciones y summaries públicos, sin ejecutar el resolver ni cargar el detail multigigabyte para P2.1. |
| [E.1](PHASE_E_1_EXACT_RECURRENCE_FAILURE_STRATIFICATION_REPORT.md) | Exact-neighbor recurrence: 99,513% de su NoContext fue ausencia del par exacto; spacing refinements destruyeron cobertura. Es precedente metodológico sobre 28.290 targets, no explicación G1 ni permiso para aproximar ausencia. |
| [G1.0](PHASE_G1_0_INTERIOR_RELATION_FEASIBILITY_REPORT.md), [reparación future-held](PHASE_LANE_0_FUTURE_HELD_REMEDIATION_ADDENDUM.md) | Estructura parent/anchor/witness y separación temporal/identity corregida; no usar los holdouts temporales históricos para sustituir estados corregidos. |
| [Lane0SpatialResearch](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs), [Lane0G1Transition](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveEvaluationRunner.cs) | Definen buckets exactos, exclusiones y estados; las transiciones persistidas conservan conteos, no todos los IDs de donors ni las firmas alternativas. Leer definiciones; no llamar evaluadores. |
| P1.1 A–E y sentinels G1.0 públicos | Uniones calificadas por SHA/fingerprint/occurrence/anchor, exposición y máscaras verificadas. No redefinir eligibility ni reconstruir donors para aumentar cobertura. |

Los CSV públicos D0/F1/E.1 sirven como evidencia histórica separada. Comparar conceptos/limitaciones no exige repetir experimentos ni fusionar observaciones sin mapping.

## 6. Plan mínimo propuesto P2.1: offline, sin nuevas consultas científicas

Unir los estados/transiciones corregidos existentes con las identidades y estratos G1 ya preservados por P1; conservar los 16.881 targets originales, incluidos no operacionales.
Las salidas mínimas serían cuatro tablas descriptivas y un registro de integridad/alcance; nada de framework o nuevos modelos.

| Tabla / pregunta | Denominador y operación propuesta |
|---|---|
| A — Estado y disponibilidad | Global y por chart/keymode/clase/bandas de duración P1. Cuatro estados exclusivos sobre todas las relaciones de cada fila; comparable = JointUnique + JointAmongAlternatives + Contradiction; soporte = los dos primeros. Publicar comparable/N y NoContext/N, soporte/N y soporte/comparable, contradicción/comparable y AmongAlternatives/soporte, sin confundir denominadores. |
| B — Ausencia y exclusiones | Denominador NoContext G1 de cada chart/global. Partición descriptiva `SELF_ONLY_QUERY_BUCKET` si DonorsConsidered=1 frente a `OTHER_QUERY_MEMBERS_ALL_EXCLUDED` si >1 y Eligible=0; bucket incluye al propio target. No llamarlo taxonomía causal de E.1. Mantener conteos temporal/identity, su intersección y unión como diagnósticos solapados, no razones sumables. |
| C — Contradicción y ambigüedad observables | Filas por estado y chart, con denominador de relaciones y conteos persistidos exactos de ComparableDonors/MatchingJointDonors; no bins nuevos ni frecuencia→confidence. La firma/parent/witness del target es trazable; marcar no disponibles las alternativas concretas y provenance de donors corregidos. No inventar separación spatial-vs-temporal de la ambigüedad. |
| D — Composición y sensibilidad descriptiva | Primero objetos/LNs/anchors/relaciones por chart y keymode con sus unidades. Fracción de objetos LN = LN originales/objetos originales; exposición G1 = relaciones/LN originales cuando el denominador >0. Son composición/exposición, no densidad temporal. Mostrar perfiles G1 por chart y todos los once escenarios de agregación omitiendo un chart, sin modificar donors ni reevaluar targets. |

En A, las filas completas de cada eje particionan su población; global y márgenes son resúmenes, no poblaciones adicionales sumables. B particiona únicamente NoContext.
C no suma exposiciones repetidas de un donor como nuevos estilos. En D, leave-one-chart-out significa solo restar sus summaries existentes: no entrenamiento, cross-validation ni evaluación en chart externo.
Publicar micro global y promedio descriptivo no ponderado de tasas chart-level con denominador G1 positivo, declarando cuántos charts entran; charts sin relaciones se muestran como N=0/tasa NA, no cero soporte porcentual.
No fabricar etiquetas «LN-heavy», cortes de densidad o un subgrupo Spring después de ver soporte. Si falta tiempo total/ocupación persistida, densidad por segundo/beat y held coverage quedan fuera.
No estimar «efecto del enriquecimiento LN»: faltan el contrafactual de selección, controles externos y etiquetas independientes de selección por chart.
Los escenarios de composición no eligen un subset ganador ni remueven charts del resultado principal.

## 7. Campos disponibles y límites de identificación

En `Lane0G1Transition` están `CorrectedState`, `CorrectedJointSupported`, `CorrectedOperational`, `CorrectedComparableDonors`, `CorrectedMatchingJointDonors`, `DonorsConsidered`, `Eligible`, `UniqueExcluded`, `TemporalExclusion`, `FutureHeldIdentityExclusion`, `BothTemporalAndIdentity` y `UniqueFutureHeldExcluded`.
El código define `DonorsConsidered = Eligible + UniqueExcluded` y unión temporal/future-held = TemporalExclusion + FutureHeldIdentityExclusion − BothTemporalAndIdentity.
Las comparaciones se hacen dentro del bucket chart/family/keymode/query exacta; comprobar esa semántica antes de interpretar SELF_ONLY.
`DonorsConsidered` y las exclusiones incluyen al propio target; `Eligible` y matching describen donors tras excluirlo. No se suman exposiciones entre targets para inferir un tamaño muestral de estilos independientes.
Se pueden describir miembros de bucket excluidos y solapamientos de higiene, pero no la causa musical de ausencia ni una partición completa por todas las razones individuales.
La diferencia entre total excluido y esa unión describe exclusiones fuera de la unión, no identifica por sí sola parent, release o grupo como causa exclusiva.

Los registros de transición **no serializan** `DistinctAlternatives`, las firmas de cada alternativa ni IDs completos del accepted donor set que sí existen durante el evaluator.
`JointAmongAlternatives` demuestra pluralidad conjunta según su definición, pero no cuántas formas ni si difieren en lane, endpoint o ambos.
Una reconstrucción nueva de donors/alternativas desde el censo equivaldría a recalcular evidencia: no pertenece al análisis offline propuesto.
Los holdouts antiguos del detail G1.0 son otra semántica y no rellenan ese vacío. Si existe un artifact corregido adicional, debe revisarse y autorizarse explícitamente antes de usarlo.
No son identificables con estas salidas: preferencia estilística, razón de elección del mapper, utilidad de articulación, exactitud latente pre-export, generalización fuera de C11 o beneficios causales de un fallback.

## 8. Entradas, integridad y aceptación

P2.1 deberá fijar su baseline publicado y hashes exactos antes de tabular, usando los de P1.0/P1.1 como anclas, nunca regenerándolos para aceptar un mismatch.
Entradas mínimas: cinco salidas P1.1 más manifest, resultado/transiciones exploratorias corregidas y su manifest de cinco archivos, detail G1.0 y censo público G1.0 para identidades/exposición.
Los summaries públicos D0.1/D0.2/F1/E.1 se consultan solo en su scope y baseline, fijando sus hashes si se vuelven entradas de tablas; no se necesitan sus grandes details privados para el núcleo G1.
Verificar hashes, nombres explícitos, ausencia de traversal/reparse redirection y duplicados; no descubrir archivos ni seguir paths de corpus almacenados en los JSON/CSV.
Revalidar conjuntos de 11 SHA científicos, fingerprints y keymodes, join 16.881 uno-a-uno y máscaras P1 sin alteración; reconciliar 22.162 anchors y 298/288 unidades operacionales.
Conservar 7.063 comparables, 2.116 soportes, 4.947 contradicciones y 9.818 NoContext; estados y flags coherentes, siete soportes operacionales y cero integridad.
Verificar ecuaciones de partición de donors y estados, incluyendo Eligible=CorrectedComparableDonors, matching≤comparable y las intersecciones acotadas; inconsistencias son STOP, no una categoría nueva.
Toda tabla declara unidad, población, exclusividad/solapamiento y denominador; chart-level debe sumar el global de la misma unidad.
Retener las cuatro disposiciones y el balance comparabilidad conservada/cobertura ausente. Menos contradicciones por pérdida de contexto no significa mejora; no se probarán refinamientos nuevos.

Aceptar solo una descripción íntegra de lo observable, con las limitaciones explícitas. Cero heterogeneidad, concentración no explicable o alternativas no identificables son conclusiones permitidas.
STOP si falta un input obligatorio, no concuerda un hash/identidad, se pierden/duplican targets, falla un sentinel o la distinción exige nuevo parsing/evaluación/corpus.
Una subpregunta sin evidencia se marca no identificable; no se fabrica una distribución. Si impide una tabla obligatoria, detener esa ejecución y pedir revisión antes de reducir el alcance.

## 9. Autorización restante

El núcleo descriptivo A–D puede operar enteramente sobre artifacts/summaries existentes, condicionado a las verificaciones anteriores; no responde todas las preguntas científicas de P2.
Faltan accepted donor identities y alternativas corregidas para atribución fina de conflictos/ambigüedad; faltan selección per-chart independiente y corpus externo para explicar el sesgo o validar generalización.
P2.1 requiere autorización humana separada y un destino nuevo; este diseño no autoriza procesamiento nuevo, instrumentación, regeneración ni acceso C11/Songs/`.osu`.
No se reabre G2/H, no se implementan selectores, pesos, probabilidades, aproximación, backoff o thresholds. No cambian engine, defaults, contratos, estado canónico ni autoridad protegida.
P2.0 no calculó nuevas distribuciones P2 ni modificó artifacts P1.1. Revisión independiente antes de cualquier análisis; sin staging, commit ni push.
