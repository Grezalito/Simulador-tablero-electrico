# Estado del Prototipo — Simulador de Seguridad Eléctrica (Módulo 1 · 220 V + Módulo 2 · 380 V)

- **Estado actual:** `Módulo 1 (Tablero Monofásico 220 V MR-Ready) completo en calidad demo profesional: 7 niveles progresivos (Nivel 0 al 6), validación positiva en vivo (✓), física real de cortocircuito C3 y neutro cortado C2, 9 invariantes formales exhaustivos, salto visual 3D con mallas DIN esculpidas + cables curvos Bézier + multímetro físico 3D + carátulas 1024x1024 100% argentinas (AEA 90364 / IRAM 2183), Flujo 220V [F], Mini Unifilar AEA [U], optimización Zero-GC para 90 Hz y ConfiguradorRealidadMixta220V. Módulo 2 (380 V · 5 Reglas de Oro) intacto. 64/64 tests xUnit aprobados en ~45 ms (26 Módulo 2 + 28 Módulo 1 + 10 Invariantes/Propiedades), Roslyn -warnaserror+ OK para Desktop y UNITY_ANDROID (0 errores / 0 warnings), validado en Unity 6000.4.6f1 vía MCP (reconstrucción idempotente 2x, 0 errores de proyecto en Console, captura única 3D verificada) y commiteado en feat/modulo1-completo-visual3d-invariantes-mr. Sin git push.`
- **Rama actual:** `feat/modulo1-completo-visual3d-invariantes-mr`
- **Proyecto Unity 6:** `C:\Users\catra\SimuladorTableroVR` (scripts en `C:\Users\catra\SimuladorTableroVR\Assets\_Project\Scripts`)
- **Escenas Unity:**
  - **Módulo 1 (220 V ~ 50 Hz MR-Ready):** `Assets\_Project\Scenes\TableroMonofasico220V.unity` (`Simulador/Construir Escena Módulo 1 (Tablero 220V)`)
  - **Módulo 2 (380 V ~ 50 Hz · 5 Reglas de Oro):** `Assets\_Project\Scenes\TableroElectrico.unity` (`Simulador/Construir Escena Tablero Greybox`)
- **Versión del Editor Unity:** `6000.4.6f1`

## Regla de flujo de trabajo
1. Editar todo código C# únicamente dentro de este repositorio (`simulador-tablero-electrico/`).
2. Validar cambios en el dominio ejecutando `dotnet test TableroSimulador.sln` (la suite debe pasar al 100%).
3. Sincronizar cambios hacia el proyecto Unity ejecutando `.\sync-unity.ps1` desde la raíz de `simulador-tablero-electrico/` (nunca editar scripts directamente dentro de `SimuladorTableroVR` sin reflejarlo primero en el repo).

## Documentación Pedagógica y MR (`docs/`)
- `docs/METODOLOGIA_PEDAGOGICA_SIMULADOR.md`: Marco de scaffolding progresivo (7 niveles), validación positiva en vivo (`✓`), triple representación (3D + Flujo 220 V + Unifilar AEA), hoja de ruta Armado en Riel DIN / JSON institucional y matriz de competencias JSON v1.0.
- `docs/CHECKLIST_REALIDAD_MIXTA_QUEST.md`: Auditoría real de `Packages/manifest.json` y `TableroMonofasico220V.unity`, elementos MR-Ready verificados hoy y pasos puntuales al conectar un visor Meta Quest (OpenXR + Passthrough + Android ARM64 IL2CPP).

## Módulos Activos en Paralelo

