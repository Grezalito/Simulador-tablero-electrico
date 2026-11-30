#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Object = UnityEngine.Object;
using TableroSimulador.Presentation.MenuPrincipal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Generador idempotente del Menú Principal Unificado (<c>Assets/_Project/Scenes/MenuPrincipal.unity</c>).
    /// Estética editorial industrial oscura (#11151D fondo, #1B2230 tarjetas, #C84B31 acento terracota, LegacyRuntime.ttf),
    /// Canvas ScreenSpaceCamera 1920x1080 (compatible con Game View, Build Windows x64 y Unity_Camera_Capture),
    /// generación de plantillas JSON de ejemplo y registro automático de las 3 escenas en Build Settings.
    /// </summary>
    public static class GeneradorMenuPrincipalEditor
    {
        private const string RutaEscenaMenu = CompiladorBuildWindowsEditor.RutaEscenaMenu;
        private const string NombreRaizEscena = "MenuPrincipal_Escena";

        private static readonly Color ColorFondo = new Color(0.067f, 0.082f, 0.114f, 1f);        // #11151D
        private static readonly Color ColorTarjeta = new Color(0.106f, 0.133f, 0.188f, 1f);      // #1B2230
        private static readonly Color ColorPanelInterno = new Color(0.078f, 0.102f, 0.145f, 1f); // #141A25
        private static readonly Color ColorBorde = new Color(0.169f, 0.208f, 0.282f, 1f);        // #2B3548
        private static readonly Color ColorTerracota = new Color(0.784f, 0.294f, 0.192f, 1f);    // #C84B31
        private static readonly Color ColorAmbarMod2 = new Color(0.831f, 0.541f, 0.165f, 1f);    // #D48A2A
        private static readonly Color ColorBotonMod2 = new Color(0.680f, 0.420f, 0.120f, 1f);
        private static readonly Color ColorBotonUtil = new Color(0.149f, 0.196f, 0.275f, 1f);    // #263246
        private static readonly Color ColorBotonSalir = new Color(0.290f, 0.145f, 0.165f, 1f);
        private static readonly Color ColorTexto = new Color(0.949f, 0.961f, 0.976f, 1f);        // #F2F5F9
        private static readonly Color ColorSecundario = new Color(0.604f, 0.659f, 0.741f, 1f);   // #9AA8BD
        private static readonly Color ColorPie = new Color(0.420f, 0.478f, 0.565f, 1f);
        private static readonly Color ColorPositivo = new Color(0.322f, 0.820f, 0.549f, 1f);     // #52D18C

        [MenuItem("Simulador/Construir Menú Principal")]
        public static void ConstruirMenuPrincipal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[GeneradorMenuPrincipalEditor] Construí el Menú Principal fuera de Play Mode.");
                return;
            }

            GeneradorPlantillasEjemploEditor.AsegurarPlantillasEjemplo();
            Scene escena = AsegurarEscenaMenuActiva();

            foreach (GameObject raizExistente in escena.GetRootGameObjects())
            {
                if (raizExistente.name == NombreRaizEscena
                    || raizExistente.name == "Main Camera"
                    || raizExistente.name == "Directional Light")
                {
                    Undo.DestroyObjectImmediate(raizExistente);
                }
            }

            GameObject raiz = new GameObject(NombreRaizEscena);
            Undo.RegisterCreatedObjectUndo(raiz, "Construir Menú Principal");

            Camera camara = ConstruirCamaraMenu(raiz.transform);
            AsegurarEventSystem(raiz.transform);
            ConstruirCanvasMenu(raiz.transform, camara);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, RutaEscenaMenu);

            CompiladorBuildWindowsEditor.ConfigurarBuildSettings();
            Selection.activeGameObject = raiz;

            Debug.Log("[GeneradorMenuPrincipalEditor] Escena Menú Principal guardada en " + RutaEscenaMenu + " y Build Settings configurados.");
        }

        private static Scene AsegurarEscenaMenuActiva()
        {
            string carpeta = Path.GetDirectoryName(RutaEscenaMenu) ?? "Assets/_Project/Scenes";
            if (!Directory.Exists(Path.GetFullPath(carpeta)))
            {
                Directory.CreateDirectory(Path.GetFullPath(carpeta));
                AssetDatabase.Refresh();
            }

            Scene activa = SceneManager.GetActiveScene();
            if (string.Equals(activa.path, RutaEscenaMenu, StringComparison.OrdinalIgnoreCase))
            {
                return activa;
            }

            if (File.Exists(Path.GetFullPath(RutaEscenaMenu)))
            {
                return EditorSceneManager.OpenScene(RutaEscenaMenu, OpenSceneMode.Single);
            }

            Scene nueva = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(nueva, RutaEscenaMenu);
            return nueva;
        }

        private static Camera ConstruirCamaraMenu(Transform padre)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(padre, false);
            camObj.transform.localPosition = new Vector3(0f, 0f, -10f);

            Camera cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColorFondo;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.cullingMask = ~0;

            UniversalAdditionalCameraData urpCam = camObj.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = false;
            return cam;
        }

        private static void ConstruirCanvasMenu(Transform padre, Camera camara)
        {
            RectTransform canvasRect = CrearRect("Canvas_MenuPrincipal", padre, 0, 0, 0, 0);
            Canvas canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camara;
            canvas.planeDistance = 1f;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();

            MenuPrincipalController ctrl = canvasRect.gameObject.AddComponent<MenuPrincipalController>();

            // Fondo base editorial oscuro (#11151D)
            Image fondo = CrearImagen("Fondo_Menu", canvasRect, 0, 0, 0, 0, ColorFondo);
            EstirarRect(fondo.rectTransform);
            fondo.raycastTarget = false;

            // Franja superior terracota de precisión (6 px)
            Image franjaTop = CrearImagen("Franja_AcentoSuperior", canvasRect, 0, 0, 0, 6, ColorTerracota);
            EstirarHorizontal(franjaTop.rectTransform, 0, 6);
            franjaTop.raycastTarget = false;

            // Contenedor principal seguro 1920x1080 centrado
            RectTransform marco = CrearRect("Contenedor_Principal", canvasRect, 0, 0, 1920, 1080);
            CentrarRect(marco);

            // CABECERA (y = 54 .. 202)
            Text eyebrow = CrearTexto("Eyebrow_Edicion", marco,
                "EDICIÓN INSTITUCIONAL  ·  UNITY 6 URP / OPENXR READY",
                140, 56, 1180, 26, 15, ColorTerracota, TextAnchor.MiddleLeft);
            eyebrow.fontStyle = FontStyle.Bold;

            Text titulo = CrearTexto("Titulo_Simulador", marco,
                "SIMULADOR ELÉCTRICO AR",
                140, 84, 1180, 58, 46, ColorTexto, TextAnchor.MiddleLeft);
            titulo.fontStyle = FontStyle.Bold;

            CrearTexto("Subtitulo_Normativa", marco,
                "Capacitación Técnica y Seguridad Eléctrica · AEA 90364 / IRAM 2183 / Ley 19.587",
                140, 146, 1220, 32, 20, ColorSecundario, TextAnchor.MiddleLeft);

            // Placa de estado derecha en cabecera
            Image placaEstado = CrearImagen("Placa_EstadoSistema", marco, 1400, 82, 380, 92, ColorTarjeta);
            placaEstado.raycastTarget = false;
            CrearImagen("Borde_PlacaEstado", placaEstado.transform, 0, 0, 5, 92, ColorPositivo).raycastTarget = false;
            Text lblPlacaSup = CrearTexto("Placa_Sup", placaEstado.transform,
                "TELEMETRÍA JSON v1.0 · OFFLINE",
                20, 16, 344, 26, 15, ColorPositivo, TextAnchor.MiddleLeft);
            lblPlacaSup.fontStyle = FontStyle.Bold;
            CrearTexto("Placa_Inf", placaEstado.transform,
                "2 Módulos Activos · Desktop x64 & Quest",
                20, 48, 344, 26, 15, ColorSecundario, TextAnchor.MiddleLeft);

            // Línea divisoria sutil
            CrearImagen("Divisor_Cabecera", marco, 140, 202, 1640, 2, ColorBorde).raycastTarget = false;

            // TARJETA 1 — MÓDULO 1 (220 V ~ 50 Hz)
            Button btnModulo1 = ConstruirTarjetaModulo(
                marco,
                "Tarjeta_Modulo1_220V",
                140,
                234,
                796,
                570,
                ColorTerracota,
                ColorTerracota,
                "MÓDULO 01  ·  BAJA TENSIÓN MONOFÁSICA",
                "Tablero Monofásico 220 V ~ 50 Hz\nTaller y Escuelas Técnicas",
                "Entrenamiento práctico de obra completa en riel DIN con cableado AEA 90364, multímetro digital, pinza amperométrica y diagnóstico de fallas reales.",
                "• 9 niveles progresivos + Cableado AEA + Pinza Amperométrica: Obra 1B en 3 etapas, protecciones y 5 fallas reales.\n\n" +
                "• Física real: Corriente (Kirchhoff), curva de sobrecarga térmica progresiva, cortocircuito, fuga 30 mA y neutro cortado.\n\n" +
                "• Plantillas JSON institucionales y exportación de Radiografía de Obra AI-Ready + Telemetría JSON v1.0.\n\n" +
                "• Validación positiva en vivo (✓), Panel de Cargas [C], Flujo 220 V y Mini Unifilar AEA.",
                "Ingresar a Módulo 1");

            // TARJETA 2 — MÓDULO 2 (380 V · 5 Reglas de Oro)
            Button btnModulo2 = ConstruirTarjetaModulo(
                marco,
                "Tarjeta_Modulo2_380V",
                984,
                234,
                796,
                570,
                ColorAmbarMod2,
                ColorBotonMod2,
                "MÓDULO 02  ·  SEGURIDAD INDUSTRIAL TRIFÁSICA",
                "Seguridad Industrial 380 V ~ 50 Hz\n5 Reglas de Oro y Protocolo LOTO",
                "Procedimiento completo de consignación eléctrica trifásica para trabajo sin tensión en tablero industrial, bajo criterios AEA 90364 y Ley 19.587.",
                "• 5 Reglas de Oro: Corte efectivo, bloqueo LOTO, verificación 0 V, PAT y señalización.\n\n" +
                "• Escenarios: Maniobra Estándar y Falla de Retorno de Tensión en fase L2.\n\n" +
                "• Código IRAM 10005 (L1 Marrón, L2 Negro, L3 Rojo, PE Verde-Amarillo) con detector 3D.\n\n" +
                "• Evaluación por 4 dimensiones y exportación de telemetría JSON v1.0.",
                "Ingresar a Módulo 2");

            // BARRA INFERIOR DE UTILIDADES (y = 836 .. 948)
            Image barraUtil = CrearImagen("Barra_Utilidades", marco, 140, 836, 1640, 112, ColorTarjeta);
            CrearImagen("Borde_BarraUtil", barraUtil.transform, 0, 0, 1640, 2, ColorBorde).raycastTarget = false;

            Text txtPlantillas = CrearTexto("Texto_EstadoPlantillas", barraUtil.transform,
                "Plantillas institucionales detectadas: 2 (listas para usar en Módulo 1)",
                28, 20, 680, 32, 18, ColorPositivo, TextAnchor.MiddleLeft);
            txtPlantillas.fontStyle = FontStyle.Bold;

            Text txtFeedback = CrearTexto("Texto_FeedbackMenu", barraUtil.transform,
                "Sumá archivos .json en PlantillasEscenarios para crear exámenes propios de tu escuela o taller.",
                28, 58, 680, 36, 15, ColorSecundario, TextAnchor.MiddleLeft);

            Button btnPlantillas = CrearBoton("Boton_CarpetaPlantillas", barraUtil.transform, "Carpeta Plantillas (.json)", 736, 27, 312, 58, ColorBotonUtil);
            btnPlantillas.GetComponentInChildren<Text>(true).fontSize = 18;

            Button btnTelemetria = CrearBoton("Boton_CarpetaTelemetria", barraUtil.transform, "Carpeta Telemetría (JSON v1.0)", 1064, 27, 340, 58, ColorBotonUtil);
            btnTelemetria.GetComponentInChildren<Text>(true).fontSize = 18;

            Button btnSalir = CrearBoton("Boton_Salir", barraUtil.transform, "Salir", 1420, 27, 192, 58, ColorBotonSalir);
            Text txtSalir = btnSalir.GetComponentInChildren<Text>(true);
            txtSalir.fontSize = 18;
            txtSalir.fontStyle = FontStyle.Bold;

            // Pie discreto
            CrearTexto("Pie_Version", marco,
                "Simulador Eléctrico AR · Normativa AEA 90364 / IRAM 2183 / Ley 19.587 · Compilación Desktop Windows x64 & Meta Quest OpenXR",
                140, 968, 1640, 28, 14, ColorPie, TextAnchor.MiddleCenter);

            // Cablear referencias serializadas
            SerializedObject ser = new SerializedObject(ctrl);
            ser.FindProperty("_botonModulo1").objectReferenceValue = btnModulo1;
            ser.FindProperty("_botonModulo2").objectReferenceValue = btnModulo2;
            ser.FindProperty("_botonCarpetaPlantillas").objectReferenceValue = btnPlantillas;
            ser.FindProperty("_botonCarpetaTelemetria").objectReferenceValue = btnTelemetria;
            ser.FindProperty("_botonSalir").objectReferenceValue = btnSalir;
            ser.FindProperty("_textoEstadoPlantillas").objectReferenceValue = txtPlantillas;
            ser.FindProperty("_textoFeedbackMenu").objectReferenceValue = txtFeedback;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Button ConstruirTarjetaModulo(
            Transform padre,
            string nombre,
            float x,
            float y,
            float w,
            float h,
            Color colorAcento,
            Color colorBoton,
            string eyebrow,
            string titulo,
            string resumen,
            string listaPuntos,
            string textoBoton)
        {
            // Borde exterior sutil (1 px) + tarjeta interior #1B2230
            Image marcoExt = CrearImagen(nombre + "_Marco", padre, x - 1, y - 1, w + 2, h + 2, ColorBorde);
            marcoExt.raycastTarget = false;

            Image tarjeta = CrearImagen(nombre, padre, x, y, w, h, ColorTarjeta);
            CrearImagen("Franja_Acento", tarjeta.transform, 0, 0, w, 6, colorAcento).raycastTarget = false;

            Text lblEye = CrearTexto("Eyebrow", tarjeta.transform, eyebrow, 40, 28, w - 80, 24, 15, colorAcento, TextAnchor.MiddleLeft);
            lblEye.fontStyle = FontStyle.Bold;

            Text lblTit = CrearTexto("Titulo", tarjeta.transform, titulo, 40, 62, w - 80, 76, 28, ColorTexto, TextAnchor.UpperLeft);
            lblTit.fontStyle = FontStyle.Bold;

            CrearTexto("Resumen", tarjeta.transform, resumen, 40, 148, w - 80, 76, 17, ColorSecundario, TextAnchor.UpperLeft);

            Image cajaSpecs = CrearImagen("Caja_Especificaciones", tarjeta.transform, 40, 238, w - 80, 214, ColorPanelInterno);
            cajaSpecs.raycastTarget = false;
            CrearImagen("Borde_Specs", cajaSpecs.transform, 0, 0, 4, 214, colorAcento).raycastTarget = false;

            CrearTexto("Lista_Especificaciones", cajaSpecs.transform, listaPuntos, 22, 18, w - 122, 182, 16, ColorTexto, TextAnchor.UpperLeft);

            Button btn = CrearBoton("Boton_" + nombre, tarjeta.transform, textoBoton, 40, 478, w - 80, 62, colorBoton);
            Text txtBtn = btn.GetComponentInChildren<Text>(true);
            txtBtn.fontSize = 22;
            txtBtn.fontStyle = FontStyle.Bold;
            txtBtn.color = Color.white;
            return btn;
        }

        private static void AsegurarEventSystem(Transform padre)
        {
            GameObject o = new GameObject("EventSystem");
            o.transform.SetParent(padre, false);
            EventSystem sis = o.AddComponent<EventSystem>();
            InputSystemUIInputModule uiMod = o.AddComponent<InputSystemUIInputModule>();

            InputActionAsset? asset = BuscarAssetUiPersistido();
            if (asset != null)
            {
                CablearReferenciasUi(uiMod, asset);
            }

            uiMod.enabled = true;
            sis.enabled = true;
        }

        private static InputActionAsset? BuscarAssetUiPersistido()
        {
            InputActionAsset? asset = InputSystem.actions;
            if (asset != null && asset.FindActionMap("UI") != null && AssetDatabase.Contains(asset)) return asset;

            string[] rutas = new string[]
            {
                "Assets/InputSystem_Actions.inputactions",
                "Packages/com.unity.inputsystem/InputSystem/Plugins/PlayerInput/DefaultInputActions.inputactions"
            };
            for (int i = 0; i < rutas.Length; i++)
            {
                asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(rutas[i]);
                if (asset != null && asset.FindActionMap("UI") != null) return asset;
            }
            return null;
        }

        private static void CablearReferenciasUi(InputSystemUIInputModule modulo, InputActionAsset asset)
        {
            SerializedObject ser = new SerializedObject(modulo);
            ser.FindProperty("m_ActionsAsset").objectReferenceValue = asset;
            ser.ApplyModifiedPropertiesWithoutUndo();

            string ruta = AssetDatabase.GetAssetPath(asset);
            Object[] objs = AssetDatabase.LoadAllAssetsAtPath(ruta);
            Dictionary<string, InputActionReference> refs = new Dictionary<string, InputActionReference>();
            foreach (Object o in objs)
            {
                InputActionReference? r = o as InputActionReference;
                if (r == null || r.action == null) continue;
                string mapa = r.action.actionMap != null ? r.action.actionMap.name : string.Empty;
                refs[mapa + "/" + r.action.name] = r;
            }

            AsignarRefUi(ser, "m_PointAction", refs, "UI/Point");
            AsignarRefUi(ser, "m_MoveAction", refs, "UI/Navigate", "UI/Move");
            AsignarRefUi(ser, "m_LeftClickAction", refs, "UI/Click", "UI/LeftClick");
            AsignarRefUi(ser, "m_MiddleClickAction", refs, "UI/MiddleClick");
            AsignarRefUi(ser, "m_RightClickAction", refs, "UI/RightClick");
            AsignarRefUi(ser, "m_ScrollWheelAction", refs, "UI/ScrollWheel");
            AsignarRefUi(ser, "m_SubmitAction", refs, "UI/Submit");
            AsignarRefUi(ser, "m_CancelAction", refs, "UI/Cancel");
            AsignarRefUi(ser, "m_TrackedDevicePositionAction", refs, "UI/TrackedDevicePosition");
            AsignarRefUi(ser, "m_TrackedDeviceOrientationAction", refs, "UI/TrackedDeviceOrientation");
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AsignarRefUi(SerializedObject ser, string prop, Dictionary<string, InputActionReference> refs, string principal, string? alt = null)
        {
            if (refs.TryGetValue(principal, out InputActionReference? r)
                || (alt != null && refs.TryGetValue(alt, out r)))
            {
                ser.FindProperty(prop).objectReferenceValue = r;
            }
        }

        private static RectTransform CrearRect(string nombre, Transform padre, float x, float y, float w, float h)
        {
            GameObject o = new GameObject(nombre, typeof(RectTransform));
            o.layer = LayerMask.NameToLayer("UI");
            RectTransform r = (RectTransform)o.transform;
            r.SetParent(padre, false);
            r.anchorMin = r.anchorMax = new Vector2(0, 1);
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private static void EstirarRect(RectTransform r, float l = 0, float t = 0, float ri = 0, float b = 0)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b);
            r.offsetMax = new Vector2(-ri, -t);
        }

        private static void EstirarHorizontal(RectTransform r, float arriba, float alto)
        {
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(0, -arriba);
            r.sizeDelta = new Vector2(0, alto);
        }

        private static void CentrarRect(RectTransform r)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = Vector2.zero;
        }

        private static Image CrearImagen(string nombre, Transform padre, float x, float y, float w, float h, Color color)
        {
            Image img = CrearRect(nombre, padre, x, y, w, h).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        private static Text CrearTexto(string nombre, Transform padre, string contenido, float x, float y, float w, float h, int fontSize, Color color, TextAnchor align)
        {
            Text txt = CrearRect(nombre, padre, x, y, w, h).gameObject.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.supportRichText = false;
            txt.raycastTarget = false;
            txt.text = contenido;
            return txt;
        }

        private static Button CrearBoton(string nombre, Transform padre, string etiqueta, float x, float y, float w, float h, Color color)
        {
            Image img = CrearImagen(nombre, padre, x, y, w, h, color);
            Button btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = ColorBlock.defaultColorBlock;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.16f, 1.16f, 1.16f, 1f);
            cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            btn.colors = cb;
            Text txt = CrearTexto("Etiqueta", img.transform, etiqueta, 0, 0, 0, 0, 20, ColorTexto, TextAnchor.MiddleCenter);
            EstirarRect(txt.rectTransform, 12, 4, 12, 4);
            return btn;
        }
    }
}
