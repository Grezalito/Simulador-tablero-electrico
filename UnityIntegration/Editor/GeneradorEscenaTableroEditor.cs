#nullable enable
using System;
using System.Collections.Generic;
using Object = UnityEngine.Object;
using TableroSimulador.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Generador automático de escena Greybox 3D en Unity 6 (URP + XRI 3.x + New Input System)
    /// para probar el simulador de las 5 Reglas de Oro tanto en escritorio como en Meta Quest.
    /// </summary>
    public static class GeneradorEscenaTableroEditor
    {
        private const string NombreRaizEscena = "TableroSimulador_Escena";
        private const string CarpetaMateriales = "Assets/_Project/Materials/TableroGreybox";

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
            foreach (GameObject raizExistente in escena.GetRootGameObjects())
            {
                if (raizExistente.name == NombreRaizEscena)
                    Undo.DestroyObjectImmediate(raizExistente);
            }

            AsegurarCarpetaMateriales();

            // Paleta de materiales URP reutilizables (con _EMISSION habilitado para resaltado sin instanciar materiales).
            Material matPiso = ObtenerOCrearMaterialUrp("Mat_PisoTaller", new Color(0.22f, 0.23f, 0.25f, 1f), 0.1f, 0.25f);
            Material matGabinete = ObtenerOCrearMaterialUrp("Mat_GabineteAcero", new Color(0.32f, 0.36f, 0.40f, 1f), 0.45f, 0.35f);
            Material matSoporte = ObtenerOCrearMaterialUrp("Mat_SoporteMetal", new Color(0.50f, 0.53f, 0.56f, 1f), 0.6f, 0.45f);
            Material matPalanca = ObtenerOCrearMaterialUrp("Mat_SeccionadorRojo", new Color(0.80f, 0.14f, 0.14f, 1f), 0.15f, 0.5f);
            Material matCandado = ObtenerOCrearMaterialUrp("Mat_CandadoAmarillo", new Color(0.95f, 0.78f, 0.10f, 1f), 0.3f, 0.5f);
            Material matTarjeta = ObtenerOCrearMaterialUrp("Mat_TarjetaBloqueo", new Color(0.88f, 0.12f, 0.12f, 1f), 0.0f, 0.3f);
            Material matAislante = ObtenerOCrearMaterialUrp("Mat_AislanteOscuro", new Color(0.14f, 0.14f, 0.16f, 1f), 0.0f, 0.4f);
            Material matIndicadorFase = ObtenerOCrearMaterialUrp("Mat_IndicadorFase", new Color(0.92f, 0.72f, 0.12f, 1f), 0.1f, 0.6f);
            Material matBarrasCobre = ObtenerOCrearMaterialUrp("Mat_BarrasCobre", new Color(0.80f, 0.44f, 0.20f, 1f), 0.85f, 0.65f);
            Material matPuestaTierra = ObtenerOCrearMaterialUrp("Mat_PuestaATierraVerde", new Color(0.15f, 0.72f, 0.24f, 1f), 0.2f, 0.45f);
            Material matVallado = ObtenerOCrearMaterialUrp("Mat_ValladoSeguridad", new Color(0.96f, 0.76f, 0.08f, 1f), 0.1f, 0.4f);
            Material matCartelSeguro = ObtenerOCrearMaterialUrp("Mat_CartelZonaSegura", new Color(0.10f, 0.62f, 0.26f, 1f), 0.0f, 0.35f);

            GameObject raiz = new GameObject(NombreRaizEscena);
            Undo.RegisterCreatedObjectUndo(raiz, "Construir Escena Tablero Greybox");

            // 1. XRInteractionManager (requerido por XRI 3.x)
            XRInteractionManager interactionManager = AsegurarXRInteractionManager(raiz.transform);

            // 2. Iluminación direccional
            AsegurarIluminacion(raiz.transform);

            // 3. Controlador central + Feedback visual
            GameObject managerObj = new GameObject("SimuladorManager");
            managerObj.transform.SetParent(raiz.transform, false);
            ExportadorTelemetriaLocal exportador = managerObj.AddComponent<ExportadorTelemetriaLocal>();
            SimuladorTableroController controlador = managerObj.AddComponent<SimuladorTableroController>();
            FeedbackVisualTablero feedbackVisual = managerObj.AddComponent<FeedbackVisualTablero>();
            ResaltadorAyudaTablero resaltador = managerObj.AddComponent<ResaltadorAyudaTablero>();

            // 4. Entorno y Gabinete Greybox
            GameObject entorno = new GameObject("Entorno_TableroGreybox");
            entorno.transform.SetParent(raiz.transform, false);

            CrearPrimitivaVisual(
                "Piso_Taller",
                PrimitiveType.Plane,
                entorno.transform,
                new Vector3(0f, 0f, -0.5f),
                new Vector3(1.2f, 1f, 1.2f),
                matPiso,
                true);

            ConstruirGabinete(entorno.transform, matGabinete);

            // 5. Regla 1 - Seccionador Principal
            Transform pivotePalanca = ConstruirSeccionadorPrincipal(
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matPalanca);

            // 6. Regla 2 - Bloqueo y Señalización (Candado + Tarjeta)
            GameObject visualCandado = ConstruirBloqueoCandado(
                entorno.transform,
                controlador,
                interactionManager,
                matSoporte,
                matCandado,
                matTarjeta);

            // 7. Regla 3 - Puntos de Medición Trifásicos (L1, L2, L3)
            Renderer indicadorL1 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L1",
                TipoElementoTablero.PuntoMedicionL1,
                new Vector3(0.05f, 1.90f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matIndicadorFase);

            Renderer indicadorL2 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L2",
                TipoElementoTablero.PuntoMedicionL2,
                new Vector3(0.28f, 1.90f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matIndicadorFase);

            Renderer indicadorL3 = ConstruirPuntoMedicionFase(
                "Regla3_PuntoMedicion_L3",
                TipoElementoTablero.PuntoMedicionL3,
                new Vector3(0.51f, 1.90f, 0.16f),
                entorno.transform,
                controlador,
                interactionManager,
                matAislante,
                matIndicadorFase);

            // 8. Barras Colectoras Trifásicas (zona peligrosa hasta Regla 4 inclusive)
            Renderer[] renderersBarras = ConstruirBarrasColectoras(
                entorno.transform,
                controlador,
                interactionManager,
                matBarrasCobre);

            // 9. Regla 4 - Pinzas de Puesta a Tierra y Cortocircuito
            GameObject visualPinzas = ConstruirPuestaATierra(
                entorno.transform,
                controlador,
                interactionManager,
                matSoporte,
                matPuestaTierra);

            // 10. Regla 5 - Vallado y Cartel de Delimitación de Zona Segura
            GameObject visualVallado = ConstruirValladoSeguridad(
                entorno.transform,
                controlador,
                interactionManager,
                matSoporte,
                matVallado,
                matCartelSeguro);

            // 11. Cámara principal posicionada frente al tablero + DesktopMouseInteractor
            Camera camaraPrincipal = AsegurarCamaraPrincipal(raiz.transform);
            DesktopMouseInteractor mouseInteractor = camaraPrincipal.GetComponent<DesktopMouseInteractor>();
            if (mouseInteractor == null)
            {
                mouseInteractor = camaraPrincipal.gameObject.AddComponent<DesktopMouseInteractor>();
            }

            // 12. Conectar todas las referencias serializadas en el Inspector mediante SerializedObject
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
                renderersBarras);
            ConectarReferenciasDesktopInteractor(mouseInteractor, camaraPrincipal, controlador);
            SerializedObject ayudaSerializada = new SerializedObject(resaltador);
            ayudaSerializada.FindProperty("_controlador").objectReferenceValue = controlador;
            AsignarArrayReferencias(ayudaSerializada, "_elementos",
                raiz.GetComponentsInChildren<ElementoTableroInteractuable>(true));
            ayudaSerializada.ApplyModifiedPropertiesWithoutUndo();

            // 13. Briefing, HUD en vivo y debriefing con entrada uGUI del New Input System.
            AsegurarEventSystem(raiz.transform);
            ConstruirHud(raiz.transform, controlador);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = raiz;

            Debug.Log(
                "[GeneradorEscenaTableroEditor] Escena Greybox construida con éxito. " +
                "En Play Mode (escritorio): clic izquierdo para interactuar, tecla 'R' para reiniciar. " +
                "En VR (Meta Quest): todos los elementos incluyen XRSimpleInteractable conectado a XRInteractionManager.");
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
            luzObj.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

            Light luz = luzObj.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.25f;
            luz.color = new Color(1f, 0.97f, 0.92f, 1f);
            luz.shadows = LightShadows.Soft;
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

            camara.transform.position = new Vector3(0f, 1.52f, -2.25f);
            camara.transform.LookAt(new Vector3(0f, 1.40f, 0.15f));
            camara.nearClipPlane = 0.05f;
            camara.farClipPlane = 100f;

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

        private static void ConstruirHud(Transform padre, SimuladorTableroController controlador)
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
            SerializedObject serialized = new SerializedObject(hud);
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            ConstruirPantallaInicio(rect, serialized);
            ConstruirPantallaEnVivo(rect, serialized);
            ConstruirPantallaCierre(rect, serialized);
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
            CrearTexto("Subtitulo", padre, "SIMULADOR DE SEGURIDAD ELÉCTRICA\nIdentificá tu sesión y prepará la maniobra sobre el tablero trifásico.",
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
                "GUIADO · Orientación y ayuda paso a paso.\nEVALUACIÓN · Resolución autónoma; los intentos de ayuda se registran.\nOperá con clic izquierdo. Atajos durante la sesión: H ayuda / R reinicio.",
                48, 576, 944, 112, 24, EstiloHud.Secundario);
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

        private static void ConstruirPantallaEnVivo(Transform canvas, SerializedObject hud)
        {
            // Sin Image en la raíz: los raycasts del mouse atraviesan el centro del HUD.
            RectTransform pantalla = CrearRect("Pantalla_EnVivo", canvas, 0, 0, 0, 0);
            EstirarRect(pantalla);
            Image superior = CrearImagen("Franja_Superior", pantalla, 0, 0, 0, 160, EstiloHud.Panel);
            EstirarHorizontal(superior.rectTransform, 0, 160);
            Text contexto = CrearTexto("Contexto", superior.transform, "GUIADO / Maniobra Estándar", 0, 0, 0, 48, 24);
            EstirarHorizontal(contexto.rectTransform, 16, 48, 28, 620);
            Text puntaje = CrearTexto("Puntaje", superior.transform, "PUNTAJE  100/100", 0, 0, 280, 48, 26, EstiloHud.Acento);
            puntaje.rectTransform.anchorMin = puntaje.rectTransform.anchorMax = Vector2.one;
            puntaje.rectTransform.pivot = Vector2.one;
            puntaje.rectTransform.anchoredPosition = new Vector2(-312, -16);
            Text cronometro = CrearTexto("Cronometro", superior.transform, "TIEMPO  00:00", 0, 0, 256, 48, 26);
            cronometro.rectTransform.anchorMin = cronometro.rectTransform.anchorMax = Vector2.one;
            cronometro.rectTransform.pivot = Vector2.one;
            cronometro.rectTransform.anchoredPosition = new Vector2(-28, -16);

            Text[] checklist = new Text[5];
            string[] etiquetas = { "1. Corte", "2. Bloqueo", "3. Ausencia", "4. Tierra", "5. Delimitación" };
            Text? fases = null;
            for (int i = 0; i < checklist.Length; i++)
            {
                RectTransform paso = CrearRect("Regla_" + (i + 1), superior.transform, 24, 80, 0, 72);
                paso.anchorMin = new Vector2(i / 5f, 1);
                paso.anchorMax = new Vector2((i + 1) / 5f, 1);
                paso.sizeDelta = new Vector2(-48, 72);
                checklist[i] = CrearTexto("Estado", paso, "[--] " + etiquetas[i], 0, 0, 0, 32, 24,
                    EstiloHud.Secundario, TextAnchor.MiddleCenter);
                EstirarHorizontal(checklist[i].rectTransform, 0, 32);
                if (i == 2)
                {
                    fases = CrearTexto("Fases", paso, "L1 --  /  L2 --  /  L3 --", 0, 36, 0, 28, 22,
                        EstiloHud.Secundario, TextAnchor.MiddleCenter);
                    EstirarHorizontal(fases.rectTransform, 36, 28);
                }
            }

            Image inferior = CrearImagen("Franja_Inferior", pantalla, 0, 0, 0, 160, EstiloHud.Panel);
            inferior.rectTransform.anchorMin = Vector2.zero;
            inferior.rectTransform.anchorMax = Vector2.right;
            inferior.rectTransform.pivot = Vector2.zero;
            Image borde = CrearImagen("Borde_Feedback", inferior.transform, 24, 12, 4, 56, EstiloHud.Acento);
            Text feedback = CrearTexto("Feedback", inferior.transform, string.Empty, 0, 0, 0, 68, 24, EstiloHud.Acento,
                TextAnchor.MiddleLeft);
            EstirarHorizontal(feedback.rectTransform, 4, 68, 44, 28);
            RectTransform acciones = CrearRect("Acciones", inferior.transform, 0, 0, 1060, 56);
            acciones.anchorMin = acciones.anchorMax = new Vector2(0.5f, 0);
            acciones.pivot = new Vector2(0.5f, 0);
            acciones.anchoredPosition = new Vector2(0, 20);
            Button ayuda = CrearBoton("PedirAyuda", acciones, "Pedir Ayuda [H]", 0, 0, 260, 56, EstiloHud.Control);
            Button reportar = CrearBoton("Reportar", acciones, "Reportar Condición Insegura", 280, 0, 500, 56, EstiloHud.Control);
            Button reiniciar = CrearBoton("Reiniciar", acciones, "Reiniciar [R]", 800, 0, 260, 56, EstiloHud.Control);

            Image tarjeta = CrearImagen("Tarjeta_Ayuda", pantalla, 24, 192, 390, 580, EstiloHud.Panel);
            Text tituloAyuda = CrearTexto("Titulo", tarjeta.transform, string.Empty, 22, 24, 346, 100, 24, EstiloHud.Acento);
            tituloAyuda.fontStyle = FontStyle.Bold;
            Text instruccion = CrearTexto("Instruccion", tarjeta.transform, string.Empty, 22, 136, 346, 198, 22);
            Text fundamento = CrearTexto("Fundamento", tarjeta.transform, string.Empty, 22, 352, 346, 206, 22, EstiloHud.Secundario);
            tarjeta.gameObject.SetActive(false);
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

        private static void ConstruirGabinete(Transform padre, Material matGabinete)
        {
            GameObject gabinete = new GameObject("Gabinete_Electrico");
            gabinete.transform.SetParent(padre, false);

            // Pedestal inferior
            CrearPrimitivaVisual("Pedestal", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 0.20f, 0.08f), new Vector3(1.56f, 0.40f, 0.44f), matGabinete, true);
            // Panel trasero
            CrearPrimitivaVisual("Fondo_Gabinete", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 1.35f, 0.26f), new Vector3(1.60f, 1.90f, 0.08f), matGabinete, true);
            // Laterales
            CrearPrimitivaVisual("Lateral_Izquierdo", PrimitiveType.Cube, gabinete.transform, new Vector3(-0.78f, 1.35f, 0.06f), new Vector3(0.06f, 1.90f, 0.48f), matGabinete, true);
            CrearPrimitivaVisual("Lateral_Derecho", PrimitiveType.Cube, gabinete.transform, new Vector3(0.78f, 1.35f, 0.06f), new Vector3(0.06f, 1.90f, 0.48f), matGabinete, true);
            // Techo y base del compartimiento
            CrearPrimitivaVisual("Techo_Gabinete", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 2.28f, 0.06f), new Vector3(1.62f, 0.06f, 0.48f), matGabinete, true);
            CrearPrimitivaVisual("Base_Compartimiento", PrimitiveType.Cube, gabinete.transform, new Vector3(0f, 0.42f, 0.06f), new Vector3(1.62f, 0.06f, 0.48f), matGabinete, true);
        }

        private static Transform ConstruirSeccionadorPrincipal(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matBase,
            Material matPalanca)
        {
            GameObject seccionador = new GameObject("Regla1_SeccionadorPrincipal");
            seccionador.transform.SetParent(padre, false);
            seccionador.transform.position = new Vector3(-0.46f, 1.84f, 0.18f);

            BoxCollider collider = seccionador.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.08f);
            collider.size = new Vector3(0.26f, 0.34f, 0.24f);

            CrearPrimitivaVisual("Base_Seccionador", PrimitiveType.Cube, seccionador.transform, Vector3.zero, new Vector3(0.22f, 0.28f, 0.08f), matBase, false);

            GameObject pivote = new GameObject("Pivote_PalancaSeccionador");
            pivote.transform.SetParent(seccionador.transform, false);
            pivote.transform.localPosition = new Vector3(0f, 0f, -0.04f);
            pivote.transform.localEulerAngles = new Vector3(-35f, 0f, 0f);

            GameObject brazo = CrearPrimitivaVisual("Brazo_Palanca", PrimitiveType.Cube, pivote.transform, new Vector3(0f, 0f, -0.08f), new Vector3(0.05f, 0.05f, 0.16f), matPalanca, false);
            CrearPrimitivaVisual("Empuñadura_Palanca", PrimitiveType.Cube, pivote.transform, new Vector3(0f, 0f, -0.16f), new Vector3(0.16f, 0.05f, 0.04f), matPalanca, false);

            ConfigurarInteractuable(
                seccionador,
                TipoElementoTablero.SeccionadorPrincipal,
                controlador,
                interactionManager,
                brazo.GetComponent<Renderer>());

            return pivote.transform;
        }

        private static GameObject ConstruirBloqueoCandado(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matSoporte,
            Material matCandado,
            Material matTarjeta)
        {
            GameObject zonaBloqueo = new GameObject("Regla2_BloqueoCandado");
            zonaBloqueo.transform.SetParent(padre, false);
            zonaBloqueo.transform.position = new Vector3(-0.46f, 1.42f, 0.18f);

            BoxCollider collider = zonaBloqueo.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.05f);
            collider.size = new Vector3(0.24f, 0.24f, 0.18f);

            // Soporte siempre visible para que el operador pueda interactuar en cualquier momento.
            GameObject soporte = CrearPrimitivaVisual("Soporte_Portacandado", PrimitiveType.Cube, zonaBloqueo.transform, Vector3.zero, new Vector3(0.18f, 0.12f, 0.06f), matSoporte, false);

            // Visual activable al completar Regla 2
            GameObject visualCandado = new GameObject("Visual_CandadoYTarjeta");
            visualCandado.transform.SetParent(zonaBloqueo.transform, false);
            visualCandado.transform.localPosition = new Vector3(0f, -0.03f, -0.06f);

            CrearPrimitivaVisual("Arco_Candado", PrimitiveType.Cylinder, visualCandado.transform, new Vector3(0f, 0.045f, 0f), new Vector3(0.05f, 0.03f, 0.02f), matSoporte, false);
            CrearPrimitivaVisual("Cuerpo_Candado", PrimitiveType.Cube, visualCandado.transform, new Vector3(0f, -0.01f, 0f), new Vector3(0.08f, 0.09f, 0.04f), matCandado, false);
            CrearPrimitivaVisual("Tarjeta_PeligroNoOperar", PrimitiveType.Cube, visualCandado.transform, new Vector3(0.09f, -0.06f, 0f), new Vector3(0.09f, 0.14f, 0.01f), matTarjeta, false);
            visualCandado.SetActive(false);

            ConfigurarInteractuable(
                zonaBloqueo,
                TipoElementoTablero.BloqueoCandado,
                controlador,
                interactionManager,
                soporte.GetComponent<Renderer>());

            return visualCandado;
        }

        private static Renderer ConstruirPuntoMedicionFase(
            string nombre,
            TipoElementoTablero tipoElemento,
            Vector3 posicion,
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matBase,
            Material matIndicador)
        {
            GameObject punto = new GameObject(nombre);
            punto.transform.SetParent(padre, false);
            punto.transform.position = posicion;

            BoxCollider collider = punto.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.04f);
            collider.size = new Vector3(0.16f, 0.20f, 0.16f);

            CrearPrimitivaVisual("Base_Borne", PrimitiveType.Cube, punto.transform, Vector3.zero, new Vector3(0.12f, 0.14f, 0.06f), matBase, false);
            GameObject indicadorObj = CrearPrimitivaVisual("Indicador_LED", PrimitiveType.Sphere, punto.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.08f, 0.08f, 0.08f), matIndicador, false);
            Renderer indicadorRenderer = indicadorObj.GetComponent<Renderer>();

            ConfigurarInteractuable(
                punto,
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
            Material matCobre)
        {
            GameObject barrasRoot = new GameObject("BarrasColectoras_Trifasicas");
            barrasRoot.transform.SetParent(padre, false);
            barrasRoot.transform.position = new Vector3(0.28f, 1.36f, 0.17f);

            BoxCollider collider = barrasRoot.AddComponent<BoxCollider>();
            collider.center = Vector3.zero;
            collider.size = new Vector3(0.62f, 0.66f, 0.12f);

            GameObject barraL1 = CrearPrimitivaVisual("Barra_L1", PrimitiveType.Cube, barrasRoot.transform, new Vector3(-0.23f, 0f, 0f), new Vector3(0.07f, 0.62f, 0.04f), matCobre, false);
            GameObject barraL2 = CrearPrimitivaVisual("Barra_L2", PrimitiveType.Cube, barrasRoot.transform, new Vector3(0f, 0f, 0f), new Vector3(0.07f, 0.62f, 0.04f), matCobre, false);
            GameObject barraL3 = CrearPrimitivaVisual("Barra_L3", PrimitiveType.Cube, barrasRoot.transform, new Vector3(0.23f, 0f, 0f), new Vector3(0.07f, 0.62f, 0.04f), matCobre, false);

            Renderer rL1 = barraL1.GetComponent<Renderer>();
            Renderer rL2 = barraL2.GetComponent<Renderer>();
            Renderer rL3 = barraL3.GetComponent<Renderer>();

            ConfigurarInteractuable(
                barrasRoot,
                TipoElementoTablero.BarrasColectoras,
                controlador,
                interactionManager,
                rL2);

            return new Renderer[] { rL1, rL2, rL3 };
        }

        private static GameObject ConstruirPuestaATierra(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matSoporte,
            Material matVerdeTierra)
        {
            GameObject zonaTierra = new GameObject("Regla4_PinzasPuestaATierra");
            zonaTierra.transform.SetParent(padre, false);
            zonaTierra.transform.position = new Vector3(0.28f, 0.78f, 0.16f);

            BoxCollider collider = zonaTierra.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.04f);
            collider.size = new Vector3(0.62f, 0.22f, 0.18f);

            // Bornera de tierra siempre visible para poder interactuar.
            GameObject bornera = CrearPrimitivaVisual("Bornera_PuestaATierra", PrimitiveType.Cube, zonaTierra.transform, Vector3.zero, new Vector3(0.56f, 0.08f, 0.06f), matSoporte, false);

            // Visual activable al completar Regla 4
            GameObject visualPinzas = new GameObject("Visual_PinzasPuestaATierra");
            visualPinzas.transform.SetParent(zonaTierra.transform, false);
            visualPinzas.transform.localPosition = new Vector3(0f, 0.22f, -0.05f);

            // 3 pinzas conectadas en cortocircuito sobre L1, L2 y L3 + puente horizontal y bajada a tierra
            CrearPrimitivaVisual("Pinza_L1", PrimitiveType.Cube, visualPinzas.transform, new Vector3(-0.23f, 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.08f), matVerdeTierra, false);
            CrearPrimitivaVisual("Pinza_L2", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.08f), matVerdeTierra, false);
            CrearPrimitivaVisual("Pinza_L3", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0.23f, 0.12f, 0f), new Vector3(0.11f, 0.09f, 0.08f), matVerdeTierra, false);
            CrearPrimitivaVisual("Cable_Cortocircuito", PrimitiveType.Cube, visualPinzas.transform, new Vector3(0f, 0.04f, -0.02f), new Vector3(0.52f, 0.03f, 0.03f), matVerdeTierra, false);
            CrearPrimitivaVisual("Cable_BajadaTierra", PrimitiveType.Cylinder, visualPinzas.transform, new Vector3(0f, -0.08f, -0.02f), new Vector3(0.03f, 0.14f, 0.03f), matVerdeTierra, false);
            visualPinzas.SetActive(false);

            ConfigurarInteractuable(
                zonaTierra,
                TipoElementoTablero.PinzasPuestaATierra,
                controlador,
                interactionManager,
                bornera.GetComponent<Renderer>());

            return visualPinzas;
        }

        private static GameObject ConstruirValladoSeguridad(
            Transform padre,
            SimuladorTableroController controlador,
            XRInteractionManager interactionManager,
            Material matSoporte,
            Material matVallado,
            Material matCartel)
        {
            GameObject zonaVallado = new GameObject("Regla5_ValladoSeguridad");
            zonaVallado.transform.SetParent(padre, false);
            zonaVallado.transform.position = new Vector3(-0.46f, 0.78f, 0.16f);

            BoxCollider collider = zonaVallado.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0f, -0.04f);
            collider.size = new Vector3(0.26f, 0.22f, 0.18f);

            // Estación de activación del vallado siempre visible en el tablero
            GameObject estacion = CrearPrimitivaVisual("Estacion_ValladoZona", PrimitiveType.Cube, zonaVallado.transform, Vector3.zero, new Vector3(0.22f, 0.14f, 0.06f), matSoporte, false);

            // Perímetro 3D activable alrededor del tablero al completar Regla 5
            GameObject visualVallado = new GameObject("Visual_ValladoSeguridad");
            visualVallado.transform.SetParent(padre, false);
            visualVallado.transform.position = Vector3.zero;

            // 4 postes perimetrales
            CrearPrimitivaVisual("Poste_Izq_Frente", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(-1.15f, 0.48f, -0.90f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);
            CrearPrimitivaVisual("Poste_Der_Frente", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(1.15f, 0.48f, -0.90f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);
            CrearPrimitivaVisual("Poste_Izq_Fondo", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(-1.15f, 0.48f, 0.35f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);
            CrearPrimitivaVisual("Poste_Der_Fondo", PrimitiveType.Cylinder, visualVallado.transform, new Vector3(1.15f, 0.48f, 0.35f), new Vector3(0.06f, 0.48f, 0.06f), matVallado, false);

            // Cintas/barandas laterales y frontales bajas (sin bloquear el raycast al tablero)
            CrearPrimitivaVisual("Baranda_Izquierda", PrimitiveType.Cube, visualVallado.transform, new Vector3(-1.15f, 0.78f, -0.275f), new Vector3(0.03f, 0.06f, 1.25f), matVallado, false);
            CrearPrimitivaVisual("Baranda_Derecha", PrimitiveType.Cube, visualVallado.transform, new Vector3(1.15f, 0.78f, -0.275f), new Vector3(0.03f, 0.06f, 1.25f), matVallado, false);
            CrearPrimitivaVisual("Baranda_Frente_Izq", PrimitiveType.Cube, visualVallado.transform, new Vector3(-0.80f, 0.78f, -0.90f), new Vector3(0.70f, 0.06f, 0.03f), matVallado, false);
            CrearPrimitivaVisual("Baranda_Frente_Der", PrimitiveType.Cube, visualVallado.transform, new Vector3(0.80f, 0.78f, -0.90f), new Vector3(0.70f, 0.06f, 0.03f), matVallado, false);

            // Cartel de "Zona Segura de Trabajo"
            CrearPrimitivaVisual("Cartel_ZonaSegura", PrimitiveType.Cube, visualVallado.transform, new Vector3(1.15f, 1.05f, -0.90f), new Vector3(0.38f, 0.24f, 0.02f), matCartel, false);

            visualVallado.SetActive(false);

            ConfigurarInteractuable(
                zonaVallado,
                TipoElementoTablero.ValladoSeguridad,
                controlador,
                interactionManager,
                estacion.GetComponent<Renderer>());

            return visualVallado;
        }

        private static void ConfigurarInteractuable(
            GameObject objeto,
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

            SerializedObject serialized = new SerializedObject(componente);
            serialized.FindProperty("_tipoElemento").enumValueIndex = (int)tipoElemento;
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.FindProperty("_rendererObjetivo").objectReferenceValue = rendererObjetivo;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
            SimuladorTableroController controlador)
        {
            SerializedObject serialized = new SerializedObject(interactor);
            serialized.FindProperty("_camara").objectReferenceValue = camara;
            serialized.FindProperty("_controlador").objectReferenceValue = controlador;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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

        private static void AsegurarCarpetaMateriales()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }

            if (!AssetDatabase.IsValidFolder("Assets/_Project/Materials"))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Materials");
            }

            if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Materials", "TableroGreybox");
            }
        }

        private static Material ObtenerOCrearMaterialUrp(string nombreArchivo, Color colorBase, float metallic, float smoothness)
        {
            string rutaAsset = CarpetaMateriales + "/" + nombreArchivo + ".mat";
            Shader? shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new global::System.InvalidOperationException(
                    "No se encontró el shader 'Universal Render Pipeline/Lit'. Verificá la configuración de URP.");
            }

            Material? existente = AssetDatabase.LoadAssetAtPath<Material>(rutaAsset);
            if (existente != null)
            {
                existente.shader = shader;
                existente.enableInstancing = true;
                existente.EnableKeyword("_EMISSION");
                EditorUtility.SetDirty(existente);
                return existente;
            }

            Material material = new Material(shader);
            material.name = nombreArchivo;
            material.enableInstancing = true;

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", colorBase);
            }
            else if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", colorBase);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            // Habilitar keyword _EMISSION para soportar resaltado por MaterialPropertyBlock en URP sin clonar materiales.
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor"))
            {
                material.SetColor("_EmissionColor", Color.black);
            }

            AssetDatabase.CreateAsset(material, rutaAsset);
            return material;
        }
    }
}
