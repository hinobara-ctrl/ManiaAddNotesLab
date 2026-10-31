# P3.B.ACQ.2 Delivery 2 — Synthetic Authenticated Integration

Disposition: **SYNTHETIC_AUTHENTICATED_INTEGRATION_VALIDATED**, exclusivamente para datos sintéticos. Validación formal externa Windows/.NET 8.0.30 aportada por el investigador: 196/196 focalizadas y 1193/1193 de regresión, cero fallos y cero omitidos. No certifica fuentes reales, adquisición C11, recertificación, conducta o P3.B.1.

## A. Baseline y autorización

Baseline verificado: `main == HEAD == origin/main == 4253ea91d50693ff4af224b9fb283d9efb5b2ae5`, origin `https://github.com/hinobara-ctrl/ManiaAddNotesLab.git`. Tracked tree inicialmente limpio e index vacío. Se preservan los seis untracked ajenos: dos propuestas ASTRA, tres HANDOFF y el binding local protegido. Se inventariaron sus nombres; no se abrió el binding. Los directorios ignorados preexistentes y artifacts científicos no son outputs de esta entrega.

Autorización humana: implementación research-only y fixtures sintéticos de Delivery 2, sin lector de corpus ni entrypoint público. No se cambian estado canónico, políticas, autoridad, contratos, snapshots, generador o defaults. El cierre formal externo de [Delivery 1](RESEARCH_P3_B_ACQ_2_SINGLETON_EQUIVALENCE.md) permanece histórico: 67 focalizados y 1117 de regresión, incluidos esos 67; no valida el código nuevo.

## B. Componentes existentes reutilizados

| API | Uso exacto |
|---|---|
| `MapperEvidenceProfileBuilder.ComputeFingerprint` | Fingerprint original distinto del SHA de bytes. |
| `InteriorRelationFeasibilityResearch.Evaluate` | Replay estructural del censo original con charts sintéticos; conserva clase, beats y observaciones legacy. |
| `Lane0FeasibilityRunner.BuildG1Occurrences(..., false)` | Único builder de targets corregidos, AnchorTime e identidades future-held. |
| `Lane0SpatialResearch.Evaluate(target, V, true)` | Única autoridad del holdout completo en cada bucket exacto. |
| `P3BPairAuditAdapter.TraceAndReconcile` | Visitas singleton, counters superpuestos y membership ordenada contra ese mismo H/V. |
| `P3BLnAlternativeAcquisition.WriteJsonLine` | Formato ACQ.0 intacto de targets, donors elegibles y alternativas J. |

Referencias: [ACQ.1 enmendado](RESEARCH_P3_B_ACQ_1_AUTHENTICATED_EVIDENCE_ACQUISITION_DESIGN.md), [ACQ.0](RESEARCH_P3_B_ACQUISITION_PREPARATION.md) y [diseño LN–LN](RESEARCH_P3_B_LN_RELATION_ALTERNATIVES_DESIGN.md). No se llama al runner histórico-versus-corregido completo ni a una ruta oficial.

## C. Componentes nuevos

- `P3BAuthenticatedAcquisition.cs`: DTOs de expectativas sintéticas, validación, observación del runtime cargado, producción/verify, hashes streaming y workspace temporal de propiedad exclusiva.
- `P3BStructuralBridge.cs`: correspondencia exacta del censo y targets con las APIs existentes; exporta la relación original y su contexto.
- `P3BAuthenticatedAcquisitionTests.cs`: 76 casos Fact/InlineData sintéticos. Dos Compile links en el proyecto de tests permiten probar las mismas fuentes internas que compila Experiments por su glob existente.

No hay nuevo framework de autoridad, extractor, clasificador, predicate de elegibilidad, cache, CLI ni parser `.osu`.

## D. Contrato de confianza sintético implementado

`Validate/Produce/Verify` requieren manifest, fuentes in-memory y un `P3BTrustedSyntheticContext` separado, con referencia, digest del manifest, inventario físico/targets, código y runtime esperados. Los tests calculan los digests con SHA256/JsonSerializer propios antes de alterar el input; no llaman al helper de identidad del productor para establecer la confianza.

