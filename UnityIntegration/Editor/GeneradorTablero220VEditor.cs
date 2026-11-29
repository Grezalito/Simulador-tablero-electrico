#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Object = UnityEngine.Object;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Monofasico220V;
using TableroSimulador.Presentation;
using TableroSimulador.Presentation.Monofasico220V;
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
    /// Generador idempotente del Módulo 1: Tablero Seccional Monofásico 220 V ~ 50 Hz ("Solo el Tablero" MR-Ready).
    /// Opera exclusivamente sobre <c>Assets/_Project/Scenes/TableroMonofasico220V.unity</c> sin tocar el Módulo 2.
    /// </summary>
    public static class GeneradorTablero220VEditor
    {
        private const string RutaEscenaModulo1 = "Assets/_Project/Scenes/TableroMonofasico220V.unity";
        private const string NombreRaizEscena = "TableroMonofasico220V_Escena";
        private const string CarpetaTexturas = "Assets/_Project/Generated/Textures";
        private const string CarpetaMateriales = "Assets/_Project/Generated/Materials";

        private static readonly Color ColorFondoMR = new Color(0.071f, 0.086f, 0.118f, 1f); // #12161E
        private static readonly Color ColorNeutroCeleste = new Color(0.11f, 0.56f, 0.88f, 1f); // IRAM 2183 Celeste
        private static readonly Color ColorFaseMarron = new Color(0.48f, 0.24f, 0.10f, 1f); // IRAM 2183 Marrón
        private static readonly Color ColorPlasticoDin = new Color(0.86f, 0.88f, 0.90f, 1f);
        private static readonly Color ColorBroncePE = new Color(0.80f, 0.64f, 0.26f, 1f);

        private sealed class Materiales220V
        {
            public Material PlasticoDin = null!;
            public Material PalancaOscura = null!;
            public Material BotonTestAzul = null!;
            public Material FaseMarron = null!;
            public Material NeutroCeleste = null!;
            public Material TierraPE = null!;
            public Material BroncePE = null!;
            public Material TornilloMetal = null!;
            public Material VentanaEstado = null!;
            public Material TestigoCarga = null!;
            public Material PadContacto = null!;
            public Material PuntaNegra = null!;
            public Material PuntaRoja = null!;
            public Material[] CaratulasDin = new Material[5];
        }

        [MenuItem("Simulador/Construir Escena Módulo 1 (Tablero 220V)")]
        public static void ConstruirEscenaTablero220V()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[GeneradorTablero220VEditor] Construí la escena fuera de Play Mode.");
                return;
            }

            Scene escena = AsegurarEscenaModulo1Activa();

            // Reutilizar ReflectionProbe para evitar NRE interno de URP 17 al destruir/recrear en el mismo MenuItem.
            ReflectionProbe? probeReutilizable = BuscarEnEscena<ReflectionProbe>(escena, true);
            if (probeReutilizable != null)
            {
                probeReutilizable.transform.SetParent(null, true);
            }

            foreach (GameObject raizExistente in escena.GetRootGameObjects())
            {
                if (raizExistente.name == NombreRaizEscena
                    || raizExistente.name == "Main Camera"
                    || raizExistente.name == "Directional Light")
                {
                    Undo.DestroyObjectImmediate(raizExistente);
                }
            }

            AssetsIndustrialesGenerados assetsBase = GeneradorAssetsIndustrialesEditor.GenerarTodo();
            Materiales220V mats220 = GenerarMateriales220V(assetsBase);

            GameObject raiz = new GameObject(NombreRaizEscena);
            Undo.RegisterCreatedObjectUndo(raiz, "Construir Escena Módulo 1 (Tablero 220V)");

            // 1. XRInteractionManager (XRI 3.x)
            XRInteractionManager xrManager = AsegurarXRInteractionManager(raiz.transform);

            // 2. Iluminación de Estudio + HDRI solo para reflejos + PostProcess + ReflectionProbe (CERO paredes, CERO piso)
            ConstruirIluminacionEstudioMR(raiz.transform, assetsBase, probeReutilizable);

            // 3. Controlador central, Feedback visual, Audio y VFX
            GameObject managerObj = new GameObject("Simulador220V_Manager");
            managerObj.transform.SetParent(raiz.transform, false);
            ExportadorTelemetriaLocal exportador = managerObj.AddComponent<ExportadorTelemetriaLocal>();
            TableroMonofasicoController controlador = managerObj.AddComponent<TableroMonofasicoController>();
            FeedbackVisualTablero220V feedbackVisual = managerObj.AddComponent<FeedbackVisualTablero220V>();
            EfectoAccidente220V efectoAccidente = managerObj.AddComponent<EfectoAccidente220V>();
            AudioFeedback220V audioFeedback = ConstruirAudioFeedback220V(managerObj, controlador);

            // 4. Hardware 3D "Solo el Tablero": Gabinete, 5 Módulos DIN, 21 Bornes, Cableado IRAM 2183 y 3 Testigos
            GameObject tableroRoot = new GameObject("TableroSeccional_220V");
            tableroRoot.transform.SetParent(raiz.transform, false);

            ConstruirGabinete220V(tableroRoot.transform, assetsBase, mats220);

            Transform[] pivotesPalancas = new Transform[5];
            Renderer[] ventanasEstado = new Renderer[5];
            Transform[] puntosBornes = new Transform[21];
            Transform? botonTestVisual = null;
            Text? textoEstadoDiferencial = null;

            float[] posicionesX = new float[] { -0.20f, -0.10f, 0.00f, 0.10f, 0.20f };
            string[] titulosCortos = new string[]
            {
                "PIA GENERAL\nC25 · 230V~",
                "DIFERENCIAL\n40A · 30mA",
                "C1 LUCES\nC10",
                "C2 TOMAS\nC16",
                "C3 TALLER\nC20"
            };

            for (int i = 0; i < 5; i++)
            {
                ModuloTablero220V mod = (ModuloTablero220V)i;
                ConstruirModuloDIN(
                    tableroRoot.transform,
                    mod,
                    new Vector3(posicionesX[i], 1.335f, -0.005f),
                    titulosCortos[i],
                    mats220,
                    assetsBase,
                    controlador,
                    xrManager,
                    out pivotesPalancas[i],
                    out ventanasEstado[i],
                    out Transform? btnTest,
                    out Text? txtEstadoDiff,
                    puntosBornes);

                if (btnTest != null) botonTestVisual = btnTest;
                if (txtEstadoDiff != null) textoEstadoDiferencial = txtEstadoDiff;
            }

            // Barra PE inferior (Borne 21)
            puntosBornes[(int)BorneMonofasicoId.BarraPE] = ConstruirBarraPE(
                tableroRoot.transform,
                mats220,
                controlador,
                xrManager);

            // Barra de 3 Testigos de Carga en la base del gabinete
            ConstruirBarraTestigosCarga(
                tableroRoot.transform,
                assetsBase,
                mats220,
                out Renderer testigoC1,
                out Renderer testigoC2,
                out Renderer testigoC3,
                out Text textoEstadoC1,
                out Text textoEstadoC2,
                out Text textoEstadoC3);

            // Cableado IRAM 2183 visible y prolijo (Marrón L, Celeste N, Verde-Amarillo PE)
            ConstruirCableadoIRAM2183(tableroRoot.transform, posicionesX, mats220);

            // Puntas 3D y cables del Multímetro (Negra cocodrilo + Roja)
            ConstruirPuntas3D(
                tableroRoot.transform,
                mats220,
                out Transform puntaNegra3D,
                out Transform puntaRoja3D,
                out LineRenderer cablePuntaNegra,
                out LineRenderer cablePuntaRoja);

            // VFX Arco Eléctrico / Chispazo Fusible
            ConstruirVfx220V(tableroRoot.transform, assetsBase, out ParticleSystem psChispas, out ParticleSystem psHumo, out Light luzArco);

            // 5. Cámara Principal MR-Ready + DesktopInteractor220V + CamaraInspeccion220V
            Camera camara = ConstruirCamaraMR(raiz.transform);
            DesktopInteractor220V interactor = camara.gameObject.AddComponent<DesktopInteractor220V>();
            CamaraInspeccion220V camInspeccion = camara.gameObject.AddComponent<CamaraInspeccion220V>();

            // 6. EventSystem y HUD uGUI (LegacyRuntime.ttf)
            AsegurarEventSystem(raiz.transform);
            Tablero220VHudController hud = ConstruirHud220V(raiz.transform, controlador, interactor, audioFeedback, out Image flashHud);

            // 7. Cablear todas las referencias serializadas
            CablearControlador(controlador, exportador);
            CablearFeedbackVisual(
                feedbackVisual,
                controlador,
                pivotesPalancas,
                ventanasEstado,
                botonTestVisual,
                textoEstadoDiferencial,
                testigoC1,
                testigoC2,
                testigoC3,
                textoEstadoC1,
                textoEstadoC2,
                textoEstadoC3,
                puntosBornes,
                puntaNegra3D,
                puntaRoja3D,
                cablePuntaNegra,
                cablePuntaRoja);
            CablearInteractorYCamara(interactor, camInspeccion, camara, controlador, audioFeedback, hud);
            CablearEfectoAccidente(efectoAccidente, controlador, psChispas, psHumo, luzArco, camara.transform, flashHud);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(escena);
            EditorSceneManager.SaveScene(escena, RutaEscenaModulo1);
            Selection.activeGameObject = raiz;

            Debug.Log("[GeneradorTablero220VEditor] Escena Módulo 1 (Tablero Monofásico 220V MR-Ready) construida y guardada en " + RutaEscenaModulo1);
        }

        private static Scene AsegurarEscenaModulo1Activa()
        {
            string carpetaEscenas = Path.GetDirectoryName(RutaEscenaModulo1) ?? "Assets/_Project/Scenes";
            if (!Directory.Exists(Path.GetFullPath(carpetaEscenas)))
            {
                Directory.CreateDirectory(Path.GetFullPath(carpetaEscenas));
                AssetDatabase.Refresh();
            }

            Scene activa = SceneManager.GetActiveScene();
            if (string.Equals(activa.path, RutaEscenaModulo1, StringComparison.OrdinalIgnoreCase))
            {
                return activa;
            }

            if (File.Exists(Path.GetFullPath(RutaEscenaModulo1)))
            {
                return EditorSceneManager.OpenScene(RutaEscenaModulo1, OpenSceneMode.Single);
            }

            Scene nueva = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(nueva, RutaEscenaModulo1);
            return nueva;
        }

        private static Materiales220V GenerarMateriales220V(AssetsIndustrialesGenerados assetsBase)
        {
            if (!Directory.Exists(Path.GetFullPath(CarpetaTexturas))) Directory.CreateDirectory(Path.GetFullPath(CarpetaTexturas));
            if (!Directory.Exists(Path.GetFullPath(CarpetaMateriales))) Directory.CreateDirectory(Path.GetFullPath(CarpetaMateriales));

            Shader shaderLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("No se encontró 'Universal Render Pipeline/Lit'.");

            Materiales220V m = new Materiales220V();
            m.PlasticoDin = CrearMaterialLit(shaderLit, "Mat220_PlasticoDIN", ColorPlasticoDin, 0.04f, 0.42f, null, Color.black);
            m.PalancaOscura = CrearMaterialLit(shaderLit, "Mat220_PalancaDIN", new Color(0.14f, 0.16f, 0.20f, 1f), 0.08f, 0.52f, null, Color.black);
            m.BotonTestAzul = CrearMaterialLit(shaderLit, "Mat220_BotonTestAzul", new Color(0.10f, 0.46f, 0.92f, 1f), 0.05f, 0.55f, null, new Color(0.02f, 0.08f, 0.18f, 1f));
            m.FaseMarron = CrearMaterialLit(shaderLit, "Mat220_FaseL_Marron", ColorFaseMarron, 0.06f, 0.48f, null, Color.black);
            m.NeutroCeleste = CrearMaterialLit(shaderLit, "Mat220_NeutroN_Celeste", ColorNeutroCeleste, 0.06f, 0.48f, null, Color.black);
            m.TierraPE = assetsBase.TierraPE;
            m.BroncePE = CrearMaterialLit(shaderLit, "Mat220_BroncePE", ColorBroncePE, 0.88f, 0.68f, null, Color.black);
            m.TornilloMetal = CrearMaterialLit(shaderLit, "Mat220_TornilloMetal", new Color(0.76f, 0.79f, 0.82f, 1f), 0.88f, 0.75f, null, Color.black);
            m.VentanaEstado = CrearMaterialLit(shaderLit, "Mat220_VentanaEstado", new Color(0.84f, 0.14f, 0.12f, 1f), 0.05f, 0.65f, null, new Color(0.25f, 0.04f, 0.04f, 1f));
            m.TestigoCarga = CrearMaterialLit(shaderLit, "Mat220_TestigoCarga", new Color(1.0f, 0.86f, 0.45f, 1f), 0.10f, 0.80f, null, new Color(2.2f, 1.7f, 0.55f, 1f));
            m.PadContacto = CrearMaterialLit(shaderLit, "Mat220_PadContactoTester", new Color(0.95f, 0.78f, 0.22f, 1f), 0.15f, 0.70f, null, new Color(0.45f, 0.35f, 0.08f, 1f));
            m.PuntaNegra = CrearMaterialLit(shaderLit, "Mat220_PuntaNegra", new Color(0.09f, 0.09f, 0.11f, 1f), 0.05f, 0.45f, null, Color.black);
            m.PuntaRoja = CrearMaterialLit(shaderLit, "Mat220_PuntaRoja", new Color(0.88f, 0.12f, 0.12f, 1f), 0.05f, 0.48f, null, new Color(0.18f, 0.02f, 0.02f, 1f));

            Color[] acentos = new Color[]
            {
                new Color(0.78f, 0.18f, 0.15f, 1f), // PIA General C25
                new Color(0.12f, 0.46f, 0.86f, 1f), // Diferencial 40A/30mA
                new Color(0.92f, 0.68f, 0.12f, 1f), // C1 Luces
                new Color(0.18f, 0.68f, 0.44f, 1f), // C2 Tomas
                new Color(0.56f, 0.34f, 0.82f, 1f)  // C3 Taller
            };

            string[] nombresTex = new string[]
            {
                "Tex_DIN220_PiaGeneral.png",
                "Tex_DIN220_Diferencial.png",
                "Tex_DIN220_C1Luces.png",
                "Tex_DIN220_C2Tomas.png",
                "Tex_DIN220_C3Taller.png"
            };

            for (int i = 0; i < 5; i++)
            {
                Texture2D tex = GenerarTexturaCaratulaDin512(nombresTex[i], acentos[i], i == 1);
                m.CaratulasDin[i] = CrearMaterialLit(shaderLit, "Mat220_Caratula_" + i, Color.white, 0.02f, 0.35f, tex, Color.black);
            }

            return m;
        }

        private static Texture2D GenerarTexturaCaratulaDin512(string archivo, Color colorBanda, bool esDiferencial)
        {
            string ruta = CarpetaTexturas + "/" + archivo;
            const int w = 512;
            const int h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pix = new Color[w * h];

            Color fondo = new Color(0.92f, 0.93f, 0.95f, 1f);
            Color borde = new Color(0.70f, 0.73f, 0.77f, 1f);
            Color linea = new Color(0.24f, 0.27f, 0.32f, 1f);
            Color bandaMarron = ColorFaseMarron;
            Color bandaCeleste = ColorNeutroCeleste;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = fondo;
                    // Borde perimetral
                    if (x < 8 || x >= w - 8 || y < 8 || y >= h - 8) c = borde;
                    // Banda superior de identificación de módulo
                    else if (y >= 420 && y < 492) c = colorBanda;
                    // Franjas L (izquierda marrón) y N (derecha celeste) arriba y abajo
                    else if ((y >= 492 && y < 504) || (y >= 8 && y < 22))
                    {
                        c = x < w / 2 ? bandaMarron : bandaCeleste;
                    }
                    // Divisor vertical sutil bipolar
                    else if (Math.Abs(x - w / 2) <= 2 && (y < 140 || y > 370)) c = borde;
                    // Marco del esquema unifilar técnico inferior
                    else if ((y == 140 || y == 141 || y == 368 || y == 369) && x > 28 && x < w - 28) c = linea;
                    // Esquema minimalista de contactos bipolares (2 líneas verticales con contacto abierto)
                    else if ((Math.Abs(x - 150) <= 3 || Math.Abs(x - 362) <= 3) && y > 40 && y < 120) c = linea;
                    else if (esDiferencial && y > 72 && y < 88 && x > 148 && x < 364) c = colorBanda;

                    pix[y * w + x] = c;
                }
            }

            tex.SetPixels(pix);
            tex.Apply();

            File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);

            TextureImporter? imp = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (imp != null)
            {
                imp.sRGBTexture = true;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 8;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta)
                ?? throw new InvalidOperationException("No se pudo cargar textura generada: " + ruta);
        }

        private static Material CrearMaterialLit(
            Shader shader,
            string nombre,
            Color baseColor,
            float metallic,
            float smoothness,
            Texture2D? mapaBase,
            Color emision)
        {
            string ruta = CarpetaMateriales + "/" + nombre + ".mat";
            Material? mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, ruta);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetTexture("_BaseMap", mapaBase);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emision);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConstruirIluminacionEstudioMR(
            Transform padre,
            AssetsIndustrialesGenerados assetsBase,
            ReflectionProbe? probeReutilizable)
        {
            // Key Light frontal-superior suave
            GameObject keyObj = new GameObject("Studio_KeyLight");
            keyObj.transform.SetParent(padre, false);
            keyObj.transform.rotation = Quaternion.Euler(28f, -24f, 0f);
            Light key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.0f, 0.98f, 0.95f, 1f);
            key.intensity = 1.15f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.55f;

            // Rim / Fill Light contralateral para volumen metálico en bornes y riel DIN
            GameObject rimObj = new GameObject("Studio_RimFillLight");
            rimObj.transform.SetParent(padre, false);
            rimObj.transform.rotation = Quaternion.Euler(18f, 142f, 0f);
            Light rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.76f, 0.88f, 1.0f, 1f);
            rim.intensity = 0.45f;
            rim.shadows = LightShadows.None;

            // Global Post-Process Volume (ACES + Bloom sutil)
            GameObject volObj = new GameObject("PostProcess_GlobalVolume");
            volObj.transform.SetParent(padre, false);
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = assetsBase.PostProcessProfile;

            // HDRI únicamente para reflejos IBL realistas (la cámara usa SolidColor #12161E sin mostrar Skybox)
            if (assetsBase.SkyboxIndustrial != null)
            {
                RenderSettings.skybox = assetsBase.SkyboxIndustrial;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 0.72f;
                RenderSettings.reflectionIntensity = 0.90f;
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
                DynamicGI.UpdateEnvironment();
            }

            ReflectionProbe probe;
            if (probeReutilizable != null)
            {
                probe = probeReutilizable;
                probe.gameObject.name = "ReflectionProbe_Tablero220V";
                probe.gameObject.SetActive(true);
            }
            else
            {
                GameObject pObj = new GameObject("ReflectionProbe_Tablero220V");
                probe = pObj.AddComponent<ReflectionProbe>();
            }

            probe.transform.SetParent(padre, false);
            probe.transform.localPosition = new Vector3(0f, 1.30f, -0.45f);
            probe.transform.localRotation = Quaternion.identity;
            probe.transform.localScale = Vector3.one;
            probe.enabled = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.boxProjection = false;
            probe.size = new Vector3(3f, 3f, 3f);
            probe.intensity = 0.85f;
            probe.resolution = 256;
        }

        private static void ConstruirGabinete220V(
            Transform padre,
            AssetsIndustrialesGenerados assetsBase,
            Materiales220V mats220)
        {
            GameObject gab = new GameObject("Gabinete_Monofasico_220V");
            gab.transform.SetParent(padre, false);
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(gab.transform, false);

            bool customOk = IntentarInstanciarModeloCustom("Gabinete220V", visualRoot.transform, new Vector3(0.62f, 0.56f, 0.14f));
            if (!customOk)
            {
                // Fondo metálico RAL 7035
                CrearPrimitiva("Fondo_Gabinete", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.30f, 0.065f), new Vector3(0.62f, 0.56f, 0.016f), assetsBase.AceroGabinete, false);
                // Paredes perimetrales del gabinete abierto de frente
                CrearPrimitiva("Pared_Izquierda", PrimitiveType.Cube, visualRoot.transform, new Vector3(-0.302f, 1.30f, 0.012f), new Vector3(0.016f, 0.56f, 0.12f), assetsBase.AceroGabinete, false);
                CrearPrimitiva("Pared_Derecha", PrimitiveType.Cube, visualRoot.transform, new Vector3(0.302f, 1.30f, 0.012f), new Vector3(0.016f, 0.56f, 0.12f), assetsBase.AceroGabinete, false);
                CrearPrimitiva("Techo_Gabinete", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.572f, 0.012f), new Vector3(0.62f, 0.016f, 0.12f), assetsBase.AceroGabinete, false);
                CrearPrimitiva("Base_Gabinete", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.028f, 0.012f), new Vector3(0.62f, 0.016f, 0.12f), assetsBase.AceroGabinete, false);

                // Marco frontal grafito industrial
                CrearPrimitiva("Marco_Arriba", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.564f, -0.048f), new Vector3(0.626f, 0.026f, 0.010f), assetsBase.AceroMarco, false);
                CrearPrimitiva("Marco_Abajo", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.036f, -0.048f), new Vector3(0.626f, 0.020f, 0.010f), assetsBase.AceroMarco, false);
                CrearPrimitiva("Marco_Izq", PrimitiveType.Cube, visualRoot.transform, new Vector3(-0.304f, 1.30f, -0.048f), new Vector3(0.018f, 0.55f, 0.010f), assetsBase.AceroMarco, false);
                CrearPrimitiva("Marco_Der", PrimitiveType.Cube, visualRoot.transform, new Vector3(0.304f, 1.30f, -0.048f), new Vector3(0.018f, 0.55f, 0.010f), assetsBase.AceroMarco, false);

                // Placa interior oscura de montaje
                CrearPrimitiva("Placa_Interior", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.30f, 0.052f), new Vector3(0.56f, 0.49f, 0.008f), assetsBase.AceroMarco, false);

                // Riel DIN 35 mm metálico cepillado (cuerpo + labios superior e inferior)
                CrearPrimitiva("Riel_DIN_Base", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.335f, 0.040f), new Vector3(0.53f, 0.036f, 0.012f), assetsBase.MetalGalvanizado, false);
                CrearPrimitiva("Riel_DIN_LabioSup", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.356f, 0.034f), new Vector3(0.53f, 0.006f, 0.018f), assetsBase.MetalGalvanizado, false);
                CrearPrimitiva("Riel_DIN_LabioInf", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.314f, 0.034f), new Vector3(0.53f, 0.006f, 0.018f), assetsBase.MetalGalvanizado, false);

                // Prensaestopas superior de acometida 220V
                CrearPrimitiva("Prensaestopa_Acometida", PrimitiveType.Cylinder, visualRoot.transform, new Vector3(-0.20f, 1.585f, 0.015f), new Vector3(0.032f, 0.016f, 0.032f), assetsBase.AceroMarco, false);
            }

            // Encabezado técnico normativo AEA 90364 / IRAM 2183
            CrearPlacaTextoWorldSpace(
                "Placa_Cabecera_220V",
                gab.transform,
                new Vector3(0f, 1.564f, -0.055f),
                Vector3.zero,
                0.58f,
                0.022f,
                "TABLERO SECCIONAL MONOFÁSICO · 220 V ~ 50 Hz · AEA 90364 / IRAM 2183",
                14,
                new Color(0.95f, 0.97f, 1f, 1f),
                TextAnchor.MiddleCenter);

            // Leyenda IRAM 2183 discreta en la esquina superior derecha interior
            CrearPlacaTextoWorldSpace(
                "Placa_Leyenda_IRAM",
                gab.transform,
                new Vector3(0.145f, 1.515f, 0.044f),
                Vector3.zero,
                0.24f,
                0.020f,
                "L: MARRÓN  ·  N: CELESTE  ·  PE: VERDE-AMARILLO",
                10,
                new Color(0.84f, 0.89f, 0.94f, 1f),
                TextAnchor.MiddleRight);
        }

        private static void ConstruirModuloDIN(
            Transform padre,
            ModuloTablero220V modulo,
            Vector3 posicion,
            string etiquetaFrontal,
            Materiales220V mats,
            AssetsIndustrialesGenerados assetsBase,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            out Transform pivotePalanca,
            out Renderer ventanaEstado,
            out Transform? botonTestVisual,
            out Text? textoEstadoDiferencial,
            Transform[] puntosBornes)
        {
            botonTestVisual = null;
            textoEstadoDiferencial = null;
            int idxMod = (int)modulo;
            GameObject modObj = new GameObject("ModuloDIN_" + modulo);
            modObj.transform.SetParent(padre, false);
            modObj.transform.localPosition = posicion;

            // Collider del cuerpo para modo [3] Reemplazar Módulo
            BoxCollider colCuerpo = modObj.AddComponent<BoxCollider>();
            colCuerpo.center = new Vector3(0f, 0f, 0.002f);
            colCuerpo.size = new Vector3(0.084f, 0.136f, 0.068f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(modObj.transform, false);

            Renderer[] renderersCuerpo;
            bool customOk = IntentarInstanciarModeloCustom("ModuloDIN", visualRoot.transform, new Vector3(0.084f, 0.136f, 0.068f));
            if (!customOk)
            {
                // Perfil DIN escalonado multipieza (base + nariz frontal + carátula 512x512)
                GameObject baseDin = CrearPrimitiva("Cuerpo_Base", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0f, 0.012f), new Vector3(0.082f, 0.134f, 0.052f), mats.PlasticoDin, false);
                GameObject narizDin = CrearPrimitiva("Nariz_Frontal", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 0f, -0.022f), new Vector3(0.080f, 0.068f, 0.024f), mats.PlasticoDin, false);

                // Placa frontal con textura procedural 512x512 (sin marcas comerciales)
                GameObject frente = CrearPrimitiva("Caratula_Frontal", PrimitiveType.Quad, visualRoot.transform, new Vector3(0f, 0f, -0.0345f), new Vector3(0.078f, 0.066f, 1f), mats.CaratulasDin[idxMod], false);
                frente.transform.localEulerAngles = Vector3.zero;

                renderersCuerpo = new Renderer[] { baseDin.GetComponent<Renderer>(), narizDin.GetComponent<Renderer>() };
            }
            else
            {
                renderersCuerpo = visualRoot.GetComponentsInChildren<Renderer>(true);
            }

            ConfigurarInteractuable220V(
                modObj,
                TipoElemento220V.CuerpoModulo,
                modulo,
                BorneMonofasicoId.BarraPE,
                controlador,
                xrManager,
                renderersCuerpo,
                null,
                null);

            // Etiqueta WorldSpace frontal de alta nitidez (arriba de la palanca)
            CrearPlacaTextoWorldSpace(
                "Etiqueta_DIN_" + modulo,
                modObj.transform,
                new Vector3(0f, 0.022f, -0.036f),
                Vector3.zero,
                0.078f,
                0.024f,
                etiquetaFrontal,
                10,
                new Color(0.08f, 0.10f, 0.14f, 1f),
                TextAnchor.MiddleCenter);

            // Ventana mecánica indicadora de estado (Rojo ON / Verde OFF / Ámbar TRIP)
            GameObject ventanaObj = CrearPrimitiva("Ventana_Estado", PrimitiveType.Cube, modObj.transform, new Vector3(-0.020f, 0.002f, -0.035f), new Vector3(0.016f, 0.007f, 0.003f), mats.VentanaEstado, false);
            ventanaEstado = ventanaObj.GetComponent<Renderer>();

            // Palanca bipolar animada (Pivote + dos brazos + barra acopladora)
            GameObject pivoteObj = new GameObject("Pivote_Palanca");
            pivoteObj.transform.SetParent(modObj.transform, false);
            pivoteObj.transform.localPosition = new Vector3(0f, -0.012f, -0.030f);
            pivotePalanca = pivoteObj.transform;

            GameObject palancaInteract = new GameObject("Palanca_Interactuable");
            palancaInteract.transform.SetParent(pivoteObj.transform, false);
            palancaInteract.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            BoxCollider colPalanca = palancaInteract.AddComponent<BoxCollider>();
            colPalanca.size = new Vector3(0.056f, 0.026f, 0.032f);

            GameObject brazoIzq = CrearPrimitiva("Brazo_L", PrimitiveType.Cube, palancaInteract.transform, new Vector3(-0.018f, 0f, 0.004f), new Vector3(0.012f, 0.011f, 0.020f), mats.PalancaOscura, false);
            GameObject brazoDer = CrearPrimitiva("Brazo_N", PrimitiveType.Cube, palancaInteract.transform, new Vector3(0.018f, 0f, 0.004f), new Vector3(0.012f, 0.011f, 0.020f), mats.PalancaOscura, false);
            GameObject barraToggle = CrearPrimitiva("Barra_Acople", PrimitiveType.Cube, palancaInteract.transform, new Vector3(0f, 0f, -0.006f), new Vector3(0.050f, 0.012f, 0.010f), mats.PalancaOscura, false);

            ConfigurarInteractuable220V(
                palancaInteract,
                TipoElemento220V.PalancaModulo,
                modulo,
                BorneMonofasicoId.BarraPE,
                controlador,
                xrManager,
                new Renderer[] { brazoIzq.GetComponent<Renderer>(), brazoDer.GetComponent<Renderer>(), barraToggle.GetComponent<Renderer>() },
                null,
                null);

            // Botón azul 'T' (Test) interactivo exclusivo del Diferencial
            if (modulo == ModuloTablero220V.Diferencial)
            {
                GameObject btnObj = new GameObject("Boton_Test_T");
                btnObj.transform.SetParent(modObj.transform, false);
                btnObj.transform.localPosition = new Vector3(0.022f, 0.004f, -0.037f);
                BoxCollider colBtn = btnObj.AddComponent<BoxCollider>();
                colBtn.size = new Vector3(0.020f, 0.016f, 0.014f);

                GameObject cuerpoBtn = CrearPrimitiva("Visual_BotonT", PrimitiveType.Cube, btnObj.transform, Vector3.zero, new Vector3(0.015f, 0.011f, 0.008f), mats.BotonTestAzul, false);
                CrearPlacaTextoWorldSpace("Etiqueta_T", btnObj.transform, new Vector3(0f, 0f, -0.005f), Vector3.zero, 0.014f, 0.010f, "T", 9, Color.white, TextAnchor.MiddleCenter);

                ConfigurarInteractuable220V(
                    btnObj,
                    TipoElemento220V.BotonTestDiferencial,
                    modulo,
                    BorneMonofasicoId.BarraPE,
                    controlador,
                    xrManager,
                    new Renderer[] { cuerpoBtn.GetComponent<Renderer>() },
                    null,
                    null);

                botonTestVisual = btnObj.transform;

                // Insignia de estado del Diferencial (ON / OFF MANUAL / DISPARADO) con alto contraste sobre carátula clara
                textoEstadoDiferencial = CrearPlacaTextoWorldSpace(
                    "Estado_Diferencial_Badge",
                    modObj.transform,
                    new Vector3(0f, -0.026f, -0.0365f),
                    Vector3.zero,
                    0.076f,
                    0.014f,
                    "ON · 30mA",
                    9,
                    new Color(0.08f, 0.24f, 0.48f, 1f),
                    TextAnchor.MiddleCenter);
            }

            // 4 Bornes medibles reales por módulo: EntradaL, EntradaN, SalidaL, SalidaN
            BorneMonofasicoId bInL = (BorneMonofasicoId)(idxMod * 4 + 0);
            BorneMonofasicoId bInN = (BorneMonofasicoId)(idxMod * 4 + 1);
            BorneMonofasicoId bOutL = (BorneMonofasicoId)(idxMod * 4 + 2);
            BorneMonofasicoId bOutN = (BorneMonofasicoId)(idxMod * 4 + 3);

            puntosBornes[(int)bInL] = ConstruirBorneModulo(modObj.transform, bInL, new Vector3(-0.019f, 0.056f, -0.015f), mats.FaseMarron, mats, controlador, xrManager, "L");
            puntosBornes[(int)bInN] = ConstruirBorneModulo(modObj.transform, bInN, new Vector3(0.019f, 0.056f, -0.015f), mats.NeutroCeleste, mats, controlador, xrManager, "N");
            puntosBornes[(int)bOutL] = ConstruirBorneModulo(modObj.transform, bOutL, new Vector3(-0.019f, -0.056f, -0.015f), mats.FaseMarron, mats, controlador, xrManager, "L");
            puntosBornes[(int)bOutN] = ConstruirBorneModulo(modObj.transform, bOutN, new Vector3(0.019f, -0.056f, -0.015f), mats.NeutroCeleste, mats, controlador, xrManager, "N");
        }

        private static Transform ConstruirBorneModulo(
            Transform padre,
            BorneMonofasicoId borneId,
            Vector3 posLocal,
            Material matCollar,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            string letra)
        {
            GameObject borneObj = new GameObject("Borne_" + borneId);
            borneObj.transform.SetParent(padre, false);
            borneObj.transform.localPosition = posLocal;

            SphereCollider col = borneObj.AddComponent<SphereCollider>();
            col.radius = 0.012f;

            // Collar de color IRAM 2183 (Marrón L / Celeste N) + tornillo metálico ranurado
            GameObject collar = CrearPrimitiva("Collar_" + letra, PrimitiveType.Cylinder, borneObj.transform, Vector3.zero, new Vector3(0.014f, 0.004f, 0.014f), matCollar, false);
            collar.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject tornillo = CrearPrimitiva("Tornillo", PrimitiveType.Cylinder, borneObj.transform, new Vector3(0f, 0f, -0.003f), new Vector3(0.0095f, 0.004f, 0.0095f), mats.TornilloMetal, false);
            tornillo.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            // Pad/anillo agrandado visible al activar [2] TESTER (Multímetro)
            GameObject pad = CrearPrimitiva("Pad_Contacto_Tester", PrimitiveType.Cylinder, borneObj.transform, new Vector3(0f, 0f, -0.006f), new Vector3(0.022f, 0.0018f, 0.022f), mats.PadContacto, false);
            pad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            pad.SetActive(false);

            GameObject puntoContacto = new GameObject("PuntoContacto");
            puntoContacto.transform.SetParent(borneObj.transform, false);
            puntoContacto.transform.localPosition = new Vector3(0f, 0f, -0.008f);

            ConfigurarInteractuable220V(
                borneObj,
                TipoElemento220V.BorneMedicion,
                ModuloTablero220V.PiaGeneral,
                borneId,
                controlador,
                xrManager,
                new Renderer[] { tornillo.GetComponent<Renderer>(), collar.GetComponent<Renderer>() },
                pad,
                pad.GetComponent<Renderer>());

            return puntoContacto.transform;
        }

        private static Transform ConstruirBarraPE(
            Transform padre,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager)
        {
            GameObject barraObj = new GameObject("Borne_BarraPE");
            barraObj.transform.SetParent(padre, false);
            barraObj.transform.localPosition = new Vector3(0f, 1.115f, 0.015f);

            BoxCollider col = barraObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.36f, 0.036f, 0.034f);

            // Soportes aislantes Verde-Amarillo + barra de bronce macizo + 5 tornillos
            CrearPrimitiva("Aislador_PE_Izq", PrimitiveType.Cube, barraObj.transform, new Vector3(-0.165f, 0f, 0.010f), new Vector3(0.026f, 0.024f, 0.024f), mats.TierraPE, false);
            CrearPrimitiva("Aislador_PE_Der", PrimitiveType.Cube, barraObj.transform, new Vector3(0.165f, 0f, 0.010f), new Vector3(0.026f, 0.024f, 0.024f), mats.TierraPE, false);
            GameObject barraBronce = CrearPrimitiva("Barra_Bronce_PE", PrimitiveType.Cube, barraObj.transform, Vector3.zero, new Vector3(0.32f, 0.016f, 0.014f), mats.BroncePE, false);

            for (int i = 0; i < 5; i++)
            {
                float x = -0.12f + i * 0.06f;
                GameObject torn = CrearPrimitiva("Tornillo_PE_" + i, PrimitiveType.Cylinder, barraObj.transform, new Vector3(x, 0f, -0.008f), new Vector3(0.009f, 0.004f, 0.009f), mats.TornilloMetal, false);
                torn.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            }

            GameObject padPE = CrearPrimitiva("Pad_Contacto_PE", PrimitiveType.Cube, barraObj.transform, new Vector3(0f, 0f, -0.011f), new Vector3(0.33f, 0.022f, 0.003f), mats.PadContacto, false);
            padPE.SetActive(false);

            CrearPlacaTextoWorldSpace(
                "Etiqueta_BarraPE",
                barraObj.transform,
                new Vector3(0f, -0.024f, -0.008f),
                Vector3.zero,
                0.30f,
                0.018f,
                "BARRA PE · PUESTA A TIERRA (0 V)",
                11,
                new Color(0.95f, 0.90f, 0.30f, 1f),
                TextAnchor.MiddleCenter);

            GameObject puntoPE = new GameObject("PuntoContacto_PE");
            puntoPE.transform.SetParent(barraObj.transform, false);
            puntoPE.transform.localPosition = new Vector3(0f, 0f, -0.012f);

            ConfigurarInteractuable220V(
                barraObj,
                TipoElemento220V.BorneMedicion,
                ModuloTablero220V.PiaGeneral,
                BorneMonofasicoId.BarraPE,
                controlador,
                xrManager,
                new Renderer[] { barraBronce.GetComponent<Renderer>() },
                padPE,
                padPE.GetComponent<Renderer>());

            return puntoPE.transform;
        }

        private static void ConstruirBarraTestigosCarga(
            Transform padre,
            AssetsIndustrialesGenerados assetsBase,
            Materiales220V mats,
            out Renderer testigoC1,
            out Renderer testigoC2,
            out Renderer testigoC3,
            out Text textoEstadoC1,
            out Text textoEstadoC2,
            out Text textoEstadoC3)
        {
            GameObject barra = new GameObject("Barra_TestigosCarga");
            barra.transform.SetParent(padre, false);
            barra.transform.localPosition = new Vector3(0f, 0.972f, -0.010f);

            // Chasis discreto acoplado bajo la base del gabinete
            CrearPrimitiva("Chasis_Testigos", PrimitiveType.Cube, barra.transform, Vector3.zero, new Vector3(0.58f, 0.082f, 0.070f), assetsBase.AceroMarco, false);

            testigoC1 = CrearTestigoUnitario(barra.transform, "Testigo_C1_Luces", "LUCES C1 (10A)", new Vector3(-0.175f, 0f, -0.036f), mats.TestigoCarga, assetsBase.MetalGalvanizado, out textoEstadoC1);
            testigoC2 = CrearTestigoUnitario(barra.transform, "Testigo_C2_Tomas", "TOMAS C2 (16A)", new Vector3(0.00f, 0f, -0.036f), mats.TestigoCarga, assetsBase.MetalGalvanizado, out textoEstadoC2);
            testigoC3 = CrearTestigoUnitario(barra.transform, "Testigo_C3_Taller", "TALLER C3 (20A)", new Vector3(0.175f, 0f, -0.036f), mats.TestigoCarga, assetsBase.MetalGalvanizado, out textoEstadoC3);
        }

        private static Renderer CrearTestigoUnitario(
            Transform padre,
            string nombre,
            string etiqueta,
            Vector3 posLocal,
            Material matLampara,
            Material matBisel,
            out Text textoEstado)
        {
            GameObject obj = new GameObject(nombre);
            obj.transform.SetParent(padre, false);
            obj.transform.localPosition = posLocal;

            GameObject bisel = CrearPrimitiva("Bisel", PrimitiveType.Cylinder, obj.transform, new Vector3(-0.064f, 0f, 0f), new Vector3(0.028f, 0.006f, 0.028f), matBisel, false);
            bisel.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject lente = CrearPrimitiva("Lente_Testigo", PrimitiveType.Sphere, obj.transform, new Vector3(-0.064f, 0f, -0.004f), new Vector3(0.022f, 0.022f, 0.013f), matLampara, false);

            CrearPlacaTextoWorldSpace(
                "Etiqueta_" + nombre,
                obj.transform,
                new Vector3(0.014f, 0.011f, -0.004f),
                Vector3.zero,
                0.124f,
                0.022f,
                etiqueta,
                11,
                new Color(0.95f, 0.97f, 1f, 1f),
                TextAnchor.MiddleLeft);

            textoEstado = CrearPlacaTextoWorldSpace(
                "Estado_" + nombre,
                obj.transform,
                new Vector3(0.014f, -0.012f, -0.004f),
                Vector3.zero,
                0.124f,
                0.020f,
                "220 V · OK",
                10,
                new Color(0.42f, 0.96f, 0.58f, 1f),
                TextAnchor.MiddleLeft);

            return lente.GetComponent<Renderer>();
        }

        private static void ConstruirCableadoIRAM2183(Transform padre, float[] xs, Materiales220V mats)
        {
            GameObject cables = new GameObject("Cableado_IRAM2183");
            cables.transform.SetParent(padre, false);

            const float r = 0.0048f;
            float yMod = 1.335f;
            float yIn = yMod + 0.056f;
            float yOut = yMod - 0.056f;
            float zBorn = -0.020f;
            float zCanalSup = 0.024f;
            float zCanalInf = 0.026f;

            // 1. Acometida de red (desde arriba -> PIA General Entrada L/N)
            CrearSegmentoCable(cables.transform, "Red_L", new Vector3(xs[0] - 0.019f, 1.56f, 0.015f), new Vector3(xs[0] - 0.019f, 1.465f, 0.015f), r, mats.FaseMarron);
            CrearSegmentoCable(cables.transform, "Red_L_Baja", new Vector3(xs[0] - 0.019f, 1.465f, 0.015f), new Vector3(xs[0] - 0.019f, yIn, zBorn), r, mats.FaseMarron);
            CrearSegmentoCable(cables.transform, "Red_N", new Vector3(xs[0] + 0.019f, 1.56f, 0.015f), new Vector3(xs[0] + 0.019f, 1.465f, 0.015f), r, mats.NeutroCeleste);
            CrearSegmentoCable(cables.transform, "Red_N_Baja", new Vector3(xs[0] + 0.019f, 1.465f, 0.015f), new Vector3(xs[0] + 0.019f, yIn, zBorn), r, mats.NeutroCeleste);

            // 2. Puente PIA General (salida inferior) -> Diferencial (entrada superior)
            CrearRutaOrtogonal(cables.transform, "Puente_GenDiff_L", mats.FaseMarron, r,
                new Vector3(xs[0] - 0.019f, yOut, zBorn),
                new Vector3(xs[0] - 0.019f, 1.235f, zCanalInf),
                new Vector3(-0.150f, 1.235f, zCanalInf),
                new Vector3(-0.150f, 1.445f, zCanalSup),
                new Vector3(xs[1] - 0.019f, 1.445f, zCanalSup),
                new Vector3(xs[1] - 0.019f, yIn, zBorn));

            CrearRutaOrtogonal(cables.transform, "Puente_GenDiff_N", mats.NeutroCeleste, r,
                new Vector3(xs[0] + 0.019f, yOut, zBorn),
                new Vector3(xs[0] + 0.019f, 1.220f, zCanalInf),
                new Vector3(-0.140f, 1.220f, zCanalInf),
                new Vector3(-0.140f, 1.460f, zCanalSup),
                new Vector3(xs[1] + 0.019f, 1.460f, zCanalSup),
                new Vector3(xs[1] + 0.019f, yIn, zBorn));

            // 3. Salida Diferencial -> Peine Superior de C1, C2 y C3 (Fase Marrón y Neutro Celeste)
            CrearRutaOrtogonal(cables.transform, "Alimentacion_Peine_L", mats.FaseMarron, r,
                new Vector3(xs[1] - 0.019f, yOut, zBorn),
                new Vector3(xs[1] - 0.019f, 1.215f, zCanalInf),
                new Vector3(-0.052f, 1.215f, zCanalInf),
                new Vector3(-0.052f, 1.440f, zCanalSup),
                new Vector3(xs[2] - 0.019f, 1.440f, zCanalSup));

            CrearRutaOrtogonal(cables.transform, "Alimentacion_Peine_N", mats.NeutroCeleste, r,
                new Vector3(xs[1] + 0.019f, yOut, zBorn),
                new Vector3(xs[1] + 0.019f, 1.200f, zCanalInf),
                new Vector3(-0.042f, 1.200f, zCanalInf),
                new Vector3(-0.042f, 1.458f, zCanalSup),
                new Vector3(xs[2] + 0.019f, 1.458f, zCanalSup));

            // Barras de peine horizontales superiores entre C1, C2 y C3
            CrearSegmentoCable(cables.transform, "Peine_Sup_L", new Vector3(xs[2] - 0.019f, 1.440f, zCanalSup), new Vector3(xs[4] - 0.019f, 1.440f, zCanalSup), r * 1.15f, mats.FaseMarron);
            CrearSegmentoCable(cables.transform, "Peine_Sup_N", new Vector3(xs[2] + 0.019f, 1.458f, zCanalSup), new Vector3(xs[4] + 0.019f, 1.458f, zCanalSup), r * 1.15f, mats.NeutroCeleste);

            for (int c = 2; c <= 4; c++)
            {
                CrearSegmentoCable(cables.transform, "BajadaPeine_L_C" + (c - 1), new Vector3(xs[c] - 0.019f, 1.440f, zCanalSup), new Vector3(xs[c] - 0.019f, yIn, zBorn), r, mats.FaseMarron);
                CrearSegmentoCable(cables.transform, "BajadaPeine_N_C" + (c - 1), new Vector3(xs[c] + 0.019f, 1.458f, zCanalSup), new Vector3(xs[c] + 0.019f, yIn, zBorn), r, mats.NeutroCeleste);
            }

            // 4. Salidas de carga de C1, C2 y C3 hacia los 3 testigos inferiores + conductores PE Verde-Amarillo
            float[] xCargas = new float[] { -0.17f, 0.00f, 0.17f };
            for (int idx = 0; idx < 3; idx++)
            {
                float xMod = xs[idx + 2];
                float xDest = xCargas[idx];
                CrearRutaOrtogonal(cables.transform, "Salida_C" + (idx + 1) + "_L", mats.FaseMarron, r,
                    new Vector3(xMod - 0.019f, yOut, zBorn),
                    new Vector3(xMod - 0.019f, 1.185f, 0.034f),
                    new Vector3(xDest - 0.014f, 1.185f, 0.034f),
                    new Vector3(xDest - 0.014f, 1.010f, 0.034f));

                CrearRutaOrtogonal(cables.transform, "Salida_C" + (idx + 1) + "_N", mats.NeutroCeleste, r,
                    new Vector3(xMod + 0.019f, yOut, zBorn),
                    new Vector3(xMod + 0.019f, 1.170f, 0.038f),
                    new Vector3(xDest + 0.014f, 1.170f, 0.038f),
                    new Vector3(xDest + 0.014f, 1.010f, 0.038f));

                // Conductor PE Verde-Amarillo desde Barra PE hacia cada circuito
                CrearSegmentoCable(
                    cables.transform,
                    "Cable_PE_C" + (idx + 1),
                    new Vector3(-0.12f + idx * 0.12f, 1.110f, 0.016f),
                    new Vector3(xDest, 1.010f, 0.016f),
                    r,
                    mats.TierraPE);
            }

            // Acometida de tierra física Verde-Amarillo entrando a la Barra PE
            CrearRutaOrtogonal(cables.transform, "Acometida_PE_Principal", mats.TierraPE, r * 1.15f,
                new Vector3(-0.265f, 1.56f, 0.030f),
                new Vector3(-0.265f, 1.115f, 0.030f),
                new Vector3(-0.14f, 1.115f, 0.016f));
        }

        private static void CrearRutaOrtogonal(Transform padre, string prefijo, Material mat, float radio, params Vector3[] puntos)
        {
            for (int i = 0; i < puntos.Length - 1; i++)
            {
                CrearSegmentoCable(padre, prefijo + "_" + i, puntos[i], puntos[i + 1], radio, mat);
            }
        }

        private static void CrearSegmentoCable(Transform padre, string nombre, Vector3 a, Vector3 b, float radio, Material mat)
        {
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.0005f) return;

            GameObject seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seg.name = nombre;
            seg.transform.SetParent(padre, false);
            seg.transform.localPosition = (a + b) * 0.5f;
            seg.transform.localRotation = Quaternion.FromToRotation(Vector3.up, diff / len);
            seg.transform.localScale = new Vector3(radio * 2f, len * 0.5f, radio * 2f);
            seg.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(seg.GetComponent<Collider>());
        }

        private static void ConstruirPuntas3D(
            Transform padre,
            Materiales220V mats,
            out Transform puntaNegra3D,
            out Transform puntaRoja3D,
            out LineRenderer cablePuntaNegra,
            out LineRenderer cablePuntaRoja)
        {
            GameObject cont = new GameObject("Sondas_Multimetro3D");
            cont.transform.SetParent(padre, false);

            // Punta Negra (Referencia) con collar blanco/celeste de alto contraste
            GameObject negra = new GameObject("PuntaNegra_Cocodrilo3D");
            negra.transform.SetParent(cont.transform, false);
            GameObject clip = CrearPrimitiva("Mordaza_Metal", PrimitiveType.Cylinder, negra.transform, new Vector3(0f, 0f, -0.013f), new Vector3(0.0065f, 0.013f, 0.0065f), mats.TornilloMetal, false);
            clip.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject collarN = CrearPrimitiva("Collar_Contraste_Negra", PrimitiveType.Cylinder, negra.transform, new Vector3(0f, 0f, -0.028f), new Vector3(0.017f, 0.0035f, 0.017f), mats.NeutroCeleste, false);
            collarN.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject mangoN = CrearPrimitiva("Mango_Negro", PrimitiveType.Cylinder, negra.transform, new Vector3(0f, 0f, -0.052f), new Vector3(0.014f, 0.026f, 0.014f), mats.PuntaNegra, false);
            mangoN.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            negra.SetActive(false);

            // Punta Roja (Medición) con guarda roja de alto contraste
            GameObject roja = new GameObject("PuntaRoja_Prueba3D");
            roja.transform.SetParent(cont.transform, false);
            GameObject aguja = CrearPrimitiva("Aguja_Metal", PrimitiveType.Cylinder, roja.transform, new Vector3(0f, 0f, -0.013f), new Vector3(0.0048f, 0.013f, 0.0048f), mats.TornilloMetal, false);
            aguja.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject collarR = CrearPrimitiva("Collar_Contraste_Roja", PrimitiveType.Cylinder, roja.transform, new Vector3(0f, 0f, -0.028f), new Vector3(0.017f, 0.0035f, 0.017f), mats.PuntaRoja, false);
            collarR.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject mangoR = CrearPrimitiva("Mango_Rojo", PrimitiveType.Cylinder, roja.transform, new Vector3(0f, 0f, -0.052f), new Vector3(0.014f, 0.026f, 0.014f), mats.PuntaRoja, false);
            mangoR.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            roja.SetActive(false);

            cablePuntaNegra = CrearCableSonda("Cable_PuntaNegra", cont.transform, mats.PuntaNegra, new Color(0.18f, 0.22f, 0.28f, 1f));
            cablePuntaRoja = CrearCableSonda("Cable_PuntaRoja", cont.transform, mats.PuntaRoja, new Color(0.92f, 0.16f, 0.16f, 1f));

            puntaNegra3D = negra.transform;
            puntaRoja3D = roja.transform;
        }

        private static LineRenderer CrearCableSonda(string nombre, Transform padre, Material mat, Color color)
        {
            GameObject obj = new GameObject(nombre);
            obj.transform.SetParent(padre, false);
            LineRenderer lr = obj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 4;
            lr.startWidth = 0.0045f;
            lr.endWidth = 0.0045f;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 4;
            lr.sharedMaterial = mat;
            lr.startColor = color;
            lr.endColor = color;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            obj.SetActive(false);
            return lr;
        }

        private static void ConstruirVfx220V(
            Transform padre,
            AssetsIndustrialesGenerados assetsBase,
            out ParticleSystem psChispas,
            out ParticleSystem psHumo,
            out Light luzArco)
        {
            GameObject fx = new GameObject("VFX_ArcoElectrico220V");
            fx.transform.SetParent(padre, false);
            fx.transform.localPosition = new Vector3(0f, 1.33f, -0.04f);

            GameObject chObj = new GameObject("PS_Chispas220V");
            chObj.transform.SetParent(fx.transform, false);
            psChispas = chObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule mc = psChispas.main;
            mc.playOnAwake = false;
            mc.loop = false;
            mc.duration = 0.60f;
            mc.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.70f);
            mc.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 3.6f);
            mc.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            mc.gravityModifier = 1.2f;
            mc.maxParticles = 90;
            mc.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.60f, 1f), new Color(0.55f, 0.85f, 1f, 1f));
            ParticleSystem.EmissionModule ec = psChispas.emission;
            ec.rateOverTime = 0f;
            ec.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 65) });
            ParticleSystemRenderer rc = chObj.GetComponent<ParticleSystemRenderer>();
            rc.sharedMaterial = assetsBase.ChispasArco;

            GameObject hmObj = new GameObject("PS_Humo220V");
            hmObj.transform.SetParent(fx.transform, false);
            psHumo = hmObj.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule mh = psHumo.main;
            mh.playOnAwake = false;
            mh.loop = false;
            mh.duration = 1.2f;
            mh.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 1.9f);
            mh.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.35f);
            mh.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            mh.gravityModifier = -0.15f;
            mh.maxParticles = 24;
            mh.startColor = new Color(0.18f, 0.19f, 0.21f, 0.55f);
            ParticleSystem.EmissionModule eh = psHumo.emission;
            eh.rateOverTime = 0f;
            eh.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0.04f, 14) });
            ParticleSystemRenderer rh = hmObj.GetComponent<ParticleSystemRenderer>();
            rh.sharedMaterial = assetsBase.HumoArco;

            GameObject lObj = new GameObject("Luz_Arco220V");
            lObj.transform.SetParent(fx.transform, false);
            lObj.transform.localPosition = new Vector3(0f, 0f, -0.12f);
            luzArco = lObj.AddComponent<Light>();
            luzArco.type = LightType.Point;
            luzArco.color = new Color(0.65f, 0.88f, 1f, 1f);
            luzArco.range = 3.5f;
            luzArco.intensity = 0f;
            luzArco.enabled = false;
        }

        private static Camera ConstruirCamaraMR(Transform padre)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(padre, false);

            Camera cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColorFondoMR;
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 40f;
            cam.fieldOfView = 46f;

            Vector3 pivote = new Vector3(0f, 1.26f, -0.01f);
            Quaternion rot = Quaternion.Euler(2f, 0f, 0f);
            camObj.transform.position = pivote + rot * new Vector3(0f, 0f, -0.94f);
            camObj.transform.LookAt(pivote);

            UniversalAdditionalCameraData camData = camObj.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            return cam;
        }

        private static AudioFeedback220V ConstruirAudioFeedback220V(GameObject managerObj, TableroMonofasicoController controlador)
        {
            AudioSource s1 = managerObj.AddComponent<AudioSource>();
            AudioSource s2 = managerObj.AddComponent<AudioSource>();
            AudioFeedback220V audio = managerObj.AddComponent<AudioFeedback220V>();
            SerializedObject ser = new SerializedObject(audio);
            ser.FindProperty("_controlador").objectReferenceValue = controlador;
            ser.FindProperty("_fuenteZumbido").objectReferenceValue = s1;
            ser.FindProperty("_fuenteEfectos").objectReferenceValue = s2;
            ser.ApplyModifiedPropertiesWithoutUndo();
            return audio;
        }

        private static Tablero220VHudController ConstruirHud220V(
            Transform padre,
            TableroMonofasicoController controlador,
            DesktopInteractor220V interactor,
            AudioFeedback220V audioFeedback,
            out Image flashHud)
        {
            RectTransform canvasRect = CrearRect("Canvas_Tablero220V_HUD", padre, 0, 0, 0, 0);
            canvasRect.gameObject.SetActive(false);

            Canvas canvas = canvasRect.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasRect.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect.gameObject.AddComponent<GraphicRaycaster>();

            Tablero220VHudController hud = canvasRect.gameObject.AddComponent<Tablero220VHudController>();
            SerializedObject ser = new SerializedObject(hud);
            ser.FindProperty("_controlador").objectReferenceValue = controlador;
            ser.FindProperty("_interactor").objectReferenceValue = interactor;
            ser.FindProperty("_audioFeedback").objectReferenceValue = audioFeedback;
            ser.FindProperty("_canvasRect").objectReferenceValue = canvasRect;

            flashHud = CrearImagen("Flash_Accidente220V", canvasRect, 0, 0, 0, 0, new Color(0.85f, 0.94f, 1f, 0f));
            EstirarRect(flashHud.rectTransform);
            flashHud.raycastTarget = false;
            flashHud.gameObject.SetActive(false);

            ConstruirPantallaEnVivo220V(canvasRect, ser);
            ConstruirModalDictamen220V(canvasRect, ser);
            ConstruirPantallaBriefing220V(canvasRect, ser);
            ConstruirPantallaDebriefing220V(canvasRect, ser);

            ser.ApplyModifiedPropertiesWithoutUndo();
            canvasRect.gameObject.SetActive(true);
            return hud;
        }

        private static void ConstruirPantallaEnVivo220V(Transform canvas, SerializedObject ser)
        {
            RectTransform enVivo = CrearRect("Pantalla_EnVivo", canvas, 0, 0, 0, 0);
            EstirarRect(enVivo);

            // Franja Superior compacta (64 px) — nunca tapa el tablero
            Image sup = CrearImagen("Franja_Superior", enVivo, 0, 0, 0, 64, EstiloHud.Panel);
            EstirarHorizontal(sup.rectTransform, 0, 64);

            Text orden = CrearTexto("Texto_OrdenTrabajo", sup.transform,
                "ORDEN DE TRABAJO: Tablero Seccional Monofásico 220 V ~ 50 Hz · AEA 90364 / IRAM 2183",
                0, 0, 0, 64, 17, EstiloHud.Texto, TextAnchor.MiddleLeft);
            orden.fontStyle = FontStyle.Bold;
            EstirarHorizontal(orden.rectTransform, 0, 64, 18, 1080);

            Text crono = CrearTexto("Texto_Cronometro", sup.transform, "TIEMPO  00:00", 0, 0, 148, 40, 19, EstiloHud.Acento, TextAnchor.MiddleRight);
            crono.rectTransform.anchorMin = crono.rectTransform.anchorMax = Vector2.one;
            crono.rectTransform.pivot = Vector2.one;
            crono.rectTransform.anchoredPosition = new Vector2(-912, -12);

            Button btnAyuda = CrearBoton("Boton_Ayuda", sup.transform, "Ayuda [H]", 0, 0, 122, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnAyuda.transform, -776, -12, 17);

            Button btnPista = CrearBoton("Boton_Pista", sup.transform, "Pista", 0, 0, 104, 40, new Color(0.14f, 0.36f, 0.46f, 1f));
            AnclarArribaDerecha(btnPista.transform, -662, -12, 17);

            Button btnReiniciar = CrearBoton("Boton_Reiniciar", sup.transform, "Reiniciar [R]", 0, 0, 138, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnReiniciar.transform, -514, -12, 17);

            Button btnEscenarios = CrearBoton("Boton_Escenarios", sup.transform, "Escenarios", 0, 0, 128, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnEscenarios.transform, -376, -12, 17);

            Button btnAudio = CrearBoton("Boton_Audio", sup.transform, "Audio: ON [M]", 0, 0, 146, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnAudio.transform, -220, -12, 16);
            Text txtAud = btnAudio.GetComponentInChildren<Text>(true);

            Button btnDictamen = CrearBoton("Boton_EmitirDictamen", sup.transform, "Emitir Dictamen", 0, 0, 194, 40, EstiloHud.Exito);
            AnclarArribaDerecha(btnDictamen.transform, -14, -12, 18);
            Text txtDic = btnDictamen.GetComponentInChildren<Text>(true);
            txtDic.color = EstiloHud.Fondo;
            txtDic.fontStyle = FontStyle.Bold;

            // Banner de herramienta activa (centrado bajo la barra superior, sin obstruir el tablero)
            Image bannerHerr = CrearImagen("Banner_HerramientaActiva", enVivo, 0, 0, 920, 34, new Color(0.08f, 0.11f, 0.16f, 0.92f));
            bannerHerr.raycastTarget = false;
            bannerHerr.rectTransform.anchorMin = bannerHerr.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            bannerHerr.rectTransform.pivot = new Vector2(0.5f, 1f);
            bannerHerr.rectTransform.anchoredPosition = new Vector2(0, -70);

            Image bordeBannerHerr = CrearImagen("Borde_BannerHerramienta", bannerHerr.transform, 0, 0, 6, 34, EstiloHud.Secundario);
            bordeBannerHerr.raycastTarget = false;
            Text txtBannerHerr = CrearTexto("Texto_BannerHerramienta", bannerHerr.transform,
                "HERRAMIENTA: MANO · Clic en palancas o botón Test (T)",
                14, 0, 896, 34, 16, EstiloHud.Texto, TextAnchor.MiddleCenter);
            txtBannerHerr.fontStyle = FontStyle.Bold;

            // Tarjeta cerrable de Pista de Criterio (bajo el banner superior, oculta por defecto)
            Image tarjetaPista = CrearImagen("Tarjeta_PistaCriterio", enVivo, 0, 0, 860, 84, EstiloHud.Panel);
            tarjetaPista.rectTransform.anchorMin = tarjetaPista.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tarjetaPista.rectTransform.pivot = new Vector2(0.5f, 1f);
            tarjetaPista.rectTransform.anchoredPosition = new Vector2(0, -110);
            CrearImagen("Borde_Pista", tarjetaPista.transform, 0, 0, 6, 84, EstiloHud.Acento).raycastTarget = false;
            Text titPista = CrearTexto("Titulo_Pista", tarjetaPista.transform, "PISTA DE CRITERIO DE TALLER", 18, 8, 700, 22, 15, EstiloHud.Acento, TextAnchor.MiddleLeft);
            titPista.fontStyle = FontStyle.Bold;
            Text txtPista = CrearTexto("Texto_Pista", tarjetaPista.transform, string.Empty, 18, 30, 720, 48, 17, EstiloHud.Texto, TextAnchor.UpperLeft);
            Button btnCerrarPista = CrearBoton("Cerrar_Pista", tarjetaPista.transform, "Cerrar [X]", 746, 22, 100, 38, EstiloHud.Control);
            btnCerrarPista.GetComponentInChildren<Text>(true).fontSize = 15;
            tarjetaPista.gameObject.SetActive(false);

            // Toast de Feedback en vivo (abajo-centro, sobre la barra inferior, duración 3.5 s)
            Image panelToast = CrearImagen("Toast_FeedbackVivo", enVivo, 0, 0, 920, 46, new Color(0.05f, 0.08f, 0.12f, 0.96f));
            panelToast.raycastTarget = false;
            panelToast.rectTransform.anchorMin = panelToast.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            panelToast.rectTransform.pivot = new Vector2(0.5f, 0f);
            panelToast.rectTransform.anchoredPosition = new Vector2(0, 96);
            Image bordeToast = CrearImagen("Borde_Toast", panelToast.transform, 0, 0, 6, 46, EstiloHud.Acento);
            bordeToast.raycastTarget = false;
            Text txtToast = CrearTexto("Texto_Toast", panelToast.transform, string.Empty, 18, 4, 888, 38, 18, EstiloHud.Texto, TextAnchor.MiddleCenter);
            txtToast.fontStyle = FontStyle.Bold;
            panelToast.gameObject.SetActive(false);

            // Franja Inferior compacta (88 px) con herramientas [1], [2], [3]
            Image inf = CrearImagen("Franja_Inferior", enVivo, 0, 0, 0, 88, EstiloHud.Panel);
            inf.rectTransform.anchorMin = Vector2.zero;
            inf.rectTransform.anchorMax = Vector2.right;
            inf.rectTransform.pivot = Vector2.zero;

            Image bordeFb = CrearImagen("Borde_Feedback", inf.transform, 18, 6, 4, 26, EstiloHud.Acento);
            Text txtFb = CrearTexto("Texto_Feedback", inf.transform,
                "Controles: Alt+Arrastrar orbitar · Rueda zoom · [V] centrar · [H] Ayuda · [Esc] Salir de herramienta",
                0, 0, 0, 30, 17, EstiloHud.Secundario, TextAnchor.MiddleLeft);
            EstirarHorizontal(txtFb.rectTransform, 4, 30, 32, 20);

            RectTransform barraTools = CrearRect("Barra_Herramientas", inf.transform, 0, 0, 960, 44);
            barraTools.anchorMin = barraTools.anchorMax = new Vector2(0.5f, 0f);
            barraTools.pivot = new Vector2(0.5f, 0f);
            barraTools.anchoredPosition = new Vector2(0, 8);

            Button btnMano = CrearBoton("Tool_Mano", barraTools, "[1] MANO (Operar)", 0, 0, 290, 42, EstiloHud.Control);
            Button btnTester = CrearBoton("Tool_Tester", barraTools, "[2] TESTER (Multímetro)", 310, 0, 315, 42, EstiloHud.Control);
            Button btnReemplazar = CrearBoton("Tool_Reemplazar", barraTools, "[3] REEMPLAZAR MÓDULO", 645, 0, 315, 42, EstiloHud.Control);
            btnMano.GetComponentInChildren<Text>(true).fontSize = 19;
            btnTester.GetComponentInChildren<Text>(true).fontSize = 19;
            btnReemplazar.GetComponentInChildren<Text>(true).fontSize = 19;

            // Panel Lateral Multímetro Digital Industrial (costado derecho libre, sin tapar el tablero)
            Image panelMulti = CrearImagen("Panel_MultimetroDigital", enVivo, 0, 0, 360, 566, new Color(0.10f, 0.12f, 0.16f, 0.97f));
            panelMulti.rectTransform.anchorMin = panelMulti.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            panelMulti.rectTransform.pivot = new Vector2(1f, 0.5f);
            panelMulti.rectTransform.anchoredPosition = new Vector2(-18, -4);

            CrearImagen("Borde_Amarillo_Tester", panelMulti.transform, 0, 0, 360, 8, EstiloHud.Alerta);
            Text titMulti = CrearTexto("Titulo_Tester", panelMulti.transform, "MULTÍMETRO DIGITAL CAT III 600V", 14, 14, 332, 26, 17, EstiloHud.Alerta, TextAnchor.MiddleCenter);
            titMulti.fontStyle = FontStyle.Bold;

            Image fondoLcd = CrearImagen("LCD_Fondo", panelMulti.transform, 16, 46, 328, 114, new Color(0.11f, 0.17f, 0.12f, 1f));
            Text txtLcd = CrearTexto("LCD_Valor", fondoLcd.transform, "220 V~", 10, 8, 308, 66, 42, new Color(0.68f, 0.98f, 0.72f, 1f), TextAnchor.MiddleCenter);
            txtLcd.fontStyle = FontStyle.Bold;
            Text txtSubLcd = CrearTexto("LCD_Sub", fondoLcd.transform, "AC VOLTS · 600 V~ MAX", 10, 78, 308, 28, 15, EstiloHud.Secundario, TextAnchor.MiddleCenter);

            // Dos filas legibles de estado de puntas justo debajo del LCD
            Image cajaPuntas = CrearImagen("Caja_EstadoPuntas", panelMulti.transform, 16, 168, 328, 86, new Color(0.06f, 0.08f, 0.11f, 0.95f));
            Text txtNegra = CrearTexto("Punta_Negra", cajaPuntas.transform, "● NEGRA (Ref.): Sin apoyar — Clic der. en borne", 10, 6, 308, 36, 14, EstiloHud.Texto, TextAnchor.MiddleLeft);
            Text txtRoja = CrearTexto("Punta_Roja", cajaPuntas.transform, "● ROJA (Medir): Sin apoyar — Clic izq. en borne", 10, 44, 308, 36, 14, EstiloHud.Peligro, TextAnchor.MiddleLeft);

            CrearTexto("Label_Selector", panelMulti.transform, "ESCALA DEL MULTÍMETRO", 16, 262, 328, 22, 14, EstiloHud.Secundario, TextAnchor.MiddleCenter);
            Button btnOff = CrearBoton("Escala_OFF", panelMulti.transform, "OFF", 16, 288, 102, 48, EstiloHud.Control);
            Button btnVolt = CrearBoton("Escala_VAC", panelMulti.transform, "● V~ 600V", 126, 288, 108, 48, EstiloHud.Alerta);
            Button btnCont = CrearBoton("Escala_CONT", panelMulti.transform, "Ω CONT.", 242, 288, 102, 48, EstiloHud.Control);
            btnOff.GetComponentInChildren<Text>(true).fontSize = 16;
            btnVolt.GetComponentInChildren<Text>(true).fontSize = 16;
            btnCont.GetComponentInChildren<Text>(true).fontSize = 16;

            // Zona de recuperación de fusible quemado (oculta cuando el fusible está sano)
            Text txtAlertaFusible = CrearTexto("Alerta_Fusible", panelMulti.transform,
                "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos",
                16, 344, 328, 44, 15, EstiloHud.Peligro, TextAnchor.MiddleCenter);
            txtAlertaFusible.fontStyle = FontStyle.Bold;
            txtAlertaFusible.gameObject.SetActive(false);

            Button btnFusible = CrearBoton("Boton_ReemplazarFusible", panelMulti.transform, "Reemplazar Fusible", 16, 392, 328, 44, new Color(0.86f, 0.22f, 0.16f, 1f));
            Text txtBtnFus = btnFusible.GetComponentInChildren<Text>(true);
            txtBtnFus.fontSize = 18;
            txtBtnFus.fontStyle = FontStyle.Bold;
            txtBtnFus.color = Color.white;
            btnFusible.gameObject.SetActive(false);

            // Guía rápida dentro del panel
            CrearTexto("Ayuda_Puntas", panelMulti.transform,
                "• Clic der. en borne: Fijar / soltar Negra\n• Clic izq. en borne: Medir con Roja",
                16, 446, 328, 44, 14, EstiloHud.Secundario, TextAnchor.MiddleLeft);

            // Botones de escape siempre visibles en la base del tester
            Button btnSoltarPuntas = CrearBoton("Boton_SoltarPuntas", panelMulti.transform, "Soltar Puntas [X]", 16, 502, 160, 46, EstiloHud.Control);
            Button btnCerrarTester = CrearBoton("Boton_CerrarTester", panelMulti.transform, "Cerrar Tester [Esc]", 184, 502, 160, 46, new Color(0.20f, 0.28f, 0.38f, 1f));
            btnSoltarPuntas.GetComponentInChildren<Text>(true).fontSize = 15;
            btnCerrarTester.GetComponentInChildren<Text>(true).fontSize = 15;

            panelMulti.gameObject.SetActive(false);

            // Tooltip flotante dinámico de 3 líneas (Título, Función eléctrica, Acción contextual)
            Image panelTip = CrearImagen("Tooltip_220V", enVivo, 0, 0, 500, 118, EstiloHud.Panel);
            panelTip.raycastTarget = false;
            panelTip.rectTransform.anchorMin = panelTip.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panelTip.rectTransform.pivot = new Vector2(0f, 1f);
            Image bordeTip = CrearImagen("Borde_Tip", panelTip.transform, 0, 0, 6, 118, EstiloHud.Acento);
            bordeTip.raycastTarget = false;
            Text tipTit = CrearTexto("Tip_Titulo", panelTip.transform, string.Empty, 16, 8, 472, 28, 19, EstiloHud.Texto);
            tipTit.fontStyle = FontStyle.Bold;
            Text tipFunc = CrearTexto("Tip_Funcion", panelTip.transform, string.Empty, 16, 38, 472, 38, 16, EstiloHud.Secundario);
            Text tipAcc = CrearTexto("Tip_Accion", panelTip.transform, string.Empty, 16, 80, 472, 30, 16, EstiloHud.Acento);
            tipAcc.fontStyle = FontStyle.Bold;
            panelTip.gameObject.SetActive(false);

            // Panel desplegable Ayuda / Controles [H]
            Image panelAyuda = CrearImagen("Panel_AyudaControles", enVivo, 0, 0, 0, 0, new Color(0.02f, 0.03f, 0.05f, 0.84f));
            EstirarRect(panelAyuda.rectTransform);
            Button fondoCerrarAyuda = panelAyuda.gameObject.AddComponent<Button>();
            fondoCerrarAyuda.transition = Selectable.Transition.None;

            Image cajaAyuda = CrearImagen("Tarjeta_Ayuda", panelAyuda.transform, 0, 0, 960, 560, EstiloHud.Panel);
            CentrarRect(cajaAyuda.rectTransform);
            Text titAyuda = CrearTexto("Titulo_Ayuda", cajaAyuda.transform, "GUÍA RÁPIDA DE TALLER Y CONTROLES [H]", 36, 26, 888, 38, 28, EstiloHud.Acento);
            titAyuda.fontStyle = FontStyle.Bold;

            CrearTexto("Bloque_Herramientas", cajaAyuda.transform,
                "1. HERRAMIENTAS DE TALLER\n" +
                "• [1] MANO (Operar): Subir/bajar llaves térmicas, rearmar el Diferencial y presionar el botón azul T (Test).\n" +
                "• [2] TESTER (Multímetro): Elegí V~ 600V o Ω CONT. en el panel derecho. Clic derecho en un borne fija la Punta Negra (Ref.); clic izquierdo apoya la Punta Roja y mide. [X] suelta ambas puntas.\n" +
                "• [3] REEMPLAZAR MÓDULO: Cambia una térmica dañada. ¡Cortá primero la PIA General y verificá 0 V con el Tester!",
                36, 80, 888, 175, 19, EstiloHud.Texto);

            CrearTexto("Bloque_Camara", cajaAyuda.transform,
                "2. CÁMARA Y ESCAPE UNIVERSAL\n" +
                "• Alt + Arrastrar (o Clic medio): Orbitar alrededor del tablero   ·   Rueda del mouse: Zoom a los bornes\n" +
                "• [V]: Centrar vista frontal   ·   [Esc] o Clic derecho en fondo vacío: Soltar puntas / Salir de herramienta / Cerrar ventanas",
                36, 268, 888, 100, 19, EstiloHud.Texto);

            CrearTexto("Bloque_Colores", cajaAyuda.transform,
                "3. CÓDIGO DE COLORES NORMATIVO ARGENTINO (AEA 90364 / IRAM 2183)\n" +
                "• MARRÓN = Fase Viva (L · 220 V~)    ·    CELESTE = Neutro (N · 0 V~)    ·    VERDE-AMARILLO = Tierra (PE · 0 V)",
                36, 382, 888, 78, 19, EstiloHud.Alerta);

            Button btnCerrarAyuda = CrearBoton("Cerrar_Ayuda", cajaAyuda.transform, "Entendido · Volver al Tablero [Esc / H]", 36, 480, 420, 50, EstiloHud.Acento);
            Text txtCerrarAyuda = btnCerrarAyuda.GetComponentInChildren<Text>(true);
            txtCerrarAyuda.color = EstiloHud.Fondo;
            txtCerrarAyuda.fontStyle = FontStyle.Bold;
            txtCerrarAyuda.fontSize = 19;
            panelAyuda.gameObject.SetActive(false);

            // En Edit Mode dejamos Pantalla_EnVivo visible para que la captura vea las franjas limpias y el tablero despejado.
            enVivo.gameObject.SetActive(true);

            ser.FindProperty("_pantallaEnVivo").objectReferenceValue = enVivo.gameObject;
            ser.FindProperty("_textoOrdenTrabajo").objectReferenceValue = orden;
            ser.FindProperty("_textoCronometro").objectReferenceValue = crono;
            ser.FindProperty("_botonAyuda").objectReferenceValue = btnAyuda;
            ser.FindProperty("_botonPista").objectReferenceValue = btnPista;
            ser.FindProperty("_botonReiniciar").objectReferenceValue = btnReiniciar;
            ser.FindProperty("_botonEscenarios").objectReferenceValue = btnEscenarios;
            ser.FindProperty("_botonAudio").objectReferenceValue = btnAudio;
            ser.FindProperty("_textoAudio").objectReferenceValue = txtAud;
            ser.FindProperty("_botonAbrirDictamen").objectReferenceValue = btnDictamen;

            ser.FindProperty("_fondoBannerHerramienta").objectReferenceValue = bannerHerr;
            ser.FindProperty("_bordeBannerHerramienta").objectReferenceValue = bordeBannerHerr;
            ser.FindProperty("_textoBannerHerramienta").objectReferenceValue = txtBannerHerr;
            ser.FindProperty("_tarjetaPistaCriterio").objectReferenceValue = tarjetaPista.gameObject;
            ser.FindProperty("_textoPistaCriterio").objectReferenceValue = txtPista;
            ser.FindProperty("_botonCerrarPista").objectReferenceValue = btnCerrarPista;

            ser.FindProperty("_panelAyudaControles").objectReferenceValue = panelAyuda.gameObject;
            ser.FindProperty("_botonCerrarAyuda").objectReferenceValue = btnCerrarAyuda;
            ser.FindProperty("_fondoCerrarAyuda").objectReferenceValue = fondoCerrarAyuda;

            ser.FindProperty("_botonMano").objectReferenceValue = btnMano;
            ser.FindProperty("_botonTester").objectReferenceValue = btnTester;
            ser.FindProperty("_botonReemplazar").objectReferenceValue = btnReemplazar;
            ser.FindProperty("_bordeFeedback").objectReferenceValue = bordeFb;
            ser.FindProperty("_textoFeedback").objectReferenceValue = txtFb;
            ser.FindProperty("_panelToast").objectReferenceValue = panelToast.gameObject;
            ser.FindProperty("_bordeToast").objectReferenceValue = bordeToast;
            ser.FindProperty("_textoToast").objectReferenceValue = txtToast;

            ser.FindProperty("_panelMultimetro").objectReferenceValue = panelMulti.gameObject;
            ser.FindProperty("_fondoLcd").objectReferenceValue = fondoLcd;
            ser.FindProperty("_textoLcd").objectReferenceValue = txtLcd;
            ser.FindProperty("_textoSubLcd").objectReferenceValue = txtSubLcd;
            ser.FindProperty("_textoPuntaNegra").objectReferenceValue = txtNegra;
            ser.FindProperty("_textoPuntaRoja").objectReferenceValue = txtRoja;
            ser.FindProperty("_botonEscalaOff").objectReferenceValue = btnOff;
            ser.FindProperty("_botonEscalaVoltaje").objectReferenceValue = btnVolt;
            ser.FindProperty("_botonEscalaContinuidad").objectReferenceValue = btnCont;
            ser.FindProperty("_botonSoltarPuntas").objectReferenceValue = btnSoltarPuntas;
            ser.FindProperty("_botonCerrarTester").objectReferenceValue = btnCerrarTester;
            ser.FindProperty("_botonReemplazarFusible").objectReferenceValue = btnFusible;
            ser.FindProperty("_textoAlertaFusible").objectReferenceValue = txtAlertaFusible;

            ser.FindProperty("_panelTooltip").objectReferenceValue = panelTip.rectTransform;
            ser.FindProperty("_bordeTooltip").objectReferenceValue = bordeTip;
            ser.FindProperty("_textoTooltipTitulo").objectReferenceValue = tipTit;
            ser.FindProperty("_textoTooltipFuncion").objectReferenceValue = tipFunc;
            ser.FindProperty("_textoTooltipAccion").objectReferenceValue = tipAcc;
        }

        private static void AnclarArribaDerecha(Transform t, float xNeg, float yNeg, int fontSize)
        {
            RectTransform rt = (RectTransform)t;
            rt.anchorMin = rt.anchorMax = Vector2.one;
            rt.pivot = Vector2.one;
            rt.anchoredPosition = new Vector2(xNeg, yNeg);
            Text? txt = t.GetComponentInChildren<Text>(true);
            if (txt != null) txt.fontSize = fontSize;
        }

        private static void ConstruirModalDictamen220V(Transform canvas, SerializedObject ser)
        {
            Image modal = CrearImagen("Modal_Dictamen", canvas, 0, 0, 0, 0, new Color(0.02f, 0.03f, 0.05f, 0.86f));
            EstirarRect(modal.rectTransform);
            Button fondoCerrar = modal.gameObject.AddComponent<Button>();
            fondoCerrar.transition = Selectable.Transition.None;

            Image caja = CrearImagen("Tarjeta_Dictamen", modal.transform, 0, 0, 920, 620, EstiloHud.Panel);
            CentrarRect(caja.rectTransform);

            Text tit = CrearTexto("Titulo_Dictamen", caja.transform, "EMITIR DICTAMEN TÉCNICO Y CERRAR ORDEN", 36, 28, 848, 40, 28, EstiloHud.Acento);
            tit.fontStyle = FontStyle.Bold;
            CrearTexto("Sub_Dictamen", caja.transform, "Seleccioná el diagnóstico técnico que respaldan tus mediciones y maniobras:", 36, 76, 848, 32, 20, EstiloHud.Secundario);

            Button[] botones = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                string textoOp = (i + 1) + ". " + CatalogoTextosMonofasico220V.ObtenerTextoDictamen((DictamenTecnico220V)i);
                botones[i] = CrearBoton("Opcion_Dictamen_" + i, caja.transform, textoOp, 36, 128 + i * 74, 848, 60, EstiloHud.Control);
                Text t = botones[i].GetComponentInChildren<Text>(true);
                t.alignment = TextAnchor.MiddleLeft;
                t.fontSize = 21;
            }

            Button cancelar = CrearBoton("Cancelar_Dictamen", caja.transform, "Volver al tablero [Esc]", 36, 528, 320, 52, EstiloHud.Control);
            cancelar.GetComponentInChildren<Text>(true).fontSize = 20;
            modal.gameObject.SetActive(false);

            ser.FindProperty("_modalDictamen").objectReferenceValue = modal.gameObject;
            AsignarArrayReferencias(ser, "_botonesDictamen", botones);
            ser.FindProperty("_botonCancelarDictamen").objectReferenceValue = cancelar;
            ser.FindProperty("_fondoCerrarDictamen").objectReferenceValue = fondoCerrar;
        }

        private static void ConstruirPantallaBriefing220V(Transform canvas, SerializedObject ser)
        {
            Image pantalla = CrearImagen("Pantalla_Inicio_220V", canvas, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(pantalla.rectTransform);
            Image tarjeta = CrearImagen("Tarjeta_Briefing", pantalla.transform, 0, 0, 1080, 910, EstiloHud.Panel);
            CentrarRect(tarjeta.rectTransform);

            Text titulo = CrearTexto("Titulo", tarjeta.transform, "MÓDULO 1 · TABLERO MONOFÁSICO 220 V", 44, 28, 992, 48, 36, EstiloHud.Acento);
            titulo.fontStyle = FontStyle.Bold;
            CrearTexto("Subtitulo", tarjeta.transform,
                "SIMULADOR PRÁCTICO DE DIAGNÓSTICO Y PROTECCIONES · AEA 90364 / IRAM 2183 (50 Hz)",
                44, 82, 992, 32, 20, EstiloHud.Secundario);

            InputField nombre = CrearEntrada("Nombre", tarjeta.transform, "NOMBRE DEL OPERARIO", "Operario Demo", 44, 134, 476);
            InputField legajo = CrearEntrada("Legajo", tarjeta.transform, "LEGAJO / DNI", "LEG-001", 560, 134, 476);
            InputField inst = CrearEntrada("Institucion", tarjeta.transform, "INSTITUCIÓN / EMPRESA", "Centro de Capacitación", 44, 236, 476);
            InputField cohorte = CrearEntrada("Cohorte", tarjeta.transform, "COHORTE / CURSO", "Cohorte 2026", 560, 236, 476);

            Dropdown modo = CrearSelector("Modo", tarjeta.transform, "MODO DE SESIÓN", 44, 344, 340,
                "Práctica (con botón Pista)", "Evaluación (sin pistas)");
            Dropdown escenario = CrearSelector("Escenario", tarjeta.transform, "ESCENARIO DE TALLER (220 V ~ 50 Hz)", 408, 344, 628,
                CatalogoTextosMonofasico220V.ObtenerNombreEscenario(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones),
                CatalogoTextosMonofasico220V.ObtenerNombreEscenario(EscenarioMonofasico220V.Practica2_FugaTierraC2),
                CatalogoTextosMonofasico220V.ObtenerNombreEscenario(EscenarioMonofasico220V.Practica3_TermicaC1Danada));

            // Tarjeta con situación cotidiana del escenario seleccionado
            Image cajaEsc = CrearImagen("Caja_ResumenEscenario", tarjeta.transform, 44, 452, 992, 108, new Color(0.05f, 0.08f, 0.12f, 0.96f));
            CrearImagen("Borde_ResumenEsc", cajaEsc.transform, 0, 0, 6, 108, EstiloHud.Acento).raycastTarget = false;
            CrearTexto("Lbl_ResumenEsc", cajaEsc.transform, "SITUACIÓN DE TALLER", 18, 10, 950, 24, 15, EstiloHud.Acento).fontStyle = FontStyle.Bold;
            Text descEscenario = CrearTexto("Desc_Escenario", cajaEsc.transform,
                CatalogoTextosMonofasico220V.ObtenerResumenCotidianoEscenario(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones),
                18, 36, 956, 66, 19, EstiloHud.Texto);

            // Tarjeta con diferencia entre Modo Práctica y Modo Evaluación
            Image cajaModo = CrearImagen("Caja_ResumenModo", tarjeta.transform, 44, 574, 992, 68, new Color(0.05f, 0.08f, 0.12f, 0.96f));
            CrearImagen("Borde_ResumenModo", cajaModo.transform, 0, 0, 6, 68, EstiloHud.Exito).raycastTarget = false;
            Text descModo = CrearTexto("Desc_Modo", cajaModo.transform,
                CatalogoTextosMonofasico220V.ObtenerDescripcionModo(ModoSimulacion.Guiado),
                18, 10, 956, 48, 18, EstiloHud.Secundario, TextAnchor.MiddleLeft);

            CrearTexto("ResumenControles", tarjeta.transform,
                "CONTROLES RÁPIDOS: [1] Mano · [2] Tester (Clic der. Negra | Clic izq. Roja | [X] Soltar) · [3] Reemplazar · [H] Ayuda · [Esc] Salir\n" +
                "CÁMARA: Alt+Arrastrar orbitar · Rueda zoom a bornes · [V] centrar · [M] audio.",
                44, 658, 992, 74, 17, EstiloHud.Secundario);

            Text err = CrearTexto("ErrorInicio", tarjeta.transform, string.Empty, 44, 744, 992, 36, 20, EstiloHud.Peligro);
            Button iniciar = CrearBoton("Iniciar_Orden", tarjeta.transform, "Iniciar Orden de Trabajo", 44, 804, 992, 64, EstiloHud.Acento);
            Text txtIni = iniciar.GetComponentInChildren<Text>(true);
            txtIni.color = EstiloHud.Fondo;
            txtIni.fontStyle = FontStyle.Bold;

            // Desactivada en Edit Mode; Tablero220VHudController.Start() la activa automáticamente al entrar en Play Mode.
            pantalla.gameObject.SetActive(false);

            ser.FindProperty("_pantallaInicio").objectReferenceValue = pantalla.gameObject;
            ser.FindProperty("_nombre").objectReferenceValue = nombre;
            ser.FindProperty("_legajo").objectReferenceValue = legajo;
            ser.FindProperty("_institucion").objectReferenceValue = inst;
            ser.FindProperty("_cohorte").objectReferenceValue = cohorte;
            ser.FindProperty("_modo").objectReferenceValue = modo;
            ser.FindProperty("_escenario").objectReferenceValue = escenario;
            ser.FindProperty("_textoDescripcionEscenarioBriefing").objectReferenceValue = descEscenario;
            ser.FindProperty("_textoDescripcionModoBriefing").objectReferenceValue = descModo;
            ser.FindProperty("_errorInicio").objectReferenceValue = err;
            ser.FindProperty("_botonIniciar").objectReferenceValue = iniciar;
        }

        private static void ConstruirPantallaDebriefing220V(Transform canvas, SerializedObject ser)
        {
            Image pantalla = CrearImagen("Pantalla_Cierre_220V", canvas, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(pantalla.rectTransform);
            Image tarjeta = CrearImagen("Tarjeta_Debriefing", pantalla.transform, 0, 0, 1360, 930, EstiloHud.Panel);
            CentrarRect(tarjeta.rectTransform);

            Image banner = CrearImagen("Banner_Veredicto", tarjeta.transform, 40, 28, 1280, 106, EstiloHud.Control);
            Text veredicto = CrearTexto("Veredicto", banner.transform, "RESULTADO", 20, 10, 1240, 86, 32, EstiloHud.Texto, TextAnchor.MiddleCenter);
            veredicto.fontStyle = FontStyle.Bold;

            Text resumen = CrearTexto("ResumenFinal", tarjeta.transform, string.Empty, 40, 148, 1280, 42, 22, EstiloHud.Texto, TextAnchor.MiddleCenter);

            Text[] dims = new Text[4];
            Image[] barras = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                Image box = CrearImagen("Dim_" + i, tarjeta.transform, 40 + i * 324, 206, 308, 122, EstiloHud.Control);
                dims[i] = CrearTexto("Val_" + i, box.transform, string.Empty, 12, 10, 284, 72, 20, EstiloHud.Texto, TextAnchor.MiddleCenter);
                dims[i].fontStyle = FontStyle.Bold;

                Image fondoBarra = CrearImagen("BarraFondo_" + i, box.transform, 16, 92, 276, 16, new Color(0.05f, 0.07f, 0.10f, 1f));
                fondoBarra.raycastTarget = false;
                Image rellenoBarra = CrearImagen("BarraRelleno_" + i, fondoBarra.transform, 0, 0, 0, 0, EstiloHud.Exito);
                rellenoBarra.raycastTarget = false;
                EstirarRect(rellenoBarra.rectTransform);
                barras[i] = rellenoBarra;
            }

            CrearTexto("TituloHallazgos", tarjeta.transform, "RESUMEN DE ACIERTOS Y ERRORES DE TALLER", 40, 348, 1280, 32, 21, EstiloHud.Secundario);
            Image scrollFondo = CrearImagen("Scroll_Hallazgos", tarjeta.transform, 40, 388, 1280, 252, EstiloHud.Fondo);
            ScrollRect scroll = scrollFondo.gameObject.AddComponent<ScrollRect>();
            Image viewport = CrearImagen("Viewport", scrollFondo.transform, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(viewport.rectTransform, 16, 12, 16, 12);
            viewport.gameObject.AddComponent<RectMask2D>();
            Text hallazgos = CrearTexto("Texto_Hallazgos", viewport.transform, string.Empty, 0, 0, 0, 220, 21, EstiloHud.Texto);
            EstirarHorizontal(hallazgos.rectTransform, 0, 220);
            scroll.viewport = viewport.rectTransform;
            scroll.content = hallazgos.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;

            Text ruta = CrearTexto("RutaTelemetria", tarjeta.transform, string.Empty, 40, 662, 1280, 114, 19, EstiloHud.Exito);

            Button reintentar = CrearBoton("Boton_Reintentar", tarjeta.transform, "Reintentar", 40, 816, 400, 62, EstiloHud.Exito);
            Text txtReint = reintentar.GetComponentInChildren<Text>(true);
            txtReint.color = EstiloHud.Fondo;
            txtReint.fontStyle = FontStyle.Bold;

            Button nueva = CrearBoton("NuevaSesion", tarjeta.transform, "Elegir otro escenario", 464, 816, 432, 62, EstiloHud.Acento);
            Text txtNueva = nueva.GetComponentInChildren<Text>(true);
            txtNueva.color = EstiloHud.Fondo;
            txtNueva.fontStyle = FontStyle.Bold;

            Button abrir = CrearBoton("AbrirCarpeta", tarjeta.transform, "Abrir Carpeta Telemetría", 920, 816, 400, 62, EstiloHud.Control);

            pantalla.gameObject.SetActive(false);

            ser.FindProperty("_pantallaCierre").objectReferenceValue = pantalla.gameObject;
            ser.FindProperty("_bannerVeredicto").objectReferenceValue = banner;
            ser.FindProperty("_textoVeredicto").objectReferenceValue = veredicto;
            ser.FindProperty("_textoResumenFinal").objectReferenceValue = resumen;
            AsignarArrayReferencias(ser, "_textosDimensiones", dims);
            AsignarArrayReferencias(ser, "_barrasDimensiones", barras);
            ser.FindProperty("_textoHallazgos").objectReferenceValue = hallazgos;
            ser.FindProperty("_textoRutaTelemetria").objectReferenceValue = ruta;
            ser.FindProperty("_botonAbrirCarpeta").objectReferenceValue = abrir;
            ser.FindProperty("_botonReintentarDebriefing").objectReferenceValue = reintentar;
            ser.FindProperty("_botonNuevaSesion").objectReferenceValue = nueva;
        }

        private static void ConfigurarInteractuable220V(
            GameObject obj,
            TipoElemento220V tipo,
            ModuloTablero220V modulo,
            BorneMonofasicoId borne,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            Renderer[] renderersResaltado,
            GameObject? padContacto,
            Renderer? rendererPad)
        {
            XRSimpleInteractable xr = obj.GetComponent<XRSimpleInteractable>() ?? obj.AddComponent<XRSimpleInteractable>();
            xr.interactionManager = xrManager;
            Collider? colPropio = obj.GetComponent<Collider>();
            if (colPropio != null)
            {
                xr.colliders.Clear();
                xr.colliders.Add(colPropio);
            }

            ElementoInteractuable220V comp = obj.GetComponent<ElementoInteractuable220V>() ?? obj.AddComponent<ElementoInteractuable220V>();
            SerializedObject ser = new SerializedObject(comp);
            ser.FindProperty("_tipoElemento").enumValueIndex = (int)tipo;
            ser.FindProperty("_modulo").enumValueIndex = (int)modulo;
            ser.FindProperty("_borne").enumValueIndex = (int)borne;
            ser.FindProperty("_controlador").objectReferenceValue = controlador;
            AsignarArrayReferencias(ser, "_renderersResaltado", renderersResaltado);
            ser.FindProperty("_padContactoTester").objectReferenceValue = padContacto;
            ser.FindProperty("_rendererPadContacto").objectReferenceValue = rendererPad;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CablearControlador(TableroMonofasicoController controlador, ExportadorTelemetriaLocal exportador)
        {
            SerializedObject ser = new SerializedObject(controlador);
            ser.FindProperty("_exportador").objectReferenceValue = exportador;
            ser.FindProperty("_iniciarAutomaticamenteEnStart").boolValue = false;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CablearFeedbackVisual(
            FeedbackVisualTablero220V fb,
            TableroMonofasicoController controlador,
            Transform[] pivotesPalancas,
            Renderer[] ventanasEstado,
            Transform? botonTestVisual,
            Text? textoEstadoDiferencial,
            Renderer testigoC1,
            Renderer testigoC2,
            Renderer testigoC3,
            Text textoEstadoC1,
            Text textoEstadoC2,
            Text textoEstadoC3,
            Transform[] puntosBornes,
            Transform puntaNegra3D,
            Transform puntaRoja3D,
            LineRenderer cablePuntaNegra,
            LineRenderer cablePuntaRoja)
        {
            SerializedObject ser = new SerializedObject(fb);
            ser.FindProperty("_controlador").objectReferenceValue = controlador;
            AsignarArrayReferencias(ser, "_pivotesPalancas", pivotesPalancas);
            AsignarArrayReferencias(ser, "_ventanasEstado", ventanasEstado);
            ser.FindProperty("_botonTestVisual").objectReferenceValue = botonTestVisual;
            ser.FindProperty("_textoEstadoDiferencial").objectReferenceValue = textoEstadoDiferencial;
            ser.FindProperty("_testigoCargaC1").objectReferenceValue = testigoC1;
            ser.FindProperty("_testigoCargaC2").objectReferenceValue = testigoC2;
            ser.FindProperty("_testigoCargaC3").objectReferenceValue = testigoC3;
            ser.FindProperty("_textoEstadoTestigoC1").objectReferenceValue = textoEstadoC1;
            ser.FindProperty("_textoEstadoTestigoC2").objectReferenceValue = textoEstadoC2;
            ser.FindProperty("_textoEstadoTestigoC3").objectReferenceValue = textoEstadoC3;
            AsignarArrayReferencias(ser, "_puntosBornes", puntosBornes);
            ser.FindProperty("_puntaNegra3D").objectReferenceValue = puntaNegra3D;
            ser.FindProperty("_puntaRoja3D").objectReferenceValue = puntaRoja3D;
            ser.FindProperty("_cablePuntaNegra").objectReferenceValue = cablePuntaNegra;
            ser.FindProperty("_cablePuntaRoja").objectReferenceValue = cablePuntaRoja;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CablearInteractorYCamara(
            DesktopInteractor220V interactor,
            CamaraInspeccion220V camInspeccion,
            Camera camara,
            TableroMonofasicoController controlador,
            AudioFeedback220V audio,
            Tablero220VHudController hud)
        {
            SerializedObject sInt = new SerializedObject(interactor);
            sInt.FindProperty("_camara").objectReferenceValue = camara;
            sInt.FindProperty("_controlador").objectReferenceValue = controlador;
            sInt.FindProperty("_audioFeedback").objectReferenceValue = audio;
            sInt.FindProperty("_hud").objectReferenceValue = hud;
            sInt.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject sCam = new SerializedObject(camInspeccion);
            sCam.FindProperty("modoPassthroughMR").boolValue = false;
            sCam.FindProperty("_controlador").objectReferenceValue = controlador;
            sCam.FindProperty("_pivoteObjetivo").vector3Value = new Vector3(0f, 1.26f, -0.01f);
            sCam.FindProperty("_pitchInicial").floatValue = 2f;
            sCam.FindProperty("_distanciaInicial").floatValue = 0.94f;
            sCam.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CablearEfectoAccidente(
            EfectoAccidente220V fx,
            TableroMonofasicoController controlador,
            ParticleSystem psChispas,
            ParticleSystem psHumo,
            Light luzArco,
            Transform camTransform,
            Image flashHud)
        {
            SerializedObject ser = new SerializedObject(fx);
            ser.FindProperty("_controlador").objectReferenceValue = controlador;
            ser.FindProperty("_particulasChispas").objectReferenceValue = psChispas;
            ser.FindProperty("_particulasHumo").objectReferenceValue = psHumo;
            ser.FindProperty("_luzArco").objectReferenceValue = luzArco;
            ser.FindProperty("_camaraTransform").objectReferenceValue = camTransform;
            ser.FindProperty("_flashHud").objectReferenceValue = flashHud;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static XRInteractionManager AsegurarXRInteractionManager(Transform padre)
        {
            XRInteractionManager? ex = BuscarEnEscena<XRInteractionManager>(padre.gameObject.scene, true);
            if (ex != null) return ex;
            GameObject o = new GameObject("XR Interaction Manager");
            o.transform.SetParent(padre, false);
            return o.AddComponent<XRInteractionManager>();
        }

        private static void AsegurarEventSystem(Transform padre)
        {
            EventSystem? sis = BuscarEnEscena<EventSystem>(padre.gameObject.scene, true);
            if (sis == null)
            {
                GameObject o = new GameObject("EventSystem");
                o.transform.SetParent(padre, false);
                sis = o.AddComponent<EventSystem>();
            }

            foreach (BaseInputModule m in sis.GetComponents<BaseInputModule>())
            {
                if (!(m is InputSystemUIInputModule)) Undo.DestroyObjectImmediate(m);
            }

            InputSystemUIInputModule uiMod = sis.GetComponent<InputSystemUIInputModule>() ?? Undo.AddComponent<InputSystemUIInputModule>(sis.gameObject);
            if (uiMod.actionsAsset == null)
            {
                InputActionAsset? asset = BuscarAssetUiPersistido();
                if (asset != null) CablearReferenciasUi(uiMod, asset);
            }
            uiMod.enabled = true;
            sis.enabled = true;
            sis.gameObject.SetActive(true);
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

        private static bool IntentarInstanciarModeloCustom(string nombreSinExt, Transform visualRoot, Vector3 tamanoObjetivo)
        {
            string[] exts = new string[] { ".glb", ".fbx" };
            GameObject? prefab = null;
            for (int i = 0; i < exts.Length; i++)
            {
                string ruta = "Assets/_Project/Models/CustomGLB/" + nombreSinExt + exts[i];
                if (File.Exists(Path.GetFullPath(ruta)))
                {
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
                    if (prefab != null) break;
                }
            }
            if (prefab == null) return false;

            GameObject? inst = PrefabUtility.InstantiatePrefab(prefab, visualRoot) as GameObject;
            if (inst == null) inst = Object.Instantiate(prefab, visualRoot, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (Collider c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            Renderer[] rends = inst.GetComponentsInChildren<Renderer>(true);
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float esc = float.MaxValue;
                if (b.size.x > 0.001f) esc = Mathf.Min(esc, tamanoObjetivo.x / b.size.x);
                if (b.size.y > 0.001f) esc = Mathf.Min(esc, tamanoObjetivo.y / b.size.y);
                if (b.size.z > 0.001f) esc = Mathf.Min(esc, tamanoObjetivo.z / b.size.z);
                if (esc < float.MaxValue && esc > 0.0001f) inst.transform.localScale = Vector3.one * esc;
            }
            return true;
        }

        private static GameObject CrearPrimitiva(string nombre, PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 esc, Material mat, bool collider)
        {
            GameObject o = GameObject.CreatePrimitive(tipo);
            o.name = nombre;
            o.transform.SetParent(padre, false);
            o.transform.localPosition = pos;
            o.transform.localScale = esc;
            o.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
            {
                Collider? c = o.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return o;
        }

        private static Text CrearPlacaTextoWorldSpace(string nombre, Transform padre, Vector3 pos, Vector3 euler, float anchoM, float altoM, string contenido, int fontSize, Color color, TextAnchor align)
        {
            GameObject o = new GameObject(nombre, typeof(RectTransform));
            o.transform.SetParent(padre, false);
            o.transform.localPosition = pos;
            o.transform.localEulerAngles = euler;
            o.transform.localScale = new Vector3(0.001f, 0.001f, 0.001f);
            ((RectTransform)o.transform).sizeDelta = new Vector2(anchoM * 1000f, altoM * 1000f);
            Canvas cv = o.AddComponent<Canvas>();
            cv.renderMode = RenderMode.WorldSpace;

            GameObject tObj = new GameObject("Texto", typeof(RectTransform));
            tObj.transform.SetParent(o.transform, false);
            EstirarRect((RectTransform)tObj.transform);
            Text txt = tObj.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = color;
            txt.alignment = align;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = false;
            txt.raycastTarget = false;
            txt.text = contenido;
            return txt;
        }

        private static T? BuscarEnEscena<T>(Scene escena, bool incluirInactivos = false) where T : Component
        {
            foreach (GameObject r in escena.GetRootGameObjects())
            {
                T? c = r.GetComponentInChildren<T>(incluirInactivos);
                if (c != null) return c;
            }
            return null;
        }

        private static void AsignarArrayReferencias<T>(SerializedObject ser, string propName, T[] valores) where T : Object
        {
            SerializedProperty p = ser.FindProperty(propName);
            p.arraySize = valores.Length;
            for (int i = 0; i < valores.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = valores[i];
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

        private static void EstirarHorizontal(RectTransform r, float arriba, float alto, float izq = 0, float der = 0)
        {
            r.anchorMin = new Vector2(0, 1);
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(izq, -arriba);
            r.sizeDelta = new Vector2(-izq - der, alto);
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

        private static Text CrearTexto(string nombre, Transform padre, string contenido, float x, float y, float w, float h, int fontSize = 22, Color? color = null, TextAnchor align = TextAnchor.UpperLeft)
        {
            Text txt = CrearRect(nombre, padre, x, y, w, h).gameObject.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = fontSize;
            txt.color = color ?? EstiloHud.Texto;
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
            cb.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            btn.colors = cb;
            Text txt = CrearTexto("Etiqueta", img.transform, etiqueta, 0, 0, 0, 0, 22, EstiloHud.Texto, TextAnchor.MiddleCenter);
            EstirarRect(txt.rectTransform, 12, 4, 12, 4);
            return btn;
        }

        private static InputField CrearEntrada(string nombre, Transform padre, string etiqueta, string valor, float x, float y, float w)
        {
            CrearTexto(nombre + "_Lbl", padre, etiqueta, x, y, w, 28, 20, EstiloHud.Secundario);
            Image img = CrearImagen(nombre, padre, x, y + 32, w, 52, EstiloHud.Control);
            InputField inp = img.gameObject.AddComponent<InputField>();
            inp.targetGraphic = img;
            Text txt = CrearTexto("Texto", img.transform, string.Empty, 0, 0, 0, 0, 22, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(txt.rectTransform, 12, 6, 12, 6);
            inp.textComponent = txt;
            inp.text = valor;
            return inp;
        }

        private static Dropdown CrearSelector(string nombre, Transform padre, string etiqueta, float x, float y, float w, params string[] opciones)
        {
            CrearTexto(nombre + "_Lbl", padre, etiqueta, x, y, w, 28, 20, EstiloHud.Secundario);
            Image img = CrearImagen(nombre, padre, x, y + 32, w, 52, EstiloHud.Control);
            Dropdown dd = img.gameObject.AddComponent<Dropdown>();
            dd.targetGraphic = img;
            Text cap = CrearTexto("Label", img.transform, string.Empty, 0, 0, 0, 0, 20, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(cap.rectTransform, 12, 6, 40, 6);
            Text arr = CrearTexto("Flecha", img.transform, "v", w - 34, 8, 24, 34, 20, EstiloHud.Acento, TextAnchor.MiddleCenter);
            arr.raycastTarget = false;

            Image tpl = CrearImagen("Template", img.transform, 0, 0, w, 168, EstiloHud.Panel);
            tpl.rectTransform.anchorMin = Vector2.zero;
            tpl.rectTransform.anchorMax = Vector2.right;
            tpl.rectTransform.pivot = new Vector2(0, 1);
            tpl.rectTransform.anchoredPosition = new Vector2(0, -4);
            tpl.rectTransform.sizeDelta = new Vector2(0, 168);
            ScrollRect sr = tpl.gameObject.AddComponent<ScrollRect>();
            Image vp = CrearImagen("Viewport", tpl.transform, 0, 0, 0, 0, EstiloHud.Panel);
            EstirarRect(vp.rectTransform);
            vp.gameObject.AddComponent<RectMask2D>();
            RectTransform content = CrearRect("Content", vp.transform, 0, 0, 0, 52);
            EstirarHorizontal(content, 0, 52);
            Image item = CrearImagen("Item", content, 0, 0, 0, 52, EstiloHud.Control);
            EstirarHorizontal(item.rectTransform, 0, 52);
            Toggle tog = item.gameObject.AddComponent<Toggle>();
            tog.targetGraphic = item;
            Image marca = CrearImagen("Marca", item.transform, 10, 18, 14, 14, EstiloHud.Acento);
            marca.raycastTarget = false;
            tog.graphic = marca;
            tog.isOn = true;
            Text itemTxt = CrearTexto("ItemText", item.transform, string.Empty, 0, 0, 0, 0, 20, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(itemTxt.rectTransform, 34, 6, 12, 6);
            sr.viewport = vp.rectTransform;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            tpl.gameObject.SetActive(false);

            dd.captionText = cap;
            dd.template = tpl.rectTransform;
            dd.itemText = itemTxt;
            dd.options.Clear();
            for (int i = 0; i < opciones.Length; i++) dd.options.Add(new Dropdown.OptionData(opciones[i]));
            dd.value = 0;
            dd.RefreshShownValue();
            return dd;
        }
    }
}
