# Metodología Pedagógica del Simulador de Seguridad Eléctrica — Módulo 1 (220 V ~ 50 Hz)

## 1. Marco Metodológico y Normativo (AEA 90364 / IRAM 2183)

El **Módulo 1 (`TableroMonofasico220V`)** modela un tablero seccional monofásico real de **220 V ~ 50 Hz** bajo normativa argentina vigente (**AEA 90364** e **IRAM 2183**: Fase `L` en color **Marrón**, Neutro `N` en color **Celeste** y Puesta a Tierra `PAT / PE` en **Verde-Amarillo**). Su diseño instruccional integra cuatro principios validados en simuladores industriales de referencia (como *eTech Simulation* e *Interplay Learning*):

1. **Scaffolding Progresivo (Andamiaje en 7 Niveles):** El alumno avanza desde el reconocimiento visual de componentes y propagación de tensión (Nivel 0), pasando por el uso seguro del multímetro digital (Nivel 1), hasta diagnósticos reales con fallas eléctricas físicas (fuga a tierra, cortocircuito franco, neutro cortado/abierto y falla interna oculta con intervención segura en Niveles 2 al 6).
2. **Micro-Validación Positiva en Tiempo Real (`✓`) vs. Evaluación Autónoma:**
   - En **Modo Práctica**, el simulador muestra un checklist vivo de objetivos verificables (`[✓]` verde completado, `[●]` cyan activo, `[ ]` gris pendiente). Cada maniobra o medición correcta confirma de inmediato **qué se logró y por qué es técnicamente correcto**, acompañada de un chime armónico suave y acceso a la tarjeta de **Pista de Criterio de Taller**.
   - En **Modo Evaluación**, se ocultan el checklist, la vista de Flujo 220 V y las pistas de criterio; se registra todo el desempeño de manera autónoma y ciega para emitir el reporte auditable **JSON v1.0**.
3. **Triple Representación Sincronizada (3D + Flujo 220 V + Unifilar AEA):**
   - **Tablero 3D Esculpido:** Módulos DIN bipolares reales sobre riel Omega 35 mm, cableado curvo IRAM 2183, `Bornera PAT / PE`, testigos de carga y multímetro digital físico 3D con perilla rotativa y puntas reales.
   - **Visión de Flujo 220 V (`[F]`, exclusiva de Práctica):** Ilumina en vivo los tramos de Fase (`L`) y bornes que poseen `220 V~` reales para que el alumno visualice dónde se interrumpe la energía al bajar una llave o ante un contacto interno abierto.
   - **Mini Esquema Unifilar AEA/IEC (`[U]`):** Diagrama sincronizado por eventos (`RED 220V~` → `ITM General C25` → `Disyuntor Diferencial ID 40A / 30mA` → `Térmica C1 IUG C10`, `Térmica C2 TUG C16`, `Térmica C3 TUE C20`) que vincula la representación simbólica de plano con el tablero físico.
4. **Seguridad Eléctrica Vivencial (Sin Trampas ni Atajos):**
   - Medir `Ω Continuidad` con diferencia de potencial `> 0 V` entre puntas quema físicamente el fusible del multímetro (`FUSE ERR`), exigiendo su reemplazo con penalización en telemetría.
   - Intentar reemplazar un módulo DIN en niveles con seguridad activa mientras su `Entrada (lado línea)` tiene `220 V~` dispara un evento de electrocución con arco eléctrico y reprueba la sesión.
   - Reemplazar tras bajar `ITM General C25` pero sin comprobar `0 V~` con el multímetro registra infracción grave de seguridad; reemplazar un módulo sano registra penalización "cambiapiezas".

---

## 2. Currícula Completa del Tema 1 (7 Niveles Progresivos)