Un manifest autoafirmado sin expectativas externas se rechaza. No existe `Authorized=true` o certificación derivada de coherencia interna. Si un caller controla también el contexto de confianza, puede inventar una aprobación: **esta API no autentica al humano ni impide sustituir el trust anchor externo**. La frontera es explícita y solo está ejercitada con fixtures fabricados.

La identidad del manifest usa JSON tipado camelCase, enums como strings y Sources ordenados por PhysicalId. El SHA no es un hash canónico de un contrato histórico ni normalización de bytes científicos. Las referencias de código separan I/D históricos, SHA exactos de las fuentes ACQ.0/singleton aprobadas y SHA del assembly de integración. `ObserveRuntime` obtiene SHA del assembly realmente cargado, SHA de Core y `Environment.Version`; se comparan también contra las expectativas externas. El build declarado debe coincidir con ese assembly observado. Esto no constituye un runtime aislado/atestado ni prueba criptográfica del proceso de compilación a partir de fuentes.

## E. SHA científico, fingerprint y censo

Cada fuente lleva PhysicalId, bytes sintéticos inmutables, chart in-memory y censo. Cada expectativa fija SourceSha256, ScientificChartSha256, G1ChartFingerprint, KeyCount, CensusSha256 y TargetIds. Se calcula SHA sobre bytes exactos; en este contrato SourceSha256 y SHA científico deben coincidir, mientras el fingerprint se recalcula mediante la API original. No se usan títulos o filenames como evidencia.

Se rechazan sintéticos dentro de OriginalObjects, additions/articulaciones, schema incorrecto, inventario faltante/repetido, sustituciones, fingerprint/keymode/censo/hash discordantes y targets distintos del inventario externo. Dos PhysicalId distintos con igual contenido se validan individualmente y conservan ambas filas; solo entonces se deduplica el trabajo científico por SHA. Un duplicate con contexto/identidades conflictivas falla.

Los blobs del fixture **no son archivos `.osu`**. La asociación bytes→chart se establece mediante la tupla aprobada externamente y su fingerprint/censo; no se demuestra parsing de un archivo real. Ese vínculo y la autenticidad de un censo real siguen siendo dependencias externas para adquisición futura.

## F. Join estructural original

Se contrasta el censo suministrado con otro `InteriorRelationFeasibilityResearch.Evaluate` del chart original, comparando todos los campos de CompleteRelations, StructuralAnchors y CurrentGateAudit por ID único. No se consumen sus Holdouts históricos para soporte corregido. Su hash de procedencia incluye el censo completo, pero no convierte esos holdouts en autoridad.

`Chart SHA → ParentLongNoteId → AnchorId → WitnessLongNoteId → OccurrenceId` se une explícitamente. Los IDs originales indexan OriginalObjects conforme a la identidad del profile existente; no se interpreta la posición del witness dentro de ObservationIds del target. El anchor debe contener el occurrence y concordar en padre/tiempo. Los targets suministrados deben coincidir en todos sus campos con el builder corregido, distinguiendo arrays default/empty.

Cada fila conserva relación, anchor completo, parent/witness originales, observación legacy disponible, fingerprint, keymode y Q/T/S/J del target corregido. Beats decimal y timestamps se exportan sin redondeo ni conversión nueva. Los fixtures incluyen anchors fraccionarios (1001 ms a beat length 500). No se colapsan occurrences que comparten LN, anchor o firmas. Missing, duplicados, orphan, cruces de chart, endpoint, gate y targets falsos fallan; ni un digest de censo recalculado evita el replay estructural.

## G. Holdout corregido y singleton

Orden científico: SHA de chart, keymode (uno por chart admitido), familia/query exacto, OccurrenceId ordinal. V se congela una vez, ordenado por OccurrenceId, **antes** de Evaluate; ese mismo ImmutableArray se pasa al adapter. La visita mantiene DonorId y ordinal original. Buckets `(Family, ChartId, KeyCount, QuerySignature)` no se mezclan.

El H original permanece autoridad. El adapter reconcilia todos sus counters y donors elegibles; los flags simultáneos se retienen como `P3BPairAuditTotals`, incluidos unions/partición/integridad derivados. Una excepción o integrity failure impide completar el paquete. Projector ACQ.0 conserva alternativas y miembros J sin fabricar combinaciones marginales. Sus campos `CorrectedAcquisitionCertified=false` y `PairLevelExclusionEvidence=UNAVAILABLE_AGGREGATE_COUNTERS_ONLY` no cambian: pairs es evidencia separada del paquete nuevo.

