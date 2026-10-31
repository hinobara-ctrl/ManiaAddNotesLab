# P3.B.ACQ.2 — Delivery 1: singleton equivalence and synthetic resources

**SINGLETON_EQUIVALENCE_VALIDATED_SYNTHETIC — exclusivamente ACQ.2 Delivery 1; validación formal externa Windows/.NET 8 incorporada. Sin adquisición real ni autorización de Delivery 2.**

## A. Baseline y alcance

Verificado `main == origin/main == dab4f56d4a1725b1dd4dbfe2a0fe471e6aeab50d`, origin `https://github.com/hinobara-ctrl/ManiaAddNotesLab.git`. Tracked inicialmente limpio, staging vacío, seis archivos untracked preexistentes y artifacts ignorados preservados.
Autoridad: Delivery 1 de implementación/testing sintético según [ACQ.1 publicado](RESEARCH_P3_B_ACQ_1_AUTHENTICATED_EVIDENCE_ACQUISITION_DESIGN.md); no adquisición real ni P3.B.1. No se modifica diseño, ROADMAP ni estado canónico.
[ACQ.0](RESEARCH_P3_B_ACQUISITION_PREPARATION.md) y sus 1050 tests externos previos son antecedentes, no validación de esta entrega.

## B. Archivos de la entrega

- Nuevo [P3BPairAuditAdapter.cs](../tools/ManiaAddNotesLab.Experiments/P3BPairAuditAdapter.cs).
- Nuevo [P3BPairAuditAdapterTests.cs](../tests/ManiaAddNotesLab.Tests/P3BPairAuditAdapterTests.cs).
- [Tests csproj](../tests/ManiaAddNotesLab.Tests/ManiaAddNotesLab.Tests.csproj): un enlace Compile al adapter nuevo.
- Este reporte técnico y un enlace mínimo en DOCUMENTATION_INDEX.

Sin otros archivos fuente, runners, CLI, helpers externos, manifests de adquisición, joins estructurales o packages. El diagnóstico de recursos vive exclusivamente en el archivo de tests y devuelve JSON por memoria/stdout, sin crear archivos de evidencia.

## C. Identidades históricas

F = `tools/ManiaAddNotesLab.Experiments/Lane0FeasibilityRunner.cs`: SHA exacto inicial `76291A57A53D62EA336BAA4335FC6383533B11CAB5E62CAD6C49057FCCE911A2`, idéntico al blob Git de HEAD, no solo tras normalización.
Contrato Counter Closure v3: identidad histórica de árbol `2F938F18D98C6299214C080195633A68B68C688CABF49DC0F4DEFFCA9C1897D9`; declarada y calculada coinciden. Se usa la cadena completa contractual: el prompt contenía una omisión en su transcripción.
Phase 2 frozen dependencies: `D5931A815701C0FAB854B878373A8ED03F3E29BDEA17C98A428C7AF6B0F7023B`, declarada y calculada coinciden. No cambiar hashes para acomodar código nuevo.
Guard/verificador/contratos y fuente protegida permanecen intactos. No se ejecutaron verificadores históricos de autoridad ni se atribuye PASS a harness snapshots antiguos distintos del working actual; esa distinción sigue documentada en ACQ.1.

## D. API y responsabilidad

API interna: `TraceAndReconcile(target, ImmutableArray<Lane0Occurrence> exactVocabulary, authoritativeHoldout, referenceRequireTemporalIntegrity, onDecision)`.
La vocabulary llega ya congelada, se valida su key `(Family,ChartId,KeyCount,QuerySignature)` contra target y se recorre en el **orden original**, sin ordenar o deduplicar. Es validación de alcance, no otro predicate científico de exclusión.
Solo se llama `Lane0SpatialResearch.Audit(target, [donor], true)` para cada visita; no Evaluate singleton, census, builder, RNG, paths, objetos gameplay ni infraestructura oficial. El Holdout completo se devuelve por la misma referencia y no se repara/reclasifica.
`P3BPairAuditDecision` preserva ordinal, target/donor originales y Lane0LeakageAudit singleton completo; Accepted solo expresa si ese auditor devolvió su donor. No se añaden razones que el auditor no computa ni se construyen alternativas T/S/J.
Resultado conserva totals widened, número de decisiones y Holdout autoritativo. `ReferenceIntegrityFailed` señala AmbiguousIntegrity/counters de integridad/partición inválida; `ScientificAcceptanceCertified=false` siempre, incluso si la reconciliación diagnóstica retorna.
El caller recibe rows provisionales mediante sink síncrono; solo retorno normal certifica que la **reconciliación diagnóstica** terminó. No hay evidencia científica/publicación aceptada en esta entrega.

