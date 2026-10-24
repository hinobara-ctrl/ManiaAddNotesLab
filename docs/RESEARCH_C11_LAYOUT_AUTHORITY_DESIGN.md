# C11 Layout Authority Remediation — investigación de diseño

**DRAFT RESEARCH ONLY — NOT A FROZEN CONTRACT — NO SUCCESSOR OR EXECUTION AUTHORIZED**

Fecha: 2026-10-24. Baseline de investigación: `a8301934d7b05b06178beea382323f5b9786ea55`, rama `main`, idéntico a `origin/main`, ahead/behind `0/0`, sin modificaciones tracked ni staged al iniciar. Este documento es una propuesta no autoritativa para revisión humana. No contiene una nueva lista aprobada de paths ni un perfil ejecutable.

## 1. Alcance y baseline

Pregunta: ¿cómo admitir el mismo C11 científico congelado mediante una representación física explícitamente autorizada, preservando identidad científica y admisión finita, sin reabrir el intento oficial consumido?

La respuesta de diseño es conservar el manifest científico histórico y autorizar por separado un conjunto finito de ubicaciones físicas. Una representación nueva requiere una autoridad nueva y revisión independiente; no hace válido retrospectivamente el layout que falló. Se comparan dos formas de materializar esa separación: una autoridad exact-path nueva y específica (A), o un modelo reutilizable de perfiles explícitos (B).

Se estudiaron únicamente documentos y código versionados en el baseline, mediante lecturas de Git. No se inspeccionaron C11, Songs, ExecutionRoot, `.artifacts/`, bindings locales, receipt ni authority-state. No se buscaron archivos `.osu` físicos. Los paths históricos citados son metadatos públicos; no se abrieron los archivos que describen.

El estado canónico permanece `LANE.0.CORRECTIVE_SUCCESSOR.OFFICIAL_EXECUTION_CLOSURE`, `COMPLETE / NON_PUBLISHABLE`, con `nextRecommendedPhase = null` y `nextRecommendedAction = NONE`. El documento no modifica esa máquina de estados ni añade autorización de implementación, binding, acceso físico o ejecución.

La evidencia de tests recibida es: suite completa previamente verificada externamente `1306/0/0`; CorrectiveExecutionPreparation reverificada externamente `31/0/0` para la publicación actual. No se afirma que las 1306 pruebas se hayan ejecutado nuevamente después del último commit. Esta investigación tampoco constituye una nueva validación de la suite completa.

## 2. Resumen del fallo histórico

Fuente: [cierre oficial](PHASE_LANE_0_CORRECTIVE_SUCCESSOR_OFFICIAL_EXECUTION_CLOSURE.md), apartados «Resultado oficial final» y «Fallo de admisión C11».

El intento oficial asociado a `f439b1f05bef0a4442e09a018cf003cb0cf35b5e` alcanzó receipt durable y `RECEIPT_VERIFIED`. La admisión comenzó por `LOCATION_00` y lanzó `DirectoryNotFoundException` al leer la ruta relativa congelada:

`20260906-131826-08255ad9b6104a4bac32bcbc4a445ed5/BUTAOTOME - Hakanaki Mono Ningen (YuEast 2018) [fake].osu`

El cierre documenta un CorpusRoot humano con layout aplanado más nuevo frente a una autoridad que esperaba directorios encapsulados `20260906-*`. No se deducen aquí los nombres ni la disposición de la representación actual a partir de los basenames históricos. Tampoco se afirma que las once ubicaciones posteriores fueran inspeccionadas: el fallo observado fue el de `LOCATION_00`.

El resultado permanece:

| Propiedad histórica | Valor preservado |
|---|---|
| Clasificación | `NON_PUBLISHABLE` |
| Resultado científico | `null` |
| Pasadas científicas iniciadas / completadas | `0 / 0` |
| Receipt consumido | `true` |
| Authority-state | `RECEIPT_VERIFIED_ATTEMPT_CONSUMED` |
| Fallo | `C11_EXACT_PATH_ADMISSION_LAYOUT_MISMATCH` |
| Ubicación fallida | `LOCATION_00` |
| Retry / rearm / delete-to-retry | `PROHIBITED` |
| Successor / remediation authorization / promotion | `NONE` |
| Cambio conductual | `false` |