## H. Esquemas, orden y verificación semántica

Schema nuevo: `p3b.synthetic-authenticated-acquisition.1`; modo `SYNTHETIC_RESEARCH_ONLY_NON_OFFICIAL`. Schema del censo original y `p3b.ln-alternative-acquisition.1` se exigen literalmente. JSON camelCase con strings enum, UTF-8 sin BOM, LF, representación decimal invariant y sin fechas/RNG. No se promete identidad byte a byte entre runtimes/serializadores distintos; build/runtime están en la procedencia.

| Archivo | Contenido y control |
|---|---|
| source_manifest.json | Inventario físico completo, fuentes, referencias/schema/código/runtime/contexto sintético. Sources en orden ordinal PhysicalId. |
| structure.jsonl | Una fila por relación/target, con IDs y hechos originales completos. |
| targets.jsonl | Bytes producidos por WriteJsonLine ACQ.0, sin esquema alternativo. |
| pairs.jsonl | Chart/key/query, TargetId, DonorId, ordinal, aceptación y todos los singleton counters; donors completos se encuentran en los targets del mismo bucket. |
| completion.json | Schema/mode/status sintético, digest de manifest confiado, conteos físicos/científicos/estructura/targets/visitas/aceptados y hash/tamaño de cada uno de los cuatro payloads. No se auto-hashea. |

`Expected` repite las APIs existentes desde inputs/expectativas confiadas y escribe los cuatro outputs esperados a streams de digest, sin retener el grafo de pares. Se compara SHA **y tamaño exacto** con readback de cada payload. Completion esperado también se calcula de nuevo y se compara byte a byte mediante digest/tamaño. Así se cubren todos los campos y filas, schemas, multiplicidad, orden y conteos sin confiar en los números declarados por el productor. Los TargetIds se contrastan antes contra inventario independiente. No es un segundo auditor independiente: un defecto común en APIs/serializer puede reproducirse; los tests externos y revisión siguen siendo necesarios.

Este verificador intencionalmente exige los bytes deterministas del contrato; no acepta JSON semánticamente equivalente con whitespace/campos reordenados. Alterar contenido y rehacer hashes/completion no basta. Se rechazan payloads faltantes, extras, directorios o reparse points dentro del paquete.

## I. Completion-last y aceptación fail-closed

Workspace nuevo bajo temp, nombre proceso+contador, lease exclusivo `.owned`; no recibe una ruta de corpus/output arbitraria. Cada paquete se crea una sola vez, sin overwrite/retry. Sus archivos son staging provisional en ese mismo directorio hasta que todas las condiciones se verifican. Streams se cierran y Flush(true) se solicita antes del readback; completion se crea **al final**, después de reconciliar y contrastar payloads. Luego se comprueba el inventario completo y completion antes de devolver éxito. Verify requiere otra verificación completa, no la mera existencia del directorio o un status string.

El diseño inicial incluía un rename opcional del directorio tras verificar. En el primer diagnóstico directo, Windows denegó Directory.Move en el temp del sandbox: 45 assertions completadas y 19 interrumpidas allí, sin aceptaciones. Se eliminó ese paso accesorio, usando el mismo directorio provisional y completion-last; no se suprimió ningún control de contenido, hashes o aceptación. Los casos finales repiten generación, verificación, interrupción y corrupción con esa semántica.

Fallos de callback, incluido el último donor, propagan excepción y dejan un prefijo inválido sin completion. Cancelación y excepciones de I/O no se convierten en evidencia aceptada. Los streams abiertos se cierran aun si una apertura posterior falla. Dispose limpia solo el root recién poseído, valida su ubicación absoluta dentro de temp y rechaza recorrer links. No elimina archivos preexistentes/ajenos.

No se prueba atomicidad física frente a power loss, fsync del directorio, almacenamiento remoto ni defensa contra otro proceso hostil que modifique simultáneamente archivos/inputs. Un completion parcial o alterado se rechaza en Verify; cualquier consumidor debe verificar y no confiar solo en su presencia. No es un receipt oficial ni un mecanismo durable de one-shot.

## J. Tests y verificaciones ejecutadas

