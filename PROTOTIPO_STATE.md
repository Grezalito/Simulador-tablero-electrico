# Estado del Prototipo — Simulador de Seguridad Eléctrica (Módulo 1 · 220 V + Módulo 2 · 380 V)

- **Estado actual:** `Módulo 1 (Tablero Monofásico 220 V MR-Ready) implementado en paralelo al Módulo 2 (5 Reglas de Oro 380 V), 46/46 tests xUnit aprobados (26 Módulo 2 + 20 Módulo 1), compilado con Roslyn -warnaserror+ para Desktop y UNITY_ANDROID (0 errores / 0 warnings), validado en Unity 6000.4.6f1 vía MCP (reconstrucción idempotente 2x, 0 errores en Console, captura única verificada) y commiteado en feat/modulo1-tablero-monofasico-220v. Sin git push.`
- **Rama actual:** `feat/modulo1-tablero-monofasico-220v`
- **Proyecto Unity 6:** `C:\Users\catra\SimuladorTableroVR` (scripts en `C:\Users\catra\SimuladorTableroVR\Assets\_Project\Scripts`)
- **Escenas Unity:**
  - **Módulo 1 (220 V ~ 50 Hz MR-Ready):** `Assets\_Project\Scenes\TableroMonofasico220V.unity` (`Simulador/Construir Escena Módulo 1 (Tablero 220V)`)
  - **Módulo 2 (380 V ~ 50 Hz · 5 Reglas de Oro):** `Assets\_Project\Scenes\TableroElectrico.unity` (`Simulador/Construir Escena Tablero Greybox`)
- **Versión del Editor Unity:** `6000.4.6f1`

## Regla de flujo de trabajo
1. Editar todo código C# únicamente dentro de este repositorio (`simulador-tablero-electrico/`).
2. Validar cambios en el dominio ejecutando `dotnet test TableroSimulador.sln` (la suite debe pasar al 100%).
3. Sincronizar cambios hacia el proyecto Unity ejecutando `.\sync-unity.ps1` desde la raíz de `simulador-tablero-electrico/` (nunca editar scripts directamente dentro de `SimuladorTableroVR` sin reflejarlo primero en el repo).

## Módulos Activos en Paralelo

### Módulo 1 — Tablero Seccional Monofásico 220 V ~ 50 Hz ("Solo el Tablero" MR-Ready)
- **Dominio puro (`TableroSimulador.Domain/Monofasico220V/`):**
  - Topología normativa AEA 90364 / IRAM 2183: 5 módulos DIN bipolares (`PiaGeneral C25`, `Diferencial ID 40A/30mA` con botón `T`, `PiaC1Iluminacion C10`, `PiaC2Tomas C16`, `PiaC3Taller C20`) + `BarraPE` = **21 bornes medibles reales** (`BorneMonofasicoId`).
  - Evaluador eléctrico físico real (`EvaluadorElectrico220V`): propagación aguas arriba → aguas abajo, disparo real de botón `T` solo con 220 V presentes, disparo instantáneo por fuga a tierra (`FugaTierraC2`), falla oculta de contacto interno (`TermicaC1Danada`) y grafo real de continuidad.
  - Multímetro digital real (`EstadoMultimetro`, `ModoMultimetro`): `Off`, `VoltajeAC` (`V~ 600V`) y `Continuidad` (`Ω / BEEP`) con **fusible real** que se quema (`FUSE ERR`) si se mide continuidad sobre tensión viva y permite reemplazo con penalización.
  - Intervención segura (`ReemplazarModulo`): electrocución fatal si `EntradaL` tiene tensión (`> 0 V`), infracción grave si no verificó `0 V` tras cortar `PiaGeneral`, penalización "cambiapiezas" si reemplaza un módulo sano.
  - 3 escenarios jugables: `Practica1_InspeccionYProtecciones`, `Practica2_FugaTierraC2`, `Practica3_TermicaC1Danada`.
  - Dictamen técnico (5 opciones) y telemetría JSON v1.0 reutilizando `SerializadorTelemetriaJson` y `ExportadorTelemetriaLocal` con `simuladorId: "tablero-monofasico-220v"` y 4 dimensiones (0–100): `SeguridadCritica`, `CriterioDiagnostico`, `DominioInstrumental`, `EficienciaOperativa`.
  - **20 tests xUnit nuevos** en `TableroSimulador.Tests/Monofasico220VTests.cs`.
- **Escena y UX Unity 6 URP (`UnityIntegration/Presentation/Monofasico220V/` + `GeneradorTablero220VEditor.cs`):**
  - Estética "Solo el Tablero" MR-Ready (sin paredes/piso/galpón), cámara `SolidColor #12161E` con flag `bool modoPassthroughMR` (`alpha = 0` para Quest), iluminación de estudio + HDRI `aerodynamics_workshop_2k.hdr` solo para reflejos metálicos.
  - Gabinete RAL 7035 + riel DIN 35 mm + 5 módulos DIN multipieza con carátulas `512x512` sin marcas comerciales, palancas animadas (`Quaternion.Slerp`), botón azul `T`, cableado IRAM 2183 (`Marrón L`, `Celeste N`, `Verde-Amarillo PE`), bornera de bronce `PE`, barra de 3 testigos de carga (`LUCES C1`, `TOMAS C2`, `TALLER C3`) y hook automático `.glb` (`Gabinete220V.glb`, `ModuloDIN.glb`).
  - Herramientas `[1] MANO`, `[2] TESTER` (panel lateral de multímetro digital + pads agrandados en los 21 bornes + puntas 3D Negra cocodrilo / Roja) y `[3] REEMPLAZAR MÓDULO`, tooltips en hover, cámara `Alt+Arrastrar` / clic medio + rueda + `V`, audio procedural 44.1 kHz y VFX de arco/chispazo.

### Módulo 2 — Tablero Trifásico 380 V ~ 50 Hz · 5 Reglas de Oro (Intacto)
- **Sprint 1 (`6fbdcd6`):** `ModoSimulacion`, `ConfiguracionEscenario` (`Estandar` / `FallaRetornoTension`), guía 5 Reglas, registrador + 4 dimensiones, serializador JSON v1.0 y 26/26 tests xUnit.
- **Sprint 2 (`8c5f277`):** HUD uGUI (`LegacyRuntime.ttf`), briefing → en vivo → debriefing, resaltado `MaterialPropertyBlock`, exportación JSON offline y `EventSystem` automático.
- **Sprint 3 (`bf085f7`):** Normativa argentina 380 V (`L1` Marrón, `L2` Negro, `L3` Rojo, `PE` Verde-Amarillo; IRAM 10005), sala industrial URP, sonda detectora animada, VFX arco eléctrico, audio procedural 50 Hz y cámara de inspección.
- **Sprint 3.5 (`437a054`):** Tooltips en hover, brújula de objetivo, marcador 3D flotante, display detector, PBR/HDRI CC0 Poly Haven y pipeline Asset-Swap `.glb` (`glTFast`).

## Próximo Sprint
- **Sprint 4 — Integración SimuCore Twin:** Ingesta unificada de telemetría JSON v1.0 para ambos módulos (`tablero-monofasico-220v` y `tablero-electrico-5-reglas`) dentro de **SimuCore Twin**.
