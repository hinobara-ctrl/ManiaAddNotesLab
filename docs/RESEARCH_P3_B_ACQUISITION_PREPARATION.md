# P3.B.ACQ.0 — Corrected LN–LN evidence acquisition preparation

**Preparación instrumental no oficial. Sin adquisición real C11 ni P3.B.1.**

## 1. Alcance y autoridad

Baseline publicado verificado: `main == origin/main == 43c2458ca4f09b0d9bbed0fca5523ca21950058a`, tracked limpio e index vacío al inicio. Se preservan seis archivos untracked preexistentes y los packages locales P1/P2/P3.A/LANE.0.
[P3.B.0](RESEARCH_P3_B_LN_RELATION_ALTERNATIVES_DESIGN.md) está publicado (blob `9675eac93daac0d3cf8b52b0107fdcc9b384b5fa`) y no se modifica. Sus preguntas, denominadores y holdouts conservan autoridad; el tracker sigue mostrando correctamente evidencia faltante.
`PROJECT_STATE` conserva `LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE`, siguiente acción `NONE` y conducta sin cambios. La autorización humana de esta tarea solo añade preparación instrumental y validación sintética; no activa adquisición científica.

## 2. Contrato de proyección implementado

Componente interno: [P3BLnAlternativeAcquisition.cs](../tools/ManiaAddNotesLab.Experiments/P3BLnAlternativeAcquisition.cs).
API: `Project(Lane0Occurrence target, Lane0Holdout holdout, P3BChartIdentityBridge bridge)` devuelve un `P3BTargetAcquisitionRecord` inmutable; `WriteJsonLine(Stream, target, holdout, bridge)` valida y escribe una sola línea JSONL UTF-8.
No acepta rutas, charts, corpus ni callbacks de evaluación; no registra CLI/engine entrypoints. No llama builder, `Audit`, `Evaluate` o `EvaluateAll`; no recalcula queries ni decide elegibilidad.
La única fuente de membership es `holdout.Leakage.Eligible`. No filtra, añade, repara o deduplica donors: incoherencia provoca excepción antes de serializar el registro.
Se reutilizan los tipos y resultados definidos en [Lane0FeasibilityRunner](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs); [P2.0](RESEARCH_P2_COMPARABLE_CONTEXT_DESIGN.md) y P3.B.0 describen la semántica corregida. El builder, auditor y evaluator permanecen intactos.

| Campo / owner | Contrato y representación |
|---|---|
| Schema / extractor | `p3b.ln-alternative-acquisition.1`: versión de proyección, no versión nueva del evaluator. `RESEARCH_ONLY_NON_OFFICIAL`; familia `G1_INTERIOR_SPATIAL`. |
| CallerSuppliedChartBridge / futuro caller autorizado | ChartId exacto, SHA científico, fingerprint G1, keymode y SHA de evidencia de verificación del bridge. El extractor exige hashes hex de 64 caracteres y correspondencia ChartId/keymode; no verifica externamente ese bridge ni deriva SHA desde ChartId/nombre. |
| Target / Lane0Occurrence recibido | Familia, chart/keymode, occurrence/group/event/parent IDs, query, T/S/J originales, ObservationIds, ReleaseEndpointObservationIds, AnchorTime, FutureHeldObservationIds, IsSynthetic, CompleteIdentity y ComponentOccurrenceIds. |
| Holdout / Lane0Holdout recibido | Estado, ComparableDonors, MatchingJointDonors, DistinctAlternatives, soporte marginal T/S, JointSupported e IndependentSupported, sin cambiar valores. |
| Audit / Lane0LeakageAudit recibido | Todos los contadores originales de motivos, considered/excluded/integrity y unión future-held; se conservan solapamientos, sin atribuir flags individuales a rechazados. |
| EligibleDonors / Leakage.Eligible | Un registro completo por occurrence elegible, con los mismos campos y firmas que target; orden ordinal por OccurrenceId, sin cambiar membership. |
| Alternatives / proyección determinista | J distintas, orden ordinal, con referencias a IDs de donors ya preservados; cada donor pertenece exactamente a su J original. No duplicar el registro completo ni construir T×S. |
| ProvenanceStatus / límite del instrumento | `CONSISTENCY_CHECKED_PROJECTION_ONLY`; `CorrectedAcquisitionCertified=false` siempre. Consistencia no autentica builder/run, mapping ni fuente original. |
| PairLevelExclusionEvidence / límite del auditor | `UNAVAILABLE_AGGREGATE_COUNTERS_ONLY`; no se inventan rejected donor IDs ni vectores individuales de razones. |

