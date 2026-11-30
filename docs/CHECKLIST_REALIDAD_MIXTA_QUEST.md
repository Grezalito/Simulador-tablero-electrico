# Checklist de Preparación para Realidad Mixta (MR) — Meta Quest (OpenXR / Passthrough)

Este documento registra la auditoría técnica real de `C:\Users\catra\SimuladorTableroVR\Packages\manifest.json` y de la escena `Assets/_Project/Scenes/TableroMonofasico220V.unity` para ejecutar el **Módulo 1 (Tablero Seccional Monofásico 220 V ~ 50 Hz · AEA 90364)** sobre **Meta Quest 2 / 3 / 3S / Pro** en modo Realidad Mixta (Passthrough), manteniendo compatibilidad 100% operativa en Desktop.

---

## 1. Auditoría Real de Paquetes (`Packages/manifest.json`)

| Paquete UPM | Versión Instalada | Estado para Quest MR | Rol en el Simulador |
| :--- | :---: | :---: | :--- |
| `com.unity.xr.interaction.toolkit` | `3.4.1` | ✅ **Listo hoy** | Interacción unificada XRI 3.x (`XRInteractionManager`, `XRSimpleInteractable`) en palancas, botón `Test (T)`, cuerpos DIN, multímetro 3D y 21 bornes. |
| `com.unity.inputsystem` | `1.19.0` | ✅ **Listo hoy** | Entrada moderna New Input System (cero uso de `UnityEngine.Input` legacy). |
| `com.unity.render-pipelines.universal` | `17.4.0` | ✅ **Listo hoy** | Renderizado URP con shader `Universal Render Pipeline/Lit`, GPU Instancing y `MaterialPropertyBlock`. |
| `com.unity.cloud.gltfast` | `6.21.0` | ✅ **Listo hoy** | Pipeline activo para intercambio opcional de modelos `.glb` en `Assets/_Project/Models/CustomGLB/`. |
| `com.unity.modules.xr` / `vr` / `androidjni` | `1.0.0` | ✅ **Listo hoy** | Módulos base del motor Unity 6 LTS habilitados. |
| `com.unity.xr.management` | *Pendiente al conectar visor* | ⏳ **Instalar en paso Quest** | Gestor de cargadores XR (*XR Plug-in Management*) para plataforma Android. |
| `com.unity.xr.openxr` | *Pendiente al conectar visor* | ⏳ **Instalar en paso Quest** | Runtime OpenXR oficial + feature group *Meta Quest Support* y composición *Passthrough*. |

---

## 2. Qué Ya Está Listo y Verificado Hoy en `TableroMonofasico220V.unity`

- **Estética "Solo el Tablero" (sin entorno opaco):** No existen paredes, techos ni pisos cerrados alrededor del tablero seccional. El gabinete, las llaves DIN, la `Bornera PAT / PE`, el cableado curvo IRAM 2183 y el multímetro físico 3D flotan limpiamente listos para superponerse a una pared real del aula o taller en Passthrough.
- **Escala Métrica Real (`1 unidad = 1 metro`):** Verificada por `ConfiguradorRealidadMixta220V`. El gabinete mide `0,62 m × 0,56 m`, el riel DIN Omega es de `35 mm`, los módulos bipolares respetan proporciones IEC/DIN reales y el centro ergonómico del tablero se ubica a `1,30 m` de altura respecto al piso (`Y = 0`).
- **Flag `modoPassthroughMR` y Cámara Transparente:** `ConfiguradorRealidadMixta220V` y `CamaraInspeccion220V` conmutan `Camera.clearFlags = CameraClearFlags.SolidColor` entre `#11151D` (Desktop) y `RGBA(0, 0, 0, 0)` transparente (Passthrough MR). Al detectar `XROrigin` o `XRSettings.isDeviceActive`, la órbita de mouse se desactiva automáticamente y la sacudida de cámara en accidente queda inhibida (VR-safe).
- **Interacción Dual Desktop + XRI 3.x:** Todos los elementos interactuables (5 palancas de `ITM General C25`, `Disyuntor Diferencial`, `Térmicas C1/C2/C3`, botón azul `Test (T)`, 5 cuerpos de módulo para intervención, 21 bornes medibles y el multímetro 3D) tienen `Collider` + `XRSimpleInteractable` cableado al `XRInteractionManager`.
- **Presupuesto de Rendimiento 90 Hz (Zero-GC + GPU Instancing):**
  - Cero clonado de materiales (`renderer.material`) en runtime; todo resaltado, ventana mecánica, testigo de carga y Visión `Flujo 220V` utiliza `MaterialPropertyBlock` pre-alocado.
  - Cero LINQ y cero asignaciones por frame en `Update()` / `LateUpdate()` (`Physics.RaycastNonAlloc` con buffer fijo en `DesktopInteractor220V`, Mini Unifilar AEA dirigido 100% por eventos, mallas estáticas persistidas en `Assets/_Project/GeneratedMeshes/`).
- **Compilación Verificada para `UNITY_ANDROID`:** El código C# 9.0 / `.NET Standard 2.1` compila con `-warnaserror+` tanto en Desktop como con símbolo `UNITY_ANDROID`.

---

## 3. Pasos Puntuales al Conectar un Meta Quest Físico

1. **Instalar paquetes OpenXR (Package Manager):**
   - Agregar `com.unity.xr.management` y `com.unity.xr.openxr` (opcionalmente `com.unity.xr.arfoundation` / `com.unity.xr.meta-openxr` para anclajes espaciales y plano de pared).
2. **Habilitar OpenXR y Passthrough en Android:**
   - Ir a *Edit > Project Settings > XR Plug-in Management* (pestaña **Android**): activar **OpenXR**.
   - En *OpenXR > Enabled Interaction Profiles*: agregar **Oculus Touch Controller Profile** (y opcionalmente **Hand Interaction Profile**).
   - En *OpenXR > OpenXR Feature Groups*: habilitar **Meta Quest Support** y **AR Foundation / Passthrough**.
3. **Ajustar URP y Player Settings para Android ARM64 (90 Hz):**
   - Cambiar Build Profile a **Android**, Scripting Backend **IL2CPP**, Target Architecture **ARM64**, Graphics API **Vulkan**.
   - En el URP Asset de Android: activar **MSAA 4x**, **Stereo Rendering Mode: Single Pass Instanced**, **Foveated Rendering** (nivel medio) y **Alpha Output** para que el fondo `RGBA(0,0,0,0)` deje ver el video Passthrough sin artefactos de post-procesado.
4. **Activar MR en la Escena y Compilar:**
   - Colocar un `XR Origin (XR Rig)` en la escena frente al tablero (`Z = -0,75 m` mirando hacia `+Z`), convertir el Canvas HUD a `WorldSpace` anclado al costado del tablero si se opera sin overlay 2D y activar `modoPassthroughMR = true` en `ConfiguradorRealidadMixta220V`.
   - Ejecutar *Build and Run* hacia el visor Meta Quest conectado por USB-C (ADB).