## E. Invariantes

A es `authoritativeHoldout.Leakage`; A_i procede exclusivamente del auditor original para una visita de V. Sumador long checked para todos los counters base, DonorsConsidered, UniqueExcluded y cantidad Eligible; derived unión future-held, IntegrityFailures y PartitionValid se comparan también.
La concatenación de E_i se compara incrementalmente con A.Eligible, en orden y con multiplicidad: familia, chart/keymode, IDs occurrence/group/event/parent, query, T/S/J, ObservationIds, ReleaseEndpointObservationIds, FutureHeldObservationIds, IsSynthetic, CompleteIdentity, ComponentOccurrenceIds y AnchorTime. Arrays preservan orden y distinción default/empty.
No se retiene un grafo de parejas en producción del adapter: se consume una decisión por vez y se compara el siguiente accepted contra la referencia. El callback puede retener fixtures pequeñas en tests; el diagnóstico de recursos solo cuenta records.
Los cuatro estados, matching, alternatives y support flags siguen en el Holdout original. El adapter no declara haber autenticado ese objeto ni recalcula estados científicos desde singleton results.

## F. Cobertura sintética implementada

67 casos declarados: 14 Facts y 53 InlineData, incluidos cuatro casos de recursos. Solo occurrences fabricadas, sin artifacts humanos ni `.osu` como fixtures.

| Control | Assertions principales |
|---|---|
| E01 | Joint exacto, objetos donor originales y misma instancia de Holdout. |
| E02/E03 | NoContext con motivos reales/empty vocabulary separado de Contradiction con E no vacío. |
| E04/E05 | Alternativas joint y repeated support de J distintos de trap marginal; nunca T de A + S de B. |
| E06/E07 | Equal/future anchors y future-held con donor anterior; counters temporal/identity separados. |
| E08/E09 | Razones solapadas con UniqueExcluded=1, self/observation, parent/group/event/release. |
| E10 | Synthetic/composition/incomplete/duplicate observations producen diagnóstico de integridad, no aceptación. Mispaired J se preserva como el auditor lo trata y el projector ACQ.0 existente lo rechaza; no se inventa un predicate. |
| E11 | Otros buckets fallan antes de emitir decisiones; visitas repetidas conservan ordinal/multiplicidad. El projector existente rechaza después duplicate occurrence ID; no se oculta con deduplicación. |
| E12 | Corrupción individual de los 15 counters base/partición y de los 18 fields completos del accepted record; default/missing evidence, modo incorrecto, visitas faltantes/adicionales y reference identity inválida. |
| E12 adicional | Excepción original en datos malformed, sink interrumpido, orden/inputs inmutables, composición multibucket frente a EvaluateAll y suma checked por encima de int32/overflow long. |

No se implementa otra política ni se debilitan tests existentes. Los fixtures copian patrones seguros de Lane0FeasibilityTests/ACQ.0; todos los outcomes iniciales vienen de los métodos originales. Las corrupciones de referencia en tests son bad controls explícitos.

## G. Compilación y VSTest: historial del entorno Codex

Comandos ejecutados previamente durante la implementación en Codex, con `DOTNET_GCHeapHardLimit=0x400000000`, `DOTNET_GCConserveMemory=9`, `DOTNET_CLI_USE_MSBUILD_SERVER=0`, `MSBUILDDISABLENODEREUSE=1`; no repetidos durante esta reconciliación documental:

```powershell
& 'C:\Program Files\dotnet\dotnet.exe' test tests/ManiaAddNotesLab.Tests/ManiaAddNotesLab.Tests.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --filter 'FullyQualifiedName~P3BPairAuditAdapterTests' --logger 'console;verbosity=detailed'
& 'C:\Program Files\dotnet\dotnet.exe' build tools/ManiaAddNotesLab.Experiments/ManiaAddNotesLab.Experiments.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
& 'C:\Program Files\dotnet\dotnet.exe' build tests/ManiaAddNotesLab.Tests/ManiaAddNotesLab.Tests.csproj -c Release --no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false
& 'C:\Program Files\dotnet\dotnet.exe' --list-runtimes
```

Ambos builds finales Release/net8.0: PASS, cero errores; warning NU1900 de Core por información de vulnerabilidades NuGet inaccesible. No significa auditoría de dependencias aprobada ni tests fallidos. Dos warnings iniciales nuevos (nullable CS8602 y xUnit2031) se corrigieron antes del build final; no se ocultan ni modifican dependencias.
El intento VSTest focalizado de Codex terminó **ABORTADO, exit 1**: `vstest.console no pudo conectar con el proceso testhost después de 90 segundos`; informó proceso 24916 aún activo al timeout. No se cambió timeout ni se reintentó. Target net8.0 y runtime 8.0.30 instalado verificados; en ese intento no se obtuvo ejecución formal de los tests ni runtime efectivo del testhost conectado. No se observó un fallo de equivalencia científica en ese output. Las ejecuciones externas posteriores se registran por separado; no se afirma haber reparado el IPC del sandbox.
El intento formal precedió las últimas correcciones del source/tests; no valida los binarios finales. Después se recompiló y se usó ese DLL Release final para diagnóstico directo.
Comprobación suplementaria, no VSTest: invocación por reflexión de solo los 63 casos de assertions no resource de esta clase, **63 passed / 0 failed**, bajo el host PowerShell **.NET 10.0.11**. No se ejecutaron otras clases ni se llama eso validación formal .NET 8.
Por separado, cuatro llamadas directas a `MeasureSyntheticBucket(8/32/128/256)` completaron las reconciliaciones y su comprobación de visits/records. Aquellas llamadas no se presentan como cuatro Theory cases VSTest pasados ni como 67 tests formales aprobados: son evidencia suplementaria histórica distinta de la posterior validación externa.

## H. Regresión

Codex no ejecutó la regresión tras su intento focalizado abortado. El investigador realizó después la regresión formal externa: **1117 passed / 0 failed / 0 skipped**, incluidos los 67 casos de Delivery 1. Los 1050 anteriores permanecen como antecedente del baseline; la evidencia posterior para esta entrega es la ejecución de 1117, no una suma de ambas poblaciones ni una ejecución atribuida a Codex.

## External Windows/.NET 8 VSTest Reverification

Evidencia aportada por el investigador humano: dos ejecuciones formales desde Windows PowerShell, proyecto/target `net8.0` y testhost **.NET 8.0.30**, completadas correctamente. Se registran como resultados externos reportados; esta tarea no repitió VSTest, benchmarks ni ciencia.
Comandos previstos que el investigador declara haber ejecutado, conservados para trazabilidad:

```powershell
$env:DOTNET_GCHeapHardLimit='0x400000000'
$env:DOTNET_GCConserveMemory='9'
$env:DOTNET_CLI_USE_MSBUILD_SERVER='0'
$env:MSBUILDDISABLENODEREUSE='1'
& 'C:\Program Files\dotnet\dotnet.exe' test 'tests\ManiaAddNotesLab.Tests\ManiaAddNotesLab.Tests.csproj' -c Release --no-restore -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --filter 'FullyQualifiedName~P3BPairAuditAdapterTests' --logger 'console;verbosity=detailed'
& 'C:\Program Files\dotnet\dotnet.exe' test 'tests\ManiaAddNotesLab.Tests\ManiaAddNotesLab.Tests.csproj' -c Release --no-restore --no-build -m:1 -p:UseSharedCompilation=false -p:NuGetAudit=false --logger 'console;verbosity=minimal'
```