Las firmas son opacas y se preservan exactamente, con comparación ordinal. Solo se comprueba que J concuerda con T + separador + S del **mismo objeto** según el builder existente; no se parsean/regeneran T, S o query.
Las arrays de identidad conservan sus valores y orden originales. ComponentOccurrenceIds default se representa como null y empty como `[]`, evitando serializar una ImmutableArray default como si estuviera poblada. El serializer no muta arrays/records compartidos.
Los IDs locales siempre se interpretan dentro del chart SHA/ChartId/keymode del registro y bridge. Un donor ID sin ese contexto no es identidad global.

## 3. Invariantes y fail-closed

Se comprueban target↔holdout, familia/chart/keymode, bridge requerido, query de cada donor, IDs completos, ausencia de self-membership, observaciones no duplicadas y donor occurrence IDs únicos.
También se exige provenance temporal no nula y future-held array definida en target/donors; se rechazan sintéticos, composición artificial, J mispaired y `AmbiguousIntegrity`/integrity counters no cero.
Los contadores exportados deben coincidir con E preservado: comparable = cardinalidad E; matching = donors cuyo J es el del target; alternativas = J distintas; flags y los cuatro estados deben ser coherentes con esos hechos.
Se comprueban `Eligible + UniqueExcluded = DonorsConsidered`, contadores no negativos/acotados y unión temporal/identity con su intersección. Motivos no son una partición sumable.
Estas son comprobaciones del contrato de exportación, no una segunda implementación de eligibility. No se vuelve a decidir parent/group/event/release/temporal/future-held para cada donor: esas decisiones pertenecen exclusivamente al auditor existente.
Rechazar duplicate donor IDs es una condición de representación adicional justificada: las referencias de Alternatives serían ambiguas y contarían dos veces una misma occurrence. No se colapsan occurrences válidas distintas que compartan J.
Comprobar pairing T/S/J cubre una limitación del tipo genérico, cuyo `CompleteIdentity` no demuestra por sí solo que las cadenas correspondan al mismo resultado. No altera la clasificación del evaluator: rechaza una exportación inconsistente.

## 4. Límites explícitos de completitud/provenance

Un objeto in-memory puede fabricarse: incluso AnchorTime y una array future-held vacía internamente consistentes no prueban que se usó el builder corregido. El instrumento nunca certifica ese origen ni convierte el hash suministrado por el caller en verificación independiente.
Falta para ejecución real un bridge SHA↔fingerprint autenticado por el caller contra fuentes autorizadas, más identidad/provenance revisada de la ejecución corregida original-only. No se accedió al corpus para producirlo aquí.
`Lane0LeakageAudit` solo expone agregados y Eligible. Auditar exhaustivamente **cada pareja rechazada** requiere una extensión separadamente autorizada del auditor existente para registrar considerados/razones; no se reconstruye otra política ni se implementa esa extensión en esta tarea.
No hay campos explícitos witness ID, parent/witness beats o duración materializada en Lane0Occurrence: se preservan raw signatures/IDs existentes, sin inferir ese detalle desde arrays. Su enlace estructural futuro requiere el censo original compatible y bridge autorizado.
NoContext, Contradiction, JointUnique y JointAmongAlternatives permanecen distintos. Ausencia de provenance no es un quinto estado científico aceptado; errores bloquean exportación y certificación sigue falsa.

