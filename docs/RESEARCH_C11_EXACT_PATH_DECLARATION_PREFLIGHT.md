# C11 Exact-Path Declaration and Preflight — diseño para revisión

**DRAFT RESEARCH ONLY — NO PHYSICAL ACCESS, IMPLEMENTATION OR SCIENTIFIC EXECUTION AUTHORIZED**

## 1. Baseline y pregunta de investigación

Fecha: 2026-10-29. Repositorio `hinobara-ctrl/ManiaAddNotesLab`, rama `main`, `HEAD == origin/main == 640845682c178742790e8a98bd1249b5ea253460`, ahead/behind `0/0`. Al iniciar no había archivos tracked modificados ni staged; los untracked protegidos permanecieron sin inspección.

Pregunta: ¿qué evidencia mínima permite demostrar que doce ubicaciones propuestas satisfacen el C11 científico congelado antes de considerar una futura ejecución irreversible? Se desarrolla el Diseño A recomendado en [la investigación publicada](RESEARCH_C11_LAYOUT_AUTHORITY_DESIGN.md), sin crear una autoridad real.

La respuesta propuesta exige cinco gates independientes:

| Gate | Evidencia que aporta | No autoriza automáticamente |
|---|---|---|
| G1: declaración humana | Membership físico propuesto, completo y literal | Acceso a archivos |
| G2: comprobación estática | Concordancia con manifest y reglas de paths; identidad del candidato revisada | Preflight físico ni aprobación de autoridad |
| G3: preflight finito con permiso separado | Doce lecturas y sus resultados, ligados al candidato y raíz declarados | Binding, ciencia ni autoridad de ejecución |
| G4: aprobación de autoridad nueva | Decisión humana independiente sobre tabla exacta y evidencia | Ejecución oficial |
| G5: eventual autoridad oficial nueva | Requeriría implementación auditada y autorización explícita propia | Retry del intento histórico |

Todos los componentes nuevos descritos son propuestas sin implementar. `PROJECT_STATE.json` y el cierre oficial permanecen intactos. El [cierre histórico](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_OFFICIAL_EXECUTION_CLOSURE.md) conserva `NON_PUBLISHABLE`, resultado científico `null`, cero pasadas, receipt consumido y prohibición permanente de retry/rearm/delete-to-retry. Su continuidad de corpus fue human-attested; este diseño no aporta prueba criptográfica del corpus físico actual.

## 2. Invariantes científicos congelados

Fuentes contrastadas, exclusivamente tracked: [manifest](g1_gate_runtime_manifest.json), [autoridad histórica](lane_0_corrective_successor_frozen_c11_explicit_path_authority.json) y [validador de referencias](../src/ManiaAddNotesLab.Core/Lane0CorrectiveSuccessorReferenceValidator.cs), `FrozenReferences`/`ValidateCore`.

| Invariante | Valor preservado |
|---|---|
| Contenidos únicos / slots físicos / duplicado adicional | 11 / 12 / 1 |
| Objetos originales únicos / keymodes | 50.836 / `{4, 7, 10}` |
| Manifest SHA-256 | `AC28C73F65B7FC896E02046E9715C8A24156FBB9B200439657B6A6F0F3E81445` |
| Contenido con dos ubicaciones | `322F995448A73713DCBECE3D140F4D516EF687DBC43CC140CFF14948566F906B` |
| Roles del duplicado | `LOCATION_07: DUPLICATE_PRIMARY`, `LOCATION_08: DUPLICATE_SECONDARY`; ORGT / DESTINY / BAIO, 7K, 1.653 objetos |
| Spring científico corregido | `E73B098AA0CB6FA3BECE45E9551EF225412F5E01F6398184093A40B944F0AAE0` |
| Referencias G1 históricas | Kikuo 9 + Spring corregido 2 = 11 |

Los once registros del manifest suman 50.836 objetos. El duplicado ocupa dos slots pero participa una vez en el conjunto científico. Las demás identidades tienen multiplicidad uno. Se conservan metadata, evaluator, referencias, thresholds, snapshots, RICE/G1 y canonicalización científica histórica. La autoridad histórica `DA86B97DA2E0309BE4C5FC035E54397846EA5B2DBA6989BDEDE4424939EDF884` sirve como fuente de asociaciones slot/contenido/rol, nunca como lista vigente de nuevas rutas.

## 3. Declaración humana propuesta

Formato conceptual mínimo; no es un esquema ejecutable ni una tabla preaprobada:

| Campo | Tipo y regla propuesta |
|---|---|
| `formatVersion` | Identificador de formato futuro, pendiente de aprobación |
| `manifestSha256` | Identidad científica histórica exacta |
| `corpusRootToken` | Literal de raíz suministrado por el humano; actualmente `UNDECLARED` |
| `rootInterpretation` | Una sola raíz Windows local absoluta, lectura de archivos relativos bajo ella; sin expansión de variables ni resolución relativa a cwd |
| `pathRulesId` | Identidad/versionado de las reglas siguientes, a congelar antes de implementar |
| `locations` | Exactamente doce entradas, ordenadas `LOCATION_00` a `LOCATION_11` |
| Cada entrada | `locationId`, `relativePath`, `chartSha256`, `family`, `keyCount`, `originalObjects`, `duplicateRole` |
| `declarationSha256` | Hash calculado del payload canónico, fuera del payload que se hashea |

**Las doce rutas físicas y la raíz siguen UNDECLARED.** No se completan nombres a partir de rutas históricas ni se eliminan sus prefijos. El humano debe proporcionar cada ruta literal y asignarla al slot correspondiente, incluida la ubicación adicional del duplicado. Metadata/SHA/roles esperados se derivan de los artifacts tracked, sin inventar nuevas expectativas. La etiqueta descriptiva `FLAT_ROOT_PLUS_ONE_EXPLICIT_DUPLICATE`, si se utiliza, no reemplaza las doce entradas.

Gramática propuesta para `relativePath`: `segmento ("/" segmento)*`, con basename final terminado literalmente en `.osu`. Cada segmento es no vacío, ya está en Unicode NFC y no es `.` ni `..`. Rechazar NUL, controles, caracteres Unicode de formato invisibles, `< > : " | ? *`, backslash y `~`; no aceptar globs, escapes de shell ni expansión de variables. Rechazar segmentos con espacio o punto inicial/final como política conservadora; los espacios y puntos internos pueden conservarse. No hacer trim, case-fold, corrección de nombre ni normalización Unicode para aceptar una entrada distinta.

Se rechazan `/` inicial/final, `//`, paths absolutos, UNC, namespaces de dispositivo/extended-path, drive-relative y drive syntax en rutas relativas. El rechazo de `:` impide ADS. Rechazar nombres de dispositivo Windows, sin distinguir case y aun con extensión: `CON`, `PRN`, `AUX`, `NUL`, `COM1..9`, `LPT1..9`, variantes con superíndices `¹²³`, `CONIN$` y `CONOUT$`. El rechazo de `~` excluye uso explícito de aliases 8.3. Estas restricciones son de diseño; si una ruta humana no las cumple, queda bloqueada para revisión, no se reescribe automáticamente.

Conservar el spelling declarado en JSON, pero detectar colisiones con comparación ordinal sin distinguir case para Windows. Rechazar pares que colisionen, incluidos prefijos donde una ruta de archivo sería directorio de otra. No se promete verificar capitalización física ni distinguir aliases físicos mediante esta gramática. Versionar las reglas y probarlas sobre la plataforma aprobada.

La raíz propuesta admite solo forma local con drive absoluto y componentes inequívocos; UNC, raíz de volumen amplia y namespaces especiales quedan fuera del alcance mínimo. Su token se valida léxicamente sin consultar disco en G2. Solo el permiso G3 permitiría interpretarlo con APIs de paths y combinar los doce relativos. Su spelling y raíz canónica observada quedarían registrados. Esto no acredita ausencia de junctions ni identidad física estable.

## 4. Reglas de verificación estática

Sin abrir el corpus, G2 comprobaría: doce entradas con el conjunto exacto de IDs; once SHA esperados; dos entradas para el duplicado con sus roles exactos y una para cada otro contenido; asociación slot/SHA/rol preservada; paths únicos según las reglas Windows; concordancia exacta de familia/keymode/objetos con el manifest; suma única 50.836 y keymodes `{4,7,10}`. Rechazar cualquier `UNDECLARED`, propiedad faltante/extra, clave JSON repetida o valor fuera de tipo. Esta propuesta no permite reasignar IDs científicos para acomodar ambigüedad física.

Canonicalización propuesta del candidato: UTF-8 sin BOM, claves ordinalmente ordenadas de forma recursiva, array en orden de ID fijo, enteros exactos, sin whitespace insignificante ni transformaciones de strings. El payload incluye raíz literal, reglas y doce entradas; excluye su propio hash y la decisión humana. Debe fijarse el algoritmo/encoder con vectores de prueba antes de implementar, sin reutilizar por accidente la canonicalización tipada del manifest.