**HUMAN-ATTESTED SAME SCIENTIFIC C11; THIS RESEARCH DOES NOT ADD A NEW CRYPTOGRAPHIC CORPUS-EQUIVALENCE CLAIM.** El fallo demuestra incumplimiento de la autoridad física esperada. No demuestra drift de contenido ni equivalencia criptográfica del corpus aplanado. El intento consumido queda cerrado con independencia de cualquier decisión futura.

## 3. Identidad científica versus identidad física

La evidencia se contrastó entre [manifest histórico](g1_gate_runtime_manifest.json), campos `manifest.charts` y `canonicalSha256`, y [autoridad explícita histórica](lane_0_corrective_successor_frozen_c11_explicit_path_authority.json), campos `authority.locations`, conteos y `canonicalSha256`.

| Invariante | Resultado de contraste de metadatos tracked |
|---|---|
| Contenidos científicos únicos | 11 |
| Slots físicos autorizados | 12 |
| Ubicación duplicada adicional | 1; dos slots para un mismo contenido |
| Objetos originales únicos | 50.836, suma de los 11 registros del manifest |
| Keymodes | `{4, 7, 10}` |
| Identidad histórica del manifest | `AC28C73F65B7FC896E02046E9715C8A24156FBB9B200439657B6A6F0F3E81445` |
| Identidad de autoridad de paths histórica | `DA86B97DA2E0309BE4C5FC035E54397846EA5B2DBA6989BDEDE4424939EDF884` |
| Contenido duplicado | `322F995448A73713DCBECE3D140F4D516EF687DBC43CC140CFF14948566F906B` |

Los 12 registros se corresponden por SHA con exactamente un registro científico cada uno y coinciden en familia, keymode y número de objetos. El duplicado corresponde a `ORGT | DESTINY | BAIO`, 7K, 1.653 objetos, con roles `DUPLICATE_PRIMARY` y `DUPLICATE_SECONDARY` en `LOCATION_07` y `LOCATION_08`. No se suman esos objetos dos veces para producir 50.836.

La referencia científica Spring válida es `E73B098AA0CB6FA3BECE45E9551EF225412F5E01F6398184093A40B944F0AAE0`. [Lane0CorrectiveSuccessorReferenceValidator.cs](../src/ManiaAddNotesLab.Core/Lane0CorrectiveSuccessorReferenceValidator.cs), `FrozenReferences` y `ValidateCore`, conserva el reparto histórico `9+2=11` entre Kikuo y Spring corregido; rechaza la identidad Spring histórica inválida. Ningún diseño cambia esa referencia, snapshots, thresholds, RICE, G1 ni el evaluator.

La identidad científica fija bytes SHA-256, familia, chart, keymode, objetos y referencias. La multiplicidad física está congelada en la autoridad de ubicaciones: deben conservarse dos evidencias para el duplicado, aunque la ciencia recibe un solo chart por contenido. La autoridad física fija qué slot puede leerse, su ruta relativa y el contenido esperado bajo una interpretación de raíz aprobada. Un contenido válido en una ubicación no autorizada sigue sin estar admitido.

Los hashes citados son identidades históricas contrastadas con sus declaraciones y constantes de confianza del código. El contraste de conteos y metadata se realizó sobre JSON tracked; no constituye un nuevo hash de archivos físicos C11. El manifest incluye también opciones y seeds históricos: no debe sustituirse por un resumen nuevo de once hashes ni cambiarse su algoritmo de canonicalización.

## 4. Arquitectura actual de admisión