Builds Release/net8.0, `--no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false`: proyecto Tests y proyecto Experiments, **PASS**, cero errores. Warning NU1900 de Core en cache: no se pudo consultar vulnerabilidades NuGet. No equivale a fallo de tests ni auditoría de dependencias aprobada.

Se intentó **una** ejecución formal focalizada combinada con el filtro de abajo, antes de las últimas ampliaciones/correcciones. Abortó exit 1: `vstest.console no pudo conectar con el proceso testhost después de 90 segundos`, PID informado 11220. No hubo resultados formales; no se cambió timeout ni se reintentó. Ese PID ya no estaba presente al comprobarlo después. El intento no valida el assembly final.

Tras recompilar las fuentes finales, diagnóstico suplementario por reflexión en procesos PowerShell independientes **.NET 10.0.11**, solo estas clases, Facts e InlineData con assertions xUnit originales:

| Clase | Assertions/casos completados | Fallos | Naturaleza |
|---|---:|---:|---|
| P3BAuthenticatedAcquisitionTests | 76 | 0 | Diagnóstico directo, no VSTest .NET 8. |
| P3BLnAlternativeAcquisitionTests | 53 | 0 | Diagnóstico directo ACQ.0. |
| P3BPairAuditAdapterTests | 67 | 0 | Diagnóstico directo; incluye cuatro medidas sintéticas existentes, no benchmarks nuevos ni validación formal. |

Los 76 nuevos cubren provenance y live runtime, source/manifest/code/schema falsos, duplicate físico, inventario independiente, joins, beats, census rehasheado, targets falsos, H/V/projector/pairs, alternativas con varios donors en J, Contradiction y NoContext, cambios T/S, cruces de charts, 17 corrupciones de payload rehasheadas, seis controles de inventory/completion, callback temprano/final, cancelación, no overwrite y permutación/generación byte-idéntica de los cinco archivos.

Codex no ejecutó la regresión completa tras el intento focalizado abortado: entonces no se había cumplido la condición previa de focalizados **formales** exitosos. El investigador realizó después las ejecuciones formales externas registradas abajo. Los 1117 externos de Delivery 1 permanecen como referencia histórica; no se suman a los resultados de Delivery 2 ni a los diagnósticos directos. Checks del cierre de implementación: DocConsistency **PASS**; `git diff --check` **PASS**; whitespace, 290 enlaces Markdown locales, scope e index vacío **PASS**, incluidos los nuevos untracked autorizados. La comparación de fuentes protegidas y los recálculos I/D históricos: **PASS**; ROADMAP coincide con su blob tras normalizar su CRLF preexistente conforme a Git. Ninguno de estos checks requiere corpus.

### External Windows/.NET 8.0.30 VSTest Reverification

Evidencia formal externa aportada por el investigador, desde Windows con runtime .NET 8.0.30 y proyecto net8.0:

| Ejecución formal externa | Passed | Failed | Skipped | Alcance |
|---|---:|---:|---:|---|
| Focalizadas Delivery 2 + ACQ.0 + Delivery 1 | 196 | 0 | 0 | 76 nuevos + 53 ACQ.0 + 67 singleton. |
| Regresión completa del proyecto | 1193 | 0 | 0 | Incluye los 196 focalizados y los 76 nuevos; no sumar ambos totales. |

Las dos ejecuciones VSTest se reportaron exitosas, con cero errores y cero omitidos. Estos resultados externos satisfacen la validación formal pendiente de Delivery 2; esta reconciliación documental no repitió tests, benchmarks ni ciencia. La evidencia se atribuye al investigador, no a una ejecución de Codex. No se aportaron aquí nuevos hashes de binarios o logs TRX para establecer un vínculo criptográfico independiente con los assemblies ejecutados.

Se conservan el aborto IPC de Codex, los diagnósticos suplementarios .NET 10.0.11 y NU1900. Los diagnósticos directos no se reinterpretan como VSTest ni se suman a sus totales. NU1900 sigue indicando que no pudo consultarse información de vulnerabilidades: no convierte los tests en fallidos ni acredita una auditoría de dependencias aprobada. Tampoco se atribuyen nuevas mediciones de recursos a .NET 8.0.30.