Exigir hash calculado = declarado = digest exacto revisado independientemente por el humano como entrada del preflight. Ese permiso de lectura futura no equivale a aprobación G4. Recalcular declaración y hash juntos no concede permisos. La decisión de aprobación se registra separadamente y referencia el digest; no surge de un campo `authorized=true` auto-declarado.

| Propiedad | Garantía publicada frente a trabajo futuro |
|---|---|
| Hash científico calculado/declarado/de confianza | Existe en `FrozenC11ManifestResearch.Load`, [fuente](../src/ManiaAddNotesLab.Core/FrozenC11ManifestResearch.cs) |
| Doce slots, once contenidos, metadata, roles y multiplicidad | Existe para la autoridad histórica en `LoadFrozenPathAuthority`/`ValidatePlan`, [adapter](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorFrozenC11Adapter.cs) |
| Paths relativos, no `..`, no backslash; lectura contenida | Controles actuales de `ValidatePlan` y `DirectCorpusReader.ReadExact` |
| Colisiones de case, gramática Windows completa, candidatos nuevos y approvals | Requerirían implementación nueva; unicidad actual de paths usa `StringComparer.Ordinal` |
| Preflight independiente, artifact de evidencia y gate de frescura | Requerirían diseño aprobado, implementación y pruebas nuevas |

La autoridad histórica exige su hash fijo `DA86…`; no admite automáticamente esta declaración. No se propone editarla para que acepte nuevas rutas.

## 5. Diseño del futuro preflight físico

**No se ejecuta ahora.** El permiso humano separado tendría que fijar candidato/digest, raíz literal, los doce paths exactos derivados, versión del verificador, alcance temporal y un destino de evidencia independiente fuera del corpus y de la autoridad oficial. Mientras raíz o rutas estén UNDECLARED, el permiso no puede concretarse y G3 permanece bloqueado.

Permitir exclusivamente interpretación autorizada de la raíz, containment léxico de cada combinación y lectura secuencial de bytes de los doce archivos, en orden de ID. No escribir, copiar, renombrar, reparar o borrar archivos del corpus; no invocar el runner oficial. Sin recursión, enumeración de extras, Songs, búsqueda por nombre/hash, fallback ni lectura de otras ubicaciones. La escritura permitida sería solo el artifact de evidencia en el destino expresamente aprobado, sin overwrite implícito. No se crea receipt oficial ni se consume una autorización científica.

Para cada slot: abrir el archivo exacto, leer hasta EOF bajo límites de recursos preregistrados, calcular SHA-256 de los bytes completos y parsear esa misma captura en memoria; comprobar keymode, objetos y familia. La receta de familia ya descrita en `C11CorpusDiscovery.Describe`/`Metadata`/`Family` es Artist/Title/Creator con whitespace consolidado y mayúsculas invariantes, [fuente](../src/ManiaAddNotesLab.Core/C11CorpusDiscovery.cs). Una implementación futura tendría que reutilizar o reproducir auditadamente esa semántica sin llamar rutas de discovery/enumeración. No añadir una expectativa de Version que el manifest no congela.

Cada copia duplicada debe leerse y verificar el SHA por separado; no inferir la segunda a partir de la primera. Agrupar resultados por SHA únicamente después para comprobar multiplicidad y total único. El conjunto final de contenidos debe ser exactamente el del manifest.

Ante ausencia, error de lectura, truncamiento, límite de recurso, parse inválido, contenido/metadata distinto o incoherencia de raíz/declaración, abortar el preflight sin fallback ni retry automático. Preservar resultado parcial y primer fallo con ID y categoría estable. Solo doce slots comprobados sin fallos permiten un resultado descriptivo `MATCH_AT_OBSERVATION`; ese resultado no autoriza otro gate.

Evidencia futura verificable propuesta:

- Payload determinista: versión de formato, digest del candidato/reglas/manifest, raíz literal y canónica observada, identidad exacta del verificador, doce filas ordenadas con SHA esperado/observado, byte count, metadata/rol, estado de lectura y agregados únicos. Sin contenido completo de charts.
- Envelope del evento: referencia al permiso humano G3, inicio/fin UTC, plataforma/runtime, identidad/digest del payload y resultado parcial/completo. Tiempos no forman parte del payload estable entre observaciones, pero sí de la identidad del envelope del evento.
- Canonicalización y campos exactos preregistrados; el consumidor recalcula los hashes y coteja todas las filas contra candidato y manifest, no solo el agregado. La procedencia y aprobación humana se verifican independientemente: un hash correcto no autentica por sí solo quién hizo una observación.