| Nivel | Identificador de Escenario | Falla Física Inyectada | Competencia Principal | Hitos Verificables en Vivo (`✓`) | Dictamen Técnico Esperado |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Nivel 0** | `Nivel0_ExploracionYFlujo` | Ninguna (Tablero sano · Sin accidentes fatales bloqueantes) | Anatomía del tablero seccional, corte general, selectividad y función del Disyuntor | 1. Bajar `ITM General C25` y comprobar corte total lado carga (`0 V` y 3 testigos apagados).<br>2. Subir `ITM General C25` confirmando retorno de `220 V`.<br>3. Bajar solo `Térmica C1 Iluminación (IUG C10)` comprobando selectividad (`C2` y `C3` con `220 V`).<br>4. Presionar botón azul `Test (T)` del Disyuntor y restablecer los 3 circuitos activos. | Tablero sano y protecciones verificadas |
| **Nivel 1** | `Nivel1_EscuelaMultimetro` | Ninguna (Tablero sano) | Dominio seguro del multímetro digital (`V~ 600V` vs. `Ω Continuidad`) | 1. Seleccionar escala `V~ 600V`.<br>2. Medir `L–N` obteniendo `220 V~`.<br>3. Medir `L–PAT` (`220 V~`) y `N–PAT` (`0 V~`).<br>4. Bajar `ITM General C25` y comprobar `0 V~` en lado carga.<br>5. Pasar a `Ω Continuidad` con tablero en `0 V` y medir entrada vs. salida de una llave sin quemar fusible. | Tablero sano y protecciones verificadas |
| **Nivel 2** | `Practica1_InspeccionYProtecciones` | Ninguna (Tablero sano) | Puesta en marcha y verificación integral AEA 90364 | 1. Medir `L–N` (`220 V~`).<br>2. Medir `L–PAT` (`220 V~`).<br>3. Medir `N–PAT` (`0 V~`).<br>4. Probar disparo del `Disyuntor Diferencial` con botón `Test (T)`.<br>5. Restablecer Disyuntor y dejar C1, C2 y C3 con `220 V · OK`.<br>6. Emitir dictamen técnico. | Tablero sano y protecciones verificadas |
| **Nivel 3** | `Practica2_FugaTierraC2` | Fuga a tierra (`> 30 mA`) en circuito terminal `C2 Tomas (TUG C16)` | Método de descarte ante disparo del Disyuntor Diferencial | 1. Bajar las 3 térmicas terminales (`C1`, `C2`, `C3`).<br>2. Restablecer `Disyuntor Diferencial` estable sin que dispare.<br>3. Aislar `Térmica C2` (baja) dejando `C1 + C3` con `220 V`.<br>4. Emitir dictamen técnico. | Fuga a tierra aislada en C2 (Tomas) |
| **Nivel 4** | `Practica4_CortocircuitoC3` | Cortocircuito franco en salida de `C3 Taller (TUE C20)` | Diferenciación física entre disparo magnético de ITM vs. disparo diferencial | 1. Comprobar que `C1` y `C2` tienen `220 V` normales con el Disyuntor arriba.<br>2. Verificar comportamiento de `Térmica C3` (disparo magnético instantáneo sin caer el Disyuntor) o medir tensión en su entrada.<br>3. Dejar `Térmica C3` aislada (baja) manteniendo `C1 + C2` en servicio.<br>4. Emitir dictamen técnico. | Cortocircuito aislado en C3 (Taller) |
| **Nivel 5** | `Practica5_NeutroCortadoC2` | Neutro abierto/cortado en salida de `C2 Tomas (TUG C16)` | Diagnóstico de falla peligrosa con tensión viva sin retorno de neutro | 1. Medir `C2.SalidaL – PAT` detectando `220 V~` vivos.<br>2. Medir `C2.SalidaL – C2.SalidaN` detectando `0 V~` (neutro flotante/abierto).<br>3. Confirmar `220 V~` en `C2.EntradaL – C2.EntradaN` (o `C2.SalidaL – C2.EntradaN`).<br>4. Emitir dictamen técnico. | Neutro cortado/abierto en salida de C2 (Tomas) |
| **Nivel 6** | `Practica3_TermicaC1Danada` | Contacto interno de fase abierto en `Térmica C1 Iluminación (IUG C10)` | Seguimiento de tensión e intervención segura (corte + verificación `0 V`) | 1. Medir `C1.EntradaL` (`220 V~`) y `C1.SalidaL` (`0 V~`).<br>2. Bajar `ITM General C25` para desenergizar.<br>3. Comprobar `0 V~` en entrada de `C1` con el multímetro.<br>4. Reemplazar `Térmica C1` dañada.<br>5. Restablecer tablero con los 3 testigos en `220 V · OK`.<br>6. Emitir dictamen técnico. | Térmica C1 dañada reemplazada con corte y verificación segura |