| Ejecución formal externa | Passed | Failed | Skipped | Alcance |
|---|---:|---:|---:|---|
| Focalizada Delivery 1 | 67 | 0 | 0 | Clase P3BPairAuditAdapterTests, incluidos los cuatro tamaños sintéticos. |
| Regresión completa del proyecto | 1117 | 0 | 0 | Incluye los 67 anteriores; **no son 1184 pruebas distintas**. |

NU1900 reportado: NuGet no pudo consultar información de vulnerabilidades. No constituye fallo de tests ni prueba de auditoría de dependencias aprobada. No se oculta el warning ni se cambia configuración para hacerlo desaparecer.
Las mediciones siguientes pertenecen a esas ejecuciones externas .NET 8, no al host directo .NET 10 de secciones I/J:

| Bucket | Reference ms | Singleton ms |
|---|---:|---:|
| 8 | 0,1034 | 0,0534 |
| 32 | 2,1192 | 1,8895 |
| 128 | 16,78 | 29,56 |
| 256 | 15,3613 | 145,2885 |

Son mediciones individuales con JIT/GC/scheduling/ruido; no se promedian con las de .NET 10 ni se extrapola un speedup/sobrecoste fijo o viabilidad C11. No se aportaron aquí nuevas mediciones externas de allocation, memoria o GC: no se trasladan las anteriores como si fueran .NET 8.
Los hashes locales de adapter/tests/csproj coinciden con los registrados al terminar Delivery 1 y permanecen intactos durante esta reconciliación. No se proporcionaron hashes de binarios ejecutados, TRX, timestamps ni receipts firmados: no se inventan ni se afirma enlace criptográfico entre los binarios probados y el árbol actual. La evidencia externa se incorpora tal como fue aportada por el investigador.
La verificación formal pendiente del cierre inicial queda satisfecha por esa evidencia externa. El fallo IPC y las assertions/mediciones .NET 10 permanecen históricos; no se borran, reinterpretan como VSTest ni sustituyen a los resultados formales .NET 8.

## I. Mediciones observadas

Host real **.NET 10.0.11**, AppContext framework `.NETCoreApp,Version=v10.0`; DLL compilado para net8.0, pero esta ejecución directa no fue .NET 8. Cuatro tamaños fijos, secuenciales, una sola ejecución por tamaño sin warmup separado ni repeticiones estadísticas.
Reference mide Audit completo por target. Setup separado crea el Holdout mediante Evaluate; singleton mide adapter + validación/comparación + auditorías singleton + sink contador. Este ejercicio ejecuta P comparaciones reference, P para setup y P singleton: **3P en total**, no la estructura 2P propuesta para una futura adquisición con reference H ya disponible.

| n | P / records singleton | Reference ms | Setup H ms | Singleton+reconcile ms | Ratio singleton/reference | Alloc thread reference bytes | Alloc thread singleton bytes | GC reference 0/1/2 | GC singleton 0/1/2 |
|---|---:|---:|---:|---:|---:|---:|---:|---|---|
| 8 | 64 | 3,3230 | 1,3697 | 3,4667 | 1,0432 | 38.136 | 95.256 | 0/0/0 | 0/0/0 |
| 32 | 1.024 | 1,0106 | 0,9678 | 2,3253 | 2,3009 | 545.080 | 1.942.080 | 0/0/0 | 0/0/0 |
| 128 | 16.384 | 16,6184 | 9,7289 | 52,4340 | 3,1552 | 8.480.296 | 58.841.152 | 1/0/0 | 4/1/0 |
| 256 | 65.536 | 33,8227 | 18,8306 | 191,5751 | 5,6641 | 33.746.224 | 374.241.776 | 2/0/0 | 25/0/0 |