La evidencia demuestra las doce lecturas observadas, no ausencia de otros archivos en el directorio. No se añade enumeración para ampliar esa afirmación.

Su fuerza depende del verificador/runtime y de la procedencia aceptados. Un reporte inventado que copie todos los valores esperados no se distingue de una lectura real por checksums y consistencia interna solamente; no se atribuye esa capacidad al consumidor del artifact.

## 6. Receipt y límites de frescura

El [worker oficial](../tools/ManiaAddNotesLab.IntegrationResearchWorker/Program.cs), `RunOfficial`, mantiene `RECEIPT_VERIFIED` antes de recibir/interpretar CorpusRoot y admitir el corpus. El preflight propuesto es una actividad distinta con permisos G3; no se inserta delante del receipt en esa capacidad histórica ni reutiliza binding, receipt, authority-state o ExecutionRoot consumidos.

La evidencia es observación temporal. Entre preflight y una ejecución futura pueden cambiar bytes, reemplazarse un archivo o la raíz, alterarse la declaración o cambiar la interpretación de paths. Incluso con los mismos tokens y timestamps, no hay prueba automática de que el objeto físico siga siendo el mismo.

Frontera fail-closed propuesta antes de considerar una futura autorización irreversible: exigir evidencia completa, permiso/provenance verificables, candidato/raíz/reglas/manifest coincidentes y ventana de frescura explícitamente aprobada. El plazo máximo y reglas de invalidación están **UNDECLARED**; no se inventa un número. Evidencia ausente, incompleta, vencida, timestamps no confiables, declaración diferente o cambios/reemplazos conocidos bloquean el gate. Un cambio del candidato exige G2 y permiso G3 nuevos; no se corrige el artifact previo.

Recomendación temporal: requerir un preflight independiente fresco para cada eventual decisión de ejecución, dentro de la ventana que apruebe el humano. No refrescarlo por iniciativa del runner. La ventana limita antigüedad; no prueba inmovilidad. Debe aceptarse explícitamente el supuesto de estabilidad operativa entre observación y uso; si no puede aceptarse, bloquear y evaluar A3.

La eventual admisión oficial volvería a comprobar todos los hashes/metadata después de su propio receipt, antes de ciencia. Esa revalidación detectaría drift posterior, pero el intento nuevo podría quedar consumido; A2 reduce el riesgo de errores conocidos, no lo elimina. Ninguna verificación anterior prueba identidad futura ni garantiza que doce lecturas secuenciales sean una snapshot atómica del directorio.

El threat model sigue siendo léxico y operativo: no protege contra OS/admin hostil, toolchain comprometido, filesystem malicioso ni manipulación privilegiada de symlinks/junctions. `GetFullPath` no demuestra identidad física. No añadir escaneos o garantías contra aliases físicos bajo este diseño.

## 7. Comparación A1 / A2 / A3

| Alternativa | Complejidad y evidencia | Permisos adicionales necesarios | Riesgo restante |
|---|---|---|---|
| A1: solo declaración estática | Menor; demuestra coherencia del plan, no existencia física | Una futura ejecución con acceso post-receipt, si llegara a aprobarse | Puede repetir el error de layout y consumir el intento antes de ciencia; insuficiente para establecer correspondencia física previa |
| A2: declaración + preflight finito | Intermedia; doce correspondencias SHA/metadata observadas antes de decidir ejecución | Implementación de verificador auditada, permiso separado de doce lecturas y evidence output; sin autoridad científica | Drift entre lectura y uso, raíz sustituida, observaciones no atómicas; posterior admisión sigue obligatoria |
| A3: snapshot estable aprobada | Mayor; podría preservar un objeto de entrada estable bajo garantías documentadas | Permiso separado para copiar/capturar y custodiar snapshot, raíz destino explícita, tecnología y verificaciones adicionales | «Read-only» por convención no es inmutabilidad; riesgos de custodia, aliases y toolchain según mecanismo |

A3 solo se justifica si el humano exige estabilidad superior o existe evidencia de mutaciones que A2 no controla. Copiar los doce archivos no crea automáticamente inmutabilidad. No se propone infraestructura de snapshot ahora ni se autoriza copiar C11.