| Fuente / métodos inspeccionados | Responsabilidad y acoplamiento observado |
|---|---|
| [FrozenC11ManifestResearch.cs](../src/ManiaAddNotesLab.Core/FrozenC11ManifestResearch.cs): `Load`, `ComputeCanonicalSha256`; `VerifiedFrozenC11Manifest` | Verifica estructura, hash canónico calculado, declarado y de confianza `AC28…`; entrega identidad y expectativas de charts conjuntamente. Su canonicalización reconstruye una representación tipada; no es intercambiable con el ordenamiento genérico de propiedades de la autoridad física. |
| [Lane0CorrectiveSuccessorFrozenC11Adapter.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorFrozenC11Adapter.cs): `CreateOfficial`, `LoadFrozenPathAuthority` | Lee el artifact tracked de autoridad; exige hash calculado = declarado = `TrustedPathAuthoritySha256` (`DA86…`). Los campos `locationId`, `relativePath`, `chartSha256`, `family`, `keyCount`, `originalObjects`, `duplicateRole` quedan congelados conjuntamente. |
| Mismo adapter: `ValidatePlan` | Exige 12 slots con IDs/rutas únicos, 11 contenidos, metadata concordante con el manifest, roles/multiplicidad del duplicado y keymodes congelados. Prohíbe paths plenamente cualificados, segmentos `..` y separadores `\`. La sobrecarga admite comparar un plan con `frozenAuthority`; la ruta oficial confía además en el hash fijo del artifact cargado. |
| Mismo adapter: `Admit` | Interpreta CorpusRoot después del receipt, lee slots ordenados por `LocationId`, verifica SHA exacto y parseo/keymode/objetos; deduplica por contenido y entrega ciencia ordenada por SHA. La familia del plan se contrasta con el manifest; `Admit` no realiza una segunda comparación textual independiente de familia parseada. Los bytes están ligados al SHA esperado. |
| Mismo adapter: `DirectCorpusReader.ReadExact` | Combina raíz y ruta, aplica `Path.GetFullPath`, comprueba prefijo con límite de directorio y lee exactamente ese archivo. No enumera directorios ni busca sustitutos. |
| [Lane0CorrectiveSuccessorExecutionPreparation.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorExecutionPreparation.cs): `ValidateStatic`, `ExecuteSynthetic` | Superficie Phase 2 que liga identidades, manifest y referencias; su ejecución identificada como sintética conserva guards y receipt antes del corpus. No debe confundirse con el entrypoint oficial integrado actual. |
| [Lane0CorrectiveSuccessorPrebindingAuthority.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorPrebindingAuthority.cs): `Lane0IntegrationOfficialLayout.Derive`, `Lane0IntegrationCanonicalBindingLoader.Load`, `Lane0IntegrationDurableReceiptVerifier.VerifyCanonicalReceipt` | Deriva autoridad fija, verifica bytes canónicos del binding y receipt. El namespace literal histórico es `LANE.0.CORRECTIVE_SUCCESSOR.INTEGRATION.ONE_SHOT`. La investigación no crea ni altera esos artifacts. |
| [Lane0CorrectiveSuccessorIsolatedLauncher.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorIsolatedLauncher.cs): `RunOfficial`, `GitAndFileIntegrationAuthorityObserver.ObserveRuntimeIdentities`, `NormalizedTextTreeIdentity` | Observa HEAD/limpieza y componentes, exige checkout detached sin hardlinks y build aislado; el hash del adapter es una identidad runtime. La autoridad de rutas está fijada por su loader y por contratos posteriores, no como un perfil independiente seleccionable dentro de los campos runtime actuales. |
| [Lane0CorrectiveSuccessorIsolatedRuntime.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorIsolatedRuntime.cs): `StartOfficial`; `Lane0IntegrationOfficialWorkerSession.VerifyCreatedReceipt`, `Complete` | Inicia el mismo worker, coordina receipt, espera `RECEIPT_VERIFIED` y recién entonces transmite CorpusRoot. |
| [IntegrationResearchWorker/Program.cs](../tools/ManiaAddNotesLab.IntegrationResearchWorker/Program.cs): `RunOfficial` | Revalida autoridad y provenance, persiste el estado consumido y, después del handshake, interpreta CorpusRoot. Carga manifest/adapter, admite C11, realiza dos evaluaciones y deep verification. Esto explica por qué la ausencia en `LOCATION_00` sucede después del consumo y antes de ciencia. |
| [Lane0CorrectiveSuccessorInternalResearchRunner.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorInternalResearchRunner.cs): `ExecuteAcquired`; `Lane0CorrectiveSuccessorOfficialResearchRunner.Execute` | El runner con dependencias sintéticas admite antes de evaluar; la capacidad oficial sellada delega al launcher oficial. No se invocó ninguna superficie. |
| [Lane0CorrectiveSuccessorDeepSemanticPackageVerifier.cs](../tools/ManiaAddNotesLab.Experiments/Lane0CorrectiveSuccessorDeepSemanticPackageVerifier.cs): `Verify`, `VerifyAdmittedCorpus` | Verifica artifacts, identidades, metadata y conjuntos de 12 ubicaciones/11 contenidos, duplicado y correspondencia con charts científicos; checksums por sí solos no sustituyen consistencia semántica. |

Lineage contractual relevante: [prerregistro de integración](lane_0_corrective_successor_integration_preregistration_contract.json), `corpusAdmission`, `duplicateSemantics`, `corpusRootOpacity`, `threatModel` y `futureReceipt`, identidad `7C0A86BF3C6647CA7092C4D3390EB97EA6E11D7E5429ECBA6F499D55C5417A02`; [contrato de integración](lane_0_corrective_successor_integration_execution_contract.json), identidad `8763BC90212AF44947C6BAF3BD7FAADD1905289F0F8A1C3480199F771D3CAA0A`; y [remediación de auditoría](lane_0_corrective_successor_integration_audit_remediation_contract.json), campo `explicitPathAuthoritySha256 = DA86…`. Sus afirmaciones de fase son históricas y no autorizaciones presentes.

El modelo ya separa parcialmente ubicación y contenido en sus tipos y artifacts. El problema no es que carezca de SHA científico: una ruta física histórica forma parte de una autoridad exacta que legítimamente rechaza la representación nueva. Cambiar ese artifact y recalcular su hash declarado no bastaría: el loader exige una identidad de confianza histórica y el runtime está ligado a componentes auditados.

## 5. Diseño A — nueva autoridad flat exact-path

Propuesta futura: congelar una autoridad nueva, específica para una representación humana declarada, con exactamente 12 registros completos. Cada registro tendría ID de ubicación, ruta relativa literal, SHA científico esperado, metadata y rol de duplicado. Mantendría una referencia explícita al manifest `AC28…` sin cambiar sus bytes, algoritmos o referencias.

No se incluye aquí esa tabla ni se deriva eliminando prefijos de las rutas históricas. El humano debe suministrar las doce rutas, incluida la ubicación diferenciada del duplicado. «Flat» no autoriza adivinar cuál de las dos copias es primaria ni cómo se representa la adicional.

Cambios eventualmente necesarios: nuevo artifact de autoridad con canonicalización preregistrada, nueva identidad de confianza y validación contra el manifest; una versión futura del manejo de autoridad del adapter que acepte exclusivamente ese artifact aprobado; propagación verificable de esa identidad al cierre de runtime y evidencia de admisión. La identidad del adapter y cualquier superficie materialmente afectada se volverían a auditar bajo autoridad nueva. No se reescriben `DA86…`, `7C0A…`, `8763…` ni otros contratos históricos.

La lógica científica, deduplicación, selección por ID de ubicación, lectura exacta, orden científico por SHA y deep verifier pueden conservar su semántica. La localización precisa del delta requiere un diseño de implementación posterior: no se promete que cambiar solamente un JSON sea suficiente ni que el binding actual pueda aceptar otro adapter.

Ventajas: reutiliza el modelo finito existente; produce una sola tabla fácil de revisar; el alcance de lectura continúa siendo doce slots; una ruta errónea no activa fallback. Desventajas: cada nuevo layout requiere otra autoridad auditada; no elimina la necesidad de evidencia física separadamente autorizada; un error físico no demostrado antes del receipt puede consumir una futura oportunidad.

Falla ante cualquier identidad de autoridad no aprobada, cantidad/ID/path/rol inválido, escape o ambigüedad de path, manifest diferente, archivo faltante/ilegible, contenido o metadata incorrectos, multiplicidad incorrecta o inconsistencia de evidencia. Cambiar el layout después de congelarlo requiere nueva autoridad; ninguna edición transforma el intento consumido en uno reutilizable.

## 6. Diseño B — identidad científica y perfil explícito de layout

Propuesta futura: mantener el manifest científico histórico como artifact de confianza y definir un modelo versionado de `EXPLICIT_C11_LAYOUT_PROFILE` separado. El perfil describiría identidad del perfil, referencia al manifest, interpretación relativa de raíz, y los doce slots completos `LOCATION_ID → relativePath → expected chart SHA-256 → duplicateRole`, con canonical SHA-256 propio. Familia/keymode/objetos se resolverían contra el manifest y cualquier copia declarada tendría que coincidir exactamente.

Cada perfil aprobado enumeraría todos los slots. No habría glob, lookup por SHA, selección por existencia de archivos, autodetección del layout ni fallback entre perfiles. El humano escogería un perfil exacto antes del binding; un futuro binding/runtime debería fijar ese perfil y su identidad. Un perfil nuevo podría cambiar rutas manteniendo intacto el manifest y el multiconjunto científico esperado, pero requeriría su propia aprobación.

La separación permite representar varios layouts sin redefinir contenido científico; en el programa actual esa flexibilidad no existe como autoridad parametrizada. Exigiría esquema/loader/verificador de perfil, regla de asociación con manifest, mecanismo sellado de selección única, propagación de identidad hasta binding/receipt/runtime/package y controles contra sustitución de perfiles. No basta un hash auto-declarado: debe estar anclado a una identidad aprobada independientemente.

Ventajas: provenance de layout explícita y mantenimiento más claro si se justifican varias representaciones. Costes: más artifacts de autoridad, versionado cruzado y decisiones de selección, con mayor superficie de errores. Su beneficio no se demuestra solo por la existencia de un layout histórico y uno aplanado atestiguado. El multiconjunto de SHA/multiplicidades debe permanecer idéntico entre perfiles; equivalencia estructural de perfiles no prueba que archivos físicos cumplan ninguno de ellos.

## 7. Matriz comparativa

Evaluación de propiedades propuestas, no resultados de implementaciones nuevas:

| Criterio | A: autoridad específica nueva | B: perfil explícito separado |
|---|---|---|
| Identidades científicas | Preserva manifest y referencias; nueva autoridad de rutas | Preserva manifest y referencias; relación manifest/perfil explícita |
| Mínimo privilegio de lectura | 12 lecturas exactas, sin discovery | Igual, si se fija un único perfil sin fallback |
| Membership de ubicaciones | Una tabla congelada de 12 slots | Cada perfil completo tiene 12 slots; requiere impedir selección tardía |
| Multiplicidad duplicada | Dos roles/lugares explícitos, una entrada científica | Igual; además se valida la misma multiplicidad entre perfiles |
| Determinismo | Reutiliza orden de slots y charts | Igual, más resolución determinista de perfil antes del binding |
| Revisión humana | Un artifact acotado | Manifest + perfil + selección/aprobación |
| Redirección accidental | Allowlist exacta y containment léxico | Igual, más rechazo de root interpretation o perfil intercambiado |
| One-shot histórico | No reutilizable; exige autoridad futura independiente | Mismo requisito; un perfil no rearma ningún receipt |
| Opacidad antes del receipt | JSON tracked validable sin interpretar CorpusRoot | Igual; interpretar perfil no debe interpretar CorpusRoot |
| Claridad del fallo | ID de autoridad + slot + motivo | ID científico + perfil + slot + motivo; más capas |
| Complejidad de implementación | Menor, cercana al adapter existente | Mayor: selección, esquema, coupling y provenance adicionales |
| Coste de próximos layouts | Nueva tabla/autoridad y revisión cada vez | Perfil nuevo/revisión; mayor coste inicial y mantenimiento del framework |
| Ausencia de archivos extra en directorio | No demostrada por exact reads | Tampoco demostrada por exact reads |

A ofrece el menor cambio de autoridad justificado por el fallo concreto. B aporta una abstracción útil si aparece un requisito humano verificable de mantener varias representaciones, pero no reduce los permisos ni pruebas necesarios para autorizar una representación concreta.

## 8. Threat model y modos de fallo

Se conserva el scope `CANONICAL_LEXICAL_ONLY` del contrato de integración. Las siguientes propiedades son distintas:

- **Containment léxico:** `GetFullPath` y comparación de raíz/paths impiden escapes y nesting accidentales según reglas documentadas. No prueban identidad física de inode/archivo ni resolución segura de junctions.
- **Garantías físicas:** un path léxicamente contenido puede involucrar symlinks/junctions. No se promete protección contra su manipulación privilegiada ni contra filesystem malicioso.
- **Identidad canónica de artifacts:** hash calculado, declarado y aprobado deben coincidir. El hash fija la autoridad elegida; un atacante no puede legitimarla recalculando solo su declaración.
- **Integridad de contenido:** el SHA de bytes leídos debe ser el del slot y coincidir con el manifest. La equivalencia por SHA no autoriza otra ubicación.
- **Admisión runtime:** parseo, metadata, multiplicidad y correspondencia con ciencia deben cumplirse sobre la evidencia admitida.
- **Autorización durable:** binding explícito, provenance, receipt y consumo one-shot son permisos/estado independientes del contenido válido y del perfil.

No se cubren administrador/root hostil, OS hostil, toolchain/runtime comprometido, filesystem malicioso, ataques privilegiados de symlink/junction ni autoridad distribuida entre máquinas. Un diseño nuevo no debe ampliar esas afirmaciones sin una investigación y autorización distintas.

| Caso negativo | Exigencia propuesta para A y B |
|---|---|
| Archivo autorizado ausente/ilegible | Fallar en el slot exacto; sin buscar otro archivo. Si ocurre tras receipt, preservar consumo y cero ciencia hasta admisión completa. |
| Contenido inesperado en path autorizado | Rechazar SHA, aunque el archivo válido exista en otro lugar. |
| Duplicado correcto en lugar incorrecto | Rechazar el slot que no cumple; el mismo contenido fuera de slots no se descubre ni sustituye. |
| Metadata incorrecta | Rechazar plan contra manifest y keymode/objetos parseados; metadata declarada no legitima contenido diferente. |
| Manifest científico cambiado | Rechazar incluso si su hash declarado fue recalculado; conservar `AC28…` como confianza histórica. |
| Hash de autoridad/perfil incorrecto | Rechazar calculado ≠ declarado, y calculado = declarado pero ≠ aprobado. |
| Membership alterada | Rechazar 11/13 slots, IDs/path repetidos, reordenación no permitida por el formato, roles cambiados o mapeos sustituidos. |
| Escape de ruta | Rechazar `..`, roots absolutos/UNC/drive-relative y cualquier forma no canónica; comprobar containment al resolver después del receipt. |
| Case/separadores ambiguos | Definir antes de implementar una sola gramática `/`, política de case y colisiones de rutas. Probar alias por case, `.`/segmentos vacíos, separadores mixtos, trailing dot/space y ADS Windows; no afirmar que el validador actual cubre todos esos casos. |
| Fallback/discovery no autorizado | Rechazarlo estructuralmente; lector espía sintético debe demostrar solo los doce slots y ninguna enumeración. |

**Doce slots admitidos no equivalen a un directorio sin archivos extra.** El adapter actual realiza lecturas exactas y puede acreditar el conjunto de ubicaciones admitidas y sus contenidos. No enumera la raíz, por lo que no puede demostrar que no exista un decimotercer `.osu`, otra copia fuera de slots o archivos auxiliares. A y B conservan ese límite: elementos no autorizados no participan ni se leen. Si una decisión humana exigiera ausencia global de extras, quedaría fuera de estos diseños y requeriría otro alcance; no se añade un escaneo para satisfacerla silenciosamente.

## 9. Declaración humana de layout

Se propone una declaración previa a cualquier binding futuro, con etiqueta descriptiva candidata `FLAT_ROOT_PLUS_ONE_EXPLICIT_DUPLICATE` y conteos `scientificUniqueContents = 11`, `physicalLocationCount = 12`, `additionalDuplicateLocations = 1`. Son campos de diseño, no una declaración realizada ni evidencia física observada.

El humano tendría que proporcionar: tabla completa de doce IDs/rutas relativas literales, asociación de cada slot a un SHA científico, roles del duplicado, representación de raíz y política de paths/plataforma, manifest objetivo, identificación del responsable de la declaración y evidencia que pretende respaldarla. La etiqueta «flat» sola es insuficiente. No se obtiene esa tabla buscando en disco ni deduciendo rutas por nombre.

Sin consultar CorpusRoot pueden validarse sintácticamente cardinalidades, unicidad, roles, multiconjunto esperado, pertenencia al manifest, metadata declarada, canonicalización y SHA aprobado. Pueden detectarse declaraciones contradictorias —por ejemplo, afirmar flat mientras la tabla mantiene prefijos de encapsulado— para revisión, sin observar el directorio.

La declaración solo se convertiría en autoridad tras un futuro prerregistro separado, revisión humana de la tabla exacta, canonicalización e identidad congeladas, implementación autorizada/auditada y vinculación explícita al public SHA y runtime futuros. Ni esta propuesta ni un JSON redactado por un agente producen autorización por sí mismos.

**Límite temporal decisivo:** una comprobación estática previa al receipt no demuestra existencia ni bytes de archivos físicos. Con el protocolo actual, CorpusRoot sigue opaco hasta `RECEIPT_VERIFIED`; no pueden añadirse `Test-Path`, normalización de raíz, lectura o hashing del corpus como preflight implícito. Para reducir el riesgo físico antes de una futura acción irreversible haría falta una autorización humana separada para una verificación finita no científica de las doce rutas y un diseño auditado de cómo preservar su evidencia/frescura. Esa verificación no se realiza ni queda autorizada aquí y no sustituiría la admisión post-receipt.

Antes de cualquier decisión irreversible deben bloquearse inconsistencias estáticas, tabla incompleta, layout no confirmado, hashes no aprobados, binding/identidades divergentes y falta de la evidencia física que el humano decida exigir. Si se exige garantía física previa y no existe permiso para obtenerla, el gate debe permanecer bloqueado. Incluso una verificación física previa necesita un supuesto de estabilidad o un modelo adicional contra cambios entre verificación y uso; no se promete eliminar ese riesgo bajo las garantías actuales.

## 10. Diseño recomendado

Se recomienda **A: nueva autoridad exact-path específica**, como propuesta para decisión humana. Resuelve el desacuerdo observado con el menor alcance adicional: doce slots literales nuevos sobre el mismo manifest, conservando el modelo de lectura finita ya auditado. B no justifica todavía el coste de selección/versionado de perfiles con evidencia de un único cambio de representación.

Antes de implementar faltan la tabla humana exacta y su procedencia, reglas de case/separadores/raíz, decisión explícita sobre slots frente a exclusividad de directorio, y decisión sobre evidencia física previa al consumo. No se conocen aquí las doce rutas actuales ni se ha probado continuidad criptográfica del corpus físico.

Un diseño de implementación autorizado posteriormente tendría que concretar: nuevo artifact específico; loader con triple comparación de hashes y validación semántica; integración con el manifest intacto; identidad de autoridad transportada o fijada inequívocamente en runtime/provenance y auditoría; evidencia de ubicaciones sin doble cómputo científico; guards y tests sintéticos. La selección entre propagar un nuevo campo de autoridad o fijarlo mediante componentes sellados debe resolverse y auditarse antes de cualquier binding. No se prescribe una edición del contrato histórico para introducirlo.

Un cambio de adapter/loader exige identidades de implementación nuevas dentro de una línea futura autorizada; no un nuevo hash que «repare» retrospectivamente los contratos congelados. La investigación no autoriza ni crea esa línea.

B quedaría como alternativa si el humano aporta una necesidad concreta de múltiples layouts aprobados y acepta la complejidad de perfiles. Ambos diseños seguirían exigiendo una nueva autoridad independiente si alguna futura ejecución llegara a ser considerada. Ninguno habilita retry del intento consumido ni reutilización de su binding, receipt o namespace como mecanismo de rearm.

## 11. Criterios propuestos de validación futura

Los siguientes son criterios para un prerregistro futuro, no tests implementados o ejecutados en esta investigación:

1. Fixtures sintéticos de once contenidos/doce ubicaciones, con un único duplicado y roles exactos; plan válido y cada mutación negativa de la sección 8. Ninguna prueba necesita C11 real.
2. Comparación contra identidad de confianza independiente: corrupción del authority/profile con hash declarado antiguo y corrupción con hash declarado recalculado deben rechazarse. Igual control para manifest y relación entre artifacts.
3. Matriz de paths de la plataforma aprobada: escape, drive/UNC, separadores, case, alias léxicos y colisiones; documentar qué se rechaza sin alegar protección física adicional.
4. Lector instrumentado: cero accesos/metadata/normalización/enumeración del CorpusRoot antes de receipt verificado; después, solo slots autorizados en orden estable. Un archivo señuelo externo al plan no se lee ni se usa como fallback; su presencia no se presenta como detectada por enumeración.
5. Ausencia o sustitución de cualquier slot bloquea ciencia; el duplicado en otro path no satisface el slot faltante. Doble evidencia de ubicación produce un solo input por SHA y conserva los 50.836 objetos únicos.
6. Si se elige B, permutar perfiles, cambiar interpretación de raíz, ofrecer uno válido junto a otro o seleccionar por existencia debe rechazarse. Si se elige A, ninguna autoridad alternativa se acepta automáticamente.
7. Pruebas independientes de authority/runtime y provenance sobre checkout detached sin hardlinks: HEAD/limpieza/identidades observados, worker construido desde ExecutionRoot y autoridad fijada antes de lectura. Los controles de consumo durable preservan un solo intento y rechazo de rearm/retry.
8. Mantener evaluator, referencias `9+2`, RICE/G1 y thresholds; dos pasadas deterministas, cero RNG, inputs/defaults/HardValidity sin cambios y deep semantic verifier con bad controls rehasheados. Estos requisitos no autorizan ejecutarlos sobre C11 bajo el presente prompt.
9. Build, DocConsistency y diff; SAFE suites en Windows normal con provenance y conteos de la versión concreta, dado el bloqueo conocido de IPC VSTest dentro del sandbox. El `1306/0/0` previo no certifica una implementación futura.

Antes de considerar autoridad de ejecución independiente harían falta diseño humano aprobado, implementación separadamente autorizada y publicada, evidencia de tests sintéticos adversariales, auditoría independiente del SHA público exacto, tabla de rutas aprobada y criterio explícito de verificación física. Solo después podría el humano decidir si emite una autorización nueva con binding/receipt propios y semántica one-shot revisada; tal decisión no está concedida ni garantizada por este documento.

## 12. Preguntas abiertas y gate de decisión humana

- ¿Cuáles son las doce rutas literales propuestas y cuál es la ubicación adicional del duplicado? No se conocen a partir de esta investigación.
- ¿Se acepta acreditar exclusivamente los doce slots admitidos, sin afirmar ausencia de otros archivos físicos? Si se exige exclusividad de directorio, detener y definir otro alcance.
- ¿Qué evidencia finita autorizaría el humano para confirmar layout/contenido antes de cualquier consumo irreversible, y qué supuestos de frescura acepta?
- ¿Qué gramática y comparación de paths se congelarán para Windows, incluidos case, separadores y alias? No convertir normalizaciones permisivas en sustitución de autoridad.
- ¿Existe un requisito concreto de mantener varios perfiles que justifique B? En ausencia de ese requisito se recomienda A.
- ¿Cómo se fija y demuestra la nueva identidad física en la futura autoridad sellada y evidencia de paquete sin modificar los contratos históricos? Requiere diseño de implementación separado.

La revisión humana puede aceptar, rechazar o pedir cambios a esta recomendación. Se requiere autorización separada antes de implementar, obtener evidencia física C11, emitir una autoridad nueva o considerar ciencia. `currentPhase` y todas las autorizaciones actuales permanecen en el cierre oficial histórico.

**C11 LAYOUT AUTHORITY RESEARCH COMPLETE — DESIGN RECOMMENDATION READY FOR HUMAN REVIEW — SCIENTIFIC IDENTITY PRESERVED — NO IMPLEMENTATION OR EXECUTION AUTHORIZED**