Comandos de referencia previstos para la reverificación externa, conservados para trazabilidad; los resultados anteriores son la evidencia humana aportada, sin afirmar una inspección independiente del log de cada comando. Ya no son pruebas pendientes ni se solicita repetirlas en esta tarea:

```powershell
$env:DOTNET_GCHeapHardLimit='0x400000000'
$env:DOTNET_GCConserveMemory='9'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MSBUILDDISABLENODEREUSE='1'
& 'C:\Program Files\dotnet\dotnet.exe' test 'tests\ManiaAddNotesLab.Tests\ManiaAddNotesLab.Tests.csproj' -c Release --no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --filter 'FullyQualifiedName~P3BAuthenticatedAcquisitionTests|FullyQualifiedName~P3BLnAlternativeAcquisitionTests|FullyQualifiedName~P3BPairAuditAdapterTests' --logger 'console;verbosity=detailed'
# Solo si el comando anterior termina con exit 0 y todos los focalizados pasan:
if ($LASTEXITCODE -eq 0) {
  & 'C:\Program Files\dotnet\dotnet.exe' test 'tests\ManiaAddNotesLab.Tests\ManiaAddNotesLab.Tests.csproj' -c Release --no-restore --no-build -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --logger 'console;verbosity=minimal'
}
```

Población focalizada validada externamente: 76 nuevos + 53 ACQ.0 + 67 Delivery 1 = 196. Regresión completa validada externamente: 1193, incluidos esos 196. No son 1389 pruebas distintas. El historial previo conserva su runtime y alcance propios.

## K. Recursos y límites

Ejecución secuencial, charts/buckets/targets ordenados; pairs se emiten uno a uno, sin grafo completo target×donor. Se copia solo el chart actual para aislar sus listas durante cada replay; la lista de fuentes/censos in-memory proviene del fixture. No se construye un corpus desde archivos. Hash/readback usa streams; no se guarda el archivo pairs completo en RAM. CancellationToken se consulta entre charts/targets/donors. Guard de memoria observa PrivateMemorySize64 y falla al alcanzar 16 GiB, sin cambiar criterios científicos. Los hijos dotnet recibieron heap limit `0x400000000`; no es un límite global del sistema ni de procesos PowerShell ya iniciados.

| Diagnóstico directo final | Elapsed ms | Private bytes al final | Peak WS del proceso |
|---|---:|---:|---:|
| Nuevos 76 | 3061,434 | 67.678.208 | 139.890.688 |
| ACQ.0 53 | 186,7134 | 40.792.064 | 103.096.320 |
| Delivery 1 67 | 628,2163 | 61.157.376 | 125.145.088 |

Son ventanas únicas con JIT/GC/loader/PowerShell/ruido, no CPU puro, benchmark estadístico o memoria exclusiva del componente. Máximo WS observado aquí ~133,4 MiB; no se agregan picos de procesos distintos como consumo simultáneo.

Cada Produce hace un pase de adquisición y otro de replay semántico; Verify separado agrega otro. Cada pase usa Evaluate más singleton Audit y la travesía de matching de Evaluate. Validate y Join también repiten census/builder. Los tests invocan estos pasos varias veces; **no es una adquisición real de un pase ni una prueba oficial de determinismo**. El sobrecoste singleton y los replays son explícitos, sin optimizaciones nuevas.

Limitación heredada: census, BuildG1FutureHeldIndex, V/H, proyección ACQ.0 y serialización síncrona pueden retener un chart/bucket/target y sus valores completos. No se demuestra una cota fija independiente del input para buffers del serializer original ni memoria de un censo humano grande. El guard consulta entre llamadas; no puede interrumpir una asignación interna ni garantiza pico absoluto menor a 16 GiB. No se alteran algoritmos para fingir esa garantía. Los fixtures acotados aquí caben holgadamente; la viabilidad C11 completa bajo ese techo sigue **no demostrada** y debe resolverse antes de autorizar una adquisición real, con parada si no es segura.

## L. Preservación histórica e identidades

Fuentes históricas, tests anteriores, documentos ACQ.0/ACQ.1/Delivery 1, guards/contratos, ROADMAP, PROJECT_STATE y autoridad permanecen sin editar. `Lane0FeasibilityRunner.cs` conserva bytes del blob Git publicado: SHA exacto `76291A57A53D62EA336BAA4335FC6383533B11CAB5E62CAD6C49057FCCE911A2`.

