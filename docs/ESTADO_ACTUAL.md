# Estado Actual del Proyecto — Simulador de Seguridad Eléctrica

- **Versión:** `v0.5.0-modulo1-mvp`
- **Rama principal:** `main`
- **Stack:** Unity `6000.4.6f1` LTS (URP), C# 9.0 / `.NET Standard 2.1`, XRI 3.x (`XRSimpleInteractable`), New Input System, OpenXR-ready.
- **Normativa:** AEA 90364-7-770 / IRAM 2183 (`L` Marrón, `N` Celeste, `PAT / PE` Verde-Amarillo) y 5 Reglas de Oro en 380 V (IRAM 10005).

## Foto Técnica de Hoy

### Módulo 1 — Tablero Seccional Monofásico 220 V ~ 50 Hz (MR-Ready)
- **9 niveles progresivos oficiales:**
  - `Nivel 0`: Anatomía y flujo de tensión 220 V.
  - `Nivel 1`: Escuela de Multímetro (`V~ 600V` y `Ω Continuidad` segura en `0 V`).
  - `Nivel 1B`: Desafío de Obra Completo en 3 etapas (Ficha de vivienda AEA 90364-7-770 → selección de calibres reales `C10 / C16 / C20 / C25` y montaje en riel DIN → cableado 3D interactivo punto a punto eligiendo color IRAM 2183 y sección `1,5 / 2,5 / 4,0 mm²` con consecuencias físicas/normativas reales → puesta en marcha con `Test (T)` y exportación de `radiografia_obra_<timestamp>.json` AI-ready).
  - `Nivel 2`: Inspección integral y prueba del `Disyuntor Diferencial (ID 40A / 30mA)`.
  - `Nivel 3`: Fuga a tierra (`> 30 mA`) en `C2 Tomas (TUG C16)` y método de descarte.
  - `Nivel 4`: Cortocircuito franco en `C3 Taller (TUE C20)` (disparo magnético selectivo).
  - `Nivel 5`: Neutro cortado/abierto en salida de `C2 Tomas (TUG C16)`.
  - `Nivel 6`: Falla oculta en `Térmica C1 Iluminación (IUG C10)` con corte de `ITM General C25` y verificación `0 V~`.
  - `Nivel 7`: Sobrecarga térmica progresiva vs. cortocircuito con **Pinza Amperométrica (`[4] PINZA A~`)**, **Panel de Cargas (`[C]`)** y conservación exacta de Kirchhoff.
- **Visual 3D y HUD educativo Zero-GC:** 5 módulos DIN esculpidos + cables curvos Bézier + Multímetro físico 3D (micro-fluctuación visual realista en LCD manteniendo `220 V` nominales en dominio), checks positivos en vivo (`✓`), Visión `Flujo 220V [F]` vía `MaterialPropertyBlock`, Mini Esquema Unifilar AEA `[U]`, Plantillas JSON institucionales (`StreamingAssets` + `persistentDataPath`) y `radiografia_obra.json` (`schemaVersion: "1.0"`).

### Módulo 2 — Tablero Trifásico 380 V ~ 50 Hz (Intacto)
- Flujo completo de las **5 Reglas de Oro** + escenario de falla de retorno en fase `L2`, escena industrial URP con materiales PBR / HDRI CC0, sonda detectora animada, VFX de arco eléctrico, audio 50 Hz y telemetría JSON v1.0.

### Empaquetado y Distribución
- **`MenuPrincipal.unity`** unificado conectando Módulo 1 (220 V) y Módulo 2 (380 V).
- **`Build Settings`** configurado con 3 escenas: `0: MenuPrincipal`, `1: TableroMonofasico220V`, `2: TableroElectrico`.
- **Compilador Windows x64:** `Simulador/Compilar Build Windows x64 (.exe)` → `SimuladorElectricoAR.exe`.

### Verificación y Calidad
- **Tests xUnit:** `94/94` aprobados en `~106 ms` (`26` Módulo 2 + `68` Módulo 1, incluyendo **14 invariantes formales exhaustivos** `Inv-1` a `Inv-14`: `441` pares de bornes, `120` permutaciones DIN, `4.096` estados de Kirchhoff, sobrecarga térmica vs. cortocircuito, grafo de cableado AEA y barrido de glosario argentino).
- **Compilación estricta:** Roslyn C# 9.0 `-nullable:enable -warnaserror+` con 0 errores / 0 warnings en `Domain`, `Presentation` Desktop, `UNITY_ANDROID` y `Editor`.
- **CI automático:** `.github/workflows/ci-domain-tests.yml` ejecuta la suite Release en cada `push` y `pull_request` hacia `main`.

## Próximo Bloque Inmediato
1. QA manual intensivo sobre `SimuladorElectricoAR.exe` (ergonomía, cableado 1B, Pinza y Nivel 7).
2. Persistencia Local-First (SQLite + cola offline) y sincronización opcional hacia backend API / Supabase.
3. Capa de Instructor IA consumiendo `radiografia_obra.json` (`schemaVersion: "1.0"`).
4. Validación física de Realidad Mixta (Passthrough OpenXR) en visor Meta Quest.
