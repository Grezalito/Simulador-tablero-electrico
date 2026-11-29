#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Object = UnityEngine.Object;
using TableroSimulador.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Generador automático idempotente de la escena industrial 3D en Unity 6 (URP + XRI 3.x + New Input System)
    /// conforme a normativa argentina (AEA 90364 / IRAM 2183 / IRAM 10005 / Ley 19.587).
    /// </summary>
    public static class GeneradorEscenaTableroEditor
    {
        private const string NombreRaizEscena = "TableroSimulador_Escena";

        [MenuItem("Simulador/Construir Escena Tablero Greybox")]
        public static void ConstruirEscenaTableroGreybox()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Construí la escena fuera de Play Mode.");
                return;
            }

            // Incluye raíces inactivas y no toca Canvas ni sistemas de otras escenas.
            Scene escena = SceneManager.GetActiveScene();
            // Reutilizar el ReflectionProbe existente evita un NullReferenceException en ReflectionProbeManager de URP 17 al destruirlo y recrearlo en el mismo MenuItem.
            ReflectionProbe? probeReutilizable = BuscarEnEscena<ReflectionProbe>(escena, true);
            if (probeReutilizable != null)
            {
                probeReutilizable.transform.SetParent(null, true);
            }

            foreach (GameObject raizExistente in escena.GetRootGameObjects())
            {
                if (raizExistente.name == NombreRaizEscena)
                {
                    Undo.DestroyObjectImmediate(raizExistente);
                }
            }

            AssetsIndustrialesGenerados assets = GeneradorAssetsIndustrialesEditor.GenerarTodo();

            GameObject raiz = new GameObject(NombreRaizEscena);
            Undo.RegisterCreatedObjectUndo(raiz, "Construir Escena Tablero Greybox");

            // 1. XRInteractionManager (requerido por XRI 3.x)
            XRInteractionManager interactionManager = AsegurarXRInteractionManager(raiz.transform);

            // 2. Iluminación direccional, HDRI IBL, Post-Processing ACES/Bloom y Reflection Probe
            AsegurarIluminacion(raiz.transform);
            ConstruirPostProcessYReflectionProbe(raiz.transform, assets, probeReutilizable);

            // 3. Controlador central + Feedback visual + Ayuda + VFX + Audio
            GameObject managerObj = new GameObject("SimuladorManager");
            managerObj.transform.SetParent(raiz.transform, false);
            ExportadorTelemetriaLocal exportador = managerObj.AddComponent<ExportadorTelemetriaLocal>();
            SimuladorTableroController controlador = managerObj.AddComponent<SimuladorTableroController>();
            FeedbackVisualTablero feedbackVisual = managerObj.AddComponent<FeedbackVisualTablero>();
            ResaltadorAyudaTablero resaltador = managerObj.AddComponent<ResaltadorAyudaTablero>();
            EfectoAccidenteTablero efectoAccidente = managerObj.AddComponent<EfectoAccidenteTablero>();
            AudioFeedbackTablero audioFeedback = ConstruirAudioFeedback(managerObj, controlador);

            // 4. Sala Eléctrica Industrial + Gabinete Trifásico Multi-Pieza (380 V ~ 50 Hz)
            GameObject entorno = new GameObject("Entorno_SalaIndustrial");
            entorno.transform.SetParent(raiz.transform, false);

            ConstruirSalaElectrica(entorno.transform, assets);
            Renderer[] pilotosCabecera = ConstruirGabineteIndustrial(entorno.transform, assets);

            // 5. Regla 1 - Seccionador Principal
            Transform pivotePalanca = ConstruirSeccionadorPrincipal(
                entorno.transform,
                controlador,
                interactionManager,
                assets);

            // 6. Regla 2 - Bloqueo y Señalización LOTO (Candado + Tarjeta)
            GameObject visualCandado = ConstruirBloqueoCandado(
                entorno.transform,
                controlador,
                interactionManager,
                assets);

            // 7. Regla 3 - Puntos de Medición Trifásicos (IRAM 2183: L1 Marrón, L2 Negro, L3 Rojo)
            Renderer indicadorL1 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L1",
                "L1",
                TipoElementoTablero.PuntoMedicionL1,
                new Vector3(-0.04f, 1.84f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                assets.FaseL1Marron,
                assets.MetalGalvanizado,
                assets.IndicadorBorne,
                out Transform contactoL1);

            Renderer indicadorL2 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L2",
                "L2",
                TipoElementoTablero.PuntoMedicionL2,
                new Vector3(0.22f, 1.84f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                assets.FaseL2Negro,
                assets.MetalGalvanizado,
                assets.IndicadorBorne,
                out Transform contactoL2);

            Renderer indicadorL3 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L3",
                "L3",
                TipoElementoTablero.PuntoMedicionL3,
                new Vector3(0.48f, 1.84f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                assets.FaseL3Rojo,
                assets.MetalGalvanizado,
                assets.IndicadorBorne,
                out Transform contactoL3);

            // 8. Barras Colectoras Trifásicas (cobre cepillado + aisladores epoxi + acrílico superior)
            Renderer[] renderersBarras = ConstruirBarrasColectoras(
                entorno.transform,
                controlador,
                interactionManager,
                assets);

            // 9. Regla 4 - Barra PE Verde-Amarillo y Pinzas de Puesta a Tierra y Cortocircuito
            GameObject visualPinzas = ConstruirPuestaATierra(
                entorno.transform,
                controlador,
                interactionManager,
                assets);

            // 10. Regla 5 - Vallado Perimetral con Cinta de Peligro y Cartel Zona Segura
            GameObject visualVallado = ConstruirValladoSeguridad(
                entorno.transform,
                controlador,
                interactionManager,
                assets);

            // 11. Detector de Tensión 3D Animado + VFX de Arco Eléctrico
            DetectorTensionVisual detectorVisual = ConstruirDetectorTensionVisual(
                entorno.transform,
                controlador,
                contactoL1,
                contactoL2,
                contactoL3,
                assets);

            ConstruirVfxArcoElectrico(
                entorno.transform,
                assets,
                out ParticleSystem psChispas,
                out ParticleSystem psHumo,
                out Light luzArco);

            // 12. Cámara principal URP + DesktopMouseInteractor + CamaraInspeccionTablero
            Camera camaraPrincipal = AsegurarCamaraPrincipal(raiz.transform);
            DesktopMouseInteractor mouseInteractor = ObtenerOAgregar<DesktopMouseInteractor>(camaraPrincipal.gameObject);
            CamaraInspeccionTablero camaraInspeccion = ObtenerOAgregar<CamaraInspeccionTablero>(camaraPrincipal.gameObject);

            // 13. Marcador 3D flotante de guía (solo Modo Guiado)
            Transform marcadorGuia = ConstruirMarcadorGuia3D(entorno.transform, assets, out Renderer[] renderersMarcadorGuia);

            // 14. EventSystem y HUD uGUI (conservar AsegurarEventSystem intacto)
            AsegurarEventSystem(raiz.transform);
            ConstruirHud(raiz.transform, controlador, mouseInteractor, audioFeedback, out Image flashAccidente);

            // 15. Cablear todas las referencias serializadas
            ConectarReferenciasControlador(controlador, feedbackVisual, exportador);
            ConectarReferenciasFeedbackVisual(
                feedbackVisual,
                controlador,
                pivotePalanca,
                visualCandado,
                visualPinzas,
                visualVallado,
                indicadorL1,
                indicadorL2,
                indicadorL3,
                pilotosCabecera[0],
                pilotosCabecera[1],
                pilotosCabecera[2],
                renderersBarras);
            ConectarReferenciasDesktopInteractor(mouseInteractor, camaraPrincipal, controlador, audioFeedback);
            ConectarReferenciasCamaraInspeccion(camaraInspeccion, controlador);
            ConectarReferenciasEfectoAccidente(
                efectoAccidente,
                controlador,
                psChispas,
                psHumo,
                luzArco,
                camaraPrincipal.transform,
                flashAccidente);
            ConectarReferenciasDetector(detectorVisual);

            SerializedObject ayudaSerializada = new SerializedObject(resaltador);
            ayudaSerializada.FindProperty("_controlador").objectReferenceValue = controlador;
            ayudaSerializada.FindProperty("_marcadorGuia3D").objectReferenceValue = marcadorGuia;
            AsignarArrayReferencias(ayudaSerializada, "_renderersMarcadorGuia", renderersMarcadorGuia);
            AsignarArrayReferencias(
                ayudaSerializada,
                "_elementos",
                raiz.GetComponentsInChildren<ElementoTableroInteractuable>(true));
            ayudaSerializada.ApplyModifiedPropertiesWithoutUndo();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = raiz;

            Debug.Log(
                "[GeneradorEscenaTableroEditor] Escena Industrial URP (Normativa AR 380V~50Hz) construida con éxito. " +
                "Controles Desktop: clic izq. operar, clic der. orbitar, rueda zoom, V centrar, H ayuda, M audio, R reiniciar.");
        }

        private static T ObtenerOAgregar<T>(GameObject objetivo) where T : Component
        {
            T? existente = objetivo.GetComponent<T>();
            return existente != null ? existente : objetivo.AddComponent<T>();
        }

        private static XRInteractionManager AsegurarXRInteractionManager(Transform padre)
        {
            XRInteractionManager? existente = Object.FindAnyObjectByType<XRInteractionManager>();
            if (existente == null || existente.gameObject.scene != padre.gameObject.scene)
                existente = BuscarEnEscena<XRInteractionManager>(padre.gameObject.scene);
            if (existente != null)
            {
                return existente;
            }

            GameObject obj = new GameObject("XR Interaction Manager");
            obj.transform.SetParent(padre, false);
            return obj.AddComponent<XRInteractionManager>();
        }

        private static void AsegurarIluminacion(Transform padre)
        {
            Light? luzExistente = Object.FindAnyObjectByType<Light>();
            if (luzExistente != null && luzExistente.gameObject.scene == padre.gameObject.scene
                && luzExistente.type == LightType.Directional)
                return;
            foreach (GameObject raiz in padre.gameObject.scene.GetRootGameObjects())
            {
                foreach (Light candidata in raiz.GetComponentsInChildren<Light>())
                    if (candidata.type == LightType.Directional) return;
            }

            GameObject luzObj = new GameObject("Directional Light");
            luzObj.transform.SetParent(padre, false);
            luzObj.transform.rotation = Quaternion.Euler(36f, -18f, 0f);

            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 0.65f;
            luz.color = new Color(1f, 0.96f, 0.91f, 1f);
            luz.shadows = LightShadows.Soft;
        }

        private static void ConstruirPostProcessYReflectionProbe(
            Transform padre,
            AssetsIndustrialesGenerados assets,
            ReflectionProbe? probeExistente = null)
        {
            GameObject volumeObj = new GameObject("PostProcess_GlobalVolume");
            volumeObj.transform.SetParent(padre, false);
            Volume volume = volumeObj.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = assets.PostProcessProfile;

            if (assets.SkyboxIndustrial != null)
            {
                RenderSettings.skybox = assets.SkyboxIndustrial;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 0.78f;
                RenderSettings.reflectionIntensity = 0.95f;
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                DynamicGI.UpdateEnvironment();
            }

            ReflectionProbe probe;
            if (probeExistente != null)
            {
                probe = probeExistente;
                probe.gameObject.name = "ReflectionProbe_Tablero";
                probe.gameObject.SetActive(true);
            }
            else
            {
                GameObject probeObj = new GameObject("ReflectionProbe_Tablero");
                probe = probeObj.AddComponent<ReflectionProbe>();
            }

            probe.transform.SetParent(padre, false);
            probe.transform.localPosition = new Vector3(0f, 1.45f, -0.75f);
            probe.transform.localRotation = Quaternion.identity;
            probe.transform.localScale = Vector3.one;
            probe.enabled = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.boxProjection = true;
            probe.size = new Vector3(8.5f, 4.4f, 6.0f);
            probe.center = Vector3.zero;
            probe.intensity = 1.0f;
            probe.resolution = 256;
        }

        private static Camera AsegurarCamaraPrincipal(Transform padre)
        {
            Camera? camara = Camera.main;
            if (camara == null || camara.gameObject.scene != padre.gameObject.scene)
                camara = Object.FindAnyObjectByType<Camera>();
            if (camara == null || camara.gameObject.scene != padre.gameObject.scene)
                camara = BuscarEnEscena<Camera>(padre.gameObject.scene);

            if (camara == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                camObj.transform.SetParent(padre, false);
                camara = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            Vector3 pivote = new Vector3(0f, 1.24f, 0.14f);
            Quaternion rotacion = Quaternion.Euler(6f, 0f, 0f);
            camara.transform.position = pivote + rotacion * new Vector3(0f, 0f, -3.45f);
            camara.transform.LookAt(pivote);
            camara.nearClipPlane = 0.05f;
            camara.farClipPlane = 100f;
            camara.fieldOfView = 56f;

            UniversalAdditionalCameraData camData = ObtenerOAgregar<UniversalAdditionalCameraData>(camara.gameObject);
            camData.renderPostProcessing = true;

            return camara;
        }

        private static T? BuscarEnEscena<T>(Scene escena, bool incluirInactivos = false) where T : Component
        {
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                T? componente = raiz.GetComponentInChildren<T>(incluirInactivos);
                if (componente != null && (incluirInactivos || componente.gameObject.activeInHierarchy))
                    return componente;
            }
            return null;
        }

        private static void AsegurarEventSystem(Transform padre)
        {
            EventSystem? sistema = BuscarEnEscena<EventSystem>(padre.gameObject.scene)
                ?? BuscarEnEscena<EventSystem>(padre.gameObject.scene, true);
            if (sistema == null)
            {
                GameObject objeto = new GameObject("EventSystem");
                objeto.transform.SetParent(padre, false);
                sistema = objeto.AddComponent<EventSystem>();
            }

            // No dejar módulos legacy/XR compitiendo con InputSystemUIInputModule.
            foreach (BaseInputModule modulo in sistema.GetComponents<BaseInputModule>())
                if (!(modulo is InputSystemUIInputModule)) Undo.DestroyObjectImmediate(modulo);

            InputSystemUIInputModule? entrada = sistema.GetComponent<InputSystemUIInputModule>();
            if (entrada == null) entrada = Undo.AddComponent<InputSystemUIInputModule>(sistema.gameObject);
            Undo.RecordObject(entrada, "Configurar entrada del HUD");
            if (entrada.actionsAsset == null)
            {
                InputActionAsset? asset = BuscarAssetUiPersistido();
                if (asset == null)
                    throw new InvalidOperationException("No se encontró un InputActionAsset persistido con el mapa UI para el HUD.");
                CablearReferenciasUi(entrada, asset);
            }
            entrada.enabled = true;
            Undo.RecordObject(sistema, "Habilitar EventSystem del HUD");
            sistema.enabled = true;
            if (!sistema.gameObject.activeSelf)
            {
                Undo.RecordObject(sistema.gameObject, "Activar EventSystem del HUD");
                sistema.gameObject.SetActive(true);
            }
            if (!sistema.gameObject.activeInHierarchy)
                Debug.LogWarning("El EventSystem reutilizado tiene un padre inactivo. Activá su jerarquía para usar el HUD.", sistema);
        }

        private static InputActionAsset? BuscarAssetUiPersistido()
        {
            InputActionAsset? asset = InputSystem.actions;
            if (asset != null && asset.FindActionMap("UI") != null && AssetDatabase.Contains(asset))
                return asset;

            const string rutaProyecto = "Assets/InputSystem_Actions.inputactions";
            asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(rutaProyecto);
            if (asset != null && asset.FindActionMap("UI") != null && AssetDatabase.Contains(asset))
                return asset;

            const string rutaPaquete = "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions";
            asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(rutaPaquete);
            if (asset != null && asset.FindActionMap("UI") != null && AssetDatabase.Contains(asset))
                return asset;

            foreach (string guid in AssetDatabase.FindAssets("t:InputActionAsset"))
            {
                string ruta = AssetDatabase.GUIDToAssetPath(guid);
                asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ruta);
                if (asset != null && asset.FindActionMap("UI") != null && AssetDatabase.Contains(asset))
                    return asset;
            }
            return null;
        }

        private static void CablearReferenciasUi(InputSystemUIInputModule modulo, InputActionAsset asset)
        {
            SerializedObject serializado = new SerializedObject(modulo);
            serializado.FindProperty("m_ActionsAsset").objectReferenceValue = asset;
            serializado.ApplyModifiedPropertiesWithoutUndo();

            string ruta = AssetDatabase.GetAssetPath(asset);
            UnityEngine.Object[] objetos = AssetDatabase.LoadAllAssetsAtPath(ruta);
            Dictionary<string, InputActionReference> referencias = new Dictionary<string, InputActionReference>();
            foreach (Object objeto in objetos)
            {
                InputActionReference? referencia = objeto as InputActionReference;
                if (referencia == null || referencia.action == null) continue;
                string mapa = referencia.action.actionMap != null ? referencia.action.actionMap.name : string.Empty;
                referencias[mapa + "/" + referencia.action.name] = referencia;
            }

            AsignarReferenciaUi(serializado, "m_PointAction", referencias, "UI/Point");
            AsignarReferenciaUi(serializado, "m_MoveAction", referencias, "UI/Navigate", "UI/Move");
            AsignarReferenciaUi(serializado, "m_LeftClickAction", referencias, "UI/Click", "UI/LeftClick");
            AsignarReferenciaUi(serializado, "m_MiddleClickAction", referencias, "UI/MiddleClick");
            AsignarReferenciaUi(serializado, "m_RightClickAction", referencias, "UI/RightClick");
            AsignarReferenciaUi(serializado, "m_ScrollWheelAction", referencias, "UI/ScrollWheel");
            AsignarReferenciaUi(serializado, "m_SubmitAction", referencias, "UI/Submit");
            AsignarReferenciaUi(serializado, "m_CancelAction", referencias, "UI/Cancel");
            AsignarReferenciaUi(serializado, "m_TrackedDevicePositionAction", referencias, "UI/TrackedDevicePosition");
            AsignarReferenciaUi(serializado, "m_TrackedDeviceOrientationAction", referencias, "UI/TrackedDeviceOrientation");
            serializado.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(modulo);
        }

        private static void AsignarReferenciaUi(SerializedObject serializado, string propiedad,
            Dictionary<string, InputActionReference> referencias, string nombrePrincipal, string? nombreAlternativo = null)
        {
            if (!referencias.TryGetValue(nombrePrincipal, out InputActionReference? referencia)
                && (nombreAlternativo == null || !referencias.TryGetValue(nombreAlternativo, out referencia)))
            {
                throw new InvalidOperationException("El asset UI no contiene la acción persistente " + nombrePrincipal + ".");
            }
            serializado.FindProperty(propiedad).objectReferenceValue = referencia;
        }

        private static void ConstruirHud(
            Transform padre,
            SimuladorTableroController controlador,
            DesktopMouseInteractor mouseInteractor,
            AudioFeedbackTablero audioFeedback,
            out Image flashAccidente)
        {
            RectTransform rect = CrearRect("Canvas_SimuladorHUD", padre, 0, 0, 0, 0);
            rect.gameObject.SetActive(false);
            Canvas canvas = rect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler escala = rect.gameObject.AddComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920, 1080);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            escala.matchWidthOrHeight = 0.5f;
            rect.gameObject.AddComponent<GraphicRaycaster>();
            SimuladorHudController hud = rect.gameObject.AddComponent<SimuladorHudController>();
            TooltipInteractuableHud tooltipHud = rect.gameObject.AddComponent<TooltipInteractuableHud>();

            flashAccidente = CrearImagen("Flash_Accidente", rect, 0, 0, 0, 0, new Color(0.85f, 0.94f, 1f, 0f));
            EstirarRect(flashAccidente.rectTransform);
            flashAccidente.raycastTarget = false;
            flashAccidente.gameObject.SetActive(false);

            SerializedObject serialized = new SerializedObject(hud);
            SerializedObject serializedTooltip = new SerializedObject(tooltipHud);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_audioFeedback").objectReferenceValue = audioFeedback;
            serialized.FindProperty("_flashAccidente").objectReferenceValue = flashAccidente;
            serializedTooltip.FindProperty("_controlador").objectReferenceValue = controlador;
            serializedTooltip.FindProperty("_interactor").objectReferenceValue = mouseInteractor;
            serializedTooltip.FindProperty("_canvasRect").objectReferenceValue = rect;
            ConstruirPantallaInicio(rect, serialized);
            ConstruirPantallaEnVivo(rect, serialized, serializedTooltip);
            ConstruirPantallaCierre(rect, serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            serializedTooltip.ApplyModifiedPropertiesWithoutUndo();
            // Todas las referencias quedan listas antes de cualquier OnEnable del HUD.
            rect.gameObject.SetActive(true);
        }

        private static void ConstruirPantallaInicio(Transform canvas, SerializedObject hud)
        {
            Image pantalla = CrearImagen("Pantalla_Inicio", canvas, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(pantalla.rectTransform);
            Image tarjeta = CrearImagen("Briefing", pantalla.transform, 0, 0, 1040, 880, EstiloHud.Panel);
            CentrarRect(tarjeta.rectTransform);
            Transform padre = tarjeta.transform;
            Text titulo = CrearTexto("Titulo", padre, "5 REGLAS DE ORO", 48, 40, 944, 56, 40, EstiloHud.Acento);
            titulo.fontStyle = FontStyle.Bold;
            CrearTexto("Subtitulo", padre,
                "SIMULADOR DE SEGURIDAD ELÉCTRICA · BAJA TENSIÓN (" + PerfilNormativoArgentina.TensionNominal + ")\n" +
                "Identificá tu sesión y prepará la maniobra sobre el tablero trifásico.",
                48, 112, 944, 72, 24, EstiloHud.Secundario);

            InputField nombre = CrearEntrada("Nombre", padre, "NOMBRE DEL OPERARIO", "Operario Demo", 48, 212, 456);
            InputField legajo = CrearEntrada("Legajo", padre, "LEGAJO / IDENTIFICADOR", "LEG-001", 536, 212, 456);
            InputField institucion = CrearEntrada("Institucion", padre, "INSTITUCIÓN / EMPRESA", "Centro de Capacitación", 48, 328, 456);
            InputField cohorte = CrearEntrada("Cohorte", padre, "COHORTE / CURSO", "Cohorte 2026", 536, 328, 456);
            Dropdown modo = CrearSelector("Modo", padre, "MODO DE ENTRENAMIENTO", 48, 444, 296,
                "Guiado", "Evaluación");
            Dropdown escenario = CrearSelector("Escenario", padre, "ESCENARIO ELÉCTRICO", 368, 444, 624,
                "Maniobra Estándar", "Falla de Retorno en Fase L2");
            CrearTexto("Instrucciones", padre,
                "GUIADO · Orientación y ayuda paso a paso.   |   EVALUACIÓN · Resolución autónoma.\n" +
                "Controles: Clic izq. operar · Clic der. orbitar · Rueda zoom · V centrar · H ayuda · M audio · R reinicio.",
                48, 576, 944, 112, 23, EstiloHud.Secundario);
            Text error = CrearTexto("ErrorInicio", padre, string.Empty, 48, 704, 944, 52, 24, EstiloHud.Peligro);
            Button iniciar = CrearBoton("Iniciar", padre, "Iniciar Simulación", 48, 776, 944, 60, EstiloHud.Acento);
            iniciar.GetComponentInChildren<Text>(true).color = EstiloHud.Fondo;

            hud.FindProperty("_pantallaInicio").objectReferenceValue = pantalla.gameObject;
            hud.FindProperty("_nombre").objectReferenceValue = nombre;
            hud.FindProperty("_legajo").objectReferenceValue = legajo;
            hud.FindProperty("_institucion").objectReferenceValue = institucion;
            hud.FindProperty("_cohorte").objectReferenceValue = cohorte;
            hud.FindProperty("_modo").objectReferenceValue = modo;
            hud.FindProperty("_escenario").objectReferenceValue = escenario;
            hud.FindProperty("_errorInicio").objectReferenceValue = error;
            hud.FindProperty("_iniciar").objectReferenceValue = iniciar;
        }

        private static void ConstruirPantallaEnVivo(Transform canvas, SerializedObject hud, SerializedObject tooltip)
        {
            // Sin Image en la raíz: los raycasts del mouse atraviesan el centro del HUD.
            RectTransform pantalla = CrearRect("Pantalla_EnVivo", canvas, 0, 0, 0, 0);
            EstirarRect(pantalla);
            Image superior = CrearImagen("Franja_Superior", pantalla, 0, 0, 0, 116, EstiloHud.Panel);
            EstirarHorizontal(superior.rectTransform, 0, 116);
            Text contexto = CrearTexto("Contexto", superior.transform, "GUIADO / Maniobra Estándar", 0, 0, 0, 38, 22);
            EstirarHorizontal(contexto.rectTransform, 10, 38, 28, 860);

            Button botonAudio = CrearBoton("Boton_Audio", superior.transform, "Audio: ON [M]", 0, 0, 196, 36, EstiloHud.Control);
            RectTransform rectAudio = (RectTransform)botonAudio.transform;
            rectAudio.anchorMin = rectAudio.anchorMax = Vector2.one;
            rectAudio.pivot = Vector2.one;
            rectAudio.anchoredPosition = new Vector2(-590, -10);
            Text textoAudio = botonAudio.GetComponentInChildren<Text>(true);
            textoAudio.fontSize = 19;

            Text puntaje = CrearTexto("Puntaje", superior.transform, "PUNTAJE  100/100", 0, 0, 270, 38, 24, EstiloHud.Acento);
            puntaje.rectTransform.anchorMin = puntaje.rectTransform.anchorMax = Vector2.one;
            puntaje.rectTransform.pivot = Vector2.one;
            puntaje.rectTransform.anchoredPosition = new Vector2(-302, -10);
            Text cronometro = CrearTexto("Cronometro", superior.transform, "TIEMPO  00:00", 0, 0, 246, 38, 24);
            cronometro.rectTransform.anchorMin = cronometro.rectTransform.anchorMax = Vector2.one;
            cronometro.rectTransform.pivot = Vector2.one;
            cronometro.rectTransform.anchoredPosition = new Vector2(-28, -10);

            Text[] checklist = new Text[5];
            string[] etiquetas = { "1. Corte", "2. Bloqueo", "3. Ausencia", "4. Tierra", "5. Delimitación" };
            Text? fases = null;
            for (int i = 0; i < checklist.Length; i++)
            {
                RectTransform paso = CrearRect("Regla_" + (i + 1), superior.transform, 24, 52, 0, 58);
                paso.anchorMin = new Vector2(i / 5f, 1);
                paso.anchorMax = new Vector2((i + 1) / 5f, 1);
                paso.sizeDelta = new Vector2(-48, 58);
                checklist[i] = CrearTexto("Estado", paso, "[--] " + etiquetas[i], 0, 0, 0, 28, 22,
                    EstiloHud.Secundario, TextAnchor.MiddleCenter);
                EstirarHorizontal(checklist[i].rectTransform, 0, 28);
                if (i == 2)
                {
                    fases = CrearTexto("Fases", paso, "L1 --  /  L2 --  /  L3 --", 0, 30, 0, 24, 20,
                        EstiloHud.Secundario, TextAnchor.MiddleCenter);
                    EstirarHorizontal(fases.rectTransform, 30, 24);
                }
            }

            // Brújula compacta de Objetivo Actual centrada debajo de la barra superior.
            Image panelObjetivo = CrearImagen("Franja_Objetivo", pantalla, 0, 0, 1220, 44, EstiloHud.Panel);
            panelObjetivo.raycastTarget = false;
            panelObjetivo.rectTransform.anchorMin = panelObjetivo.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            panelObjetivo.rectTransform.pivot = new Vector2(0.5f, 1f);
            panelObjetivo.rectTransform.anchoredPosition = new Vector2(0, -122);
            Image bordeObjetivo = CrearImagen("Borde_Objetivo", panelObjetivo.transform, 0, 0, 6, 44, EstiloHud.Acento);
            bordeObjetivo.raycastTarget = false;
            Text textoObjetivo = CrearTexto("Texto_Objetivo", panelObjetivo.transform, string.Empty, 0, 0, 0, 44, 21,
                EstiloHud.Texto, TextAnchor.MiddleCenter);
            textoObjetivo.fontStyle = FontStyle.Bold;
            EstirarRect(textoObjetivo.rectTransform, 20, 4, 16, 4);

            // Display Digital de Instrumento (Detector de Tensión).
            Image panelDisplay = CrearImagen("Display_Detector", pantalla, 0, 0, 470, 92, new Color(0.04f, 0.14f, 0.09f, 0.96f));
            panelDisplay.raycastTarget = false;
            panelDisplay.rectTransform.anchorMin = panelDisplay.rectTransform.anchorMax = Vector2.one;
            panelDisplay.rectTransform.pivot = Vector2.one;
            panelDisplay.rectTransform.anchoredPosition = new Vector2(-24, -176);
            Image bordeDisplay = CrearImagen("Borde_Display", panelDisplay.transform, 0, 0, 6, 92, EstiloHud.Exito);
            bordeDisplay.raycastTarget = false;
            Text tituloDisplay = CrearTexto("Titulo_Display", panelDisplay.transform, "DETECTOR · FASE L1 (MARRÓN)", 20, 12, 434, 28, 19, EstiloHud.Texto);
            tituloDisplay.fontStyle = FontStyle.Bold;
            Text lecturaDisplay = CrearTexto("Lectura_Display", panelDisplay.transform, "→ 0 V · AUSENCIA CONFIRMADA", 20, 46, 434, 34, 21, EstiloHud.Exito);
            lecturaDisplay.fontStyle = FontStyle.Bold;
            panelDisplay.gameObject.SetActive(false);

            Image inferior = CrearImagen("Franja_Inferior", pantalla, 0, 0, 0, 124, EstiloHud.Panel);
            inferior.rectTransform.anchorMin = Vector2.zero;
            inferior.rectTransform.anchorMax = Vector2.right;
            inferior.rectTransform.pivot = Vector2.zero;
            Image borde = CrearImagen("Borde_Feedback", inferior.transform, 24, 10, 4, 42, EstiloHud.Acento);
            Text feedback = CrearTexto("Feedback", inferior.transform, string.Empty, 0, 0, 0, 48, 22, EstiloHud.Acento,
                TextAnchor.MiddleLeft);
            EstirarHorizontal(feedback.rectTransform, 6, 48, 42, 28);
            RectTransform acciones = CrearRect("Acciones", inferior.transform, 0, 0, 1060, 48);
            acciones.anchorMin = acciones.anchorMax = new Vector2(0.5f, 0);
            acciones.pivot = new Vector2(0.5f, 0);
            acciones.anchoredPosition = new Vector2(0, 14);
            Button ayuda = CrearBoton("PedirAyuda", acciones, "Pedir Ayuda [H]", 0, 0, 260, 48, EstiloHud.Control);
            Button reportar = CrearBoton("Reportar", acciones, "Reportar Condición Insegura", 280, 0, 500, 48, EstiloHud.Control);
            Button reiniciar = CrearBoton("Reiniciar", acciones, "Reiniciar [R]", 800, 0, 260, 48, EstiloHud.Control);
            ayuda.GetComponentInChildren<Text>(true).fontSize = 22;
            reportar.GetComponentInChildren<Text>(true).fontSize = 22;
            reiniciar.GetComponentInChildren<Text>(true).fontSize = 22;

            Image tarjeta = CrearImagen("Tarjeta_Ayuda", pantalla, 20, 176, 340, 430, EstiloHud.Panel);
            Text tituloAyuda = CrearTexto("Titulo", tarjeta.transform, string.Empty, 18, 16, 304, 72, 22, EstiloHud.Acento);
            tituloAyuda.fontStyle = FontStyle.Bold;
            Text instruccion = CrearTexto("Instruccion", tarjeta.transform, string.Empty, 18, 98, 304, 152, 20);
            Text fundamento = CrearTexto("Fundamento", tarjeta.transform, string.Empty, 18, 260, 304, 154, 19, EstiloHud.Secundario);
            tarjeta.gameObject.SetActive(false);

            // Tooltip Dinámico en Hover (siempre por encima de los demás paneles y sin raycastTarget).
            Image panelTooltip = CrearImagen("Tooltip_Interactuable", pantalla, 0, 0, 440, 102, EstiloHud.Panel);
            panelTooltip.raycastTarget = false;
            panelTooltip.rectTransform.anchorMin = panelTooltip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panelTooltip.rectTransform.pivot = new Vector2(0f, 1f);
            Image bordeTooltip = CrearImagen("Borde_Tooltip", panelTooltip.transform, 0, 0, 6, 102, EstiloHud.Acento);
            bordeTooltip.raycastTarget = false;
            Text nombreTooltip = CrearTexto("Nombre_Tooltip", panelTooltip.transform, string.Empty, 18, 12, 408, 30, 22, EstiloHud.Texto);
            nombreTooltip.fontStyle = FontStyle.Bold;
            Text accionTooltip = CrearTexto("Accion_Tooltip", panelTooltip.transform, string.Empty, 18, 46, 408, 48, 19, EstiloHud.Secundario);
            panelTooltip.gameObject.SetActive(false);

            pantalla.gameObject.SetActive(false);

            hud.FindProperty("_pantallaEnVivo").objectReferenceValue = pantalla.gameObject;
            hud.FindProperty("_contexto").objectReferenceValue = contexto;
            hud.FindProperty("_puntaje").objectReferenceValue = puntaje;
            hud.FindProperty("_cronometro").objectReferenceValue = cronometro;
            AsignarArrayReferencias(hud, "_checklist", checklist);
            hud.FindProperty("_fases").objectReferenceValue = fases;
            hud.FindProperty("_feedback").objectReferenceValue = feedback;
            hud.FindProperty("_bordeFeedback").objectReferenceValue = borde;
            hud.FindProperty("_tarjetaAyuda").objectReferenceValue = tarjeta.gameObject;
            hud.FindProperty("_tituloAyuda").objectReferenceValue = tituloAyuda;
            hud.FindProperty("_instruccionAyuda").objectReferenceValue = instruccion;
            hud.FindProperty("_fundamentoAyuda").objectReferenceValue = fundamento;
            hud.FindProperty("_ayuda").objectReferenceValue = ayuda;
            hud.FindProperty("_reportar").objectReferenceValue = reportar;
            hud.FindProperty("_reiniciar").objectReferenceValue = reiniciar;
            hud.FindProperty("_textoReportar").objectReferenceValue = reportar.GetComponentInChildren<Text>(true);
            hud.FindProperty("_botonAudio").objectReferenceValue = botonAudio;
            hud.FindProperty("_textoAudio").objectReferenceValue = textoAudio;
            hud.FindProperty("_panelObjetivo").objectReferenceValue = panelObjetivo.gameObject;
            hud.FindProperty("_fondoObjetivo").objectReferenceValue = panelObjetivo;
            hud.FindProperty("_bordeObjetivo").objectReferenceValue = bordeObjetivo;
            hud.FindProperty("_textoObjetivo").objectReferenceValue = textoObjetivo;
            hud.FindProperty("_panelDisplayDetector").objectReferenceValue = panelDisplay.gameObject;
            hud.FindProperty("_fondoDisplayDetector").objectReferenceValue = panelDisplay;
            hud.FindProperty("_bordeDisplayDetector").objectReferenceValue = bordeDisplay;
            hud.FindProperty("_tituloDisplayDetector").objectReferenceValue = tituloDisplay;
            hud.FindProperty("_lecturaDisplayDetector").objectReferenceValue = lecturaDisplay;

            tooltip.FindProperty("_panelTooltip").objectReferenceValue = panelTooltip.rectTransform;
            tooltip.FindProperty("_fondoTooltip").objectReferenceValue = panelTooltip;
            tooltip.FindProperty("_bordeAcento").objectReferenceValue = bordeTooltip;
            tooltip.FindProperty("_textoNombre").objectReferenceValue = nombreTooltip;
            tooltip.FindProperty("_textoAccion").objectReferenceValue = accionTooltip;
        }

        private static void ConstruirPantallaCierre(Transform canvas, SerializedObject hud)
        {
            Image pantalla = CrearImagen("Pantalla_Cierre", canvas, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(pantalla.rectTransform);
            Image tarjeta = CrearImagen("Debriefing", pantalla.transform, 0, 0, 1360, 920, EstiloHud.Panel);
            CentrarRect(tarjeta.rectTransform);
            Transform padre = tarjeta.transform;
            Image banner = CrearImagen("Banner_Veredicto", padre, 40, 32, 1280, 128, EstiloHud.Control);
            Text veredicto = CrearTexto("Veredicto", banner.transform, "RESULTADO DE LA SESIÓN", 24, 14, 1232, 100, 40,
                EstiloHud.Texto, TextAnchor.MiddleCenter);
            veredicto.fontStyle = FontStyle.Bold;
            Text resumen = CrearTexto("ResumenFinal", padre, string.Empty, 40, 180, 1280, 46, 26,
                EstiloHud.Texto, TextAnchor.MiddleCenter);
            Text[] dimensiones = new Text[4];
            for (int i = 0; i < dimensiones.Length; i++)
            {
                Image metrica = CrearImagen("Metrica_" + (i + 1), padre, 40 + i * 324, 250, 308, 102, EstiloHud.Control);
                dimensiones[i] = CrearTexto("Valor", metrica.transform, string.Empty, 12, 12, 284, 78, 22,
                    EstiloHud.Texto, TextAnchor.MiddleCenter);
            }
            CrearTexto("TituloInfracciones", padre, "BALANCE DE SEGURIDAD / INFRACCIONES", 40, 380, 1280, 34, 24, EstiloHud.Secundario);
            Image fondoScroll = CrearImagen("Scroll_Infracciones", padre, 40, 426, 1280, 214, EstiloHud.Fondo);
            ScrollRect scroll = fondoScroll.gameObject.AddComponent<ScrollRect>();
            Image viewport = CrearImagen("Viewport", fondoScroll.transform, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(viewport.rectTransform, 16, 12, 16, 12);
            viewport.gameObject.AddComponent<RectMask2D>();
            Text infracciones = CrearTexto("Infracciones", viewport.transform, string.Empty, 0, 0, 0, 190, 24);
            // El HUD cambia sizeDelta.y según preferredHeight; no estirar verticalmente el contenido.
            EstirarHorizontal(infracciones.rectTransform, 0, 190);
            scroll.viewport = viewport.rectTransform;
            scroll.content = infracciones.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28;
            Text ruta = CrearTexto("RutaTelemetria", padre, string.Empty, 40, 666, 1280, 126, 22, EstiloHud.Exito);
            Button abrir = CrearBoton("AbrirCarpeta", padre, "Abrir Carpeta Telemetría", 40, 818, 624, 62, EstiloHud.Control);
            Button nueva = CrearBoton("NuevaSesion", padre, "Nueva Sesión", 696, 818, 624, 62, EstiloHud.Acento);
            nueva.GetComponentInChildren<Text>(true).color = EstiloHud.Fondo;
            pantalla.gameObject.SetActive(false);

            hud.FindProperty("_pantallaCierre").objectReferenceValue = pantalla.gameObject;
            hud.FindProperty("_bannerVeredicto").objectReferenceValue = banner;
            hud.FindProperty("_veredicto").objectReferenceValue = veredicto;
            hud.FindProperty("_resumenFinal").objectReferenceValue = resumen;
            AsignarArrayReferencias(hud, "_dimensiones", dimensiones);
            hud.FindProperty("_infracciones").objectReferenceValue = infracciones;
            hud.FindProperty("_rutaTelemetria").objectReferenceValue = ruta;
            hud.FindProperty("_abrirCarpeta").objectReferenceValue = abrir;
            hud.FindProperty("_nuevaSesion").objectReferenceValue = nueva;
        }

        private static RectTransform CrearRect(string nombre, Transform padre, float x, float y, float ancho, float alto)
        {
            GameObject objeto = new GameObject(nombre, typeof(RectTransform));
            objeto.layer = LayerMask.NameToLayer("UI");
            RectTransform rect = (RectTransform)objeto.transform;
            rect.SetParent(padre, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(ancho, alto);
            return rect;
        }

        private static void EstirarRect(RectTransform rect, float izquierda = 0, float arriba = 0, float derecha = 0, float abajo = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(izquierda, abajo);
            rect.offsetMax = new Vector2(-derecha, -arriba);
        }

        private static void EstirarHorizontal(RectTransform rect, float arriba, float alto, float izquierda = 0, float derecha = 0)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(izquierda, -arriba);
            rect.sizeDelta = new Vector2(-izquierda - derecha, alto);
        }

        private static void CentrarRect(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        private static Image CrearImagen(string nombre, Transform padre, float x, float y, float ancho, float alto, Color color)
        {
            Image imagen = CrearRect(nombre, padre, x, y, ancho, alto).gameObject.AddComponent<Image>();
            imagen.color = color;
            imagen.raycastTarget = true;
            return imagen;
        }

        private static Text CrearTexto(string nombre, Transform padre, string contenido, float x, float y, float ancho, float alto,
            int tamano = 24, Color? color = null, TextAnchor alineacion = TextAnchor.UpperLeft)
        {
            Text texto = CrearRect(nombre, padre, x, y, ancho, alto).gameObject.AddComponent<Text>();
            texto.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            texto.fontSize = tamano;
            texto.color = color ?? EstiloHud.Texto;
            texto.alignment = alineacion;
            texto.horizontalOverflow = HorizontalWrapMode.Wrap;
            texto.verticalOverflow = VerticalWrapMode.Truncate;
            texto.resizeTextForBestFit = false;
            texto.supportRichText = false;
            texto.raycastTarget = false;
            texto.text = contenido;
            return texto;
        }

        private static void ConfigurarSeleccionable(Selectable control, Image imagen)
        {
            control.targetGraphic = imagen;
            control.transition = Selectable.Transition.ColorTint;
            // Multiplicadores blancos: preservar los tintes que aplica el HUD a reportar.image.
            ColorBlock colores = ColorBlock.defaultColorBlock;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1);
            colores.selectedColor = new Color(1.4f, 1.4f, 1.4f, 1);
            colores.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1);
            control.colors = colores;
            control.navigation = new Navigation { mode = Navigation.Mode.Automatic };
        }

        private static Button CrearBoton(string nombre, Transform padre, string etiqueta, float x, float y, float ancho, float alto, Color color)
        {
            Image imagen = CrearImagen(nombre, padre, x, y, ancho, alto, color);
            Button boton = imagen.gameObject.AddComponent<Button>();
            ConfigurarSeleccionable(boton, imagen);
            Text texto = CrearTexto("Etiqueta", imagen.transform, etiqueta, 0, 0, 0, 0, 24, EstiloHud.Texto, TextAnchor.MiddleCenter);
            EstirarRect(texto.rectTransform, 12, 6, 12, 6);
            return boton;
        }

        private static InputField CrearEntrada(string nombre, Transform padre, string etiqueta, string valor, float x, float y, float ancho)
        {
            CrearTexto(nombre + "_Etiqueta", padre, etiqueta, x, y, ancho, 30, 22, EstiloHud.Secundario);
            Image imagen = CrearImagen(nombre, padre, x, y + 36, ancho, 56, EstiloHud.Control);
            InputField entrada = imagen.gameObject.AddComponent<InputField>();
            ConfigurarSeleccionable(entrada, imagen);
            Text texto = CrearTexto("Texto", imagen.transform, string.Empty, 0, 0, 0, 0, 24, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(texto.rectTransform, 14, 8, 14, 8);
            entrada.textComponent = texto;
            entrada.contentType = InputField.ContentType.Standard;
            entrada.lineType = InputField.LineType.SingleLine;
            entrada.characterLimit = 120;
            entrada.customCaretColor = true;
            entrada.caretColor = EstiloHud.Texto;
            entrada.selectionColor = new Color(EstiloHud.Acento.r, EstiloHud.Acento.g, EstiloHud.Acento.b, 0.35f);
            entrada.text = valor;
            return entrada;
        }

        private static Dropdown CrearSelector(string nombre, Transform padre, string etiqueta, float x, float y, float ancho, params string[] opciones)
        {
            CrearTexto(nombre + "_Etiqueta", padre, etiqueta, x, y, ancho, 30, 22, EstiloHud.Secundario);
            Image imagen = CrearImagen(nombre, padre, x, y + 36, ancho, 56, EstiloHud.Control);
            Dropdown selector = imagen.gameObject.AddComponent<Dropdown>();
            ConfigurarSeleccionable(selector, imagen);
            Text seleccion = CrearTexto("Seleccion", imagen.transform, string.Empty, 0, 0, 0, 0, 24, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(seleccion.rectTransform, 14, 8, 48, 8);
            Text flecha = CrearTexto("Flecha", imagen.transform, "v", ancho - 38, 10, 28, 36, 24, EstiloHud.Acento, TextAnchor.MiddleCenter);
            flecha.raycastTarget = false;

            // Template uGUI completo: el Dropdown clona y enlaza un Toggle por opción al abrirse.
            Image template = CrearImagen("Template", imagen.transform, 0, 0, ancho, 124, EstiloHud.Panel);
            RectTransform templateRect = template.rectTransform;
            templateRect.anchorMin = Vector2.zero;
            templateRect.anchorMax = Vector2.right;
            templateRect.pivot = new Vector2(0, 1);
            templateRect.anchoredPosition = new Vector2(0, -4);
            templateRect.sizeDelta = new Vector2(0, 124);
            ScrollRect scroll = template.gameObject.AddComponent<ScrollRect>();
            Image viewport = CrearImagen("Viewport", template.transform, 0, 0, 0, 0, EstiloHud.Panel);
            // Dropdown ajusta el alto de la lista al contenido: sin márgenes verticales que corten el último Item.
            EstirarRect(viewport.rectTransform);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = CrearRect("Content", viewport.transform, 0, 0, 0, 56);
            EstirarHorizontal(content, 0, 56);
            Image item = CrearImagen("Item", content, 0, 0, 0, 56, EstiloHud.Control);
            EstirarHorizontal(item.rectTransform, 0, 56);
            Toggle toggle = item.gameObject.AddComponent<Toggle>();
            ConfigurarSeleccionable(toggle, item);
            Image marca = CrearImagen("Marca", item.transform, 12, 20, 16, 16, EstiloHud.Acento);
            marca.raycastTarget = false;
            toggle.graphic = marca;
            toggle.isOn = true;
            Text itemText = CrearTexto("ItemText", item.transform, string.Empty, 0, 0, 0, 0, 24, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(itemText.rectTransform, 42, 8, 12, 8);
            scroll.viewport = viewport.rectTransform;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 28;
            selector.template = templateRect;
            selector.captionText = seleccion;
            selector.itemText = itemText;
            selector.ClearOptions();
            foreach (string opcion in opciones) selector.options.Add(new Dropdown.OptionData(opcion));
            selector.value = 0;
            selector.RefreshShownValue();
            template.gameObject.SetActive(false);
            return selector;
        }

        private static void AsignarArrayReferencias(SerializedObject serialized, string propiedad, UnityEngine.Object[] referencias)
        {
            SerializedProperty array = serialized.FindProperty(propiedad);
            array.arraySize = referencias.Length;
            for (int i = 0; i < referencias.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = referencias[i];
        }

        private static void ConstruirSalaElectrica(Transform padre, AssetsIndustrialesGenerados assets)
        {
            GameObject sala = new GameObject("Sala_Electrica");
            sala.transform.SetParent(padre, false);

            // Piso hormigón industrial con collider para raycast/partículas
            CrearPrimitivaVisual("Piso_Hormigon", PrimitiveType.Plane, sala.transform, new Vector3(0f, 0f, -1.0f), new Vector3(1.8f, 1f, 1.8f), assets.PisoHormigon, true);
            // Alfombra dieléctrica CC0 con borde perimetral de seguridad amarillo
            CrearPrimitivaVisual("Alfombra_Dielectrica", PrimitiveType.Cube, sala.transform, new Vector3(0f, 0.008f, -0.78f), new Vector3(1.96f, 0.016f, 1.10f), assets.AlfombraDielectrica, false);
            CrearPrimitivaVisual("Borde_Alfombra_Frente", PrimitiveType.Cube, sala.transform, new Vector3(0f, 0.012f, -1.32f), new Vector3(1.98f, 0.012f, 0.045f), assets.EscudoAmarillo, false);
            CrearPrimitivaVisual("Borde_Alfombra_Fondo", PrimitiveType.Cube, sala.transform, new Vector3(0f, 0.012f, -0.24f), new Vector3(1.98f, 0.012f, 0.045f), assets.EscudoAmarillo, false);
            CrearPrimitivaVisual("Borde_Alfombra_Izq", PrimitiveType.Cube, sala.transform, new Vector3(-0.97f, 0.012f, -0.78f), new Vector3(0.045f, 0.012f, 1.12f), assets.EscudoAmarillo, false);
            CrearPrimitivaVisual("Borde_Alfombra_Der", PrimitiveType.Cube, sala.transform, new Vector3(0.97f, 0.012f, -0.78f), new Vector3(0.045f, 0.012f, 1.12f), assets.EscudoAmarillo, false);

            // Pared trasera, zócalo de cinta de peligro, columnas laterales y techo
            CrearPrimitivaVisual("Pared_Trasera", PrimitiveType.Cube, sala.transform, new Vector3(0f, 1.75f, 0.44f), new Vector3(8.4f, 3.6f, 0.12f), assets.ParedSala, false);
            CrearPrimitivaVisual("Zocalo_Seguridad", PrimitiveType.Cube, sala.transform, new Vector3(0f, 0.09f, 0.37f), new Vector3(8.4f, 0.18f, 0.02f), assets.CintaPeligro, false);
            CrearPrimitivaVisual("Columna_Izquierda", PrimitiveType.Cube, sala.transform, new Vector3(-3.45f, 1.75f, 0.34f), new Vector3(0.32f, 3.6f, 0.32f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Columna_Derecha", PrimitiveType.Cube, sala.transform, new Vector3(3.45f, 1.75f, 0.34f), new Vector3(0.32f, 3.6f, 0.32f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Techo_Sala", PrimitiveType.Cube, sala.transform, new Vector3(0f, 3.45f, -1.2f), new Vector3(8.6f, 0.12f, 5.8f), assets.ParedSala, false);

            // Bandeja portacables superior y cañerías galvanizadas ingresando al gabinete
            CrearPrimitivaVisual("Bandeja_Portacables", PrimitiveType.Cube, sala.transform, new Vector3(0f, 2.90f, 0.22f), new Vector3(3.6f, 0.06f, 0.28f), assets.MetalGalvanizado, false);
            float[] xsCaños = { -0.42f, 0.0f, 0.42f };
            for (int i = 0; i < xsCaños.Length; i++)
            {
                CrearPrimitivaVisual("Caño_Galvanizado_" + (i + 1), PrimitiveType.Cylinder, sala.transform, new Vector3(xsCaños[i], 2.62f, 0.14f), new Vector3(0.055f, 0.34f, 0.055f), assets.MetalGalvanizado, false);
                CrearPrimitivaVisual("PrensaEstopa_" + (i + 1), PrimitiveType.Cylinder, sala.transform, new Vector3(xsCaños[i], 2.33f, 0.14f), new Vector3(0.08f, 0.03f, 0.08f), assets.AceroMarco, false);
            }

            // Cartel mural técnico de la sala eléctrica (Normativa Argentina)
            GameObject mural = new GameObject("Cartel_Mural_Normativa");
            mural.transform.SetParent(sala.transform, false);
            mural.transform.localPosition = new Vector3(1.68f, 1.56f, 0.365f);
            CrearPrimitivaVisual("Marco_Mural", PrimitiveType.Cube, mural.transform, Vector3.zero, new Vector3(1.16f, 0.88f, 0.025f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Fondo_Mural", PrimitiveType.Cube, mural.transform, new Vector3(0f, 0f, -0.01f), new Vector3(1.08f, 0.80f, 0.012f), assets.EscudoAmarillo, false);
            CrearPlacaTextoWorldSpace(
                "Texto_Mural",
                mural.transform,
                new Vector3(0f, 0f, -0.018f),
                Vector3.zero,
                1.04f,
                0.76f,
                "5 REGLAS DE ORO\n" + PerfilNormativoArgentina.TensionNominal + "\n\n" +
                "1. Cortar todas las fuentes de tensión\n" +
                "2. Bloquear y señalizar (LOTO)\n" +
                "3. Verificar ausencia de tensión (L1-L2-L3)\n" +
                "4. Puesta a tierra y en cortocircuito\n" +
                "5. Delimitar y señalizar zona segura\n\n" +
                PerfilNormativoArgentina.PieMural,
                34,
                new Color(0.08f, 0.09f, 0.11f, 1f),
                TextAnchor.MiddleCenter);

            // Luminaria industrial LED colgada arriba del tablero proyectando iluminación real
            GameObject luminaria = new GameObject("Luminaria_LED_Industrial");
            luminaria.transform.SetParent(sala.transform, false);
            luminaria.transform.localPosition = new Vector3(0f, 2.98f, -0.58f);
            CrearPrimitivaVisual("Carcasa_Luminaria", PrimitiveType.Cube, luminaria.transform, new Vector3(0f, 0.04f, 0f), new Vector3(1.45f, 0.06f, 0.20f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Tubo_LED", PrimitiveType.Cube, luminaria.transform, new Vector3(0f, -0.005f, 0f), new Vector3(1.36f, 0.03f, 0.12f), assets.TuboLedEmisivo, false);
            CrearPrimitivaVisual("Tensor_Izq", PrimitiveType.Cylinder, luminaria.transform, new Vector3(-0.55f, 0.26f, 0f), new Vector3(0.012f, 0.22f, 0.012f), assets.MetalGalvanizado, false);
            CrearPrimitivaVisual("Tensor_Der", PrimitiveType.Cylinder, luminaria.transform, new Vector3(0.55f, 0.26f, 0f), new Vector3(0.012f, 0.22f, 0.012f), assets.MetalGalvanizado, false);

            GameObject luzSpotObj = new GameObject("Luz_Luminaria_Spot");
            luzSpotObj.transform.SetParent(luminaria.transform, false);
            luzSpotObj.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            luzSpotObj.transform.LookAt(new Vector3(0f, 1.35f, 0.14f));
            Light spot = luzSpotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(0.96f, 0.98f, 1f, 1f);
            spot.intensity = 5.2f;
            spot.range = 9.5f;
            spot.spotAngle = 102f;
            spot.innerSpotAngle = 60f;
            spot.shadows = LightShadows.Soft;

            // Luz de relleno interior sin sombras ni hotspot especular sobre barras/acrílico.
            GameObject luzRellenoObj = new GameObject("Luz_Interior_Gabinete");
            luzRellenoObj.transform.SetParent(sala.transform, false);
            luzRellenoObj.transform.localPosition = new Vector3(0f, 1.96f, -0.85f);
            Light luzRelleno = luzRellenoObj.AddComponent<Light>();
            luzRelleno.type = LightType.Point;
            luzRelleno.color = new Color(0.95f, 0.97f, 1f, 1f);
            luzRelleno.intensity = 0.72f;
            luzRelleno.range = 4.2f;
            luzRelleno.shadows = LightShadows.None;

            // Luz suave general para puerta abierta (IRAM 10005) y cartel mural derecho.
            GameObject luzSalaObj = new GameObject("Luz_Puerta_Y_Mural");
            luzSalaObj.transform.SetParent(sala.transform, false);
            luzSalaObj.transform.localPosition = new Vector3(-0.4f, 1.85f, -1.65f);
            Light luzSala = luzSalaObj.AddComponent<Light>();
            luzSala.type = LightType.Point;
            luzSala.color = new Color(0.96f, 0.98f, 1f, 1f);
            luzSala.intensity = 0.95f;
            luzSala.range = 6.5f;
            luzSala.shadows = LightShadows.None;
        }

        private static Renderer[] ConstruirGabineteIndustrial(Transform padre, AssetsIndustrialesGenerados assets)
        {
            GameObject gabinete = new GameObject("Gabinete_Electrico");
            gabinete.transform.SetParent(padre, false);

            GameObject visualGabinete = CrearVisualRoot(gabinete.transform);
            visualGabinete.transform.position = new Vector3(0f, 1.15f, 0.05f);
            if (!IntentarInstanciarModeloCustom("Gabinete", visualGabinete.transform, new Vector3(1.64f, 2.28f, 0.52f)))
            {
                // Pedestal grafito, chasis RAL 7035 y marco biselado
                CrearPrimitivaVisual("Pedestal_Zocalo", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0f, 0.18f - 1.15f, 0.06f - 0.05f), new Vector3(1.56f, 0.36f, 0.44f), assets.AceroMarco, true);
                CrearPrimitivaVisual("Fondo_Gabinete", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0f, 1.32f - 1.15f, 0.26f - 0.05f), new Vector3(1.62f, 1.94f, 0.08f), assets.AceroGabinete, true);
                CrearPrimitivaVisual("Lateral_Izquierdo", PrimitiveType.Cube, visualGabinete.transform, new Vector3(-0.79f, 1.32f - 1.15f, 0.04f - 0.05f), new Vector3(0.06f, 1.94f, 0.48f), assets.AceroGabinete, true);
                CrearPrimitivaVisual("Lateral_Derecho", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0.79f, 1.32f - 1.15f, 0.04f - 0.05f), new Vector3(0.06f, 1.94f, 0.48f), assets.AceroGabinete, true);
                CrearPrimitivaVisual("Techo_Gabinete", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0f, 2.28f - 1.15f, 0.04f - 0.05f), new Vector3(1.64f, 0.06f, 0.48f), assets.AceroGabinete, true);
                CrearPrimitivaVisual("Base_Compartimiento", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0f, 0.37f - 1.15f, 0.04f - 0.05f), new Vector3(1.64f, 0.06f, 0.48f), assets.AceroGabinete, true);

                // Marco frontal grafito
                CrearPrimitivaVisual("Marco_Sup", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0f, 2.24f - 1.15f, -0.19f - 0.05f), new Vector3(1.64f, 0.04f, 0.03f), assets.AceroMarco, false);
                CrearPrimitivaVisual("Marco_Inf", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0f, 0.40f - 1.15f, -0.19f - 0.05f), new Vector3(1.64f, 0.04f, 0.03f), assets.AceroMarco, false);
                CrearPrimitivaVisual("Marco_Izq", PrimitiveType.Cube, visualGabinete.transform, new Vector3(-0.78f, 1.32f - 1.15f, -0.19f - 0.05f), new Vector3(0.04f, 1.88f, 0.03f), assets.AceroMarco, false);
                CrearPrimitivaVisual("Marco_Der", PrimitiveType.Cube, visualGabinete.transform, new Vector3(0.78f, 1.32f - 1.15f, -0.19f - 0.05f), new Vector3(0.04f, 1.88f, 0.03f), assets.AceroMarco, false);
            }

            // Placa de montaje naranja, rieles DIN, cablecanales ranurados y cableado trifásico IRAM 2183
            CrearPrimitivaVisual("Placa_Montaje_Interior", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 1.32f, 0.21f), new Vector3(1.44f, 1.76f, 0.025f), assets.PlacaMontaje, false);
            CrearPrimitivaVisual("Riel_DIN_Superior", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 1.84f, 0.19f), new Vector3(1.36f, 0.045f, 0.02f), assets.MetalGalvanizado, false);
            CrearPrimitivaVisual("Riel_DIN_Inferior", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 0.72f, 0.19f), new Vector3(1.36f, 0.045f, 0.02f), assets.MetalGalvanizado, false);

            CrearPrimitivaVisual("Cablecanal_Izq", PrimitiveType.Cube, gabinete.transform, new Vector3(-0.63f, 1.32f, 0.195f), new Vector3(0.055f, 1.50f, 0.032f), assets.CableCanalGris, false);
            CrearPrimitivaVisual("Cablecanal_Der", PrimitiveType.Cube, gabinete.transform, new Vector3(0.63f, 1.32f, 0.195f), new Vector3(0.055f, 1.50f, 0.032f), assets.CableCanalGris, false);
            CrearPrimitivaVisual("Cablecanal_Sup", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 2.04f, 0.200f), new Vector3(1.32f, 0.048f, 0.024f), assets.CableCanalGris, false);
            CrearPrimitivaVisual("Cablecanal_Inf", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 0.54f, 0.195f), new Vector3(1.32f, 0.048f, 0.032f), assets.CableCanalGris, false);

            Material[] matsCables = { assets.FaseL1Marron, assets.FaseL2Negro, assets.FaseL3Rojo };
            float[] xsTerminales = { -0.04f, 0.22f, 0.48f };
            float[] ysHoriz = { 2.04f, 2.005f, 1.97f };
            for (int i = 0; i < 3; i++)
            {
                float xPolos = -0.52f + i * 0.06f;
                float xFin = xsTerminales[i];
                float yHoriz = ysHoriz[i];
                CrearPrimitivaVisual("Cable_Entrada_L" + (i + 1), PrimitiveType.Cylinder, gabinete.transform, new Vector3(xPolos, 2.11f, 0.165f), new Vector3(0.018f, 0.12f, 0.018f), matsCables[i], false);
                CrearPrimitivaVisual("Cable_Puente_L" + (i + 1), PrimitiveType.Cube, gabinete.transform, new Vector3((xPolos + xFin) * 0.5f, yHoriz, 0.175f), new Vector3(Mathf.Abs(xFin - xPolos), 0.016f, 0.016f), matsCables[i], false);
                float alturaBajada = yHoriz - 1.90f;
                CrearPrimitivaVisual("Cable_BajadaBorne_L" + (i + 1), PrimitiveType.Cube, gabinete.transform, new Vector3(xFin, 1.90f + alturaBajada * 0.5f, 0.175f), new Vector3(0.016f, alturaBajada, 0.016f), matsCables[i], false);
                CrearPrimitivaVisual("Cable_BajadaBarra_L" + (i + 1), PrimitiveType.Cylinder, gabinete.transform, new Vector3(xFin, 1.69f, 0.165f), new Vector3(0.019f, 0.085f, 0.019f), matsCables[i], false);
            }

            // Cenefa superior de cabecera + 3 pilotos luminosos L1 / L2 / L3 (IRAM 2183)
            CrearPrimitivaVisual("Cenefa_Cabecera", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 2.13f, -0.16f), new Vector3(1.50f, 0.18f, 0.04f), assets.AceroMarco, false);
            CrearPlacaTextoWorldSpace(
                "Titulo_Gabinete_380V",
                gabinete.transform,
                new Vector3(-0.22f, 2.13f, -0.184f),
                Vector3.zero,
                0.96f,
                0.14f,
                "TABLERO SECCIONAL TRIFÁSICO · " + PerfilNormativoArgentina.TensionNominal,
                34,
                Color.white,
                TextAnchor.MiddleLeft);

            Renderer[] pilotos = new Renderer[3];
            Material[] arosFase = { assets.FaseL1Marron, assets.FaseL2Negro, assets.FaseL3Rojo };
            string[] etiquetasFase = { "L1", "L2", "L3" };
            for (int i = 0; i < 3; i++)
            {
                float px = 0.34f + i * 0.16f;
                CrearPrimitivaVisual("Aro_Piloto_" + etiquetasFase[i], PrimitiveType.Cylinder, gabinete.transform, new Vector3(px, 2.14f, -0.18f), new Vector3(0.068f, 0.015f, 0.068f), arosFase[i], false).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
                GameObject piloto = CrearPrimitivaVisual("Piloto_Cabecera_" + etiquetasFase[i], PrimitiveType.Sphere, gabinete.transform, new Vector3(px, 2.14f, -0.192f), new Vector3(0.048f, 0.048f, 0.032f), assets.PilotoTension, false);
                pilotos[i] = piloto.GetComponent<Renderer>();
                CrearPlacaTextoWorldSpace("Etiqueta_Piloto_" + etiquetasFase[i], gabinete.transform, new Vector3(px, 2.075f, -0.184f), Vector3.zero, 0.12f, 0.045f, etiquetasFase[i], 28, new Color(0.86f, 0.90f, 0.95f, 1f), TextAnchor.MiddleCenter);
            }

            // Puerta frontal abierta hacia el frente-izquierda (+168°) sin atravesar pared trasera
            GameObject bisagraPuerta = new GameObject("Puerta_Gabinete_Pivote");
            bisagraPuerta.transform.SetParent(gabinete.transform, false);
            bisagraPuerta.transform.localPosition = new Vector3(-0.80f, 1.32f, -0.20f);
            bisagraPuerta.transform.localEulerAngles = new Vector3(0f, 168f, 0f);

            CrearPrimitivaVisual("Hoja_Puerta", PrimitiveType.Cube, bisagraPuerta.transform, new Vector3(0.78f, 0f, -0.02f), new Vector3(1.56f, 1.86f, 0.035f), assets.AceroGabinete, false);
            // Burlete perimetral delgado para dejar visible la chapa RAL 7035 interior de la puerta
            CrearPrimitivaVisual("Burlete_Sup", PrimitiveType.Cube, bisagraPuerta.transform, new Vector3(0.78f, 0.89f, 0.002f), new Vector3(1.50f, 0.025f, 0.010f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Burlete_Inf", PrimitiveType.Cube, bisagraPuerta.transform, new Vector3(0.78f, -0.89f, 0.002f), new Vector3(1.50f, 0.025f, 0.010f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Burlete_Izq", PrimitiveType.Cube, bisagraPuerta.transform, new Vector3(0.04f, 0f, 0.002f), new Vector3(0.025f, 1.80f, 0.010f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Burlete_Der", PrimitiveType.Cube, bisagraPuerta.transform, new Vector3(1.52f, 0f, 0.002f), new Vector3(0.025f, 1.80f, 0.010f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Manija_Puerta", PrimitiveType.Cube, bisagraPuerta.transform, new Vector3(1.44f, 0f, -0.05f), new Vector3(0.04f, 0.18f, 0.035f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Bisagra_Sup", PrimitiveType.Cylinder, bisagraPuerta.transform, new Vector3(0f, 0.70f, -0.01f), new Vector3(0.028f, 0.06f, 0.028f), assets.MetalGalvanizado, false);
            CrearPrimitivaVisual("Bisagra_Inf", PrimitiveType.Cylinder, bisagraPuerta.transform, new Vector3(0f, -0.70f, -0.01f), new Vector3(0.028f, 0.06f, 0.028f), assets.MetalGalvanizado, false);

            // Cartel IRAM 10005 derecho (Quad con UVs rectas) en cara interior visible y cara exterior
            GameObject placaInt = CrearPrimitivaVisual("Placa_IRAM10005_Interior", PrimitiveType.Quad, bisagraPuerta.transform, new Vector3(0.78f, 0.24f, 0.014f), new Vector3(0.46f, 0.46f, 1f), assets.SenalIram10005, false);
            placaInt.transform.localEulerAngles = new Vector3(0f, 180f, 0f);
            CrearPlacaTextoWorldSpace(
                "Texto_IRAM10005_Interior",
                bisagraPuerta.transform,
                new Vector3(0.78f, 0.080f, 0.017f),
                new Vector3(0f, 180f, 0f),
                0.41f,
                0.105f,
                PerfilNormativoArgentina.TituloRiesgo + "\n" + PerfilNormativoArgentina.SubtituloRiesgo,
                20,
                Color.white,
                TextAnchor.MiddleCenter);

            CrearPrimitivaVisual("Placa_IRAM10005_Exterior", PrimitiveType.Quad, bisagraPuerta.transform, new Vector3(0.78f, 0.24f, -0.040f), new Vector3(0.46f, 0.46f, 1f), assets.SenalIram10005, false);
            CrearPlacaTextoWorldSpace(
                "Texto_IRAM10005_Exterior",
                bisagraPuerta.transform,
                new Vector3(0.78f, 0.080f, -0.043f),
                Vector3.zero,
                0.41f,
                0.105f,
                PerfilNormativoArgentina.TituloRiesgo + "\n" + PerfilNormativoArgentina.SubtituloRiesgo,
                20,
                Color.white,
                TextAnchor.MiddleCenter);

            return pilotos;
        }

        private static Transform ConstruirSeccionadorPrincipal(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            AssetsIndustrialesGenerados assets)
        {
            GameObject seccionador = new GameObject("Regla1_SeccionadorPrincipal");
            seccionador.transform.SetParent(padre, false);
            seccionador.transform.position = new Vector3(-0.46f, 1.82f, 0.16f);

            BoxCollider collider = seccionador.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.08f);
            collider.size = new Vector3(0.30f, 0.36f, 0.26f);

            GameObject visualRoot = CrearVisualRoot(seccionador.transform);

            GameObject pivote = new GameObject("Pivote_PalancaSeccionador");
            pivote.transform.SetParent(visualRoot.transform, false);
            pivote.transform.localPosition = new Vector3(0f, 0.02f, -0.05f);
            pivote.transform.localEulerAngles = new Vector3(-35f, 0f, 0f);

            Renderer? rendererObjetivo = null;
            if (!IntentarInstanciarModeloCustom("Seccionador", visualRoot.transform, new Vector3(0.26f, 0.34f, 0.20f)))
            {
                CrearPrimitivaVisual("Base_Seccionador", PrimitiveType.Cube, visualRoot.transform, Vector3.zero, new Vector3(0.24f, 0.30f, 0.07f), assets.AceroMarco, false);
                CrearPrimitivaVisual("Escudo_Amarillo", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.02f, -0.04f), new Vector3(0.18f, 0.18f, 0.015f), assets.EscudoAmarillo, false);

                // 3 cuchillas/contactos trifásicos visibles en cabecera del seccionador
                float[] xsPolos = { -0.06f, 0f, 0.06f };
                for (int i = 0; i < xsPolos.Length; i++)
                {
                    CrearPrimitivaVisual("Cuchilla_Polo_" + (i + 1), PrimitiveType.Cube, visualRoot.transform, new Vector3(xsPolos[i], 0.15f, -0.02f), new Vector3(0.022f, 0.06f, 0.03f), assets.CobreCepillado, false);
                }

                GameObject brazo = CrearPrimitivaVisual("Brazo_Palanca", PrimitiveType.Cube, pivote.transform, new Vector3(0f, 0f, -0.075f), new Vector3(0.045f, 0.045f, 0.15f), assets.PalancaRoja, false);
                CrearPrimitivaVisual("Empuñadura_Palanca", PrimitiveType.Cube, pivote.transform, new Vector3(0f, 0f, -0.15f), new Vector3(0.17f, 0.048f, 0.038f), assets.PalancaRoja, false);
                rendererObjetivo = brazo.GetComponent<Renderer>();
            }
            else
            {
                rendererObjetivo = visualRoot.GetComponentInChildren<Renderer>(true);
            }

            CrearPlacaTextoWorldSpace(
                "Etiqueta_Seccionador",
                visualRoot.transform,
                new Vector3(0f, -0.18f, -0.045f),
                Vector3.zero,
                0.30f,
                0.055f,
                "1 · SECCIONADOR PRINCIPAL",
                21,
                Color.white,
                TextAnchor.MiddleCenter);

            ConfigurarInteractuable(
                seccionador,
                visualRoot.transform,
                TipoElementoTablero.SeccionadorPrincipal,
                controlador,
                interactionManager,
                rendererObjetivo);

            return pivote.transform;
        }

        private static GameObject ConstruirBloqueoCandado(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            AssetsIndustrialesGenerados assets)
        {
            GameObject zonaBloqueo = new GameObject("Regla2_BloqueoCandado");
            zonaBloqueo.transform.SetParent(padre, false);
            zonaBloqueo.transform.position = new Vector3(-0.46f, 1.38f, 0.16f);

            BoxCollider collider = zonaBloqueo.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.05f);
            collider.size = new Vector3(0.26f, 0.26f, 0.20f);

            GameObject visualRoot = CrearVisualRoot(zonaBloqueo.transform);

            // Aldaba y portacandado siempre visibles para operar
            GameObject soporte = CrearPrimitivaVisual("Soporte_Portacandado", PrimitiveType.Cube, visualRoot.transform, Vector3.zero, new Vector3(0.18f, 0.11f, 0.05f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Aldaba_LOTO", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0f, -0.035f), new Vector3(0.06f, 0.07f, 0.025f), assets.MetalGalvanizado, false);

            CrearPlacaTextoWorldSpace(
                "Etiqueta_LOTO",
                visualRoot.transform,
                new Vector3(0f, -0.105f, -0.045f),
                Vector3.zero,
                0.28f,
                0.05f,
                "2 · BLOQUEO LOTO",
                21,
                Color.white,
                TextAnchor.MiddleCenter);

            // Visual activable al completar Regla 2 (candado rojo + tarjeta NO OPERAR o modelo GLB custom)
            GameObject visualCandado = new GameObject("Visual_CandadoYTarjeta");
            visualCandado.transform.SetParent(zonaBloqueo.transform, false);
            visualCandado.transform.localPosition = new Vector3(0f, -0.02f, -0.065f);

            if (!IntentarInstanciarModeloCustom("CandadoLOTO", visualCandado.transform, new Vector3(0.22f, 0.24f, 0.08f)))
            {
                CrearPrimitivaVisual("Arco_Candado", PrimitiveType.Cylinder, visualCandado.transform, new Vector3(0f, 0.048f, 0f), new Vector3(0.052f, 0.032f, 0.022f), assets.MetalGalvanizado, false);
                CrearPrimitivaVisual("Cuerpo_Candado", PrimitiveType.Cube, visualCandado.transform, new Vector3(0f, -0.01f, 0f), new Vector3(0.082f, 0.088f, 0.042f), assets.CandadoRojoLoto, false);
                CrearPrimitivaVisual("Tarjeta_PeligroNoOperar", PrimitiveType.Cube, visualCandado.transform, new Vector3(0.098f, -0.06f, 0f), new Vector3(0.105f, 0.165f, 0.01f), assets.TarjetaLoto, false);
                CrearPlacaTextoWorldSpace(
                    "Texto_TarjetaLOTO",
                    visualCandado.transform,
                    new Vector3(0.098f, -0.075f, -0.007f),
                    Vector3.zero,
                    0.098f,
                    0.10f,
                    PerfilNormativoArgentina.EtiquetaLotoTitulo + "\n" + PerfilNormativoArgentina.EtiquetaLotoSubtitulo,
                    16,
                    new Color(0.1f, 0.1f, 0.1f, 1f),
                    TextAnchor.MiddleCenter);
            }
            visualCandado.SetActive(false);

            ConfigurarInteractuable(
                zonaBloqueo,
                visualRoot.transform,
                TipoElementoTablero.BloqueoCandado,
                controlador,
                interactionManager,
                soporte.GetComponent<Renderer>());

            return visualCandado;
        }

        private static Renderer ConstruirPuntoMedicionFase(
            string nombre,
            string etiquetaFase,
            TipoElementoTablero tipoElemento,
            Vector3 posicion,
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matAisladorIrAm,
            Material matMetal,
            Material matIndicador,
            out Transform puntoContacto)
        {
            GameObject punto = new GameObject(nombre);
            punto.transform.SetParent(padre, false);
            punto.transform.position = posicion;

            BoxCollider collider = punto.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.05f);
            collider.size = new Vector3(0.18f, 0.22f, 0.18f);

            GameObject visualRoot = CrearVisualRoot(punto.transform);

            CrearPrimitivaVisual("Aislador_Fase_" + etiquetaFase, PrimitiveType.Cube, visualRoot.transform, Vector3.zero, new Vector3(0.135f, 0.155f, 0.06f), matAisladorIrAm, false);
            CrearPrimitivaVisual("Casquillo_Prueba_" + etiquetaFase, PrimitiveType.Cylinder, visualRoot.transform, new Vector3(0f, -0.025f, -0.04f), new Vector3(0.052f, 0.028f, 0.052f), matMetal, false).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject indicadorObj = CrearPrimitivaVisual("Indicador_LED", PrimitiveType.Sphere, visualRoot.transform, new Vector3(0f, 0.042f, -0.042f), new Vector3(0.062f, 0.062f, 0.045f), matIndicador, false);
            Renderer indicadorRenderer = indicadorObj.GetComponent<Renderer>();

            CrearPlacaTextoWorldSpace(
                "Etiqueta_" + etiquetaFase,
                visualRoot.transform,
                new Vector3(0f, -0.105f, -0.04f),
                Vector3.zero,
                0.15f,
                0.05f,
                etiquetaFase,
                28,
                Color.white,
                TextAnchor.MiddleCenter);

            GameObject contactoObj = new GameObject("Contacto_Sonda_" + etiquetaFase);
            contactoObj.transform.SetParent(punto.transform, false);
            contactoObj.transform.localPosition = new Vector3(0f, -0.025f, -0.072f);
            contactoObj.transform.localEulerAngles = new Vector3(-90f, 0f, 0f);
            puntoContacto = contactoObj.transform;

            ConfigurarInteractuable(
                punto,
                visualRoot.transform,
                tipoElemento,
                controlador,
                interactionManager,
                indicadorRenderer);

            return indicadorRenderer;
        }

        private static Renderer[] ConstruirBarrasColectoras(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            AssetsIndustrialesGenerados assets)
        {
            GameObject barrasRoot = new GameObject("BarrasColectoras_Trifasicas");
            barrasRoot.transform.SetParent(padre, false);
            barrasRoot.transform.position = new Vector3(0.22f, 1.30f, 0.155f);

            BoxCollider collider = barrasRoot.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = new Vector3(0.68f, 0.68f, 0.14f);

            GameObject visualRoot = CrearVisualRoot(barrasRoot.transform);

            float[] xs = { -0.26f, 0f, 0.26f };
            Material[] anillosFase = { assets.FaseL1Marron, assets.FaseL2Negro, assets.FaseL3Rojo };
            Renderer[] renderersBarras = new Renderer[3];

            for (int i = 0; i < 3; i++)
            {
                GameObject barra = CrearPrimitivaVisual("Barra_L" + (i + 1), PrimitiveType.Cube, visualRoot.transform, new Vector3(xs[i], 0f, 0f), new Vector3(0.075f, 0.62f, 0.036f), assets.CobreCepillado, false);
                renderersBarras[i] = barra.GetComponent<Renderer>();

                // Aisladores epoxi rojos y anillos identificadores IRAM
                CrearPrimitivaVisual("Aislador_Sup_L" + (i + 1), PrimitiveType.Cylinder, visualRoot.transform, new Vector3(xs[i], 0.23f, 0.035f), new Vector3(0.07f, 0.028f, 0.07f), assets.ResinaEpoxiRoja, false).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
                CrearPrimitivaVisual("Aislador_Inf_L" + (i + 1), PrimitiveType.Cylinder, visualRoot.transform, new Vector3(xs[i], -0.23f, 0.035f), new Vector3(0.07f, 0.028f, 0.07f), assets.ResinaEpoxiRoja, false).transform.localEulerAngles = new Vector3(90f, 0f, 0f);
                CrearPrimitivaVisual("Anillo_IRAM_L" + (i + 1), PrimitiveType.Cube, visualRoot.transform, new Vector3(xs[i], 0.26f, -0.02f), new Vector3(0.082f, 0.045f, 0.015f), anillosFase[i], false);
            }

            // Pantalla acrílica protectora superior y placa de advertencia 380V con fondo de alto contraste
            CrearPrimitivaVisual("Pantalla_Acrilico_Superior", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.255f, -0.030f), new Vector3(0.68f, 0.055f, 0.008f), assets.AcrilicoProtector, false);
            CrearPrimitivaVisual("Fondo_Etiqueta_Barras380V", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.318f, -0.036f), new Vector3(0.66f, 0.052f, 0.010f), assets.AceroMarco, false);
            CrearPlacaTextoWorldSpace(
                "Etiqueta_Barras380V",
                visualRoot.transform,
                new Vector3(0f, 0.318f, -0.044f),
                Vector3.zero,
                0.64f,
                0.048f,
                PerfilNormativoArgentina.EtiquetaBarras,
                21,
                new Color(1f, 0.85f, 0.18f, 1f),
                TextAnchor.MiddleCenter);

            ConfigurarInteractuable(
                barrasRoot,
                visualRoot.transform,
                TipoElementoTablero.BarrasColectoras,
                controlador,
                interactionManager,
                renderersBarras[1]);

            return renderersBarras;
        }

        private static GameObject ConstruirPuestaATierra(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            AssetsIndustrialesGenerados assets)
        {
            GameObject zonaTierra = new GameObject("Regla4_PinzasPuestaATierra");
            zonaTierra.transform.SetParent(padre, false);
            zonaTierra.transform.position = new Vector3(0.22f, 0.72f, 0.16f);

            BoxCollider collider = zonaTierra.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.05f);
            collider.size = new Vector3(0.66f, 0.24f, 0.20f);

            GameObject visualRoot = CrearVisualRoot(zonaTierra.transform);

            // Barra inferior de Tierra Física (PE) verde-amarillo siempre visible
            GameObject barraPE = CrearPrimitivaVisual("Barra_Tierra_PE", PrimitiveType.Cube, visualRoot.transform, Vector3.zero, new Vector3(0.60f, 0.085f, 0.05f), assets.TierraPE, false);
            CrearPrimitivaVisual("Bornera_PE_Soporte", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, -0.05f, 0f), new Vector3(0.64f, 0.025f, 0.07f), assets.AceroMarco, false);
            CrearPlacaTextoWorldSpace(
                "Etiqueta_Barra_PE",
                visualRoot.transform,
                new Vector3(0f, -0.105f, -0.04f),
                Vector3.zero,
                0.56f,
                0.05f,
                "4 · " + PerfilNormativoArgentina.EtiquetaPuestaATierra,
                21,
                new Color(0.56f, 0.96f, 0.45f, 1f),
                TextAnchor.MiddleCenter);

            // Visual activable al completar Regla 4 (3 pinzas + puente + cable verde-amarillo a PE o modelo GLB custom)
            GameObject visualPinzas = new GameObject("Visual_PinzasPuestaATierra");
            visualPinzas.transform.SetParent(zonaTierra.transform, false);
            visualPinzas.transform.localPosition = new Vector3(0f, 0.25f, -0.05f);

            if (!IntentarInstanciarModeloCustom("PinzasTierra", visualPinzas.transform, new Vector3(0.62f, 0.36f, 0.14f)))
            {
                float[] xs = { -0.26f, 0f, 0.26f };
                for (int i = 0; i < xs.Length; i++)
                {
                    CrearPrimitivaVisual("Pinza_Mordaza_L" + (i + 1), PrimitiveType.Cube, visualPinzas.transform, new Vector3(xs[i], 0.14f, 0f), new Vector3(0.11f, 0.085f, 0.075f), assets.MetalGalvanizado, false);
                    CrearPrimitivaVisual("Aislador_Pinza_L" + (i + 1), PrimitiveType.Cube, visualPinzas.transform, new Vector3(xs[i], 0.09f, -0.02f), new Vector3(0.06f, 0.05f, 0.05f), assets.TierraPE, false);
                }
                CrearPrimitivaVisual("Cable_Cortocircuito", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0f, 0.04f, -0.025f), new Vector3(0.56f, 0.032f, 0.032f), assets.TierraPE, false);
                CrearPrimitivaVisual("Cable_Bajada_PE", PrimitiveType.Cylinder, visualPinzas.transform, new Vector3(0f, -0.10f, -0.02f), new Vector3(0.034f, 0.145f, 0.034f), assets.TierraPE, false);
            }
            visualPinzas.SetActive(false);

            ConfigurarInteractuable(
                zonaTierra,
                visualRoot.transform,
                TipoElementoTablero.PinzasPuestaATierra,
                controlador,
                interactionManager,
                barraPE.GetComponent<Renderer>());

            return visualPinzas;
        }

        private static GameObject ConstruirValladoSeguridad(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            AssetsIndustrialesGenerados assets)
        {
            GameObject zonaVallado = new GameObject("Regla5_ValladoSeguridad");
            zonaVallado.transform.SetParent(padre, false);
            zonaVallado.transform.position = new Vector3(-0.46f, 0.72f, 0.16f);

            BoxCollider collider = zonaVallado.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.05f);
            collider.size = new Vector3(0.28f, 0.24f, 0.20f);

            GameObject visualRoot = CrearVisualRoot(zonaVallado.transform);

            GameObject estacion = CrearPrimitivaVisual("Estacion_ValladoZona", PrimitiveType.Cube, visualRoot.transform, Vector3.zero, new Vector3(0.22f, 0.13f, 0.055f), assets.AceroMarco, false);
            CrearPrimitivaVisual("Banda_Estacion_Vallado", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0.03f, -0.03f), new Vector3(0.20f, 0.035f, 0.01f), assets.CintaPeligro, false);
            CrearPlacaTextoWorldSpace(
                "Etiqueta_Estacion_Vallado",
                visualRoot.transform,
                new Vector3(0f, -0.105f, -0.04f),
                Vector3.zero,
                0.30f,
                0.05f,
                "5 · DELIMITAR ZONA",
                21,
                Color.white,
                TextAnchor.MiddleCenter);

            // Perímetro 3D activable alrededor de la alfombra dieléctrica al completar Regla 5
            GameObject visualVallado = new GameObject("Visual_ValladoSeguridad");
            visualVallado.transform.SetParent(padre, false);
            visualVallado.transform.position = Vector3.zero;

            Vector3[] posicionesPostes =
            {
                new Vector3(-1.12f, 0.48f, -1.25f),
                new Vector3(1.12f, 0.48f, -1.25f),
                new Vector3(-1.12f, 0.48f, 0.25f),
                new Vector3(1.12f, 0.48f, 0.25f)
            };
            for (int i = 0; i < posicionesPostes.Length; i++)
            {
                Vector3 pos = posicionesPostes[i];
                GameObject postePivot = new GameObject("Poste_Contenedor_" + (i + 1));
                postePivot.transform.SetParent(visualVallado.transform, false);
                postePivot.transform.localPosition = pos;
                if (!IntentarInstanciarModeloCustom("PosteVallado", postePivot.transform, new Vector3(0.24f, 0.96f, 0.24f)))
                {
                    CrearPrimitivaVisual("Base_Poste_" + (i + 1), PrimitiveType.Cylinder, postePivot.transform, new Vector3(0f, 0.025f - pos.y, 0f), new Vector3(0.22f, 0.025f, 0.22f), assets.AceroMarco, false);
                    CrearPrimitivaVisual("Poste_" + (i + 1), PrimitiveType.Cylinder, postePivot.transform, Vector3.zero, new Vector3(0.065f, 0.48f, 0.065f), assets.EscudoAmarillo, false);
                    CrearPrimitivaVisual("Tope_Poste_" + (i + 1), PrimitiveType.Cylinder, postePivot.transform, new Vector3(0f, 0.94f - pos.y, 0f), new Vector3(0.075f, 0.04f, 0.075f), assets.AceroMarco, false);
                }
            }

            // Cintas de peligro laterales y frontales bajas (sin obstruir la cámara ni el raycast)
            CrearPrimitivaVisual("Cinta_Izquierda", PrimitiveType.Cube, visualVallado.transform, new Vector3(-1.12f, 0.80f, -0.50f), new Vector3(0.025f, 0.075f, 1.50f), assets.CintaPeligro, false);
            CrearPrimitivaVisual("Cinta_Derecha", PrimitiveType.Cube, visualVallado.transform, new Vector3(1.12f, 0.80f, -0.50f), new Vector3(0.025f, 0.075f, 1.50f), assets.CintaPeligro, false);
            CrearPrimitivaVisual("Cinta_Frente_Izq", PrimitiveType.Cube, visualVallado.transform, new Vector3(-0.78f, 0.80f, -1.25f), new Vector3(0.68f, 0.075f, 0.025f), assets.CintaPeligro, false);
            CrearPrimitivaVisual("Cinta_Frente_Der", PrimitiveType.Cube, visualVallado.transform, new Vector3(0.78f, 0.80f, -1.25f), new Vector3(0.68f, 0.075f, 0.025f), assets.CintaPeligro, false);

            // Cartel vertical "ZONA DE TRABAJO SIN TENSIÓN"
            CrearPrimitivaVisual("Cartel_ZonaSegura_Placa", PrimitiveType.Cube, visualVallado.transform, new Vector3(1.12f, 1.12f, -1.25f), new Vector3(0.42f, 0.24f, 0.02f), assets.TierraPE, false);
            CrearPlacaTextoWorldSpace(
                "Texto_ZonaSegura",
                visualVallado.transform,
                new Vector3(1.12f, 1.12f, -1.264f),
                Vector3.zero,
                0.38f,
                0.19f,
                PerfilNormativoArgentina.EtiquetaZonaSegura,
                22,
                new Color(0.06f, 0.08f, 0.09f, 1f),
                TextAnchor.MiddleCenter);

            visualVallado.SetActive(false);

            ConfigurarInteractuable(
                zonaVallado,
                visualRoot.transform,
                TipoElementoTablero.ValladoSeguridad,
                controlador,
                interactionManager,
                estacion.GetComponent<Renderer>());

            return visualVallado;
        }

        private static DetectorTensionVisual ConstruirDetectorTensionVisual(
            Transform padre,
            SimuladorTableroController controlador,
            Transform contactoL1,
            Transform contactoL2,
            Transform contactoL3,
            AssetsIndustrialesGenerados assets)
        {
            GameObject detectorRaiz = new GameObject("DetectorTension_Sonda");
            detectorRaiz.transform.SetParent(padre, false);

            // Soporte lateral derecho en el gabinete
            GameObject soporte = new GameObject("Soporte_Detector_Lateral");
            soporte.transform.SetParent(detectorRaiz.transform, false);
            soporte.transform.position = new Vector3(0.86f, 1.44f, 0.04f);
            CrearPrimitivaVisual("Base_Soporte_Detector", PrimitiveType.Cube, soporte.transform, new Vector3(-0.03f, 0f, 0f), new Vector3(0.06f, 0.16f, 0.12f), assets.AceroMarco, false);

            GameObject reposoTransform = new GameObject("Pose_Reposo_Sonda");
            reposoTransform.transform.SetParent(soporte.transform, false);
            reposoTransform.transform.localPosition = new Vector3(0.04f, 0f, 0f);
            reposoTransform.transform.localEulerAngles = Vector3.zero;

            // Sonda multi-pieza (cuerpo amarillo, grip negro, aro LED emisivo y punta metálica aislada) o modelo GLB custom
            GameObject sonda = new GameObject("Sonda_DetectorTension");
            sonda.transform.SetParent(detectorRaiz.transform, false);
            sonda.transform.position = reposoTransform.transform.position;
            sonda.transform.rotation = reposoTransform.transform.rotation;

            Renderer? rendererAroLed = null;
            if (!IntentarInstanciarModeloCustom("DetectorTension", sonda.transform, new Vector3(0.08f, 0.36f, 0.08f)))
            {
                CrearPrimitivaVisual("Grip_Negro", PrimitiveType.Cylinder, sonda.transform, new Vector3(0f, -0.08f, 0f), new Vector3(0.042f, 0.09f, 0.042f), assets.DetectorGripNegro, false);
                CrearPrimitivaVisual("Cuerpo_Amarillo", PrimitiveType.Cylinder, sonda.transform, new Vector3(0f, 0.04f, 0f), new Vector3(0.046f, 0.055f, 0.046f), assets.DetectorCuerpoAmarillo, false);
                GameObject aroLed = CrearPrimitivaVisual("Aro_LED_Detector", PrimitiveType.Cylinder, sonda.transform, new Vector3(0f, 0.098f, 0f), new Vector3(0.048f, 0.015f, 0.048f), assets.DetectorLedAro, false);
                CrearPrimitivaVisual("Vaina_Aislante", PrimitiveType.Cylinder, sonda.transform, new Vector3(0f, 0.15f, 0f), new Vector3(0.020f, 0.045f, 0.020f), assets.DetectorGripNegro, false);
                CrearPrimitivaVisual("Punta_Metalica", PrimitiveType.Cylinder, sonda.transform, new Vector3(0f, 0.21f, 0f), new Vector3(0.008f, 0.025f, 0.008f), assets.MetalGalvanizado, false);
                rendererAroLed = aroLed.GetComponent<Renderer>();
            }
            else
            {
                rendererAroLed = sonda.GetComponentInChildren<Renderer>(true);
            }

            DetectorTensionVisual componente = detectorRaiz.AddComponent<DetectorTensionVisual>();
            SerializedObject serialized = new SerializedObject(componente);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_sondaTransform").objectReferenceValue = sonda.transform;
            serialized.FindProperty("_soporteReposo").objectReferenceValue = reposoTransform.transform;
            serialized.FindProperty("_contactoL1").objectReferenceValue = contactoL1;
            serialized.FindProperty("_contactoL2").objectReferenceValue = contactoL2;
            serialized.FindProperty("_contactoL3").objectReferenceValue = contactoL3;
            serialized.FindProperty("_rendererAroLed").objectReferenceValue = rendererAroLed;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return componente;
        }

        private static void ConstruirVfxArcoElectrico(
            Transform padre,
            AssetsIndustrialesGenerados assets,
            out ParticleSystem psChispas,
            out ParticleSystem psHumo,
            out Light luzArco)
        {
            GameObject efectos = new GameObject("Efectos_ArcoElectrico");
            efectos.transform.SetParent(padre, false);
            efectos.transform.position = new Vector3(0.22f, 1.32f, 0.07f);

            // ParticleSystem 1: Chispas eléctricas URP con gravedad y rebote en el piso
            GameObject chispasObj = new GameObject("PS_ChispasArco");
            chispasObj.transform.SetParent(efectos.transform, false);
            psChispas = chispasObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule mainChispas = psChispas.main;
            mainChispas.playOnAwake = false;
            mainChispas.loop = false;
            mainChispas.duration = 0.70f;
            mainChispas.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            mainChispas.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.2f);
            mainChispas.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            mainChispas.gravityModifier = 1.45f;
            mainChispas.maxParticles = 160;
            mainChispas.simulationSpace = ParticleSystemSimulationSpace.World;
            mainChispas.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.94f, 0.65f, 1f),
                new Color(0.55f, 0.82f, 1f, 1f));

            ParticleSystem.EmissionModule emisionChispas = psChispas.emission;
            emisionChispas.enabled = true;
            emisionChispas.rateOverTime = 0f;
            emisionChispas.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 105) });

            ParticleSystem.ShapeModule shapeChispas = psChispas.shape;
            shapeChispas.enabled = true;
            shapeChispas.shapeType = ParticleSystemShapeType.Sphere;
            shapeChispas.radius = 0.24f;

            ParticleSystem.CollisionModule colisionChispas = psChispas.collision;
            colisionChispas.enabled = true;
            colisionChispas.type = ParticleSystemCollisionType.World;
            colisionChispas.bounce = 0.45f;
            colisionChispas.dampen = 0.22f;
            colisionChispas.lifetimeLoss = 0.15f;

            ParticleSystem.ColorOverLifetimeModule colorChispas = psChispas.colorOverLifetime;
            colorChispas.enabled = true;
            Gradient gradChispas = new Gradient();
            gradChispas.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.85f, 0.95f, 1f), 0f),
                    new GradientColorKey(new Color(1f, 0.75f, 0.22f), 0.45f),
                    new GradientColorKey(new Color(1f, 0.35f, 0.05f), 1f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.9f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorChispas.color = new ParticleSystem.MinMaxGradient(gradChispas);

            ParticleSystemRenderer rendererChispas = chispasObj.GetComponent<ParticleSystemRenderer>();
            rendererChispas.renderMode = ParticleSystemRenderMode.Stretch;
            rendererChispas.velocityScale = 0.12f;
            rendererChispas.lengthScale = 2.2f;
            rendererChispas.sharedMaterial = assets.ChispasArco;

            // ParticleSystem 2: Humo oscuro ascendente tras el fogonazo (~2.5 s)
            GameObject humoObj = new GameObject("PS_HumoArco");
            humoObj.transform.SetParent(efectos.transform, false);
            psHumo = humoObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule mainHumo = psHumo.main;
            mainHumo.playOnAwake = false;
            mainHumo.loop = false;
            mainHumo.duration = 1.6f;
            mainHumo.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.5f);
            mainHumo.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
            mainHumo.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.42f);
            mainHumo.gravityModifier = -0.18f;
            mainHumo.maxParticles = 40;
            mainHumo.simulationSpace = ParticleSystemSimulationSpace.World;
            mainHumo.startColor = new Color(0.18f, 0.19f, 0.21f, 0.55f);

            ParticleSystem.EmissionModule emisionHumo = psHumo.emission;
            emisionHumo.enabled = true;
            emisionHumo.rateOverTime = 0f;
            emisionHumo.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.05f, 22) });

            ParticleSystem.ShapeModule shapeHumo = psHumo.shape;
            shapeHumo.enabled = true;
            shapeHumo.shapeType = ParticleSystemShapeType.Sphere;
            shapeHumo.radius = 0.26f;

            ParticleSystem.SizeOverLifetimeModule sizeHumo = psHumo.sizeOverLifetime;
            sizeHumo.enabled = true;
            sizeHumo.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.6f), new Keyframe(1f, 2.1f)));

            ParticleSystem.ColorOverLifetimeModule colorHumo = psHumo.colorOverLifetime;
            colorHumo.enabled = true;
            Gradient gradHumo = new Gradient();
            gradHumo.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(0.22f, 0.23f, 0.25f), 0f), new GradientColorKey(new Color(0.12f, 0.12f, 0.14f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.35f, 0.4f), new GradientAlphaKey(0f, 1f) });
            colorHumo.color = new ParticleSystem.MinMaxGradient(gradHumo);

            ParticleSystemRenderer rendererHumo = humoObj.GetComponent<ParticleSystemRenderer>();
            rendererHumo.renderMode = ParticleSystemRenderMode.Billboard;
            rendererHumo.sharedMaterial = assets.HumoArco;

            // Luz puntual dinámica de arco eléctrico
            GameObject luzObj = new GameObject("Luz_ArcoElectrico");
            luzObj.transform.SetParent(efectos.transform, false);
            luzObj.transform.localPosition = new Vector3(0f, 0f, -0.18f);
            luzArco = luzObj.AddComponent<Light>();
            luzArco.type = LightType.Point;
            luzArco.color = new Color(0.60f, 0.85f, 1f, 1f);
            luzArco.range = 7.5f;
            luzArco.intensity = 0f;
            luzArco.enabled = false;
        }

        private static AudioFeedbackTablero ConstruirAudioFeedback(GameObject managerObj, SimuladorTableroController controlador)
        {
            AudioSource fuenteZumbido = managerObj.AddComponent<AudioSource>();
            AudioSource fuenteEfectos = managerObj.AddComponent<AudioSource>();
            AudioFeedbackTablero audio = managerObj.AddComponent<AudioFeedbackTablero>();

            SerializedObject serialized = new SerializedObject(audio);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_fuenteZumbido").objectReferenceValue = fuenteZumbido;
            serialized.FindProperty("_fuenteEfectos").objectReferenceValue = fuenteEfectos;
            serialized.FindProperty("frecuenciaRedHz").floatValue = 50f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            return audio;
        }

        private static GameObject CrearVisualRoot(Transform padre)
        {
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(padre, false);
            return visualRoot;
        }

        private static void ConfigurarInteractuable(
            GameObject objeto,
            Transform visualRoot,
            TipoElementoTablero tipoElemento,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Renderer? rendererObjetivo)
        {
            XRSimpleInteractable xrInteractable = objeto.GetComponent<XRSimpleInteractable>();
            if (xrInteractable == null)
            {
                xrInteractable = objeto.AddComponent<XRSimpleInteractable>();
            }

            xrInteractable.interactionManager = interactionManager;

            ElementoTableroInteractuable componente = objeto.GetComponent<ElementoTableroInteractuable>();
            if (componente == null)
            {
                componente = objeto.AddComponent<ElementoTableroInteractuable>();
            }

            ObtenerMetadatosUx(tipoElemento, out string nombreLegible, out string accionSugerida);

            SerializedObject serialized = new SerializedObject(componente);
            serialized.FindProperty("_tipoElemento").enumValueIndex = (int)tipoElemento;
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_visualRoot").objectReferenceValue = visualRoot;
            serialized.FindProperty("_rendererObjetivo").objectReferenceValue = rendererObjetivo;
            serialized.FindProperty("_nombreLegible").stringValue = nombreLegible;
            serialized.FindProperty("_accionSugerida").stringValue = accionSugerida;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ObtenerMetadatosUx(TipoElementoTablero tipo, out string nombre, out string accion)
        {
            switch (tipo)
            {
                case TipoElementoTablero.SeccionadorPrincipal:
                    nombre = "Seccionador Principal 380V";
                    accion = "Clic izquierdo: Abrir corte visible (Regla 1)";
                    break;
                case TipoElementoTablero.BloqueoCandado:
                    nombre = "Bloqueo LOTO (Candado y Tarjeta)";
                    accion = "Clic izquierdo: Colocar candado y tarjeta (Regla 2)";
                    break;
                case TipoElementoTablero.PuntoMedicionL1:
                    nombre = "Borne Fase L1 (Marrón)";
                    accion = "Clic izquierdo: Medir tensión con detector (Regla 3)";
                    break;
                case TipoElementoTablero.PuntoMedicionL2:
                    nombre = "Borne Fase L2 (Negro)";
                    accion = "Clic izquierdo: Medir tensión con detector (Regla 3)";
                    break;
                case TipoElementoTablero.PuntoMedicionL3:
                    nombre = "Borne Fase L3 (Rojo)";
                    accion = "Clic izquierdo: Medir tensión con detector (Regla 3)";
                    break;
                case TipoElementoTablero.PinzasPuestaATierra:
                    nombre = "Puesta a Tierra y Cortocircuito (PE)";
                    accion = "Clic izquierdo: Instalar pinzas de tierra (Regla 4)";
                    break;
                case TipoElementoTablero.ValladoSeguridad:
                    nombre = "Zona de Trabajo / Vallado";
                    accion = "Clic izquierdo: Delimitar y señalizar zona (Regla 5)";
                    break;
                case TipoElementoTablero.BarrasColectoras:
                    nombre = "Barras Colectoras de Cobre";
                    accion = "¡PELIGRO! Tocar con tensión provoca arco eléctrico";
                    break;
                default:
                    nombre = tipo.ToString();
                    accion = "Clic izquierdo: Operar elemento";
                    break;
            }
        }

        private static void ConectarReferenciasControlador(
            SimuladorTableroController controlador,
            FeedbackVisualTablero feedbackVisual,
            ExportadorTelemetriaLocal exportador)
        {
            SerializedObject serialized = new SerializedObject(controlador);
            serialized.FindProperty("_feedbackVisual").objectReferenceValue = feedbackVisual;
            serialized.FindProperty("_exportador").objectReferenceValue = exportador;
            serialized.FindProperty("_iniciarAutomaticamenteEnStart").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasFeedbackVisual(
            FeedbackVisualTablero feedbackVisual,
            SimuladorTableroController controlador,
            Transform pivotePalanca,
            GameObject visualCandado,
            GameObject visualPinzas,
            GameObject visualVallado,
            Renderer indicadorL1,
            Renderer indicadorL2,
            Renderer indicadorL3,
            Renderer pilotoL1,
            Renderer pilotoL2,
            Renderer pilotoL3,
            Renderer[] renderersBarras)
        {
            SerializedObject serialized = new SerializedObject(feedbackVisual);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_pivotePalancaSeccionador").objectReferenceValue = pivotePalanca;
            serialized.FindProperty("_visualCandadoYTarjeta").objectReferenceValue = visualCandado;
            serialized.FindProperty("_visualPinzasPuestaATierra").objectReferenceValue = visualPinzas;
            serialized.FindProperty("_visualValladoSeguridad").objectReferenceValue = visualVallado;
            serialized.FindProperty("_indicadorFaseL1").objectReferenceValue = indicadorL1;
            serialized.FindProperty("_indicadorFaseL2").objectReferenceValue = indicadorL2;
            serialized.FindProperty("_indicadorFaseL3").objectReferenceValue = indicadorL3;
            serialized.FindProperty("_pilotoCabeceraL1").objectReferenceValue = pilotoL1;
            serialized.FindProperty("_pilotoCabeceraL2").objectReferenceValue = pilotoL2;
            serialized.FindProperty("_pilotoCabeceraL3").objectReferenceValue = pilotoL3;

            SerializedProperty barrasProp = serialized.FindProperty("_renderersBarrasColectoras");
            barrasProp.arraySize = renderersBarras.Length;
            for (int i = 0; i < renderersBarras.Length; i++)
            {
                barrasProp.GetArrayElementAtIndex(i).objectReferenceValue = renderersBarras[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasDesktopInteractor(
            DesktopMouseInteractor interactor,
            Camera camara,
            SimuladorTableroController controlador,
            AudioFeedbackTablero audioFeedback)
        {
            SerializedObject serialized = new SerializedObject(interactor);
            serialized.FindProperty("_camara").objectReferenceValue = camara;
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_audioFeedback").objectReferenceValue = audioFeedback;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasCamaraInspeccion(
            CamaraInspeccionTablero camaraInspeccion,
            SimuladorTableroController controlador)
        {
            SerializedObject serialized = new SerializedObject(camaraInspeccion);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_pivoteObjetivo").vector3Value = new Vector3(0f, 1.24f, 0.14f);
            serialized.FindProperty("_pitchInicial").floatValue = 6f;
            serialized.FindProperty("_distanciaInicial").floatValue = 3.45f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasEfectoAccidente(
            EfectoAccidenteTablero efectoAccidente,
            SimuladorTableroController controlador,
            ParticleSystem psChispas,
            ParticleSystem psHumo,
            Light luzArco,
            Transform camaraTransform,
            Image flashHud)
        {
            SerializedObject serialized = new SerializedObject(efectoAccidente);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_particulasChispas").objectReferenceValue = psChispas;
            serialized.FindProperty("_particulasHumo").objectReferenceValue = psHumo;
            serialized.FindProperty("_luzArco").objectReferenceValue = luzArco;
            serialized.FindProperty("_camaraTransform").objectReferenceValue = camaraTransform;
            serialized.FindProperty("_flashHud").objectReferenceValue = flashHud;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConectarReferenciasDetector(DetectorTensionVisual detector)
        {
            EditorUtility.SetDirty(detector);
        }

        private static void CrearPlacaTextoWorldSpace(
            string nombre,
            Transform padre,
            Vector3 posicionLocal,
            Vector3 rotacionEulerLocal,
            float anchoMetros,
            float altoMetros,
            string textoContenido,
            int tamanoFuente,
            Color colorTexto,
            TextAnchor alineacion)
        {
            GameObject obj = new GameObject(nombre, typeof(RectTransform));
            obj.transform.SetParent(padre, false);
            obj.transform.localPosition = posicionLocal;
            obj.transform.localEulerAngles = rotacionEulerLocal;
            obj.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);

            RectTransform rect = (RectTransform)obj.transform;
            rect.sizeDelta = new Vector2(anchoMetros * 1000f, altoMetros * 1000f);

            Canvas canvas = obj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            GameObject txtObj = new GameObject("Texto", typeof(RectTransform));
            txtObj.transform.SetParent(obj.transform, false);
            RectTransform txtRect = (RectTransform)txtObj.transform;
            EstirarRect(txtRect);

            Text txt = txtObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = tamanoFuente;
            txt.fontStyle = FontStyle.Bold;
            txt.color = colorTexto;
            txt.alignment = alineacion;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = false;
            txt.raycastTarget = false;
            txt.text = textoContenido;
        }

        private static GameObject CrearPrimitivaVisual(
            string nombre,
            PrimitiveType tipo,
            Transform padre,
            Vector3 posicionLocal,
            Vector3 escalaLocal,
            Material material,
            bool conservarCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(tipo);
            obj.name = nombre;
            obj.transform.SetParent(padre, false);
            obj.transform.localPosition = posicionLocal;
            obj.transform.localScale = escalaLocal;

            Renderer renderer = obj.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }

            if (!conservarCollider)
            {
                Collider collider = obj.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }

            return obj;
        }

        private static Transform ConstruirMarcadorGuia3D(
            Transform padre,
            AssetsIndustrialesGenerados assets,
            out Renderer[] renderersMarcador)
        {
            GameObject marcador = new GameObject("Marcador_Guia3D");
            marcador.transform.SetParent(padre, false);

            CrearPrimitivaVisual("Vastago_Flecha", PrimitiveType.Cylinder, marcador.transform, new Vector3(0f, 0.055f, 0f), new Vector3(0.022f, 0.032f, 0.022f), assets.IndicadorGuia3D, false);
            GameObject alaIzq = CrearPrimitivaVisual("Ala_Izq", PrimitiveType.Cube, marcador.transform, new Vector3(-0.022f, 0.015f, 0f), new Vector3(0.055f, 0.018f, 0.020f), assets.IndicadorGuia3D, false);
            alaIzq.transform.localEulerAngles = new Vector3(0f, 0f, -40f);
            GameObject alaDer = CrearPrimitivaVisual("Ala_Der", PrimitiveType.Cube, marcador.transform, new Vector3(0.022f, 0.015f, 0f), new Vector3(0.055f, 0.018f, 0.020f), assets.IndicadorGuia3D, false);
            alaDer.transform.localEulerAngles = new Vector3(0f, 0f, 40f);
            CrearPrimitivaVisual("Aro_Halo", PrimitiveType.Cylinder, marcador.transform, new Vector3(0f, 0.095f, 0f), new Vector3(0.11f, 0.008f, 0.11f), assets.IndicadorGuia3D, false);

            renderersMarcador = marcador.GetComponentsInChildren<Renderer>(true);
            marcador.SetActive(false);
            return marcador.transform;
        }

        private static bool IntentarInstanciarModeloCustom(
            string nombreArchivoSinExtension,
            Transform visualRoot,
            Vector3 tamanoObjetivo)
        {
            string[] extensiones = { ".glb", ".fbx" };
            GameObject? prefab = null;
            for (int i = 0; i < extensiones.Length; i++)
            {
                string ruta = "Assets/_Project/Models/CustomGLB/" + nombreArchivoSinExtension + extensiones[i];
                if (File.Exists(Path.GetFullPath(ruta)))
                {
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                    if (prefab != null) break;
                }
            }

            if (prefab == null)
            {
                return false;
            }

            GameObject? instancia = PrefabUtility.InstantiatePrefab(prefab, visualRoot) as GameObject;
            if (instancia == null)
            {
                instancia = Object.Instantiate(prefab, visualRoot, false);
            }

            instancia.transform.localPosition = Vector3.zero;
            instancia.transform.localRotation = Quaternion.identity;
            instancia.transform.localScale = Vector3.one;

            foreach (Collider col in instancia.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(col);
            }

            Renderer[] renderers = instancia.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                {
                    bounds.Encapsulate(renderers[i].bounds);
                }

                Vector3 tamanoActual = bounds.size;
                float factorEscala = float.MaxValue;
                if (tamanoObjetivo.x > 0.001f && tamanoActual.x > 0.001f)
                    factorEscala = Mathf.Min(factorEscala, tamanoObjetivo.x / tamanoActual.x);
                if (tamanoObjetivo.y > 0.001f && tamanoActual.y > 0.001f)
                    factorEscala = Mathf.Min(factorEscala, tamanoObjetivo.y / tamanoActual.y);
                if (tamanoObjetivo.z > 0.001f && tamanoActual.z > 0.001f)
                    factorEscala = Mathf.Min(factorEscala, tamanoObjetivo.z / tamanoActual.z);

                if (factorEscala >= float.MaxValue || factorEscala <= 0.0001f)
                {
                    factorEscala = 1f;
                }

                instancia.transform.localScale = Vector3.one * factorEscala;
                Vector3 centroEscalado = visualRoot.position + (bounds.center - visualRoot.position) * factorEscala;
                instancia.transform.position += visualRoot.position - centroEscalado;

                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = renderers[i].sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        Material? mat = mats[m];
                        if (mat != null && mat.shader != null
                            && mat.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal))
                        {
                            mat.enableInstancing = true;
                        }
                    }
                }
            }

            return true;
        }
    }
}