Allocation se midió con GC.GetAllocatedBytesForCurrentThread; adicionalmente GC.GetTotalAllocatedBytes(true) registró allocation managed de todo el proceso. Diferencias relevantes: n128 reference=8.481.640 y singleton=58.843.792 bytes process-wide; n256 singleton=374.241.800. En n8/n32 ambos contadores coincidieron con thread; setup thread/process coincidieron en los cuatro tamaños (43.680 / 570.360 / 8.584.680 / 33.927.856 bytes).
Los ratios son descriptivos y redondeados, no thresholds de aceptación ni benchmarks generalizables. El primer caso incluye JIT/cold startup y puede tardar más que n32; el aumento de ratio/allocaciones es compatible con reconstrucción repetida de sets, pero no prueba un modelo causal ni predice C11. Stopwatch mide tiempo elapsed, no CPU puro ni throughput de escritura en disco.

## J. Memoria, presupuesto y límites del diagnóstico

| n | Process peak WS antes bytes | Process peak WS después bytes | WS al terminar bytes | Private bytes al terminar | Elapsed total diagnóstico ms |
|---|---:|---:|---:|---:|---:|
| 8 | 84.856.832 | 84.938.752 | 84.496.384 | 28.594.176 | 11,4877 |
| 32 | 89.309.184 | 92.684.288 | 92.684.288 | 34.017.280 | 13,4437 |
| 128 | 93.147.136 | 105.172.992 | 105.172.992 | 45.682.688 | 113,6391 |
| 256 | 105.172.992 | 113.905.664 | 113.905.664 | 53.051.392 | 312,5584 |

PeakWorkingSet64 es máximo desde inicio del proceso PowerShell, compartido por tamaños secuenciales; no es pico aislado atribuible al adapter ni memoria total del conjunto de procesos. Process.Refresh/loader/JIT/GC y scheduling introducen ruido. GC counts son process-wide durante ventanas de medida; no se les atribuye causalidad exclusiva a una función.
GC allocation acumulada no es memoria retenida ni WS: n256 asignó unos 357 MiB en singleton, mientras el máximo WS del proceso fue unos 109 MiB. No hay grafo retenido de pairs, solo bucket/holdout actual, sumas y un resultado por visita. Las fixtures sí materializan arrays future-held de tamaño creciente, todos sintéticos.
Máximo autorizado planificado 16 GiB. El diagnóstico incorpora STOP conservador a 12 GiB de WS/private/GC committed observado, o 45 s por tamaño, antes/después de targets: son budgets de seguridad, **no criterios de performance científica**. No se alcanzaron ni elevaron. El host directo ya estaba iniciado: variables de heap del comando dotnet previo no constituyen garantía de hard cap de ese host PowerShell; aquí se cuenta con workload acotado y guard explícito, no se afirma aislamiento total de memoria.
No valida memoria de censo real/BuildG1FutureHeldIndex, tamaños de buckets humanos, I/O, discos, programas concurrentes ni adquisición completa dentro de 16 GiB. No benchmark C11, stress test grande ni optimización/caché del auditor.

## K. Fail-closed y limitaciones de autenticación

Counters, ordered E y fields discrepantes lanzan InvalidDataException; missing vocabulary/evidence o otro bucket no se convierten en donors rechazados. Original Audit exceptions y sink exceptions se propagan. Un prefijo de decisiones nunca es un éxito final ni package aceptado; no hay retries ni generación de completion.
AmbiguousIntegrity o counters de integridad se pueden reconciliar como **diagnóstico sintético**, con ReferenceIntegrityFailed=true y certificación científica false. Duplicated occurrence IDs y J mispaired muestran límites distintos: el auditor original no los clasifica todos como integridad; la proyección ACQ.0 existente sigue rechazándolos. Delivery 1 no inventa nuevos predicates para cambiar esa semántica.
Lane0Holdout no almacena requireTemporalIntegrity. El adapter exige declaración explícita true y usa exactamente ese modo; no puede autenticar que el caller creó antes H con ese setting. Tampoco A puede probar por sí solo la identidad de todos los considerados originales: otro vocabulario excluido con counters iguales podría no distinguirse desde agregados. Congelar/proveer V exacto y autenticar invocation/producer siguen siendo responsabilidad futura; no se implementa full provenance aquí.
La comparación de fields no prueba autenticidad de fuentes, intención del mapper, legalidad de placement ni selección. Sin nuevas reglas, ninguna aceptación científica se deriva de reconciliación por sí sola.