## 5. Validación sintética y resultados reales de preparación

[P3BLnAlternativeAcquisitionTests](../tests/ManiaAddNotesLab.Tests/P3BLnAlternativeAcquisitionTests.cs) declara 53 casos (8 Facts y 45 InlineData) usando exclusivamente occurrences fabricadas. Los outcomes/holdouts iniciales se obtienen con los métodos research existentes; las corrupciones posteriores son bad controls explícitos.

| Controles | Evidencia comprobada |
|---|---|
| S01–S04 | Soporte joint exacto y alternativas solo espaciales, solo temporales y ambas; preservar donor y T/S/J asociados. |
| S05 | Marginales T y S en donors distintos permanecen Contradiction; no J artificial. |
| S06–S10 | Auditor existente excluye parent, target/group/event, release compartido, anchor igual/posterior e identity future-held aun con donor anterior; proyección conserva E y counters. |
| S11–S13 | Teaching sintético, composición, incompletitud, mispairing, contaminación de chart/familia/keymode/query, duplicate ObservationIds y duplicate occurrence IDs se excluyen o bloquean según semántica existente y contrato de proyección. |
| S14–S17 | NoContext distinto de Contradiction; permutaciones producen JSONL byte-identical; inputs intactos; provenance faltante falla y consistencia nunca certifica adquisición corregida. |
| Bad controls adicionales | 25 corrupciones de identidad/counts/flags/state/partition/counters/bridge; cero bytes escritos al fallar consistencia. Referencias de alternativas cubren exactamente E sin perder soporte repetido de J. |

Build Debug del proyecto experiments: PASS, cero errores. Build del proyecto tests dentro del intento focalizado: PASS. Apareció warning NU1900 de datos de vulnerabilidades NuGet inaccesibles; no se instalaron dependencias.
VSTest focalizado se intentó con `--no-restore`, filtro de la clase nueva y heap hard limit 16 GiB: **ABORTADO**, exit 1; `vstest.console` no conectó con testhost tras 90 segundos. No hay conteo VSTest passing/failed; no se reintentó ni aumentó timeout.
Comprobación suplementaria directa, en memoria y sin archivos: **45 casos InlineData + 8 Facts, 53 passed / 0 failed**, ejecutando únicamente métodos de la clase nueva con sus assertions xUnit. El primer despacho omitió los Facts por cómo PowerShell enumeraba arrays vacías; se detectó el conteo 45/53 y se ejecutaron aparte los ocho Facts. Host **.NET 10.0.11**, no VSTest/.NET 8 ni suite completa.
En el cierre inicial, por instrucción humana, VSTest y regresión completa quedaron para ejecución manual externa; entonces no se presentaron como PASS. Esa limitación instrumental no demostraba un defecto científico o conductual. La evidencia humana posterior se registra separadamente en sección 6, sin borrar el fallo IPC anterior ni atribuir esas ejecuciones a Codex.
DocConsistency: **PASS**. `git diff --check`: **PASS**. Enlaces relativos/whitespace de los cinco archivos autorizados, incluidos los tres nuevos untracked: PASS. Scope e index vacío verificados; ROADMAP, P3.B.0, evaluadores y estado/autoridad permanecen sin diff.
Preservación comprobada antes/después contra manifests sin cambios: 6 salidas P1, 8 P2, 12 P3.A y 5 exploratorias LANE.0, **31 archivos byte-identical donde se verificó**. No se recalcularon distribuciones ni se reprodujo ciencia para este control de integridad.

## 6. External Windows/.NET 8 VSTest Reverification

Evidencia aportada por el investigador humano en la solicitud de reconciliación: dos ejecuciones manuales desde Windows PowerShell en la raíz del repositorio, no ejecutadas por Codex. Entorno configurado y comando A exactos:

```powershell
$env:DOTNET_GCHeapHardLimit='0x400000000'
$env:DOTNET_GCConserveMemory='9'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MSBUILDDISABLENODEREUSE='1'
& 'C:\Program Files\dotnet\dotnet.exe' test 'tests\ManiaAddNotesLab.Tests\ManiaAddNotesLab.Tests.csproj' -c Release --no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --filter 'FullyQualifiedName~P3BLnAlternativeAcquisitionTests' --logger 'console;verbosity=minimal'
```

Resultado A reportado: target `net8.0`, runtime .NET 8.0.30, xUnit.net VSTest Adapter v2.8.2 de 64 bits; **53 passed / 0 failed / 0 skipped**, compilación Release exitosa y un warning NU1900. El transcript incluye `Correctas! - Con error: 0, Superado: 53, Omitido: 0, Total: 53`.
Comando B exacto, regresión completa del mismo proyecto usando esos outputs Release, sin nueva compilación por `--no-build`:

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' test 'tests\ManiaAddNotesLab.Tests\ManiaAddNotesLab.Tests.csproj' -c Release --no-restore --no-build -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --logger 'console;verbosity=minimal'
```

Resultado B reportado: **1050 passed / 0 failed / 0 skipped**, VSTest finalizado normalmente, con `Correctas! - Con error: 0, Superado: 1050, Omitido: 0, Total: 1050`. Los **53 focalizados están incluidos en los 1050**: no son 1103 tests distintos ni 1050 tests dedicados P3.B.
NU1900 significa que no se recuperó información de auditoría de vulnerabilidades NuGet: no es fallo de tests ni prueba de que la auditoría de dependencias pasó. No se altera ese warning ni la configuración para ocultarlo.
El bloqueo de comunicación testhost del sandbox sigue siendo un hecho histórico local; no se afirma haber reparado Codex. La validación formal externa .NET 8 elimina el pendiente de reverificación en el host humano. Las assertions directas .NET 10 de sección 5 permanecen apoyo histórico distinto; no sustituyen estas ejecuciones formales. No se repitió VSTest durante esta revisión.
No se aportaron TRX, timestamps de ejecución, hashes de binarios/fuentes probados ni receipts firmados; no se inventan. El transcript prueba los resultados reportados, pero no enlaza criptográficamente los binarios ejecutados con el árbol actual. El snapshot local de sección 9 muestra el código revisado y su continuidad; la aplicación de los tests a ese código queda sujeta a confirmar que no hubo cambios de fuentes tras las ejecuciones humanas.
Esta evidencia valida tests sintéticos/regresión del proyecto, no adquisición C11, recertificación, promoción o P3.B.1. Las limitaciones de provenance y exclusiones de sección 4 siguen vigentes.

## 7. Recursos, revisión y siguiente autorización

JSONL escribe un target cada vez, sin buffer de población completa ni donor graph global. Se ordena E y se agrupan referencias dentro del target; coste temporal O(E log E) y memoria adicional O(E + referencias), no O(toda la población de parejas).
El futuro caller debe procesar secuencialmente chart SHA/keymode/query/occurrence en orden ordinal estable, con inputs revisados y un bucket a la vez, y no retener todas las proyecciones. `WriteJsonLine` deja el orden entre targets y la vida del stream a ese caller.
Plan máximo 16 GiB incluyendo evaluación y exportación; requiere medición/gate antes de ciencia real, STOP si no cabe. No se ha medido ni validado consumo futuro C11 con estos tests pequeños; no hay retry automático, lectura de artifacts multigigabyte ni traversal físico.
Sentinels futuros sin recalcular aquí: 11 charts, 16.881 relaciones, estados 177/1.939/4.947/9.818, comparables 7.063, soportadas 2.116, operacionales 288 y soportadas operacionales 7. Adquirir todo el universo, no solo los siete supervivientes o los 1.939 ambiguos soportados.
El `NEEDS_REVIEW` inicial registraba la reverificación formal .NET 8 pendiente y la revisión independiente del instrumento; no registraba un defecto de implementación bloqueante. Los gates de provenance/adquisición ya estaban expresamente diferidos y no equivalen a evidencia adquirida.
**Estado de preparación reconciliado: READY_FOR_INDEPENDENT_ACQUISITION_AUDIT.** Evidencia externa registrada y auditoría estática prepublicación sin hallazgos BLOCKING en el alcance restringido de proyección. Es preparación para una revisión externa independiente, **no una declaración de que esa revisión ya pasó**, ni autorización para ejecutar.
Después se necesita autorización explícita de adquisición no oficial, freeze de fuentes/schema/provenance, bridge verificado y resolución del alcance de pair-level auditing bajo gate propio. Cualquier instrumentación adicional o acceso físico requiere permiso separado. P3.B.1 sigue no autorizado incluso después de preparar el extractor.
Sin cambios de generator, RNG, evaluator, defaults, comportamiento, cierres históricos, PROJECT_STATE o autoridad; sin rutas oficiales, binding/receipt/authority-state, staging, commit o push. Este reporte no afirma que la evidencia corregida completa ya fue adquirida.

## 8. Auditoría técnica estática prepublicación

Referencias de líneas del código sin modificar: **E** = [P3BLnAlternativeAcquisition.cs](../tools/ManiaAddNotesLab.Experiments/P3BLnAlternativeAcquisition.cs); **T** = [P3BLnAlternativeAcquisitionTests.cs](../tests/ManiaAddNotesLab.Tests/P3BLnAlternativeAcquisitionTests.cs); **P** = [tests csproj](../tests/ManiaAddNotesLab.Tests/ManiaAddNotesLab.Tests.csproj); **L** = [Lane0FeasibilityRunner.cs](../tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs).

| Área revisada | Evidencia estática y conclusión acotada |
|---|---|
| C1 — Aislamiento | E:55–123 usa exclusivamente target/holdout/bridge y Eligible; solo ordena/copia/agrupa/valida. No hay filtro que redecida membership, llamada a census/holdout/builder, acceso chart/archivo, RNG ni ruta oficial. Tipo y métodos internos, sin call site en generator/CLI/Web. |
| C2 — Preservación | E:88–103,153,175–180 copia T/S/J de cada objeto, agrupa por su J original y enlaza sus propios IDs; concatenación solo comprueba pairing, no fabrica output. Query y signatures se copian sin parseo, rounding, trim o cambio de case. El escaping JSON es representación; las cadenas válidas del productor se conservan al decodificar. S01–S05 y S16 ejercitan esas rutas. |
| C3/C4 — Identidad/provenance | E:7–8,35–40,61–68 verifica formato hex y consistencia chart/keymode; no autentica SHA, correspondencia con fingerprint o ejecución corregida. `CorrectedAcquisitionCertified` es siempre false, incluso con bridge sintácticamente válido y datos fabricados. S01/S17 lo hacen explícito; no hay claim de certificación basado en un hash posterior. |
| C5 — Exclusión | L:51–105 conserva target/group/parent/release/event, anchor igual/futuro, future-held, sintéticos y controles de integridad. L:665–715 construye tiempo e identidades corregidas; no se llama aquí ni se usa modo histórico. E solo recibe Eligible y counters; no prueba independientemente la corrección de cada rechazo. |
| C6 — Cardinalidad/estados | E:82–112,157–172 verifica referencias únicas, matching, cardinalidad J, flags, partición y cuatro estados contra E; AmbiguousIntegrity/integrity falla. Coincide con L:108–128 para resultados corregidos íntegros. Pairing explícito, ParentId requerido y donor IDs únicos son restricciones justificadas del formato G1 original, más estricto que el record genérico, no cambios de eligibility. |
| C7 — Serialización | E:49–53,77–92,128–133,175–180 usa orden ordinal de donors/J/referencias, números/enum mediante System.Text.Json y arrays originales; HashSet solo valida, no dicta orden. No timestamps ni fusión de targets; default ComponentOccurrenceIds→null y empty→[] conservan la distinción. El caller conserva stream y orden global; no hay garantía transaccional de I/O. |
| C8 — Tests/regresión | T contiene 8 Facts + 45 InlineData = 53 casos; usa el evaluator original (T:90,131,149,328–329,345), no una copia. T:53–62 impide joint artificial; T:214–234 no certifica origen. P:33–34 enlaza una sola vez el mismo archivo real junto a L; defaults del SDK compilan los tests locales, no duplican ese enlace. Los 1050 son la suite completa reportada, no cobertura dedicada ni exhaustividad formal. |
| C9 — Límites | Root args/identidad, arrays necesarias, counters y estado se validan antes de escribir; no hay file path/overwrite interno ni efectos de filesystem ocultos. E retiene/ordena E por target y referencias; memoria depende además de bytes de firmas/IDs y buffers del serializer. No se validó producción C11, streams defectuosos ni toda entrada malformada posible; no se declara PASS de esas condiciones no probadas. |

Registro de hallazgos; **ninguno BLOCKING para la preparación restringida**:

- **F01 — FUTURE_ACQUISITION_GATE**, E:7–8,39,61–64. Un bridge suministrado puede ser sintácticamente correcto y falso; esperado: autenticación independiente antes de aceptar evidencia humana. Importa porque ChartId no prueba SHA/fingerprint ni productor. Cobertura S01/S17 comprueba el límite, no la autenticación real. Acción: caller autorizado verifica mapping, fuentes e identidad del productor; diferido, sin cambiar código ni declarar certificación.
- **F02 — FUTURE_ACQUISITION_GATE**, E:18–22,40,114–119 y L:21–32. Solo hay counters y Eligible; faltan rechazados/razones individuales. Esperado antes de auditar admisión completa: evidencia por pareja con motivos solapados. S06–S10 comprueba agregados/membership, no exhaustividad por pareja. Acción: adquisición instrumental separadamente autorizada en el auditor existente; no inferir flags ni implementar otra política.
- **F03 — FUTURE_ACQUISITION_GATE**, E:77–92,126–133; T:179–193,341–347. Orden local determinista no prueba unicidad/orden de todos los targets, un chart SHA auténtico, cobertura 16.881 o presupuesto 16 GiB. Esperado: caller secuencial, joins/población únicos, sentinels y medición real bajo gate. S15 cubre permutaciones pequeñas; no carga real. Acción: verificar todo eso antes de adquisición; no llamar esta preparación resource-validated C11.
- **F04 — NON_BLOCKING**, E:77,128–133. El writer no es transaccional: un fallo de stream después de iniciar Serialize o al escribir LF puede dejar bytes parciales; el stream pertenece al caller. Esperado para publicación de un package: nunca aceptar salida incompleta. T:299–301 demuestra cero bytes para errores de consistencia previos, no atomicidad ante I/O; no hay test de stream fallido. Acción: futuro caller descarta package parcial, valida framing/checksums/totales y no reintenta ejecuciones autoritativas. No contradice el contrato de proyección por registro ni permite certificación falsa.
- **F05 — NON_BLOCKING**, E:77,136–138. Un miembro null dentro de Eligible incumple el contrato tipado y puede fallar en la clave de orden antes del guard de occurrence, con NullReferenceException en lugar de InvalidDataException. Esperado: no producir evidencia aceptada; eso sigue cumpliéndose porque Project precede toda escritura (E:131). Los guards de null raíz sí existen; el null interno no tiene caso dedicado. Acción: documentar diagnóstico no uniforme para entrada corrupta, exigir colección original no nula del productor autenticado; cualquier mejora diagnóstica futura requiere tarea propia. No altera datos válidos ni la política científica.
- **F06 — INFORMATIONAL**, E:136–154; L:665–688; T:9–14,323–329. Las fixtures ejercitan identidad/strings y holdouts fabricados, no reconstrucción física de LNs ni todos los invariantes de un chart. Esperado: describir validación de proyección sin convertirla en validación del pipeline real. S01–S17 cumplen ese alcance; no se prueba aquí builder→caller→package con corpus humano. Acción: conservar la distinción y revisar ese enlace solo bajo autorización futura. No se modifican tests/evaluator para expandir el claim.

F04/F05 son limitaciones de frontera documentadas: no selección errónea, pérdida de evidencia válida ni certificación falsa. No hay corrección de código autorizada o necesaria para declarar el paquete revisable; si una revisión independiente las considera bloqueantes para otro alcance, se requiere tarea correctiva explícita y nueva validación externa.

## 9. Snapshot de fuentes, diff y handoff

SHA-256 exacto de bytes locales al inicio de esta revisión; fuente/tests/csproj deben conservarlos al terminar. No son hashes independientes de los binarios ejecutados por el humano ni nuevas identidades científicas congeladas.

| Archivo / procedencia | SHA-256 |
|---|---|
| E, adición local ACQ.0; ausente del baseline | `1F8063061ED8216F15553163743FFA10182BAEB51C053EC0209326B1A65A1A22` |
| T, adición local ACQ.0; ausente del baseline | `FA5F0973C42F27628FA886B5F441AF18393C36974905A7D06836395F1997A589` |
| P, baseline publicado, bytes de `git show HEAD:path` | `04DCE5D23074F08E94CFBCC87927E8D6B18FA3637D5DBE2B1045295C2DED6366` |
| P, local ACQ.0 con un enlace Compile añadido | `22B0393F75EDFB21953CBE6E01FBC1E1178988763B8409A2CCE2760B23830509` |
| Este informe, local ACQ.0 antes de la enmienda documental actual | `7327CFB898D91F47543E0B64285B0C94AB85A4B289559265B7A5B2CA631A3738` |

E/T coinciden con los SHA registrados al finalizar su implementación; P conserva su único cambio esperado respecto de HEAD y se compara byte a byte/hash al inicio/final de esta revisión. No existe prueba criptográfica que enlace el transcript con los binarios; no se afirma identidad probada de esos binarios. El humano debe confirmar ausencia de cambios de fuentes posteriores a sus tests.
Identidades SHA-256 de patch UTF-8 emitido por `git diff --no-ext-diff --binary`: diff tracked inicial `7BE47320E8D18060747CFEFEC742081525884448F5A8E582151EE89DF2FE3ED1`; diff de P aislado `6F5671697829E9EF74325C3035DB7BEB85BC0141AE2DBA5A54F67515949D1EE4`. **Git diff no incluye los tres archivos nuevos untracked**; sus hashes/scope se registran por separado. El hash final del informe y del diff se entrega fuera del propio archivo para evitar identidad autorreferente.
Modificaciones de esta tarea: solo enmienda de este informe y descripción del enlace existente en DOCUMENTATION_INDEX. E/T/P no cambian; ROADMAP, P3.B.0 y estado canónico permanecen iguales al baseline. Los cinco archivos a publicar son E, T, P, este informe y DOCUMENTATION_INDEX; excluir los seis untracked ajenos, incluido el binding protegido.
Reconciliación de preservación: en la preparación anterior se rehashearon los 31 payloads. Ahora se reconfirmaron SHA de los cuatro manifests y presencia de las mismas 6/8/12/5 entradas; **no se rehashearon otra vez los 31 payloads**. No hay nueva demostración de integridad completa de su contenido en esta revisión ni modificación de artifacts.
Verificaciones documentales y de scope actuales: DocConsistency, `git diff --check`, whitespace/links de archivos nuevos y hashes E/T/P al inicio/final se registran en el handoff final. No se ejecuta VSTest ni ciencia para reiterar evidencia externa válida.
Commit recomendado para el humano: `Prepare P3.B corrected LN evidence acquisition and validate extractor`. Solo después de revisar el diff y confirmar continuidad de fuentes respecto de los tests; staging/commit/push permanecen exclusivamente a cargo del humano. La posterior revisión GitHub independiente aún no ha ocurrido.