- I Counter Closure: `2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9`.
- D Phase 2: `D5931A815701C0FAB854B878373A8ED03F3E29BDEA17C98A428C7AF6B0F7023B`.
- ACQ.0 source: `1F8063061ED8216F15553163743FFA10182BAEB51C053EC0209326B1A65A1A22`.
- Delivery 1 adapter: `2B72CDD5A44797F3363D5F84A4C4F576F35C944F0267DB1F8706A8F47F232606`.

Hashes exactos de archivos implementados, distintos de identidades históricas de árbol:

| Archivo | SHA-256 |
|---|---|
| P3BAuthenticatedAcquisition.cs | `F8FF51D7E76283E18A801773BED495D7D9D1620F2ACC18E2C239F566AAE88728` |
| P3BStructuralBridge.cs | `7F81F897E59B39D808215A728044915C8353E9E08704626E17CC68E183C15D77` |
| P3BAuthenticatedAcquisitionTests.cs | `E8AC9D0CB2BD2434BA2CEB9D69A6F4A39AD123002EEBA5B697D6E67B26DC4F4E` |
| Tests csproj | `06BA6B96839883A14F951824FD0013DEED5F8788EC18A9F7B251D1F2B988111E` |

El SHA del propio informe se entrega fuera de su contenido para evitar una identidad circular. Los hashes del assembly son identidades de ejecución observadas en cada contexto sintético, no un nuevo harness histórico congelado.

## M. Requisitos restantes para adquisición real

No se abrió C11 ni ningún `.osu` real; no se crearon outputs científicos, bindings, receipts o authority-state. No existe un lector autorizado por este código. VSTest formal final y regresión sintética quedan satisfechos por la evidencia externa de J. Para una adquisición futura siguen faltando revisión independiente del alcance real, trust anchor humano externo y autenticación bytes→parse/censo, referencias aprobadas de build/runtime/código, entrada física exacta separadamente autorizada y viabilidad de recursos/I/O. No sustituirlo por el manifest autocreado ni interpretar el cierre sintético como autorización de acceso real.

Sentinels históricos para reconciliación **futura**, no cantidades medidas en esta entrega: 11 charts; 16.881 relaciones; 177 JointUnique, 1.939 JointAmongAlternatives, 4.947 Contradiction, 9.818 NoContext; 7.063 comparables, 2.116 supported; 288 operational y siete supported. Relaciones, targets, pares, donors aceptados, alternativas J y placements son denominadores distintos. Nada de esto concede selección generativa ni utilidad humana.

## N. Disposición y handoff

| Checkpoint | Evidencia sintética local preservada | Validación formal externa |
|---|---|---|
| A provenance | 28 casos sintéticos completados; trust externo sigue siendo dependencia explícita. | Incluido en 196/196 focalizadas y 1193/1193 de regresión, Windows/.NET 8.0.30. |
| B bridge | 19 casos de joins/corrupciones y replay corregido completados en diagnóstico sintético. | Incluido en ambas ejecuciones formales externas exitosas. |
| C package | 29 casos de determinismo, readback y bad controls completados en diagnóstico sintético. | Incluido en ambas ejecuciones formales externas exitosas. |

El cierre inicial fue NEEDS_REVIEW por validación formal pendiente tras el bloqueo IPC. Ese motivo queda resuelto con la evidencia externa de J, conservando íntegro el historial previo.

**SYNTHETIC_AUTHENTICATED_INTEGRATION_VALIDATED**, exclusivamente para P3.B.ACQ.2 Delivery 2 y datos sintéticos contrastados con expectativas sintéticas independientes. Los tres checkpoints quedan validados dentro de ese alcance. Permanecen todas las limitaciones de confianza, procedencia real, defectos comunes de replay, atomicidad física, callbacks, sobrecoste y recursos de D–M; los resultados externos no demuestran viabilidad C11 bajo 16 GiB ni autorización científica real.

Siguiente acción humana: revisión independiente y publicación manual de esta reconciliación documental, preservando las fuentes probadas. La tarea actual no solicita repetir las pruebas ya reportadas ni autoriza adquisición real, P3.B.1, recertificación, cambios conductuales o nuevos experimentos. Sin stage, commit o push por el agente.