### Módulo 1 — Tablero Seccional Monofásico 220 V ~ 50 Hz ("Solo el Tablero" MR-Ready · AEA 90364 / IRAM 2183)
- **Dominio puro (`TableroSimulador.Domain/Monofasico220V/`):**
  - Topología normativa AEA 90364 / IRAM 2183: 5 módulos DIN bipolares (`ITM General C25`, `Disyuntor Diferencial ID 40A / 30mA` con botón `Test (T)`, `Térmica C1 Iluminación IUG C10`, `Térmica C2 Tomas TUG C16`, `Térmica C3 Taller TUE C20`) + `Bornera PAT / PE` = **21 bornes medibles reales**.
  - **7 Niveles progresivos (Nivel 0 al 6):**
    - `Nivel 0`: Anatomía y Flujo 220 V (sin falla, sin accidentes bloqueantes).
    - `Nivel 1`: Escuela de Multímetro Paso a Paso (`V~ 600V` y `Ω Continuidad` segura en `0 V`).
    - `Nivel 2`: Inspección y Protecciones (Tablero Sano + tríada `L–N / L–PAT / N–PAT` + botón `Test (T)`).
    - `Nivel 3`: Fuga a Tierra en C2 Tomas (disparo instantáneo del Disyuntor + método de descarte).
    - `Nivel 4`: Cortocircuito en C3 Taller (disparo magnético selectivo únicamente de `Térmica C3`, sin caída del Disyuntor).
    - `Nivel 5`: Neutro Cortado en C2 Tomas (`C2.SalidaL – PAT = 220 V~`, `C2.SalidaL – C2.EntradaN = 220 V~`, `C2.SalidaL – C2.SalidaN = 0 V~` flotante).
    - `Nivel 6`: Falla Oculta en Térmica C1 + intervención segura con corte de `ITM General C25` y verificación `0 V~`.
  - **Sistema de Micro-Validación Positiva en Vivo (`ObjetivoPractica220V` + `EvaluadorObjetivos220V`):** Hitos ordenados con confirmación inmediata (`✓`), chime armónico y `ObtenerEstadoUnifilar()` Zero-GC (`struct`).
  - **Verificación Formal Exhaustiva (`TableroSimulador.Tests/InvariantesYPropiedades220VTests.cs`):** 9 invariantes verificados sobre todo el espacio de estados alcanzable y los `21 × 21 = 441` pares de bornes + 200 secuencias deterministas de fuzzing + barrido 100% glosario argentino. **64/64 tests xUnit en ~45 ms**.
- **Salto Visual 3D, HUD Zero-GC y MR (`UnityIntegration/Editor/GeneradorMallasTablero220V.cs`, `GeneradorTablero220VEditor.cs`, `Presentation/Monofasico220V/`):**
  - Mallas esculpidas `.asset` en `Assets/_Project/GeneratedMeshes/`: cuerpos DIN bipolares con cavidades y tabique aislante `L|N`, palancas ergonómicas biseladas, tornillos ranurados 3D, riel DIN Omega 35 mm con PBR `metal_plate_02` (Poly Haven), gabinete biselado, cables tubulares curvos Bézier con punteras metálicas y **Multímetro Físico 3D** junto al tablero con LCD vivo, perilla selectora rotativa y cables Bézier desde sus jacks `COM` y `VΩ`.
  - Carátulas `1024×1024` sin marcas comerciales con simbología IEC/AEA impresa y vocabulario 100% argentino; hook `CustomGLB` preservado intacto.
  - HUD educativo Zero-GC (`Physics.RaycastNonAlloc`, sin LINQ ni alocaciones por frame): Panel izquierdo de Objetivos en Vivo (`[✓]`/`[●]`/`[ ]`, colapsable `[O]`), Mini Esquema Unifilar AEA `[U]` dirigido por eventos, Visión `Flujo 220V [F]` vía `MaterialPropertyBlock`, Briefing de 7 niveles, Modal Dictamen de 6 opciones y Debriefing con `Siguiente Nivel`.
  - `ConfiguradorRealidadMixta220V.cs`: escala métrica `1 u = 1 m`, flag `modoPassthroughMR` (`#11151D` Desktop vs. `RGBA(0,0,0,0)` Passthrough) y desactivación automática de órbita mouse ante `XROrigin` / visor XR.

### Módulo 2 — Tablero Trifásico 380 V ~ 50 Hz · 5 Reglas de Oro (Intacto)
- **Sprint 1 (`6fbdcd6`):** `ModoSimulacion`, `ConfiguracionEscenario` (`Estandar` / `FallaRetornoTension`), guía 5 Reglas, registrador + 4 dimensiones, serializador JSON v1.0 y 26/26 tests xUnit.
- **Sprint 2 (`8c5f277`):** HUD uGUI (`LegacyRuntime.ttf`), briefing → en vivo → debriefing, resaltado `MaterialPropertyBlock`, exportación JSON offline y `EventSystem` automático.
- **Sprint 3 (`bf085f7`):** Normativa argentina 380 V (`L1` Marrón, `L2` Negro, `L3` Rojo, `PE` Verde-Amarillo; IRAM 10005), sala industrial URP, sonda detectora animada, VFX arco eléctrico, audio procedural 50 Hz y cámara de inspección.
- **Sprint 3.5 (`437a054`):** Tooltips en hover, brújula de objetivo, marcador 3D flotante, display detector, PBR/HDRI CC0 Poly Haven y pipeline Asset-Swap `.glb` (`glTFast`).

## Próximo Sprint
- **Sprint 4 — Integración SimuCore Twin:** Ingesta unificada de telemetría JSON v1.0 para ambos módulos (`tablero-monofasico-220v` y `tablero-electrico-5-reglas`) dentro de **SimuCore Twin**.
