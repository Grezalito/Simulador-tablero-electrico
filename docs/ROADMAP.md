# Roadmap del Proyecto — Simulador de Seguridad Eléctrica

Plan evolutivo por fases alineado a normativa argentina (**AEA 90364 / IRAM 2183 / IRAM 10005**), arquitectura `Domain` puro en C# 9.0 y despliegue multiplataforma Desktop → Meta Quest MR.

| Fase | Estado | Alcance y Entregables Clave |
| :--- | :---: | :--- |
| **Fase 1** | **Completada** | Base arquitectónica (`TableroSimulador.Domain` sin dependencias Unity, `noEngineReferences: true`) y **Módulo 2 (380 V ~ 50 Hz · 5 Reglas de Oro)** con escenario de falla de retorno en L2, escena industrial URP PBR/HDRI CC0, telemetría JSON v1.0 y 26 tests xUnit. |
| **Fase 2** | **Completada** | **Módulo 1 pedagógico (220 V ~ 50 Hz MR-Ready)**: mallas DIN esculpidas, cables curvos Bézier, Multímetro físico 3D, checks en vivo (`✓`), Visión Flujo 220 V `[F]`, Mini Unifilar AEA `[U]`, Plantillas JSON institucionales, `MenuPrincipal.unity`, `Build Settings` (3 escenas) y compilador Windows x64 (`SimuladorElectricoAR.exe`). |
| **Fase 3** | **Completada (`v0.5.0-modulo1-mvp`)** | **Desafío de Obra 1B en 3 etapas** (ficha vivienda AEA 90364-7-770, selección de calibres `C10 / C16 / C20 / C25`, cableado 3D punto a punto por color IRAM 2183 y sección `1,5 / 2,5 / 4,0 mm²`, `radiografia_obra.json` AI-ready), física de corriente real (Kirchhoff), **Pinza Amperométrica (`[4]`)**, **Panel de Cargas (`[C]`)**, curva de sobrecarga térmica y **Nivel 7**. 94/94 tests + 14 invariantes + CI GitHub Actions. |
| **Fase 4** | **Próxima** | QA humano sobre `SimuladorElectricoAR.exe`, ajustes de ergonomía e interacción, persistencia **Local-First** (SQLite + cola offline) con sincronización opcional hacia PostgreSQL/Supabase vía API HTTPS y **Portal Docente** (constructor visual de plantillas JSON y visor de telemetría v1.0). |
| **Fase 5** | **Planificada** | Capa de **Inteligencia Artificial**: Instructor de Taller IA consumiendo `radiografia_obra.json` para devolución pedagógica personalizada (sin alterar la física determinista) y Generador de Obras IA hacia plantillas JSON validadas por `ValidadorPlantilla220V`. |
| **Fase 6** | **Planificada** | Extracción de núcleo compartido `Domain/Core`, nuevo **Tablero Industrial 380 V de Fuerza y Comando de Motor** (contactor, relé térmico, pulsadores marcha/parada) y validación física de **Passthrough MR** en casco Meta Quest (OpenXR + Vulkan + IL2CPP ARM64). |

---

## Fuera de alcance por ahora

- **Asistencia por cámara sobre tableros físicos reales energizados:** Riesgo eléctrico no mitigable por visión artificial; el simulador opera sobre gemelos digitales deterministas y seguros.
- **Multijugador en tiempo real:** Prioridad en prácticas individuales evaluables, despliegue offline en aulas técnicas y rendimiento estable en Desktop y Meta Quest.
- **Credenciales de base de datos embebidas en el `.exe`:** Toda persistencia remota futura pasará exclusivamente por una API HTTPS autenticada (nunca claves de Supabase ni strings de conexión dentro del cliente compilado).
