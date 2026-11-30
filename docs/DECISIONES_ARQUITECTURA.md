# Decisiones de Arquitectura (ADRs)

Registro conciso de las decisiones estructurales vigentes del simulador. Toda nueva funcionalidad debe respetar estos lineamientos o registrar una revisión explícita.

---

## ADR-01 — Física determinista en C# puro; la IA solo consume/produce JSON
- **Decisión:** Toda la física eléctrica (tensión, corrientes por ley de Kirchhoff, disparos diferenciales, magnéticos y térmicos, validación de riel DIN y grafo de cableado) vive en `TableroSimulador.Domain` (C# 9.0 / `.NET Standard 2.1`, `"noEngineReferences": true`), sin dependencias de Unity ni de modelos de lenguaje.
- **Motivo:** Garantiza reproducibilidad exacta, ejecución de 94 tests y 14 invariantes formales en ~106 ms en CI y seguridad pedagógica absoluta: un futuro Tutor IA explica hallazgos a partir del JSON estructurado sin inventar resultados eléctricos.

## ADR-02 — Enfoque "Solo el Tablero" MR-Ready
- **Decisión:** El Módulo 1 (`TableroMonofasico220V.unity`) prescinde de habitaciones, paredes y mobiliario opaco, manteniendo escala métrica real (`1 u = 1 m`), fondo conmutable a `RGBA(0,0,0,0)` para Passthrough, Zero-GC en `Update()` y renderizado vía `MaterialPropertyBlock` + GPU Instancing.
- **Motivo:** Maximiza la legibilidad inmediata en monitores Desktop hoy y habilita composición directa sobre una pared real en Meta Quest (90 Hz) mañana sin rehacer la escena.

## ADR-03 — Terminología y normativa estrictamente argentinas (AEA 90364 / IRAM 2183)
- **Decisión:** Toda etiqueta 3D, UI, pista de criterio, dictamen, telemetría y documentación emplea vocabulario técnico de escuelas técnicas argentinas (`ITM General`, `Térmica`, `Disyuntor Diferencial`, `Entrada lado línea` / `Salida lado carga`, `Bornera PAT / PE`, `Restablecer`, circuitos `IUG / TUG / TUE`, código de colores IRAM 2183).
- **Motivo:** Evita fricción pedagógica y extranjerismos; su cumplimiento se blinda automáticamente en CI mediante las pruebas `Inv-9` e `Inv-14`.

## ADR-04 — Contratos JSON v1.0 congelados
- **Decisión:** Los esquemas de salida `schemaVersion: "1.0"` —telemetría de sesión (`tablero-monofasico-220v` y `tablero-electrico-5-reglas`) y radiografía de obra (`radiografia-obra-220v-ai-ready`)— se serializan en C# puro RFC-8259 y mantienen retrocompatibilidad estricta.
- **Motivo:** Permite acoplar de forma desacoplada a SimuCore Twin, al Portal Docente y a la capa de Instructor IA sin romper consumidores existentes.

## ADR-05 — Persistencia Local-First sin secretos en cliente
- **Decisión:** La captura de evidencias y el progreso operan primero en almacenamiento local (JSON / futura base SQLite con cola offline) y la sincronización en la nube se realizará exclusivamente mediante una API HTTPS con autenticación por sesión.
- **Motivo:** Las escuelas técnicas y talleres frecuentemente carecen de conectividad estable; además impide exponer credenciales de Supabase o llaves administrativas dentro del ejecutable `.exe`.

## ADR-06 — Plantillas JSON modulares en lugar de reconocimiento de fotos
- **Decisión:** La personalización institucional de tableros y escenarios se realiza mediante plantillas JSON declarativas (`PlantillaEscenario220V`) descubiertas en `StreamingAssets` y `persistentDataPath`, validadas de forma tolerante a fallos por `ValidadorPlantilla220V`.
- **Motivo:** Entrega resultados deterministas, editables por docentes sin recompilar Unity y auditables bajo normativa AEA 90364, evitando la fragilidad de inferir esquemas eléctricos a partir de fotografías.