---

## 3. Evolución Futura: Modo Armado en Riel DIN y Plantillas JSON Institucionales

### 3.1 Modo Armado en Riel DIN (Hoja de Ruta)
Sobre la misma base de dominio puro (`EvaluadorElectrico220V`) y las mallas DIN esculpidas ya generadas, la siguiente etapa habilitará un **Modo Taller de Armado**:
- Montaje mecánico de módulos (`ITM General`, `Disyuntor Diferencial`, `Térmicas C1/C2/C3`) sobre el riel DIN Omega 35 mm validando orden normativo AEA 90364 (corte general → protección diferencial → circuitos terminales `IUG / TUG / TUE`).
- Cableado punto a punto por bornes (Fase Marrón, Neutro Celeste, `PAT / PE` Verde-Amarillo) validado por el grafo topológico para detectar automáticamente inversiones de polaridad, puentes faltantes, ausencia de `PAT` o cortocircuitos directos antes de energizar.

### 3.2 Plantillas JSON Personalizables por Institución
Cada escuela técnica, centro de formación profesional o empresa podrá cargar escenarios propios mediante un archivo JSON declarativo sin recompilar Unity:

```json
{
  "plantillaVersion": "1.0",
  "institucion": "Escuela Técnica N° 1",
  "nombreEscenario": "Práctica Personalizada: Falla Doble Taller",
  "normativa": "AEA-90364",
  "seguridadActiva": true,
  "estadoInicialLlaves": {
    "itmGeneral": "Arriba",
    "disyuntor": "Arriba",
    "termicaC1": "Arriba",
    "termicaC2": "Arriba",
    "termicaC3": "Disparada"
  },
  "fallaFisica": "CortocircuitoC3",
  "dictamenEsperado": "CortocircuitoAisladoEnC3Taller",
  "tiempoObjetivoSegundos": 150
}
```

---

## 4. Matriz de Competencias — Contrato Telemetría JSON v1.0

Toda sesión cerrada (por dictamen o por accidente) exporta un reporte compatible con `schemaVersion: "1.0"` y `simuladorId: "tablero-monofasico-220v"`, evaluando **4 dimensiones normalizadas en el rango `[0, 100]`**:

| Dimensión | Peso en Puntaje Final | Evidencias Positivas y Penalizaciones Principales |
| :--- | :---: | :--- |
| **`SeguridadCritica`** | **35%** | Electrocución por reemplazar con `> 0 V` en `Entrada (lado línea)` → `0` inmediato y reprobación automática. Reemplazo sin verificar `0 V~` tras bajar `ITM General C25` → `-45` pts. Quemar fusible del multímetro midiendo `Ω Continuidad` con tensión viva → `-35` pts por evento. |
| **`CriterioDiagnostico`** | **30%** | Dictamen técnico correcto (`+` pleno; error `-50` pts). Uso correcto del método de descarte en fuga C2, diferenciación de cortocircuito en C3, detección de neutro abierto en C2, prueba de botón `Test (T)` y entrega operativa correcta de los circuitos terminales. Penalización "cambiapiezas" (`-30` pts) por reemplazar módulos sanos. |
| **`DominioInstrumental`** | **20%** | Uso adecuado de `V~ 600V` y `Ω Continuidad`, tríada `L–N / L–PAT / N–PAT`, seguimiento de tensión entrada/salida, verificación `0 V~` y preservación del fusible del tester (`-40` pts por fusible quemado). |
| **`EficienciaOperativa`** | **15%** | Resolución dentro del tiempo objetivo (`150 s` → `100` pts; descenso gradual con piso operativo) y estado final de servicio correcto (`-30` pts si un circuito sano queda sin energía o una falla queda energizada). |

**Criterio de aprobación:** Dictamen técnico correcto, estado de servicio final conforme a norma, `SeguridadCritica >= 60.0`, sin accidentes fatales y `PuntajeFinal >= 70`.