## 8. Matriz de tests negativos propuestos

Pruebas futuras exclusivamente sintéticas hasta permiso distinto; no se implementan ni ejecutan en esta investigación.

| Mutación / condición | Resultado esperado |
|---|---|
| Raíz/path UNDECLARED; 11/13 slots; ID repetido o desconocido | Bloqueo estático; cero lecturas |
| SHA ajeno al manifest, slot reasignado, rol invertido, duplicado con multiplicidad 1/3 | Rechazo semántico antes de acceso |
| Familia/keymode/objetos declarados diferentes | Rechazo contra expectativas tracked |
| `..`, `.`, segmento vacío, backslash, absoluto/UNC/drive-relative/ADS | Rechazo de gramática, sin intentar resolver archivos |
| Case collision, prefijo archivo/directorio, trailing space/dot, dispositivo, alias 8.3, Unicode no canónico | Rechazo; sin reparación del path |
| Manifest o candidato alterado con hash declarado antiguo | Rechazo de integridad |
| Candidato y hash declarado alterados juntos | Rechazo contra digest independiente aprobado; no concede permiso |
| Permiso G3 ausente o root/digest diferente | Cero lecturas y cero ejecución |
| Archivo ausente/ilegible, parse inválido, SHA/metadata físicos incorrectos | Aborto con primer slot fallido; sin fallback y sin ciencia |
| Segunda copia faltante aunque exista otra copia fuera del plan | Aborto del slot; ninguna búsqueda de sustituto |
| Extras/señuelos fuera del plan | Lector espía demuestra que no se leen ni enumeran; no se afirma ausencia global |
| Evidencia parcial, rehasheada con filas inconsistentes con candidato/manifest, tool identity distinta o permiso inválido | Rechazo del consumidor por cross-check semántico/provenance |
| Evidencia vieja, declaración drifted, root reemplazada o cambios conocidos | Bloquear decisión futura; nuevo permiso/observación si el humano lo autoriza |
| Cambio de bytes posterior al preflight | Nueva admisión post-receipt rechaza antes de ciencia; no hay garantía de evitar consumo |
| Intento de usar preflight para rearmar el receipt histórico | Rechazo de autoridad; consumo histórico preservado |

## 9. Enfoque mínimo recomendado

Recomendar **A2** para satisfacer la pregunta de correspondencia física previa. A1 no genera esa evidencia; A3 añade infraestructura cuya necesidad todavía no está demostrada. A2 requiere una declaración exacta revisada, comprobación estática, permiso de lectura distinto y evidencia completa/fresca. Cada transición exige decisión explícita; un PASS no emite autoridad.

Lo mínimo suficiente es una prueba de correspondencia en el momento observado, más un gate humano que acepte sus límites temporales y exija nueva admisión oficial si alguna ejecución futura llega a autorizarse. Si el objetivo humano fuera garantía continua hasta uso, A2 no la cumple: detener y diseñar/aprobar A3 u otro mecanismo antes de avanzar. No relajar el objetivo para emitir un PASS.

No se crea un contrato, autoridad de paths, executable verifier, binding ni receipt. La continuidad científica física sigue pendiente de verificación separadamente autorizada.

## 10. Preguntas pendientes y gates humanos

El humano debe decidir/proporcionar: doce rutas exactas y raíz literal; ubicación adicional del duplicado; aprobación de gramática Windows y límites de recursos; formato/canonicalización del candidato y evidencia; identidad del verificador a auditar; permiso G3 y destino de evidencia; ventana de frescura, confianza en timestamps y supuesto de estabilidad; y aceptación explícita de que los extras no se enumeran.

Después harían falta autorizaciones distintas para implementar/probar sintéticamente un verificador, ejecutar el preflight físico y aprobar una autoridad nueva. El orden y alcance de cada autorización se deben documentar antes de actuar. Cualquier eventual implementación oficial y decisión de ejecución exigirían su propia revisión independiente; este documento no las concede ni modifica las autorizaciones actuales.

Validación de esta investigación: DocConsistency y diff-check, sin VSTest ni nueva afirmación de tests científicos. Se preservan las referencias a `1306/0/0` previamente verificados externamente y `31/0/0` de la suite específica; no se afirma una nueva ejecución completa para este baseline.

**C11 DECLARATION AND PREFLIGHT DESIGN READY FOR INDEPENDENT REVIEW — NO PHYSICAL ACCESS OR EXECUTION.**