## L. Checks documentales y preservación

DocConsistency: **PASS**. `git diff --check`: **PASS**. Estructura Markdown, 290 enlaces relativos y whitespace/completitud de los cinco archivos autorizados, incluidos los tres nuevos untracked: **PASS**. Scope exacto e index vacío comprobados; seis untracked ajenos preservados.
Fuente protegida byte a byte idéntica al blob Git original; I/D permanecen iguales. Diseño ACQ.1, projector ACQ.0, ROADMAP, estado canónico, guards y verificadores sin cambios. Static check confirma un único call site Audit original y ninguna llamada nueva a evaluator, filesystem, RNG o entrada pública en el adapter.
Durante la preparación se reconfirmaron los SHA de cuatro manifests científicos locales conocidos; no se rehashearon payloads ni recrearon artifacts. No se ejecutaron verificadores de receipts para forzar PASS. La reconciliación actual solo actualiza este informe e incorpora validación formal externa; repite checks documentales y compara scope/fuentes, no tests ni artifacts.

## M. Disposición y revisión

El cierre inicial fue NEEDS_REVIEW por validación formal .NET 8 pendiente tras el bloqueo de infraestructura. Ese motivo queda resuelto documentalmente con los resultados humanos externos 67/67 y 1117/1117, sin borrar el historial del intento de Codex.
**SINGLETON_EQUIVALENCE_VALIDATED_SYNTHETIC**, exclusivamente para **P3.B.ACQ.2 Delivery 1** y sus controles fabricados. La evidencia formal externa valida esta entrega sintética; no certifica adquisición autenticada, corpus real, recertificación o conducta.
Se preservan íntegramente las limitaciones de sección K: autenticación del productor/modo/vocabulario original, suficiencia de agregados, prefijos de callbacks no atómicos y ausencia de aceptación científica automática. Las mediciones de ambas plataformas conservan su coste/ruido y no prueban viabilidad C11 ni adquisición completa dentro de 16 GiB. No autoriza H/V, nueva instrumentación, acquisition, packages autenticados o P3.B.1; Delivery 2 requiere otra autorización.
Nuevos hashes exactos de bytes del source/test/csproj finales (no nueva identidad histórica):

| Archivo | SHA-256 |
|---|---|
| P3BPairAuditAdapter.cs | `2B72CDD5A44797F3363D5F84A4C4F576F35C944F0267DB1F8706A8F47F232606` |
| P3BPairAuditAdapterTests.cs | `78C2BB96C05ED7D4D8D14956A424E944F6EADCE86B097B098C74B05ED1CEA0A2` |
| Tests csproj | `7D2C18B73C87BA7557EC69B572E40811DB61C9CCF71564FCE2725DA20A82A3A3` |

## N. Cierre documental y siguiente paso

Las ejecuciones externas previstas ya fueron reportadas como exitosas y están registradas con sus comandos; no se solicita repetirlas en esta tarea. Siguiente acción: revisión y publicación manual de la documentación reconciliada, preservando las fuentes probadas.
Esta enmienda solo modifica el informe. El índice y los restantes archivos pendientes se preservan por alcance, aunque su descripción anterior de validación pendiente no constituye ya el estado de Delivery 1 aquí reconciliado.
No corregir política, ampliar budgets o ejecutar ciencia a partir del resultado sintético. ACQ.2 Delivery 2, adquisición real y P3.B.1 siguen necesitando autorizaciones separadas. Sin staging/commit/push por Codex ni cambios a corpus, generador, contratos, guards, ROADMAP, PROJECT_STATE o autoridad.
