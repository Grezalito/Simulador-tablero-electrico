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
    /// Generador idempotente del Módulo 1: Tablero Seccional Monofásico 220 V ~ 50 Hz (AEA 90364 / IRAM 2183, MR-Ready).
    /// Construye mallas 3D esculpidas reales (DIN 43880, riel Omega 35 mm, cables curvos Bézier, multímetro físico 3D),
    /// carátulas 1024x1024 en terminología 100% argentina, iluminación Key+Fill+Rim HDRI y HUD Zero-GC completo.
    /// Opera exclusivamente sobre <c>Assets/_Project/Scenes/TableroMonofasico220V.unity</c> sin tocar el Módulo 2.
    /// </summary>
    public static class GeneradorTablero220VEditor
    {
        private const string RutaEscenaModulo1 = "Assets/_Project/Scenes/TableroMonofasico220V.unity";
        private const string NombreRaizEscena = "TableroMonofasico220V_Escena";
        private const string CarpetaTexturas = "Assets/_Project/Generated/Textures";
        private const string CarpetaMateriales = "Assets/_Project/Generated/Materials";

        private static readonly Color ColorFondoMR = new Color(0.067f, 0.082f, 0.114f, 1f); // #11151D
        private static readonly Color ColorNeutroCeleste = new Color(0.11f, 0.56f, 0.88f, 1f); // IRAM 2183 Celeste
        private static readonly Color ColorFaseMarron = new Color(0.48f, 0.24f, 0.10f, 1f); // IRAM 2183 Marrón
        private static readonly Color ColorPlasticoDin = new Color(0.88f, 0.90f, 0.92f, 1f);
        private static readonly Color ColorBroncePE = new Color(0.82f, 0.65f, 0.26f, 1f);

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
            public Material PunteraMetal = null!;
            public Material VentanaEstado = null!;
            public Material TestigoCarga = null!;
            public Material PadContacto = null!;
            public Material PuntaNegra = null!;
            public Material PuntaRoja = null!;
            public Material MultimetroAmarillo = null!;
            public Material MultimetroCarcasaOscura = null!;
            public Material MultimetroPantallaLcd = null!;
            public Material[] CaratulasDin = new Material[5];
        }

        private sealed class GruposFlujoFase
        {
            public readonly List<Renderer> Acometida = new List<Renderer>();
            public readonly List<Renderer> GeneralADisyuntor = new List<Renderer>();
            public readonly List<Renderer> PeineDistribucion = new List<Renderer>();
            public readonly List<Renderer> SalidaC1 = new List<Renderer>();
            public readonly List<Renderer> SalidaC2 = new List<Renderer>();
            public readonly List<Renderer> SalidaC3 = new List<Renderer>();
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
            MallasTablero220V mallas = GeneradorMallasTablero220V.GenerarTodasLasMallas();
            Materiales220V mats220 = GenerarMateriales220V(assetsBase);
            GeneradorPlantillasEjemploEditor.AsegurarPlantillasEjemplo();

            GameObject raiz = new GameObject(NombreRaizEscena);
            Undo.RegisterCreatedObjectUndo(raiz, "Construir Escena Módulo 1 (Tablero 220V)");

            // 1. XRInteractionManager (XRI 3.x)
            XRInteractionManager xrManager = AsegurarXRInteractionManager(raiz.transform);

            // 2. Iluminación de Estudio Key + Fill + Rim + HDRI + PostProcess + ReflectionProbe (MR-Ready sin paredes/piso)
            ConstruirIluminacionEstudioMR(raiz.transform, assetsBase, probeReutilizable);

            // 3. Controlador central, Feedback visual, Audio, VFX y Configurador Realidad Mixta
            GameObject managerObj = new GameObject("Simulador220V_Manager");
            managerObj.transform.SetParent(raiz.transform, false);
            ExportadorTelemetriaLocal exportador = managerObj.AddComponent<ExportadorTelemetriaLocal>();
            TableroMonofasicoController controlador = managerObj.AddComponent<TableroMonofasicoController>();
            FeedbackVisualTablero220V feedbackVisual = managerObj.AddComponent<FeedbackVisualTablero220V>();
            EfectoAccidente220V efectoAccidente = managerObj.AddComponent<EfectoAccidente220V>();
            AudioFeedback220V audioFeedback = ConstruirAudioFeedback220V(managerObj, controlador);
            ConfiguradorRealidadMixta220V configMR = managerObj.AddComponent<ConfiguradorRealidadMixta220V>();

            // 4. Hardware 3D Esculpido: Gabinete, Riel DIN Omega, 5 Módulos DIN, 21 Bornes, Cables Curvos y Multímetro 3D
            GameObject tableroRoot = new GameObject("TableroSeccional_220V");
            tableroRoot.transform.SetParent(raiz.transform, false);

            ConstruirGabinete220V(tableroRoot.transform, assetsBase, mallas, mats220);

            Transform[] modulosDinRoots = new Transform[5];
            Text[] textosEtiquetasModulos = new Text[5];
            Transform[] pivotesPalancas = new Transform[5];
            Renderer[] ventanasEstado = new Renderer[5];
            Transform[] puntosBornes = new Transform[21];
            Transform? botonTestVisual = null;
            Text? textoEstadoDiferencial = null;

            float[] posicionesX = new float[] { -0.20f, -0.10f, 0.00f, 0.10f, 0.20f };
            string[] titulosCortos = new string[]
            {
                "ITM GENERAL\nC25 · 220V~",
                "DISYUNTOR ID\n40A · 30mA",
                "TÉRMICA C1\nLUCES · IUG C10",
                "TÉRMICA C2\nTOMAS · TUG C16",
                "TÉRMICA C3\nTALLER · TUE C20"
            };

            for (int i = 0; i < 5; i++)
            {
                ModuloTablero220V mod = (ModuloTablero220V)i;
                ConstruirModuloDIN(
                    tableroRoot.transform,
                    mod,
                    new Vector3(posicionesX[i], 1.335f, -0.005f),
                    titulosCortos[i],
                    mallas,
                    mats220,
                    controlador,
                    xrManager,
                    out modulosDinRoots[i],
                    out textosEtiquetasModulos[i],
                    out pivotesPalancas[i],
                    out ventanasEstado[i],
                    out Transform? btnTest,
                    out Text? txtEstadoDiff,
                    puntosBornes);

                if (btnTest != null) botonTestVisual = btnTest;
                if (txtEstadoDiff != null) textoEstadoDiferencial = txtEstadoDiff;
            }

            // 5 Ranuras interactuables del riel DIN (POS 1 a POS 5) para Nivel 1B Armado Normativo
            GameObject raizRanurasDin = ConstruirRanurasArmadoDin(
                tableroRoot.transform,
                posicionesX,
                mats220,
                controlador,
                xrManager,
                out Renderer[] renderersRanurasDin);

            // Bornera PAT / PE inferior (Borne 21)
            puntosBornes[(int)BorneMonofasicoId.BarraPE] = ConstruirBarraPE(
                tableroRoot.transform,
                mallas,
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
                out Text textoNombreC1,
                out Text textoNombreC2,
                out Text textoNombreC3,
                out Text textoEstadoC1,
                out Text textoEstadoC2,
                out Text textoEstadoC3);

            // Cableado 3D curvo Bézier IRAM 2183 con punteras metálicas + grupos Flujo 220V
            GruposFlujoFase gruposFlujo = ConstruirCableadoCurvoIRAM2183(tableroRoot.transform, posicionesX, mats220, out GameObject raizCableadoCurvo);

            // Pool Zero-GC de 24 cables curvos 3D + 3 bajadas PAT interactuables para Obra 1B Etapa 2
            LineRenderer[] poolCablesObra = ConstruirPoolCablesObra3D(tableroRoot.transform, mats220);
            ConstruirSalidasPatObra3D(tableroRoot.transform, mats220, controlador, xrManager, out Transform[] puntosPatObra, out GameObject[] objsPatObra);

            // Pinza Amperométrica 3D (mordaza + 4 puntos de abrazo en conductores de Fase)
            ConstruirPinzaAmperometrica3D(tableroRoot.transform, posicionesX, mats220, controlador, xrManager, out Transform mordazaPinza3D, out Transform[] puntosPinza3D, out GameObject[] objsPuntoPinza);

            // Multímetro Físico 3D industrial junto al tablero (costado derecho en escena)
            ConstruirMultimetroFisico3D(
                tableroRoot.transform,
                mallas,
                mats220,
                controlador,
                xrManager,
                out Transform perillaMultimetro3D,
                out Text textoLcd3D,
                out Text textoSubLcd3D,
                out Transform jackCom3D,
                out Transform jackVOhm3D);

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
            CablearConfiguradorMR(configMR, camara, camInspeccion, tableroRoot.transform);
            CablearFeedbackVisual(
                feedbackVisual,
                controlador,
                modulosDinRoots,
                pivotesPalancas,
                ventanasEstado,
                botonTestVisual,
                textoEstadoDiferencial,
                textosEtiquetasModulos[0],
                textosEtiquetasModulos[2],
                textosEtiquetasModulos[3],
                textosEtiquetasModulos[4],
                raizCableadoCurvo,
                raizRanurasDin,
                renderersRanurasDin,
                poolCablesObra,
                puntosPatObra,
                objsPatObra,
                mats220.FaseMarron,
                mats220.NeutroCeleste,
                mats220.TierraPE,
                mordazaPinza3D,
                puntosPinza3D,
                objsPuntoPinza,
                testigoC1,
                testigoC2,
                testigoC3,
                textoNombreC1,
                textoNombreC2,
                textoNombreC3,
                textoEstadoC1,
                textoEstadoC2,
                textoEstadoC3,
                gruposFlujo,
                puntosBornes,
                perillaMultimetro3D,
                textoLcd3D,
                textoSubLcd3D,
                jackCom3D,
                jackVOhm3D,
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

            Debug.Log("[GeneradorTablero220VEditor] Escena Módulo 1 (Tablero Monofásico 220V · Mallas Esculpidas + Tester 3D + MR-Ready) guardada en " + RutaEscenaModulo1);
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
            m.PlasticoDin = CrearMaterialLit(shaderLit, "Mat220_PlasticoDIN", ColorPlasticoDin, 0.04f, 0.48f, null, Color.black);
            m.PalancaOscura = CrearMaterialLit(shaderLit, "Mat220_PalancaDIN", new Color(0.13f, 0.15f, 0.19f, 1f), 0.08f, 0.56f, null, Color.black);
            m.BotonTestAzul = CrearMaterialLit(shaderLit, "Mat220_BotonTestAzul", new Color(0.08f, 0.46f, 0.94f, 1f), 0.05f, 0.60f, null, new Color(0.02f, 0.10f, 0.22f, 1f));
            m.FaseMarron = CrearMaterialLit(shaderLit, "Mat220_FaseL_Marron", ColorFaseMarron, 0.06f, 0.54f, null, Color.black);
            m.NeutroCeleste = CrearMaterialLit(shaderLit, "Mat220_NeutroN_Celeste", ColorNeutroCeleste, 0.06f, 0.54f, null, Color.black);
            m.TierraPE = assetsBase.TierraPE;
            m.BroncePE = CrearMaterialLit(shaderLit, "Mat220_BroncePE", ColorBroncePE, 0.90f, 0.72f, null, Color.black);
            m.TornilloMetal = CrearMaterialLit(shaderLit, "Mat220_TornilloMetal", new Color(0.80f, 0.82f, 0.85f, 1f), 0.92f, 0.78f, null, Color.black);
            m.PunteraMetal = CrearMaterialLit(shaderLit, "Mat220_PunteraMetal", new Color(0.86f, 0.87f, 0.90f, 1f), 0.94f, 0.80f, null, Color.black);
            m.VentanaEstado = CrearMaterialLit(shaderLit, "Mat220_VentanaEstado", new Color(0.84f, 0.14f, 0.12f, 1f), 0.05f, 0.65f, null, new Color(0.25f, 0.04f, 0.04f, 1f));
            m.TestigoCarga = CrearMaterialLit(shaderLit, "Mat220_TestigoCarga", new Color(1.0f, 0.86f, 0.45f, 1f), 0.10f, 0.82f, null, new Color(2.2f, 1.7f, 0.55f, 1f));
            m.PadContacto = CrearMaterialLit(shaderLit, "Mat220_PadContactoTester", new Color(0.95f, 0.78f, 0.22f, 1f), 0.15f, 0.70f, null, new Color(0.45f, 0.35f, 0.08f, 1f));
            m.PuntaNegra = CrearMaterialLit(shaderLit, "Mat220_PuntaNegra", new Color(0.08f, 0.09f, 0.11f, 1f), 0.05f, 0.46f, null, Color.black);
            m.PuntaRoja = CrearMaterialLit(shaderLit, "Mat220_PuntaRoja", new Color(0.88f, 0.12f, 0.12f, 1f), 0.05f, 0.50f, null, new Color(0.18f, 0.02f, 0.02f, 1f));
            m.MultimetroAmarillo = CrearMaterialLit(shaderLit, "Mat220_MultimetroAmarillo", new Color(0.95f, 0.72f, 0.07f, 1f), 0.04f, 0.38f, null, Color.black);
            m.MultimetroCarcasaOscura = CrearMaterialLit(shaderLit, "Mat220_MultimetroCarcasa", new Color(0.12f, 0.14f, 0.17f, 1f), 0.08f, 0.46f, null, Color.black);
            m.MultimetroPantallaLcd = CrearMaterialLit(shaderLit, "Mat220_MultimetroLCD", new Color(0.10f, 0.18f, 0.13f, 1f), 0.05f, 0.75f, null, new Color(0.06f, 0.14f, 0.08f, 1f));

            Color[] acentos = new Color[]
            {
                new Color(0.78f, 0.18f, 0.15f, 1f), // ITM General C25
                new Color(0.10f, 0.46f, 0.88f, 1f), // Disyuntor ID 40A/30mA
                new Color(0.90f, 0.66f, 0.10f, 1f), // Térmica C1 Luces
                new Color(0.16f, 0.68f, 0.44f, 1f), // Térmica C2 Tomas
                new Color(0.56f, 0.34f, 0.84f, 1f)  // Térmica C3 Taller
            };

            string[] nombresTex = new string[]
            {
                "Tex_DIN220_ItmGeneral_1024.png",
                "Tex_DIN220_DisyuntorID_1024.png",
                "Tex_DIN220_TermicaC1_1024.png",
                "Tex_DIN220_TermicaC2_1024.png",
                "Tex_DIN220_TermicaC3_1024.png"
            };

            for (int i = 0; i < 5; i++)
            {
                Texture2D tex = GenerarTexturaCaratulaDin1024(nombresTex[i], acentos[i], i == 1);
                m.CaratulasDin[i] = CrearMaterialLit(shaderLit, "Mat220_Caratula_" + i, Color.white, 0.02f, 0.36f, tex, Color.black);
            }

            return m;
        }

        /// <summary>
        /// Genera carátula frontal serigrafiada de alta nitidez 1024×1024 sin marcas comerciales,
        /// con código IRAM 2183, marco de capacidad de ruptura y símbolo esquemático IEC/AEA (térmica o diferencial).
        /// </summary>
        private static Texture2D GenerarTexturaCaratulaDin1024(string archivo, Color colorBanda, bool esDiferencial)
        {
            string ruta = CarpetaTexturas + "/" + archivo;
            const int w = 1024;
            const int h = 1024;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pix = new Color[w * h];

            Color fondo = new Color(0.93f, 0.94f, 0.96f, 1f);
            Color borde = new Color(0.68f, 0.72f, 0.76f, 1f);
            Color linea = new Color(0.18f, 0.21f, 0.26f, 1f);
            Color grisSuave = new Color(0.84f, 0.86f, 0.90f, 1f);
            Color bandaMarron = ColorFaseMarron;
            Color bandaCeleste = ColorNeutroCeleste;

            for (int y = 0; y < h; y++)
            {
                int fila = y * w;
                for (int x = 0; x < w; x++)
                {
                    Color c = fondo;
                    if (x < 14 || x >= w - 14 || y < 14 || y >= h - 14) c = borde;
                    else if (y >= 850 && y < 984) c = colorBanda;
                    else if ((y >= 984 && y < 1010) || (y >= 14 && y < 40))
                    {
                        c = x < w / 2 ? bandaMarron : bandaCeleste;
                    }
                    else if (Math.Abs(x - w / 2) <= 4 && (y < 290 || y > 740)) c = borde;
                    else if ((Math.Abs(y - 290) <= 3 || Math.Abs(y - 740) <= 3) && x > 44 && x < w - 44) c = linea;
                    // Recuadro inferior para simbología IEC/AEA
                    else if (y > 58 && y < 272 && x > 58 && x < w - 58)
                    {
                        if (y < 64 || y > 266 || x < 64 || x > w - 64) c = grisSuave;
                        else c = new Color(0.96f, 0.97f, 0.98f, 1f);
                    }

                    pix[fila + x] = c;
                }
            }

            // Dibujar símbolo esquemático IEC/AEA en la zona inferior (y: 75..255)
            // Polos verticales L (x=320) y N (x=704)
            DibujarRect(pix, w, h, 316, 80, 324, 140, linea);
            DibujarRect(pix, w, h, 316, 195, 324, 255, linea);
            DibujarRect(pix, w, h, 700, 80, 708, 140, linea);
            DibujarRect(pix, w, h, 700, 195, 708, 255, linea);

            // Cuchillas diagonales de contacto móvil
            DibujarLinea(pix, w, h, 320, 140, 275, 196, 5, linea);
            DibujarLinea(pix, w, h, 704, 140, 659, 196, 5, linea);

            // Acoplamiento mecánico horizontal punteado entre polo L y polo N
            for (int sx = 305; sx < 680; sx += 34)
            {
                DibujarRect(pix, w, h, sx, 165, Math.Min(sx + 18, 680), 171, linea);
            }

            if (esDiferencial)
            {
                // Toroide diferencial rodeando ambos polos + lazo del botón de prueba T
                DibujarElipseHueca(pix, w, h, 512, 112, 230, 26, 5, colorBanda);
                DibujarLinea(pix, w, h, 742, 112, 845, 112, 4, colorBanda);
                DibujarLinea(pix, w, h, 845, 112, 845, 222, 4, colorBanda);
                DibujarLinea(pix, w, h, 845, 222, 704, 222, 4, colorBanda);
                DibujarRect(pix, w, h, 822, 148, 868, 184, colorBanda);
            }
            else
            {
                // Símbolo térmico (cuadrado) y magnético (arco) en ambos polos de la ITM
                DibujarRectHueco(pix, w, h, 286, 102, 318, 130, 4, linea);
                DibujarElipseHueca(pix, w, h, 304, 88, 16, 14, 4, linea);
                DibujarRectHueco(pix, w, h, 670, 102, 702, 130, 4, linea);
                DibujarElipseHueca(pix, w, h, 688, 88, 16, 14, 4, linea);
                // Recuadro poder de corte [ 6000 ] en el centro
                DibujarRectHueco(pix, w, h, 434, 88, 590, 136, 4, colorBanda);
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
                imp.maxTextureSize = 1024;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta)
                ?? throw new InvalidOperationException("No se pudo cargar textura generada: " + ruta);
        }

        private static void DibujarRect(Color[] pix, int w, int h, int x0, int y0, int x1, int y1, Color col)
        {
            x0 = Mathf.Clamp(x0, 0, w - 1);
            x1 = Mathf.Clamp(x1, 0, w - 1);
            y0 = Mathf.Clamp(y0, 0, h - 1);
            y1 = Mathf.Clamp(y1, 0, h - 1);
            for (int y = y0; y <= y1; y++)
            {
                int fila = y * w;
                for (int x = x0; x <= x1; x++) pix[fila + x] = col;
            }
        }

        private static void DibujarRectHueco(Color[] pix, int w, int h, int x0, int y0, int x1, int y1, int grosor, Color col)
        {
            DibujarRect(pix, w, h, x0, y0, x1, y0 + grosor, col);
            DibujarRect(pix, w, h, x0, y1 - grosor, x1, y1, col);
            DibujarRect(pix, w, h, x0, y0, x0 + grosor, y1, col);
            DibujarRect(pix, w, h, x1 - grosor, y0, x1, y1, col);
        }

        private static void DibujarLinea(Color[] pix, int w, int h, int x0, int y0, int x1, int y1, int grosor, Color col)
        {
            int pasos = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
            if (pasos == 0) return;
            int r = Math.Max(1, grosor / 2);
            for (int i = 0; i <= pasos; i++)
            {
                float t = i / (float)pasos;
                int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                DibujarRect(pix, w, h, cx - r, cy - r, cx + r, cy + r, col);
            }
        }

        private static void DibujarElipseHueca(Color[] pix, int w, int h, int cx, int cy, int rx, int ry, int grosor, Color col)
        {
            int pasos = 180;
            int r = Math.Max(1, grosor / 2);
            for (int i = 0; i < pasos; i++)
            {
                float a = (i / (float)pasos) * Mathf.PI * 2f;
                int x = cx + Mathf.RoundToInt(Mathf.Cos(a) * rx);
                int y = cy + Mathf.RoundToInt(Mathf.Sin(a) * ry);
                DibujarRect(pix, w, h, x - r, y - r, x + r, y + r, col);
            }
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
            // Key Light principal (frontal superior izquierda, sombras suaves)
            GameObject keyObj = new GameObject("Studio_KeyLight");
            keyObj.transform.SetParent(padre, false);
            keyObj.transform.rotation = Quaternion.Euler(28f, -26f, 0f);
            Light key = keyObj.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1.0f, 0.98f, 0.94f, 1f);
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.58f;

            // Fill Light frontal derecha suave para leer cavidades de bornes y LCD 3D
            GameObject fillObj = new GameObject("Studio_FillLight");
            fillObj.transform.SetParent(padre, false);
            fillObj.transform.rotation = Quaternion.Euler(14f, 38f, 0f);
            Light fill = fillObj.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.84f, 0.91f, 1.0f, 1f);
            fill.intensity = 0.42f;
            fill.shadows = LightShadows.None;

            // Rim Light trasera/superior para reflejos metálicos en tornillos, riel DIN Omega y bornera de bronce
            GameObject rimObj = new GameObject("Studio_RimLight");
            rimObj.transform.SetParent(padre, false);
            rimObj.transform.rotation = Quaternion.Euler(24f, 148f, 0f);
            Light rim = rimObj.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.72f, 0.86f, 1.0f, 1f);
            rim.intensity = 0.55f;
            rim.shadows = LightShadows.None;

            GameObject volObj = new GameObject("PostProcess_GlobalVolume");
            volObj.transform.SetParent(padre, false);
            Volume vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.sharedProfile = assetsBase.PostProcessProfile;

            // HDRI aerodynamics_workshop_2k.hdr para reflejos metálicos realistas (cámara usa SolidColor #11151D)
            if (assetsBase.SkyboxIndustrial != null)
            {
                RenderSettings.skybox = assetsBase.SkyboxIndustrial;
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 0.74f;
                RenderSettings.reflectionIntensity = 0.96f;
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
            probe.transform.localPosition = new Vector3(0.08f, 1.30f, -0.45f);
            probe.transform.localRotation = Quaternion.identity;
            probe.transform.localScale = Vector3.one;
            probe.enabled = true;
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.boxProjection = false;
            probe.size = new Vector3(3.2f, 3.2f, 3.2f);
            probe.intensity = 0.90f;
            probe.resolution = 256;
        }

        private static void ConstruirGabinete220V(
            Transform padre,
            AssetsIndustrialesGenerados assetsBase,
            MallasTablero220V mallas,
            Materiales220V mats220)
        {
            GameObject gab = new GameObject("Gabinete_Monofasico_220V");
            gab.transform.SetParent(padre, false);
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(gab.transform, false);

            bool customOk = IntentarInstanciarModeloCustom("Gabinete220V", visualRoot.transform, new Vector3(0.62f, 0.56f, 0.14f));
            if (!customOk)
            {
                // Gabinete esculpido con marco perimetral biselado + PBR acero Poly Haven
                CrearObjetoMalla("Cuerpo_Gabinete_Biselado", mallas.GabineteBiselado, visualRoot.transform, new Vector3(0f, 1.30f, 0.008f), Vector3.zero, assetsBase.AceroGabinete);

                // Placa interior grafito de montaje + regleta portacables superior e inferior
                CrearPrimitiva("Placa_Interior", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.30f, 0.054f), new Vector3(0.56f, 0.49f, 0.008f), assetsBase.AceroMarco, false);
                CrearPrimitiva("CableCanal_Superior", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.468f, 0.036f), new Vector3(0.54f, 0.022f, 0.024f), assetsBase.CableCanalGris, false);
                CrearPrimitiva("CableCanal_Inferior", PrimitiveType.Cube, visualRoot.transform, new Vector3(0f, 1.182f, 0.038f), new Vector3(0.54f, 0.020f, 0.024f), assetsBase.CableCanalGris, false);

                // Riel DIN Omega 35 mm esculpido real (acero cepillado PBR metal_plate_02)
                CrearObjetoMalla("Riel_DIN_Omega35mm", mallas.RielDinOmega, visualRoot.transform, new Vector3(0f, 1.335f, 0.034f), Vector3.zero, assetsBase.MetalGalvanizado);

                // Prensaestopas superior de acometida 220V
                CrearPrimitiva("Prensaestopa_Acometida", PrimitiveType.Cylinder, visualRoot.transform, new Vector3(-0.20f, 1.588f, 0.015f), new Vector3(0.032f, 0.016f, 0.032f), assetsBase.AceroMarco, false);
            }

            // Encabezado técnico normativo AEA 90364 / IRAM 2183
            CrearPlacaTextoWorldSpace(
                "Placa_Cabecera_220V",
                gab.transform,
                new Vector3(0f, 1.566f, -0.058f),
                Vector3.zero,
                0.58f,
                0.022f,
                "TABLERO SECCIONAL MONOFÁSICO · 220 V ~ 50 Hz · AEA 90364 / IRAM 2183",
                13,
                new Color(0.95f, 0.97f, 1f, 1f),
                TextAnchor.MiddleCenter);

            // Leyenda IRAM 2183 discreta
            CrearPlacaTextoWorldSpace(
                "Placa_Leyenda_IRAM",
                gab.transform,
                new Vector3(0.135f, 1.516f, 0.044f),
                Vector3.zero,
                0.27f,
                0.020f,
                "L: MARRÓN · N: CELESTE · PAT: VERDE-AMARILLO",
                9,
                new Color(0.84f, 0.89f, 0.94f, 1f),
                TextAnchor.MiddleRight);
        }

        private static void ConstruirModuloDIN(
            Transform padre,
            ModuloTablero220V modulo,
            Vector3 posicion,
            string etiquetaFrontal,
            MallasTablero220V mallas,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            out Transform moduloRoot,
            out Text textoEtiquetaModulo,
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
            moduloRoot = modObj.transform;

            BoxCollider colCuerpo = modObj.AddComponent<BoxCollider>();
            colCuerpo.center = new Vector3(0f, 0f, 0.002f);
            colCuerpo.size = new Vector3(0.084f, 0.136f, 0.068f);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(modObj.transform, false);

            Renderer[] renderersCuerpo;
            bool customOk = IntentarInstanciarModeloCustom("ModuloDIN", visualRoot.transform, new Vector3(0.084f, 0.136f, 0.068f));
            if (!customOk)
            {
                // Cuerpo DIN bipolar esculpido real (cavidades bornes, divisor aislante L|N, biseles frontales)
                GameObject cuerpoDin = CrearObjetoMalla("Cuerpo_DIN_Esculpido", mallas.CuerpoModuloDin, visualRoot.transform, Vector3.zero, Vector3.zero, mats.PlasticoDin);

                // Placa frontal serigrafiada 1024×1024
                GameObject frente = CrearPrimitiva("Caratula_Frontal_1024", PrimitiveType.Quad, visualRoot.transform, new Vector3(0f, 0f, -0.0346f), new Vector3(0.074f, 0.065f, 1f), mats.CaratulasDin[idxMod], false);
                frente.transform.localEulerAngles = Vector3.zero;

                renderersCuerpo = new Renderer[] { cuerpoDin.GetComponent<Renderer>() };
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

            // Etiqueta WorldSpace frontal 100% argentina
            textoEtiquetaModulo = CrearPlacaTextoWorldSpace(
                "Etiqueta_DIN_" + modulo,
                modObj.transform,
                new Vector3(0f, 0.020f, -0.036f),
                Vector3.zero,
                0.074f,
                0.022f,
                etiquetaFrontal,
                9,
                new Color(0.08f, 0.10f, 0.14f, 1f),
                TextAnchor.MiddleCenter);

            // Ventana mecánica indicadora de estado (ON / OFF / DISP)
            GameObject ventanaObj = CrearPrimitiva("Ventana_Estado", PrimitiveType.Cube, modObj.transform, new Vector3(-0.020f, 0.002f, -0.035f), new Vector3(0.015f, 0.0065f, 0.003f), mats.VentanaEstado, false);
            ventanaEstado = ventanaObj.GetComponent<Renderer>();

            // Palanca bipolar ergonómica esculpida (animada con Quaternion.Slerp)
            GameObject pivoteObj = new GameObject("Pivote_Palanca");
            pivoteObj.transform.SetParent(modObj.transform, false);
            pivoteObj.transform.localPosition = new Vector3(0f, -0.011f, -0.030f);
            pivotePalanca = pivoteObj.transform;

            GameObject palancaInteract = new GameObject("Palanca_Interactuable");
            palancaInteract.transform.SetParent(pivoteObj.transform, false);
            palancaInteract.transform.localPosition = new Vector3(0f, 0f, -0.012f);
            BoxCollider colPalanca = palancaInteract.AddComponent<BoxCollider>();
            colPalanca.size = new Vector3(0.056f, 0.026f, 0.032f);

            GameObject mallaPalanca = CrearObjetoMalla("Palanca_Bipolar_Esculpida", mallas.PalancaBipolar, palancaInteract.transform, Vector3.zero, Vector3.zero, mats.PalancaOscura);

            ConfigurarInteractuable220V(
                palancaInteract,
                TipoElemento220V.PalancaModulo,
                modulo,
                BorneMonofasicoId.BarraPE,
                controlador,
                xrManager,
                new Renderer[] { mallaPalanca.GetComponent<Renderer>() },
                null,
                null);

            // Botón azul esculpido 'Test (T)' exclusivo del Disyuntor Diferencial
            if (modulo == ModuloTablero220V.Diferencial)
            {
                GameObject btnObj = new GameObject("Boton_Test_T");
                btnObj.transform.SetParent(modObj.transform, false);
                btnObj.transform.localPosition = new Vector3(0.021f, 0.003f, -0.037f);
                BoxCollider colBtn = btnObj.AddComponent<BoxCollider>();
                colBtn.size = new Vector3(0.020f, 0.016f, 0.014f);

                GameObject cuerpoBtn = CrearObjetoMalla("Visual_BotonT_Esculpido", mallas.BotonTestEsculpido, btnObj.transform, Vector3.zero, Vector3.zero, mats.BotonTestAzul);
                CrearPlacaTextoWorldSpace("Etiqueta_T", btnObj.transform, new Vector3(0f, 0f, -0.0056f), Vector3.zero, 0.014f, 0.010f, "T", 9, Color.white, TextAnchor.MiddleCenter);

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

                textoEstadoDiferencial = CrearPlacaTextoWorldSpace(
                    "Estado_Diferencial_Badge",
                    modObj.transform,
                    new Vector3(0f, -0.026f, -0.0365f),
                    Vector3.zero,
                    0.074f,
                    0.013f,
                    "ON · 30mA",
                    8,
                    new Color(0.08f, 0.24f, 0.48f, 1f),
                    TextAnchor.MiddleCenter);
            }

            // 4 Bornes medibles reales alojados en las cavidades del módulo DIN con tornillo ranurado 3D
            BorneMonofasicoId bInL = (BorneMonofasicoId)(idxMod * 4 + 0);
            BorneMonofasicoId bInN = (BorneMonofasicoId)(idxMod * 4 + 1);
            BorneMonofasicoId bOutL = (BorneMonofasicoId)(idxMod * 4 + 2);
            BorneMonofasicoId bOutN = (BorneMonofasicoId)(idxMod * 4 + 3);

            puntosBornes[(int)bInL] = ConstruirBorneModulo(modObj.transform, bInL, new Vector3(-0.019f, 0.052f, -0.011f), mats.FaseMarron, mallas, mats, controlador, xrManager, "L");
            puntosBornes[(int)bInN] = ConstruirBorneModulo(modObj.transform, bInN, new Vector3(0.019f, 0.052f, -0.011f), mats.NeutroCeleste, mallas, mats, controlador, xrManager, "N");
            puntosBornes[(int)bOutL] = ConstruirBorneModulo(modObj.transform, bOutL, new Vector3(-0.019f, -0.052f, -0.011f), mats.FaseMarron, mallas, mats, controlador, xrManager, "L");
            puntosBornes[(int)bOutN] = ConstruirBorneModulo(modObj.transform, bOutN, new Vector3(0.019f, -0.052f, -0.011f), mats.NeutroCeleste, mallas, mats, controlador, xrManager, "N");
        }

        private static GameObject ConstruirRanurasArmadoDin(
            Transform padre,
            float[] posicionesX,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            out Renderer[] renderersRanuras)
        {
            GameObject cont = new GameObject("Ranuras_ArmadoDIN");
            cont.transform.SetParent(padre, false);

            Shader shaderLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("No se encontró 'Universal Render Pipeline/Lit'.");
            Material matRanura = CrearMaterialLit(shaderLit, "Mat220_RanuraArmadoDIN", new Color(0.16f, 0.24f, 0.34f, 1f), 0.12f, 0.45f, null, Color.black);

            renderersRanuras = new Renderer[5];
            for (int i = 0; i < 5; i++)
            {
                GameObject slot = new GameObject("RanuraDIN_POS" + (i + 1));
                slot.transform.SetParent(cont.transform, false);
                slot.transform.localPosition = new Vector3(posicionesX[i], 1.335f, 0.018f);

                BoxCollider col = slot.AddComponent<BoxCollider>();
                col.size = new Vector3(0.086f, 0.140f, 0.026f);

                GameObject placa = CrearPrimitiva("Marco_Ranura_" + (i + 1), PrimitiveType.Cube, slot.transform, Vector3.zero, new Vector3(0.084f, 0.138f, 0.008f), matRanura, false);
                renderersRanuras[i] = placa.GetComponent<Renderer>();

                string tituloPos = i == 0 ? "POS 1\nENTRADA LÍNEA" : ("POS " + (i + 1));
                CrearPlacaTextoWorldSpace(
                    "Etiqueta_POS_" + (i + 1),
                    slot.transform,
                    new Vector3(0f, 0.012f, -0.006f),
                    Vector3.zero,
                    0.080f,
                    0.044f,
                    tituloPos,
                    11,
                    new Color(0.92f, 0.96f, 1f, 1f),
                    TextAnchor.MiddleCenter);

                ConfigurarInteractuable220V(
                    slot,
                    TipoElemento220V.RanuraArmadoDin,
                    ModuloTablero220V.PiaGeneral,
                    BorneMonofasicoId.BarraPE,
                    controlador,
                    xrManager,
                    new Renderer[] { renderersRanuras[i] },
                    null,
                    null,
                    i);
            }

            cont.SetActive(false);
            return cont;
        }

        private static Transform ConstruirBorneModulo(
            Transform padre,
            BorneMonofasicoId borneId,
            Vector3 posLocal,
            Material matCollar,
            MallasTablero220V mallas,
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

            // Collar aislante IRAM 2183 + tornillo ranurado metálico 3D real
            GameObject collar = CrearPrimitiva("Collar_" + letra, PrimitiveType.Cylinder, borneObj.transform, new Vector3(0f, 0f, 0.002f), new Vector3(0.015f, 0.004f, 0.015f), matCollar, false);
            collar.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject tornillo = CrearObjetoMalla("Tornillo_Ranurado3D", mallas.TornilloRanurado, borneObj.transform, new Vector3(0f, 0f, -0.003f), Vector3.zero, mats.TornilloMetal);

            GameObject pad = CrearPrimitiva("Pad_Contacto_Tester", PrimitiveType.Cylinder, borneObj.transform, new Vector3(0f, 0f, -0.007f), new Vector3(0.022f, 0.0018f, 0.022f), mats.PadContacto, false);
            pad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            pad.SetActive(false);

            GameObject puntoContacto = new GameObject("PuntoContacto");
            puntoContacto.transform.SetParent(borneObj.transform, false);
            puntoContacto.transform.localPosition = new Vector3(0f, 0f, -0.009f);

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
            MallasTablero220V mallas,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager)
        {
            GameObject barraObj = new GameObject("Borne_BarraPE");
            barraObj.transform.SetParent(padre, false);
            barraObj.transform.localPosition = new Vector3(0f, 1.115f, 0.015f);

            BoxCollider col = barraObj.AddComponent<BoxCollider>();
            col.size = new Vector3(0.36f, 0.036f, 0.034f);

            CrearPrimitiva("Aislador_PAT_Izq", PrimitiveType.Cube, barraObj.transform, new Vector3(-0.165f, 0f, 0.010f), new Vector3(0.026f, 0.024f, 0.024f), mats.TierraPE, false);
            CrearPrimitiva("Aislador_PAT_Der", PrimitiveType.Cube, barraObj.transform, new Vector3(0.165f, 0f, 0.010f), new Vector3(0.026f, 0.024f, 0.024f), mats.TierraPE, false);
            GameObject barraBronce = CrearPrimitiva("Barra_Bronce_PAT", PrimitiveType.Cube, barraObj.transform, Vector3.zero, new Vector3(0.32f, 0.016f, 0.015f), mats.BroncePE, false);

            for (int i = 0; i < 5; i++)
            {
                float x = -0.12f + i * 0.06f;
                CrearObjetoMalla("Tornillo_PAT_" + i, mallas.TornilloRanurado, barraObj.transform, new Vector3(x, 0f, -0.0085f), Vector3.zero, mats.TornilloMetal);
            }

            GameObject padPE = CrearPrimitiva("Pad_Contacto_PAT", PrimitiveType.Cube, barraObj.transform, new Vector3(0f, 0f, -0.012f), new Vector3(0.33f, 0.022f, 0.003f), mats.PadContacto, false);
            padPE.SetActive(false);

            CrearPlacaTextoWorldSpace(
                "Etiqueta_BarraPAT",
                barraObj.transform,
                new Vector3(0f, -0.024f, -0.008f),
                Vector3.zero,
                0.34f,
                0.018f,
                "BORNERA PAT / PE · PUESTA A TIERRA (0 V)",
                10,
                new Color(0.95f, 0.90f, 0.30f, 1f),
                TextAnchor.MiddleCenter);

            GameObject puntoPE = new GameObject("PuntoContacto_PAT");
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
            out Text textoNombreC1,
            out Text textoNombreC2,
            out Text textoNombreC3,
            out Text textoEstadoC1,
            out Text textoEstadoC2,
            out Text textoEstadoC3)
        {
            GameObject barra = new GameObject("Barra_TestigosCarga");
            barra.transform.SetParent(padre, false);
            barra.transform.localPosition = new Vector3(0f, 0.972f, -0.010f);

            CrearPrimitiva("Chasis_Testigos", PrimitiveType.Cube, barra.transform, Vector3.zero, new Vector3(0.58f, 0.082f, 0.070f), assetsBase.AceroMarco, false);

            testigoC1 = CrearTestigoUnitario(barra.transform, "Testigo_C1_Luces", "C1 LUCES (IUG C10)", new Vector3(-0.175f, 0f, -0.036f), mats.TestigoCarga, assetsBase.MetalGalvanizado, out textoNombreC1, out textoEstadoC1);
            testigoC2 = CrearTestigoUnitario(barra.transform, "Testigo_C2_Tomas", "C2 TOMAS (TUG C16)", new Vector3(0.00f, 0f, -0.036f), mats.TestigoCarga, assetsBase.MetalGalvanizado, out textoNombreC2, out textoEstadoC2);
            testigoC3 = CrearTestigoUnitario(barra.transform, "Testigo_C3_Taller", "C3 TALLER (TUE C20)", new Vector3(0.175f, 0f, -0.036f), mats.TestigoCarga, assetsBase.MetalGalvanizado, out textoNombreC3, out textoEstadoC3);
        }

        private static Renderer CrearTestigoUnitario(
            Transform padre,
            string nombre,
            string etiqueta,
            Vector3 posLocal,
            Material matLampara,
            Material matBisel,
            out Text textoNombre,
            out Text textoEstado)
        {
            GameObject obj = new GameObject(nombre);
            obj.transform.SetParent(padre, false);
            obj.transform.localPosition = posLocal;

            GameObject bisel = CrearPrimitiva("Bisel", PrimitiveType.Cylinder, obj.transform, new Vector3(-0.064f, 0f, 0f), new Vector3(0.028f, 0.006f, 0.028f), matBisel, false);
            bisel.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

            GameObject lente = CrearPrimitiva("Lente_Testigo", PrimitiveType.Sphere, obj.transform, new Vector3(-0.064f, 0f, -0.004f), new Vector3(0.022f, 0.022f, 0.013f), matLampara, false);

            textoNombre = CrearPlacaTextoWorldSpace(
                "Etiqueta_" + nombre,
                obj.transform,
                new Vector3(0.016f, 0.011f, -0.004f),
                Vector3.zero,
                0.132f,
                0.022f,
                etiqueta,
                10,
                new Color(0.95f, 0.97f, 1f, 1f),
                TextAnchor.MiddleLeft);

            textoEstado = CrearPlacaTextoWorldSpace(
                "Estado_" + nombre,
                obj.transform,
                new Vector3(0.016f, -0.012f, -0.004f),
                Vector3.zero,
                0.132f,
                0.020f,
                "220 V · OK",
                10,
                new Color(0.42f, 0.96f, 0.58f, 1f),
                TextAnchor.MiddleLeft);

            return lente.GetComponent<Renderer>();
        }

        private static GruposFlujoFase ConstruirCableadoCurvoIRAM2183(Transform padre, float[] xs, Materiales220V mats, out GameObject raizCableado)
        {
            GameObject cables = new GameObject("Cableado_Curvo_IRAM2183");
            cables.transform.SetParent(padre, false);
            raizCableado = cables;
            GruposFlujoFase grupos = new GruposFlujoFase();

            const float r = 0.0048f;
            float yMod = 1.335f;
            float yIn = yMod + 0.056f;
            float yOut = yMod - 0.056f;
            float zBorn = -0.016f;
            float zCanalSup = 0.022f;
            float zCanalInf = 0.024f;

            // 1. Acometida de red 220V (Fase Marrón + Neutro Celeste -> ITM General C25)
            Renderer rAcomL = CrearCableCurvoConPunteras(cables.transform, "Cable_Acometida_L", mats.FaseMarron, mats.PunteraMetal, r,
                new Vector3(xs[0] - 0.019f, 1.565f, 0.016f),
                new Vector3(xs[0] - 0.019f, 1.468f, 0.016f),
                new Vector3(xs[0] - 0.019f, 1.422f, zBorn),
                new Vector3(xs[0] - 0.019f, yIn, zBorn));
            grupos.Acometida.Add(rAcomL);

            CrearCableCurvoConPunteras(cables.transform, "Cable_Acometida_N", mats.NeutroCeleste, mats.PunteraMetal, r,
                new Vector3(xs[0] + 0.019f, 1.565f, 0.016f),
                new Vector3(xs[0] + 0.019f, 1.468f, 0.016f),
                new Vector3(xs[0] + 0.019f, 1.422f, zBorn),
                new Vector3(xs[0] + 0.019f, yIn, zBorn));

            // 2. Puente ITM General C25 (salida) -> Disyuntor Diferencial (entrada)
            Renderer rGenDiffL = CrearCableCurvoConPunteras(cables.transform, "Cable_Puente_GenDiff_L", mats.FaseMarron, mats.PunteraMetal, r,
                new Vector3(xs[0] - 0.019f, yOut, zBorn),
                new Vector3(xs[0] - 0.019f, 1.232f, zCanalInf),
                new Vector3(-0.150f, 1.232f, zCanalInf),
                new Vector3(-0.150f, 1.448f, zCanalSup),
                new Vector3(xs[1] - 0.019f, 1.448f, zCanalSup),
                new Vector3(xs[1] - 0.019f, yIn, zBorn));
            grupos.GeneralADisyuntor.Add(rGenDiffL);

            CrearCableCurvoConPunteras(cables.transform, "Cable_Puente_GenDiff_N", mats.NeutroCeleste, mats.PunteraMetal, r,
                new Vector3(xs[0] + 0.019f, yOut, zBorn),
                new Vector3(xs[0] + 0.019f, 1.216f, zCanalInf),
                new Vector3(-0.140f, 1.216f, zCanalInf),
                new Vector3(-0.140f, 1.462f, zCanalSup),
                new Vector3(xs[1] + 0.019f, 1.462f, zCanalSup),
                new Vector3(xs[1] + 0.019f, yIn, zBorn));

            // 3. Salida Disyuntor -> Peine superior de distribución hacia C1, C2 y C3
            Renderer rAlimPeineL = CrearCableCurvoConPunteras(cables.transform, "Cable_Peine_DiffACircuitos_L", mats.FaseMarron, mats.PunteraMetal, r,
                new Vector3(xs[1] - 0.019f, yOut, zBorn),
                new Vector3(xs[1] - 0.019f, 1.214f, zCanalInf),
                new Vector3(-0.052f, 1.214f, zCanalInf),
                new Vector3(-0.052f, 1.444f, zCanalSup),
                new Vector3(xs[2] - 0.019f, 1.444f, zCanalSup));
            grupos.PeineDistribucion.Add(rAlimPeineL);

            CrearCableCurvoConPunteras(cables.transform, "Cable_Peine_DiffACircuitos_N", mats.NeutroCeleste, mats.PunteraMetal, r,
                new Vector3(xs[1] + 0.019f, yOut, zBorn),
                new Vector3(xs[1] + 0.019f, 1.198f, zCanalInf),
                new Vector3(-0.042f, 1.198f, zCanalInf),
                new Vector3(-0.042f, 1.462f, zCanalSup),
                new Vector3(xs[2] + 0.019f, 1.462f, zCanalSup));

            Renderer rPeineSupL = CrearCableCurvoConPunteras(cables.transform, "Cable_BarraPeine_Sup_L", mats.FaseMarron, mats.PunteraMetal, r * 1.15f,
                new Vector3(xs[2] - 0.019f, 1.444f, zCanalSup),
                new Vector3(xs[4] - 0.019f, 1.444f, zCanalSup));
            grupos.PeineDistribucion.Add(rPeineSupL);

            CrearCableCurvoConPunteras(cables.transform, "Cable_BarraPeine_Sup_N", mats.NeutroCeleste, mats.PunteraMetal, r * 1.15f,
                new Vector3(xs[2] + 0.019f, 1.462f, zCanalSup),
                new Vector3(xs[4] + 0.019f, 1.462f, zCanalSup));

            for (int c = 2; c <= 4; c++)
            {
                Renderer rBajL = CrearCableCurvoConPunteras(cables.transform, "Cable_BajadaPeine_C" + (c - 1) + "_L", mats.FaseMarron, mats.PunteraMetal, r,
                    new Vector3(xs[c] - 0.019f, 1.444f, zCanalSup),
                    new Vector3(xs[c] - 0.019f, 1.418f, zBorn),
                    new Vector3(xs[c] - 0.019f, yIn, zBorn));
                grupos.PeineDistribucion.Add(rBajL);

                CrearCableCurvoConPunteras(cables.transform, "Cable_BajadaPeine_C" + (c - 1) + "_N", mats.NeutroCeleste, mats.PunteraMetal, r,
                    new Vector3(xs[c] + 0.019f, 1.462f, zCanalSup),
                    new Vector3(xs[c] + 0.019f, 1.418f, zBorn),
                    new Vector3(xs[c] + 0.019f, yIn, zBorn));
            }

            // 4. Salidas de circuitos terminales C1, C2 y C3 hacia los 3 testigos + conductores PAT Verde-Amarillo
            float[] xCargas = new float[] { -0.17f, 0.00f, 0.17f };
            for (int idx = 0; idx < 3; idx++)
            {
                float xMod = xs[idx + 2];
                float xDest = xCargas[idx];
                Renderer rSalL = CrearCableCurvoConPunteras(cables.transform, "Cable_Salida_C" + (idx + 1) + "_L", mats.FaseMarron, mats.PunteraMetal, r,
                    new Vector3(xMod - 0.019f, yOut, zBorn),
                    new Vector3(xMod - 0.019f, 1.186f, 0.032f),
                    new Vector3(xDest - 0.014f, 1.186f, 0.032f),
                    new Vector3(xDest - 0.014f, 1.010f, 0.032f));

                if (idx == 0) grupos.SalidaC1.Add(rSalL);
                else if (idx == 1) grupos.SalidaC2.Add(rSalL);
                else grupos.SalidaC3.Add(rSalL);

                CrearCableCurvoConPunteras(cables.transform, "Cable_Salida_C" + (idx + 1) + "_N", mats.NeutroCeleste, mats.PunteraMetal, r,
                    new Vector3(xMod + 0.019f, yOut, zBorn),
                    new Vector3(xMod + 0.019f, 1.170f, 0.036f),
                    new Vector3(xDest + 0.014f, 1.170f, 0.036f),
                    new Vector3(xDest + 0.014f, 1.010f, 0.036f));

                CrearCableCurvoConPunteras(cables.transform, "Cable_PAT_C" + (idx + 1), mats.TierraPE, mats.PunteraMetal, r,
                    new Vector3(-0.12f + idx * 0.12f, 1.112f, 0.015f),
                    new Vector3(-0.12f + idx * 0.12f, 1.068f, 0.022f),
                    new Vector3(xDest, 1.050f, 0.022f),
                    new Vector3(xDest, 1.010f, 0.018f));
            }

            // Acometida principal de puesta a tierra PAT (Verde-Amarillo)
            CrearCableCurvoConPunteras(cables.transform, "Cable_Acometida_PAT", mats.TierraPE, mats.PunteraMetal, r * 1.15f,
                new Vector3(-0.265f, 1.565f, 0.028f),
                new Vector3(-0.265f, 1.115f, 0.028f),
                new Vector3(-0.145f, 1.115f, 0.016f));

            return grupos;
        }

        private static LineRenderer[] ConstruirPoolCablesObra3D(Transform padre, Materiales220V mats)
        {
            GameObject cont = new GameObject("Pool_CablesObra1B_3D");
            cont.transform.SetParent(padre, false);
            LineRenderer[] pool = new LineRenderer[24];
            for (int i = 0; i < pool.Length; i++)
            {
                GameObject o = new GameObject("CableObra_" + i.ToString("00"));
                o.transform.SetParent(cont.transform, false);
                LineRenderer lr = o.AddComponent<LineRenderer>();
                lr.useWorldSpace = true;
                lr.positionCount = 14;
                lr.startWidth = 0.0058f;
                lr.endWidth = 0.0058f;
                lr.numCapVertices = 4;
                lr.numCornerVertices = 4;
                lr.sharedMaterial = mats.FaseMarron;
                lr.startColor = Color.white;
                lr.endColor = Color.white;
                lr.shadowCastingMode = ShadowCastingMode.Off;
                lr.receiveShadows = false;
                o.SetActive(false);
                pool[i] = lr;
            }
            return pool;
        }

        private static void ConstruirSalidasPatObra3D(
            Transform padre,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            out Transform[] puntosPat,
            out GameObject[] objsPat)
        {
            GameObject cont = new GameObject("Salidas_PAT_Obra1B");
            cont.transform.SetParent(padre, false);

            puntosPat = new Transform[3];
            objsPat = new GameObject[3];
            float[] xsPat = new float[] { -0.175f, 0.00f, 0.175f };
            PuntoConexionObra220V[] idsPat = new PuntoConexionObra220V[]
            {
                PuntoConexionObra220V.SalidaPAT_C1,
                PuntoConexionObra220V.SalidaPAT_C2,
                PuntoConexionObra220V.SalidaPAT_C3
            };

            for (int i = 0; i < 3; i++)
            {
                GameObject o = new GameObject("Borne_SalidaPAT_C" + (i + 1));
                o.transform.SetParent(cont.transform, false);
                o.transform.localPosition = new Vector3(xsPat[i], 1.024f, -0.015f);

                SphereCollider col = o.AddComponent<SphereCollider>();
                col.radius = 0.016f;

                GameObject collar = CrearPrimitiva("Collar_PAT", PrimitiveType.Cylinder, o.transform, Vector3.zero, new Vector3(0.018f, 0.005f, 0.018f), mats.TierraPE, false);
                collar.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

                GameObject pad = CrearPrimitiva("Pad_PAT_Obra", PrimitiveType.Cylinder, o.transform, new Vector3(0f, 0f, -0.007f), new Vector3(0.024f, 0.002f, 0.024f), mats.PadContacto, false);
                pad.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

                CrearPlacaTextoWorldSpace("Lbl_PAT_C" + (i + 1), o.transform, new Vector3(0f, 0.020f, -0.005f), Vector3.zero, 0.072f, 0.014f, "PAT C" + (i + 1), 8, new Color(0.72f, 0.98f, 0.36f, 1f), TextAnchor.MiddleCenter);

                GameObject pt = new GameObject("PuntoContacto");
                pt.transform.SetParent(o.transform, false);
                pt.transform.localPosition = new Vector3(0f, 0f, -0.009f);

                ConfigurarInteractuable220V(
                    o,
                    TipoElemento220V.BorneSalidaPatObra,
                    ModuloTablero220V.PiaGeneral,
                    BorneMonofasicoId.BarraPE,
                    controlador,
                    xrManager,
                    new Renderer[] { collar.GetComponent<Renderer>() },
                    pad,
                    pad.GetComponent<Renderer>(),
                    0,
                    idsPat[i],
                    PuntoPinza220V.CabeceraGeneral);

                o.SetActive(false);
                puntosPat[i] = pt.transform;
                objsPat[i] = o;
            }
        }

        private static void ConstruirPinzaAmperometrica3D(
            Transform padre,
            float[] posicionesX,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            out Transform mordazaPinza3D,
            out Transform[] puntosPinza3D,
            out GameObject[] objsPuntoPinza)
        {
            GameObject cont = new GameObject("PinzaAmperometrica3D");
            cont.transform.SetParent(padre, false);

            Vector3[] coords = new Vector3[]
            {
                new Vector3(posicionesX[0] - 0.019f, 1.448f, -0.004f), // Cabecera General C25
                new Vector3(posicionesX[2] - 0.019f, 1.242f, 0.008f),  // Salida C1
                new Vector3(posicionesX[3] - 0.019f, 1.242f, 0.008f),  // Salida C2
                new Vector3(posicionesX[4] - 0.019f, 1.242f, 0.008f)   // Salida C3
            };
            string[] etiquetas = new string[] { "A~ C25", "A~ C1", "A~ C2", "A~ C3" };

            puntosPinza3D = new Transform[4];
            objsPuntoPinza = new GameObject[4];

            for (int i = 0; i < 4; i++)
            {
                PuntoPinza220V p = (PuntoPinza220V)i;
                GameObject o = new GameObject("PuntoPinza_" + p);
                o.transform.SetParent(cont.transform, false);
                o.transform.localPosition = coords[i];

                SphereCollider col = o.AddComponent<SphereCollider>();
                col.radius = 0.022f;

                GameObject aro = CrearPrimitiva("Aro_Pinza_" + i, PrimitiveType.Cylinder, o.transform, Vector3.zero, new Vector3(0.026f, 0.005f, 0.026f), mats.MultimetroAmarillo, false);
                aro.transform.localEulerAngles = new Vector3(90f, 0f, 0f);

                CrearPlacaTextoWorldSpace("Lbl_Pinza_" + i, o.transform, new Vector3(0f, 0.020f, -0.012f), Vector3.zero, 0.056f, 0.014f, etiquetas[i], 8, new Color(1f, 0.88f, 0.28f, 1f), TextAnchor.MiddleCenter);

                ConfigurarInteractuable220V(
                    o,
                    TipoElemento220V.PuntoAbrazoPinza,
                    ModuloTablero220V.PiaGeneral,
                    BorneMonofasicoId.BarraPE,
                    controlador,
                    xrManager,
                    new Renderer[] { aro.GetComponent<Renderer>() },
                    null,
                    null,
                    0,
                    PuntoConexionObra220V.BorneraPAT,
                    p);

                o.SetActive(false);
                puntosPinza3D[i] = o.transform;
                objsPuntoPinza[i] = o;
            }

            // Indicador 3D de mordaza de pinza amperométrica industrial abrazando el cable activo
            GameObject mordaza = new GameObject("Indicador_MordazaPinza3D");
            mordaza.transform.SetParent(cont.transform, false);
            CrearPrimitiva("Mordaza_Izq", PrimitiveType.Cube, mordaza.transform, new Vector3(-0.014f, 0f, -0.008f), new Vector3(0.007f, 0.024f, 0.026f), mats.PuntaRoja, false);
            CrearPrimitiva("Mordaza_Der", PrimitiveType.Cube, mordaza.transform, new Vector3(0.014f, 0f, -0.008f), new Vector3(0.007f, 0.024f, 0.026f), mats.PuntaRoja, false);
            CrearPrimitiva("Mordaza_Puente", PrimitiveType.Cube, mordaza.transform, new Vector3(0f, 0f, 0.005f), new Vector3(0.035f, 0.024f, 0.007f), mats.PuntaRoja, false);
            CrearPrimitiva("Cuerpo_Pinza", PrimitiveType.Cube, mordaza.transform, new Vector3(0f, -0.012f, -0.036f), new Vector3(0.028f, 0.022f, 0.044f), mats.MultimetroAmarillo, false);
            CrearPrimitiva("Agarre_Pinza", PrimitiveType.Cube, mordaza.transform, new Vector3(0f, -0.012f, -0.062f), new Vector3(0.022f, 0.018f, 0.026f), mats.MultimetroCarcasaOscura, false);
            mordaza.SetActive(false);
            mordazaPinza3D = mordaza.transform;
        }

        private static Renderer CrearCableCurvoConPunteras(
            Transform padre,
            string nombre,
            Material matCable,
            Material matPuntera,
            float radio,
            params Vector3[] puntos)
        {
            Mesh mallaCable = GeneradorMallasTablero220V.CrearOCargarMallaCableCurvo("Mesh_" + nombre, puntos, radio);
            GameObject obj = CrearObjetoMalla(nombre, mallaCable, padre, Vector3.zero, Vector3.zero, matCable);

            // Punteras metálicas tubulares en los extremos
            if (puntos.Length >= 2)
            {
                CrearPunteraExtremo(obj.transform, "Puntera_Ini", puntos[0], puntos[1] - puntos[0], radio * 1.25f, matPuntera);
                CrearPunteraExtremo(obj.transform, "Puntera_Fin", puntos[puntos.Length - 1], puntos[puntos.Length - 2] - puntos[puntos.Length - 1], radio * 1.25f, matPuntera);
            }

            return obj.GetComponent<Renderer>();
        }

        private static void CrearPunteraExtremo(Transform padre, string nombre, Vector3 pos, Vector3 dir, float radio, Material mat)
        {
            if (dir.sqrMagnitude < 1e-6f) return;
            GameObject pun = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pun.name = nombre;
            pun.transform.SetParent(padre, false);
            pun.transform.localPosition = pos + dir.normalized * 0.004f;
            pun.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
            pun.transform.localScale = new Vector3(radio * 2f, 0.0045f, radio * 2f);
            pun.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(pun.GetComponent<Collider>());
        }

        private static void ConstruirMultimetroFisico3D(
            Transform padre,
            MallasTablero220V mallas,
            Materiales220V mats,
            TableroMonofasicoController controlador,
            XRInteractionManager xrManager,
            out Transform perilla3D,
            out Text textoLcd3D,
            out Text textoSubLcd3D,
            out Transform jackCom3D,
            out Transform jackVOhm3D)
        {
            GameObject multi = new GameObject("Multimetro3D_Escena");
            multi.transform.SetParent(padre, false);
            multi.transform.localPosition = new Vector3(0.435f, 1.245f, -0.015f);
            multi.transform.localEulerAngles = new Vector3(-6f, -15f, 0f);

            BoxCollider col = multi.AddComponent<BoxCollider>();
            col.size = new Vector3(0.116f, 0.206f, 0.048f);

            // Funda protectora amarilla esculpida + frente oscuro industrial
            GameObject funda = CrearObjetoMalla("Funda_Goma_Amarilla", mallas.CuerpoMultimetro3D, multi.transform, Vector3.zero, Vector3.zero, mats.MultimetroAmarillo);
            CrearPrimitiva("Frente_Oscuro_Tester", PrimitiveType.Cube, multi.transform, new Vector3(0f, 0f, -0.012f), new Vector3(0.092f, 0.178f, 0.010f), mats.MultimetroCarcasaOscura, false);

            // Pantalla LCD inclinada con lectura 3D viva
            CrearPrimitiva("Marco_LCD", PrimitiveType.Cube, multi.transform, new Vector3(0f, 0.056f, -0.0175f), new Vector3(0.082f, 0.052f, 0.004f), mats.MultimetroPantallaLcd, false);
            textoLcd3D = CrearPlacaTextoWorldSpace("LCD_Lectura3D", multi.transform, new Vector3(0f, 0.062f, -0.0205f), Vector3.zero, 0.078f, 0.028f, "220 V~", 16, new Color(0.68f, 0.98f, 0.72f, 1f), TextAnchor.MiddleCenter);
            textoSubLcd3D = CrearPlacaTextoWorldSpace("LCD_Modo3D", multi.transform, new Vector3(0f, 0.041f, -0.0205f), Vector3.zero, 0.078f, 0.014f, "AC V~ 600V", 8, new Color(0.75f, 0.86f, 0.78f, 1f), TextAnchor.MiddleCenter);

            // Etiquetas alrededor de la perilla selectora
            CrearPlacaTextoWorldSpace("Lbl_OFF_3D", multi.transform, new Vector3(-0.032f, 0.010f, -0.0185f), Vector3.zero, 0.024f, 0.012f, "OFF", 7, Color.white, TextAnchor.MiddleCenter);
            CrearPlacaTextoWorldSpace("Lbl_VAC_3D", multi.transform, new Vector3(0f, 0.020f, -0.0185f), Vector3.zero, 0.028f, 0.012f, "V~", 8, new Color(1f, 0.82f, 0.25f, 1f), TextAnchor.MiddleCenter);
            CrearPlacaTextoWorldSpace("Lbl_OHM_3D", multi.transform, new Vector3(0.032f, 0.010f, -0.0185f), Vector3.zero, 0.024f, 0.012f, "Ω", 8, new Color(0.35f, 0.85f, 1f, 1f), TextAnchor.MiddleCenter);

            // Perilla selectora física rotativa 3D
            GameObject pivPerilla = new GameObject("Perilla_Selector3D");
            pivPerilla.transform.SetParent(multi.transform, false);
            pivPerilla.transform.localPosition = new Vector3(0f, -0.014f, -0.020f);
            CrearObjetoMalla("Malla_Perilla3D", mallas.PerillaMultimetro3D, pivPerilla.transform, Vector3.zero, Vector3.zero, mats.PalancaOscura);
            perilla3D = pivPerilla.transform;

            // Jacks COM (Negro) y VΩ (Rojo) en la base del multímetro 3D
            GameObject jackCom = CrearPrimitiva("Jack_COM_Negro", PrimitiveType.Cylinder, multi.transform, new Vector3(-0.024f, -0.068f, -0.018f), new Vector3(0.016f, 0.005f, 0.016f), mats.PuntaNegra, false);
            jackCom.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            CrearPlacaTextoWorldSpace("Lbl_COM", multi.transform, new Vector3(-0.024f, -0.054f, -0.0185f), Vector3.zero, 0.028f, 0.010f, "COM", 7, Color.white, TextAnchor.MiddleCenter);

            GameObject jackVOhm = CrearPrimitiva("Jack_VOhm_Rojo", PrimitiveType.Cylinder, multi.transform, new Vector3(0.024f, -0.068f, -0.018f), new Vector3(0.016f, 0.005f, 0.016f), mats.PuntaRoja, false);
            jackVOhm.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            CrearPlacaTextoWorldSpace("Lbl_VOHM", multi.transform, new Vector3(0.024f, -0.054f, -0.0185f), Vector3.zero, 0.028f, 0.010f, "VΩ", 7, new Color(1f, 0.45f, 0.45f, 1f), TextAnchor.MiddleCenter);

            GameObject anclaCom = new GameObject("Anclaje_Jack_COM");
            anclaCom.transform.SetParent(multi.transform, false);
            anclaCom.transform.localPosition = new Vector3(-0.024f, -0.068f, -0.024f);
            jackCom3D = anclaCom.transform;

            GameObject anclaVOhm = new GameObject("Anclaje_Jack_VOhm");
            anclaVOhm.transform.SetParent(multi.transform, false);
            anclaVOhm.transform.localPosition = new Vector3(0.024f, -0.068f, -0.024f);
            jackVOhm3D = anclaVOhm.transform;

            CrearPlacaTextoWorldSpace("Marca_CAT3_3D", multi.transform, new Vector3(0f, -0.084f, -0.0185f), Vector3.zero, 0.086f, 0.011f, "CAT III 600V · TRUE RMS", 6, new Color(0.95f, 0.80f, 0.25f, 1f), TextAnchor.MiddleCenter);

            ConfigurarInteractuable220V(
                multi,
                TipoElemento220V.MultimetroFisico3D,
                ModuloTablero220V.PiaGeneral,
                BorneMonofasicoId.BarraPE,
                controlador,
                xrManager,
                new Renderer[] { funda.GetComponent<Renderer>() },
                null,
                null);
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

            GameObject negra = new GameObject("PuntaNegra_Cocodrilo3D");
            negra.transform.SetParent(cont.transform, false);
            GameObject clip = CrearPrimitiva("Mordaza_Metal", PrimitiveType.Cylinder, negra.transform, new Vector3(0f, 0f, -0.013f), new Vector3(0.0065f, 0.013f, 0.0065f), mats.TornilloMetal, false);
            clip.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject collarN = CrearPrimitiva("Collar_Contraste_Negra", PrimitiveType.Cylinder, negra.transform, new Vector3(0f, 0f, -0.028f), new Vector3(0.017f, 0.0035f, 0.017f), mats.NeutroCeleste, false);
            collarN.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            GameObject mangoN = CrearPrimitiva("Mango_Negro", PrimitiveType.Cylinder, negra.transform, new Vector3(0f, 0f, -0.052f), new Vector3(0.014f, 0.026f, 0.014f), mats.PuntaNegra, false);
            mangoN.transform.localEulerAngles = new Vector3(90f, 0f, 0f);
            negra.SetActive(false);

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
            lr.positionCount = 10;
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

            Vector3 pivote = new Vector3(0.06f, 1.25f, -0.01f);
            Quaternion rot = Quaternion.Euler(2f, 0f, 0f);
            camObj.transform.position = pivote + rot * new Vector3(0f, 0f, -1.04f);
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

            // Franja Superior compacta (64 px)
            Image sup = CrearImagen("Franja_Superior", enVivo, 0, 0, 0, 64, EstiloHud.Panel);
            EstirarHorizontal(sup.rectTransform, 0, 64);

            Text orden = CrearTexto("Texto_OrdenTrabajo", sup.transform,
                "NIVEL 0 · EXPLORACIÓN: Tablero Seccional 220 V ~ 50 Hz · AEA 90364 / IRAM 2183",
                0, 0, 0, 64, 15, EstiloHud.Texto, TextAnchor.MiddleLeft);
            orden.fontStyle = FontStyle.Bold;
            EstirarHorizontal(orden.rectTransform, 0, 64, 16, 1312);

            Text crono = CrearTexto("Texto_Cronometro", sup.transform, "TIEMPO  00:00", 0, 0, 132, 40, 15, EstiloHud.Acento, TextAnchor.MiddleRight);
            crono.rectTransform.anchorMin = crono.rectTransform.anchorMax = Vector2.one;
            crono.rectTransform.pivot = Vector2.one;
            crono.rectTransform.anchoredPosition = new Vector2(-1168, -12);

            Button btnFlujo = CrearBoton("Boton_Flujo220V", sup.transform, "Flujo 220V [F]", 0, 0, 132, 40, new Color(0.88f, 0.44f, 0.08f, 1f));
            AnclarArribaDerecha(btnFlujo.transform, -1028, -12, 14);

            Button btnUnifilar = CrearBoton("Boton_Unifilar", sup.transform, "Unifilar [U]", 0, 0, 108, 40, new Color(0.16f, 0.58f, 0.76f, 1f));
            AnclarArribaDerecha(btnUnifilar.transform, -912, -12, 14);

            Button btnCargas = CrearBoton("Boton_Cargas", sup.transform, "Cargas [C]", 0, 0, 102, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnCargas.transform, -802, -12, 14);

            Button btnAyuda = CrearBoton("Boton_Ayuda", sup.transform, "Ayuda [H]", 0, 0, 96, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnAyuda.transform, -698, -12, 14);

            Button btnPista = CrearBoton("Boton_Pista", sup.transform, "Pista", 0, 0, 70, 40, new Color(0.14f, 0.36f, 0.46f, 1f));
            AnclarArribaDerecha(btnPista.transform, -620, -12, 14);

            Button btnReiniciar = CrearBoton("Boton_Reiniciar", sup.transform, "Reiniciar [R]", 0, 0, 116, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnReiniciar.transform, -496, -12, 14);

            Button btnEscenarios = CrearBoton("Boton_Escenarios", sup.transform, "Niveles", 0, 0, 86, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnEscenarios.transform, -402, -12, 14);

            Button btnMenu = CrearBoton("Boton_MenuPrincipal", sup.transform, "Menú", 0, 0, 72, 40, new Color(0.24f, 0.17f, 0.16f, 1f));
            AnclarArribaDerecha(btnMenu.transform, -322, -12, 14);

            Button btnAudio = CrearBoton("Boton_Audio", sup.transform, "Audio: ON [M]", 0, 0, 122, 40, EstiloHud.Control);
            AnclarArribaDerecha(btnAudio.transform, -192, -12, 14);
            Text txtAud = btnAudio.GetComponentInChildren<Text>(true);

            Button btnDictamen = CrearBoton("Boton_EmitirDictamen", sup.transform, "Emitir Dictamen", 0, 0, 170, 40, EstiloHud.Exito);
            AnclarArribaDerecha(btnDictamen.transform, -14, -12, 15);
            Text txtDic = btnDictamen.GetComponentInChildren<Text>(true);
            txtDic.color = EstiloHud.Fondo;
            txtDic.fontStyle = FontStyle.Bold;

            // Banner de herramienta activa (centrado)
            Image bannerHerr = CrearImagen("Banner_HerramientaActiva", enVivo, 0, 0, 780, 32, new Color(0.08f, 0.11f, 0.16f, 0.92f));
            bannerHerr.raycastTarget = false;
            bannerHerr.rectTransform.anchorMin = bannerHerr.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            bannerHerr.rectTransform.pivot = new Vector2(0.5f, 1f);
            bannerHerr.rectTransform.anchoredPosition = new Vector2(60, -70);

            Image bordeBannerHerr = CrearImagen("Borde_BannerHerramienta", bannerHerr.transform, 0, 0, 6, 32, EstiloHud.Secundario);
            bordeBannerHerr.raycastTarget = false;
            Text txtBannerHerr = CrearTexto("Texto_BannerHerramienta", bannerHerr.transform,
                "HERRAMIENTA: MANO · Clic en palancas o botón Test (T)",
                14, 0, 756, 32, 15, EstiloHud.Texto, TextAnchor.MiddleCenter);
            txtBannerHerr.fontStyle = FontStyle.Bold;

            // Panel Izquierdo Superior: Objetivos en Vivo (colapsable, sin tapar el tablero)
            Image panelObj = CrearImagen("Panel_ObjetivosVivo", enVivo, 16, 78, 354, 344, new Color(0.07f, 0.10f, 0.14f, 0.94f));
            CrearImagen("Borde_Objetivos", panelObj.transform, 0, 0, 354, 4, EstiloHud.Acento).raycastTarget = false;
            Text titObj = CrearTexto("Titulo_Objetivos", panelObj.transform, "OBJETIVOS (0/4) [O]", 14, 10, 276, 26, 16, EstiloHud.Acento, TextAnchor.MiddleLeft);
            titObj.fontStyle = FontStyle.Bold;
            Button btnColObj = CrearBoton("Boton_ColapsarObj", panelObj.transform, "[-]", 302, 8, 40, 28, EstiloHud.Control);
            Text txtBtnColObj = btnColObj.GetComponentInChildren<Text>(true);
            txtBtnColObj.fontSize = 14;

            RectTransform cuerpoObj = CrearRect("Cuerpo_Objetivos", panelObj.transform, 0, 42, 354, 300);
            Image barraFondoObj = CrearImagen("BarraProgreso_Fondo", cuerpoObj, 14, 2, 326, 10, new Color(0.03f, 0.05f, 0.08f, 1f));
            barraFondoObj.raycastTarget = false;
            Image barraRellenoObj = CrearImagen("BarraProgreso_Relleno", barraFondoObj.transform, 0, 0, 0, 0, EstiloHud.Acento);
            barraRellenoObj.raycastTarget = false;
            EstirarRect(barraRellenoObj.rectTransform);
            barraRellenoObj.rectTransform.anchorMax = new Vector2(0.25f, 1f);

            string[] ejemplosObj = new string[]
            {
                "[✓] Bajar ITM General C25 (corte 0 V)",
                "[●] Subir ITM General C25 (retorno 220 V)",
                "[ ] Bajar solo Térmica C1 (selectividad)",
                "[ ] Probar Test (T) y restablecer 3 circuitos",
                string.Empty,
                string.Empty
            };

            Text[] filasObj = new Text[6];
            for (int i = 0; i < 6; i++)
            {
                Color cIni = i == 0 ? EstiloHud.Exito : (i == 1 ? EstiloHud.Acento : EstiloHud.Secundario);
                filasObj[i] = CrearTexto("Fila_Objetivo_" + i, cuerpoObj, ejemplosObj[i], 14, 20 + i * 36, 326, 34, 14, cIni, TextAnchor.MiddleLeft);
                if (i == 1) filasObj[i].fontStyle = FontStyle.Bold;
                if (i >= 4) filasObj[i].gameObject.SetActive(false);
            }

            Image cajaDetObj = CrearImagen("Caja_DetalleObjetivo", cuerpoObj, 12, 238, 330, 54, new Color(0.04f, 0.07f, 0.11f, 0.96f));
            cajaDetObj.raycastTarget = false;
            Text txtDetObj = CrearTexto("Texto_DetalleObjetivo", cajaDetObj.transform,
                "SIGUIENTE: Subí ITM General C25 confirmando retorno de 220 V en los 3 testigos.",
                10, 4, 310, 46, 13, EstiloHud.Texto, TextAnchor.MiddleLeft);

            Image placaEval = CrearImagen("Placa_EvaluacionActiva", panelObj.transform, 14, 48, 326, 76, new Color(0.30f, 0.14f, 0.08f, 0.95f));
            placaEval.raycastTarget = false;
            Text txtEval = CrearTexto("Texto_EvalActiva", placaEval.transform,
                "MODO EVALUACIÓN ACTIVO\nChecklist y pistas ocultas. Diagnóstico autónomo.",
                12, 8, 302, 60, 14, EstiloHud.Alerta, TextAnchor.MiddleCenter);
            txtEval.fontStyle = FontStyle.Bold;
            placaEval.gameObject.SetActive(false);

            // Panel Izquierdo Inferior: Mini Esquema Unifilar AEA/IEC [U] (dirigido por eventos)
            Image panelUni = CrearImagen("Panel_UnifilarAEA", enVivo, 16, 436, 354, 308, new Color(0.07f, 0.10f, 0.14f, 0.94f));
            CrearImagen("Borde_Unifilar", panelUni.transform, 0, 0, 354, 4, new Color(0.95f, 0.56f, 0.14f, 1f)).raycastTarget = false;
            Text titUni = CrearTexto("Titulo_Unifilar", panelUni.transform, "UNIFILAR AEA 90364 · 220 V~ [U]", 14, 10, 326, 22, 14, EstiloHud.Alerta, TextAnchor.MiddleCenter);
            titUni.fontStyle = FontStyle.Bold;

            CrearTexto("Uni_RedLabel", panelUni.transform, "RED 220V~ 50Hz", 112, 34, 130, 18, 12, EstiloHud.Texto, TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
            Image uniLineaRed = CrearImagen("Uni_LineaRed", panelUni.transform, 174, 52, 6, 18, new Color(0.95f, 0.56f, 0.14f, 1f));
            uniLineaRed.raycastTarget = false;

            Image uniCajaGen = CrearImagen("Uni_CajaItmGen", panelUni.transform, 96, 70, 162, 30, new Color(0.95f, 0.56f, 0.14f, 1f));
            uniCajaGen.raycastTarget = false;
            Text uniTxtGen = CrearTexto("Uni_TxtItmGen", uniCajaGen.transform, "ITM C25 · ON", 4, 2, 154, 26, 13, Color.white, TextAnchor.MiddleCenter);
            uniTxtGen.fontStyle = FontStyle.Bold;

            Image uniLineaGenDiff = CrearImagen("Uni_LineaGenDiff", panelUni.transform, 174, 100, 6, 18, new Color(0.95f, 0.56f, 0.14f, 1f));
            uniLineaGenDiff.raycastTarget = false;

            Image uniCajaDiff = CrearImagen("Uni_CajaDisyuntor", panelUni.transform, 96, 118, 162, 30, new Color(0.95f, 0.56f, 0.14f, 1f));
            uniCajaDiff.raycastTarget = false;
            Text uniTxtDiff = CrearTexto("Uni_TxtDisyuntor", uniCajaDiff.transform, "ID 30mA · ON", 4, 2, 154, 26, 13, Color.white, TextAnchor.MiddleCenter);
            uniTxtDiff.fontStyle = FontStyle.Bold;

            Image uniBarraPeine = CrearImagen("Uni_BarraPeine", panelUni.transform, 58, 164, 238, 6, new Color(0.95f, 0.56f, 0.14f, 1f));
            uniBarraPeine.raycastTarget = false;
            CrearImagen("Uni_TalloPeine", panelUni.transform, 174, 148, 6, 16, new Color(0.95f, 0.56f, 0.14f, 1f)).raycastTarget = false;

            Image[] uniCajasC = new Image[3];
            Text[] uniTxtsC = new Text[3];
            Image[] uniLineasC = new Image[3];
            Text[] uniTxtsCarga = new Text[3];
            string[] cods = new string[] { "C1 IUG\nON", "C2 TUG\nON", "C3 TUE\nON" };
            string[] cargas = new string[] { "Luces\n220V", "Tomas\n220V", "Taller\n220V" };
            float[] xsUni = new float[] { 20, 132, 244 };

            for (int i = 0; i < 3; i++)
            {
                float cx = xsUni[i] + 42;
                CrearImagen("Uni_BajPeine_" + i, panelUni.transform, cx - 3, 170, 6, 14, new Color(0.95f, 0.56f, 0.14f, 1f)).raycastTarget = false;
                uniCajasC[i] = CrearImagen("Uni_CajaC" + (i + 1), panelUni.transform, xsUni[i], 184, 90, 42, new Color(0.95f, 0.56f, 0.14f, 1f));
                uniCajasC[i].raycastTarget = false;
                uniTxtsC[i] = CrearTexto("Uni_TxtC" + (i + 1), uniCajasC[i].transform, cods[i], 4, 2, 82, 38, 12, Color.white, TextAnchor.MiddleCenter);
                uniTxtsC[i].fontStyle = FontStyle.Bold;

                uniLineasC[i] = CrearImagen("Uni_LinCarga_" + i, panelUni.transform, cx - 3, 226, 6, 22, new Color(0.95f, 0.56f, 0.14f, 1f));
                uniLineasC[i].raycastTarget = false;

                uniTxtsCarga[i] = CrearTexto("Uni_TxtCarga_" + i, panelUni.transform, cargas[i], xsUni[i], 250, 90, 42, 13, EstiloHud.Exito, TextAnchor.MiddleCenter);
                uniTxtsCarga[i].fontStyle = FontStyle.Bold;
            }

            // Panel Izquierdo Inferior Alternativo: Ficha de Obra 1B (visible únicamente en Etapas 1 y 2 de Nivel 1B)
            Image panelFichaObra = CrearImagen("Panel_FichaObra1B", enVivo, 16, 436, 354, 344, new Color(0.07f, 0.10f, 0.15f, 0.96f));
            CrearImagen("Borde_FichaObra", panelFichaObra.transform, 0, 0, 354, 4, new Color(0.78f, 0.30f, 0.19f, 1f)).raycastTarget = false;
            Text titFichaObra = CrearTexto("Titulo_FichaObra1B", panelFichaObra.transform, "FICHA DE VIVIENDA · AEA 90364-7-770", 14, 10, 326, 22, 14, EstiloHud.Alerta, TextAnchor.MiddleCenter);
            titFichaObra.fontStyle = FontStyle.Bold;
            Text txtFichaObra = CrearTexto("Texto_FichaObra1B", panelFichaObra.transform,
                "Vivienda Grado de Electrificación Medio\n• Cabecera: ITM General C25 (>= 4,0 mm²) + ID 40A/30mA\n• C1 IUG Luces (10 bocas): C10 · >= 1,5 mm²\n• C2 TUG Tomas (12 bocas): C16 · >= 2,5 mm²\n• C3 TUE Aire/Taller (1 boca): C20 · >= 4,0 mm²\n• PAT / PE: Verde-Amarillo >= 2,5 mm²",
                14, 38, 326, 186, 13, EstiloHud.Texto, TextAnchor.UpperLeft);

            Image cajaTablaAea = CrearImagen("Caja_TablaReferenciaObra1B", panelFichaObra.transform, 12, 232, 330, 98, new Color(0.04f, 0.08f, 0.12f, 0.96f));
            cajaTablaAea.raycastTarget = false;
            CrearTexto("Titulo_TablaAEA", cajaTablaAea.transform, "TABLA RÁPIDA AEA (PRÁCTICA)", 10, 6, 310, 20, 12, EstiloHud.Acento, TextAnchor.MiddleLeft).fontStyle = FontStyle.Bold;
            CrearTexto("Texto_TablaAEA", cajaTablaAea.transform,
                "1,5 mm² -> Iz = 15 A (C10)\n2,5 mm² -> Iz = 21 A (C16 / PAT)\n4,0 mm² -> Iz = 28 A (C20 TUE / C25 Gen)",
                10, 28, 310, 64, 12, EstiloHud.Exito, TextAnchor.UpperLeft);
            panelFichaObra.gameObject.SetActive(false);

            // Tarjeta cerrable de Pista de Criterio (bajo el banner superior, oculta por defecto)
            Image tarjetaPista = CrearImagen("Tarjeta_PistaCriterio", enVivo, 0, 0, 780, 84, EstiloHud.Panel);
            tarjetaPista.rectTransform.anchorMin = tarjetaPista.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tarjetaPista.rectTransform.pivot = new Vector2(0.5f, 1f);
            tarjetaPista.rectTransform.anchoredPosition = new Vector2(60, -108);
            CrearImagen("Borde_Pista", tarjetaPista.transform, 0, 0, 6, 84, EstiloHud.Acento).raycastTarget = false;
            Text titPista = CrearTexto("Titulo_Pista", tarjetaPista.transform, "PISTA DE CRITERIO DE TALLER", 18, 8, 630, 22, 15, EstiloHud.Acento, TextAnchor.MiddleLeft);
            titPista.fontStyle = FontStyle.Bold;
            Text txtPista = CrearTexto("Texto_Pista", tarjetaPista.transform, string.Empty, 18, 30, 646, 48, 16, EstiloHud.Texto, TextAnchor.UpperLeft);
            Button btnCerrarPista = CrearBoton("Cerrar_Pista", tarjetaPista.transform, "Cerrar [X]", 670, 22, 98, 38, EstiloHud.Control);
            btnCerrarPista.GetComponentInChildren<Text>(true).fontSize = 14;
            tarjetaPista.gameObject.SetActive(false);

            // Tarjeta roja/ámbar de resultado normativo Armado DIN (Nivel 1B)
            Image tarjetaArmadoErr = CrearImagen("Tarjeta_ResultadoArmadoDIN", enVivo, 0, 0, 820, 110, new Color(0.28f, 0.08f, 0.07f, 0.96f));
            tarjetaArmadoErr.rectTransform.anchorMin = tarjetaArmadoErr.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            tarjetaArmadoErr.rectTransform.pivot = new Vector2(0.5f, 1f);
            tarjetaArmadoErr.rectTransform.anchoredPosition = new Vector2(60, -108);
            CrearImagen("Borde_ArmadoErr", tarjetaArmadoErr.transform, 0, 0, 6, 110, EstiloHud.Alerta).raycastTarget = false;
            Text titArmadoErr = CrearTexto("Titulo_ArmadoErr", tarjetaArmadoErr.transform, "VERIFICACIÓN NORMATIVA AEA 90364 · CORREGÍ EL ARMADO", 18, 8, 670, 22, 15, EstiloHud.Alerta, TextAnchor.MiddleLeft);
            titArmadoErr.fontStyle = FontStyle.Bold;
            Text txtArmadoErr = CrearTexto("Texto_ArmadoErr", tarjetaArmadoErr.transform, string.Empty, 18, 32, 686, 70, 15, EstiloHud.Texto, TextAnchor.UpperLeft);
            Button btnCerrarArmadoErr = CrearBoton("Cerrar_ArmadoErr", tarjetaArmadoErr.transform, "Corregir", 710, 32, 96, 42, EstiloHud.Control);
            btnCerrarArmadoErr.GetComponentInChildren<Text>(true).fontSize = 14;
            tarjetaArmadoErr.gameObject.SetActive(false);

            // Toast de Feedback en vivo (abajo-centro, sobre la barra inferior)
            Image panelToast = CrearImagen("Toast_FeedbackVivo", enVivo, 0, 0, 880, 44, new Color(0.05f, 0.08f, 0.12f, 0.96f));
            panelToast.raycastTarget = false;
            panelToast.rectTransform.anchorMin = panelToast.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            panelToast.rectTransform.pivot = new Vector2(0.5f, 0f);
            panelToast.rectTransform.anchoredPosition = new Vector2(40, 94);
            Image bordeToast = CrearImagen("Borde_Toast", panelToast.transform, 0, 0, 6, 44, EstiloHud.Acento);
            bordeToast.raycastTarget = false;
            Text txtToast = CrearTexto("Texto_Toast", panelToast.transform, string.Empty, 18, 4, 848, 36, 17, EstiloHud.Texto, TextAnchor.MiddleCenter);
            txtToast.fontStyle = FontStyle.Bold;
            panelToast.gameObject.SetActive(false);

            // Franja Inferior compacta (88 px) con herramientas [1], [2], [3]
            Image inf = CrearImagen("Franja_Inferior", enVivo, 0, 0, 0, 88, EstiloHud.Panel);
            inf.rectTransform.anchorMin = Vector2.zero;
            inf.rectTransform.anchorMax = Vector2.right;
            inf.rectTransform.pivot = Vector2.zero;

            Image bordeFb = CrearImagen("Borde_Feedback", inf.transform, 18, 6, 4, 26, EstiloHud.Acento);
            Text txtFb = CrearTexto("Texto_Feedback", inf.transform,
                "Controles: Alt+Arrastrar orbitar · Rueda zoom · [V] centrar · [F] Flujo 220V · [U] Unifilar · [O] Objetivos · [H] Ayuda · [Esc] Salir",
                0, 0, 0, 30, 16, EstiloHud.Secundario, TextAnchor.MiddleLeft);
            EstirarHorizontal(txtFb.rectTransform, 4, 30, 32, 20);

            RectTransform barraTools = CrearRect("Barra_Herramientas", inf.transform, 0, 0, 1220, 44);
            barraTools.anchorMin = barraTools.anchorMax = new Vector2(0.5f, 0f);
            barraTools.pivot = new Vector2(0.5f, 0f);
            barraTools.anchoredPosition = new Vector2(0, 8);

            Button btnMano = CrearBoton("Tool_Mano", barraTools, "[1] MANO (Operar)", 0, 0, 284, 42, EstiloHud.Control);
            Button btnTester = CrearBoton("Tool_Tester", barraTools, "[2] TESTER (V~ / Ω)", 300, 0, 296, 42, EstiloHud.Control);
            Button btnReemplazar = CrearBoton("Tool_Reemplazar", barraTools, "[3] REEMPLAZAR", 612, 0, 296, 42, EstiloHud.Control);
            Button btnPinza = CrearBoton("Tool_Pinza", barraTools, "[4] PINZA (A~)", 924, 0, 296, 42, EstiloHud.Control);
            btnMano.GetComponentInChildren<Text>(true).fontSize = 17;
            btnTester.GetComponentInChildren<Text>(true).fontSize = 17;
            btnReemplazar.GetComponentInChildren<Text>(true).fontSize = 17;
            btnPinza.GetComponentInChildren<Text>(true).fontSize = 17;

            // Bandeja inferior de Armado DIN + Selección de Calibres (Etapa 1 de Nivel 1B)
            RectTransform panelBandejaDin = CrearRect("Panel_BandejaArmadoDIN", inf.transform, 0, 0, 1740, 46);
            panelBandejaDin.anchorMin = panelBandejaDin.anchorMax = new Vector2(0.5f, 0f);
            panelBandejaDin.pivot = new Vector2(0.5f, 0f);
            panelBandejaDin.anchoredPosition = new Vector2(0, 6);

            string[] nombresBandeja = new string[]
            {
                "ITM General",
                "Disyuntor ID 30mA",
                "Térmica C1 (IUG)",
                "Térmica C2 (TUG)",
                "Térmica C3 (TUE)"
            };
            string[] calibresIniciales = new string[] { "C25", "C10", "C16", "C20" };
            Button[] botonesBandejaDin = new Button[5];
            Button[] botonesCalibresDin = new Button[4];
            float cursorX = 0f;
            int idxCal = 0;
            for (int i = 0; i < 5; i++)
            {
                bool tieneCalibre = i != 1;
                float anchoMod = tieneCalibre ? 200f : 220f;
                botonesBandejaDin[i] = CrearBoton("BandejaDIN_Mod_" + i, panelBandejaDin, nombresBandeja[i], cursorX, 2, anchoMod, 42, EstiloHud.Control);
                botonesBandejaDin[i].GetComponentInChildren<Text>(true).fontSize = 14;
                cursorX += anchoMod + 4f;
                if (tieneCalibre)
                {
                    botonesCalibresDin[idxCal] = CrearBoton("BandejaDIN_Cal_" + idxCal, panelBandejaDin, calibresIniciales[idxCal], cursorX, 2, 62, 42, new Color(0.18f, 0.30f, 0.44f, 1f));
                    Text tc = botonesCalibresDin[idxCal].GetComponentInChildren<Text>(true);
                    tc.fontSize = 14;
                    tc.fontStyle = FontStyle.Bold;
                    tc.color = EstiloHud.Alerta;
                    cursorX += 70f;
                    idxCal++;
                }
                else
                {
                    cursorX += 8f;
                }
            }

            Button btnVerificarArmado = CrearBoton("Boton_VerificarArmadoDIN", panelBandejaDin, "Confirmar Montaje → Pasar a Cableado", cursorX + 4f, 2, 340, 42, new Color(0.78f, 0.30f, 0.19f, 1f));
            Text txtVerArmado = btnVerificarArmado.GetComponentInChildren<Text>(true);
            txtVerArmado.fontSize = 15;
            txtVerArmado.fontStyle = FontStyle.Bold;
            txtVerArmado.color = Color.white;
            panelBandejaDin.gameObject.SetActive(false);

            // Barra inferior de Cableado Interactivo Punto a Punto (Etapa 2 de Nivel 1B)
            RectTransform panelCableado = CrearRect("Panel_BarraCableadoObra", inf.transform, 0, 0, 1740, 46);
            panelCableado.anchorMin = panelCableado.anchorMax = new Vector2(0.5f, 0f);
            panelCableado.pivot = new Vector2(0.5f, 0f);
            panelCableado.anchoredPosition = new Vector2(0, 6);

            Button btnColMarron = CrearBoton("Cable_Color_Marron", panelCableado, "Marrón L", 0, 2, 132, 42, new Color(0.54f, 0.28f, 0.12f, 1f));
            Button btnColCeleste = CrearBoton("Cable_Color_Celeste", panelCableado, "Celeste N", 138, 2, 132, 42, EstiloHud.Control);
            Button btnColPat = CrearBoton("Cable_Color_PAT", panelCableado, "Verde-Am PAT", 276, 2, 160, 42, EstiloHud.Control);

            Button btnSec15 = CrearBoton("Cable_Sec_15", panelCableado, "1,5 mm²", 452, 2, 108, 42, EstiloHud.Control);
            Button btnSec25 = CrearBoton("Cable_Sec_25", panelCableado, "2,5 mm²", 566, 2, 108, 42, EstiloHud.Control);
            Button btnSec40 = CrearBoton("Cable_Sec_40", panelCableado, "4,0 mm²", 680, 2, 108, 42, new Color(0.16f, 0.58f, 0.76f, 1f));

            Text txtContCables = CrearTexto("Texto_ContadorCablesObra", panelCableado, "Cables: 0", 802, 2, 114, 42, 15, EstiloHud.Acento, TextAnchor.MiddleCenter);
            txtContCables.fontStyle = FontStyle.Bold;

            Button btnDeshacerCable = CrearBoton("Cable_Deshacer", panelCableado, "Deshacer [Z]", 924, 2, 152, 42, EstiloHud.Control);
            Button btnLimpiarCables = CrearBoton("Cable_Limpiar", panelCableado, "Limpiar Cables", 1084, 2, 168, 42, EstiloHud.Control);
            Button btnEnergizarObra = CrearBoton("Cable_EnergizarObra", panelCableado, "Energizar y Probar Obra", 1264, 2, 286, 42, EstiloHud.Exito);
            Text txtEnObra = btnEnergizarObra.GetComponentInChildren<Text>(true);
            txtEnObra.color = EstiloHud.Fondo;
            txtEnObra.fontStyle = FontStyle.Bold;
            txtEnObra.fontSize = 16;

            btnColMarron.GetComponentInChildren<Text>(true).fontSize = 15;
            btnColCeleste.GetComponentInChildren<Text>(true).fontSize = 15;
            btnColPat.GetComponentInChildren<Text>(true).fontSize = 14;
            btnSec15.GetComponentInChildren<Text>(true).fontSize = 15;
            btnSec25.GetComponentInChildren<Text>(true).fontSize = 15;
            btnSec40.GetComponentInChildren<Text>(true).fontSize = 15;
            btnDeshacerCable.GetComponentInChildren<Text>(true).fontSize = 15;
            btnLimpiarCables.GetComponentInChildren<Text>(true).fontSize = 15;
            panelCableado.gameObject.SetActive(false);

            // Panel Lateral Multímetro Digital Industrial (margen derecho, se activa al usar [2] Tester)
            Image panelMulti = CrearImagen("Panel_MultimetroDigital", enVivo, 0, 0, 356, 566, new Color(0.10f, 0.12f, 0.16f, 0.97f));
            panelMulti.rectTransform.anchorMin = panelMulti.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            panelMulti.rectTransform.pivot = new Vector2(1f, 0.5f);
            panelMulti.rectTransform.anchoredPosition = new Vector2(-16, -4);

            CrearImagen("Borde_Amarillo_Tester", panelMulti.transform, 0, 0, 356, 8, EstiloHud.Alerta);
            Text titMulti = CrearTexto("Titulo_Tester", panelMulti.transform, "MULTÍMETRO DIGITAL CAT III 600V", 14, 14, 328, 26, 16, EstiloHud.Alerta, TextAnchor.MiddleCenter);
            titMulti.fontStyle = FontStyle.Bold;

            Image fondoLcd = CrearImagen("LCD_Fondo", panelMulti.transform, 16, 46, 324, 114, new Color(0.11f, 0.17f, 0.12f, 1f));
            Text txtLcd = CrearTexto("LCD_Valor", fondoLcd.transform, "220 V~", 10, 8, 304, 66, 42, new Color(0.68f, 0.98f, 0.72f, 1f), TextAnchor.MiddleCenter);
            txtLcd.fontStyle = FontStyle.Bold;
            Text txtSubLcd = CrearTexto("LCD_Sub", fondoLcd.transform, "AC VOLTS · 600 V~ MAX", 10, 78, 304, 28, 15, EstiloHud.Secundario, TextAnchor.MiddleCenter);

            Image cajaPuntas = CrearImagen("Caja_EstadoPuntas", panelMulti.transform, 16, 168, 324, 86, new Color(0.06f, 0.08f, 0.11f, 0.95f));
            Text txtNegra = CrearTexto("Punta_Negra", cajaPuntas.transform, "● NEGRA (Ref.): Sin apoyar — Clic der. en borne", 10, 6, 304, 36, 14, EstiloHud.Texto, TextAnchor.MiddleLeft);
            Text txtRoja = CrearTexto("Punta_Roja", cajaPuntas.transform, "● ROJA (Medir): Sin apoyar — Clic izq. en borne", 10, 44, 304, 36, 14, EstiloHud.Peligro, TextAnchor.MiddleLeft);

            CrearTexto("Label_Selector", panelMulti.transform, "ESCALA DEL MULTÍMETRO", 16, 262, 324, 22, 14, EstiloHud.Secundario, TextAnchor.MiddleCenter);
            Button btnOff = CrearBoton("Escala_OFF", panelMulti.transform, "OFF", 16, 288, 100, 48, EstiloHud.Control);
            Button btnVolt = CrearBoton("Escala_VAC", panelMulti.transform, "● V~ 600V", 124, 288, 108, 48, EstiloHud.Alerta);
            Button btnCont = CrearBoton("Escala_CONT", panelMulti.transform, "Ω CONT.", 240, 288, 100, 48, EstiloHud.Control);
            btnOff.GetComponentInChildren<Text>(true).fontSize = 15;
            btnVolt.GetComponentInChildren<Text>(true).fontSize = 15;
            btnCont.GetComponentInChildren<Text>(true).fontSize = 15;

            Text txtAlertaFusible = CrearTexto("Alerta_Fusible", panelMulti.transform,
                "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos",
                16, 344, 324, 44, 15, EstiloHud.Peligro, TextAnchor.MiddleCenter);
            txtAlertaFusible.fontStyle = FontStyle.Bold;
            txtAlertaFusible.gameObject.SetActive(false);

            Button btnFusible = CrearBoton("Boton_ReemplazarFusible", panelMulti.transform, "Reemplazar Fusible", 16, 392, 324, 44, new Color(0.86f, 0.22f, 0.16f, 1f));
            Text txtBtnFus = btnFusible.GetComponentInChildren<Text>(true);
            txtBtnFus.fontSize = 18;
            txtBtnFus.fontStyle = FontStyle.Bold;
            txtBtnFus.color = Color.white;
            btnFusible.gameObject.SetActive(false);

            CrearTexto("Ayuda_Puntas", panelMulti.transform,
                "• Clic der. en borne: Fijar / soltar Negra\n• Clic izq. en borne: Medir con Roja",
                16, 446, 324, 44, 14, EstiloHud.Secundario, TextAnchor.MiddleLeft);

            Button btnSoltarPuntas = CrearBoton("Boton_SoltarPuntas", panelMulti.transform, "Soltar Puntas [X]", 16, 502, 158, 46, EstiloHud.Control);
            Button btnCerrarTester = CrearBoton("Boton_CerrarTester", panelMulti.transform, "Cerrar Tester [Esc]", 182, 502, 158, 46, new Color(0.20f, 0.28f, 0.38f, 1f));
            btnSoltarPuntas.GetComponentInChildren<Text>(true).fontSize = 15;
            btnCerrarTester.GetComponentInChildren<Text>(true).fontSize = 15;

            panelMulti.gameObject.SetActive(false);

            // Panel Lateral Pinza Amperométrica (A~) (arriba derecha, sin solapar Panel de Cargas [C])
            Image panelPinza = CrearImagen("Panel_PinzaAmperometrica", enVivo, 0, 0, 356, 380, new Color(0.10f, 0.12f, 0.16f, 0.97f));
            panelPinza.rectTransform.anchorMin = panelPinza.rectTransform.anchorMax = Vector2.one;
            panelPinza.rectTransform.pivot = Vector2.one;
            panelPinza.rectTransform.anchoredPosition = new Vector2(-16, -76);

            CrearImagen("Borde_Pinza", panelPinza.transform, 0, 0, 356, 6, EstiloHud.Alerta).raycastTarget = false;
            Text titPinza = CrearTexto("Titulo_Pinza", panelPinza.transform, "PINZA AMPEROMÉTRICA · TRUE RMS (A~)", 12, 12, 332, 24, 14, EstiloHud.Alerta, TextAnchor.MiddleCenter);
            titPinza.fontStyle = FontStyle.Bold;

            Image fondoLcdPinza = CrearImagen("LCD_Pinza_Fondo", panelPinza.transform, 16, 42, 324, 108, new Color(0.11f, 0.17f, 0.12f, 1f));
            Text txtLcdPinza = CrearTexto("LCD_Pinza_Valor", fondoLcdPinza.transform, "--- A~", 10, 6, 304, 62, 42, new Color(0.68f, 0.98f, 0.72f, 1f), TextAnchor.MiddleCenter);
            txtLcdPinza.fontStyle = FontStyle.Bold;
            Text txtSubLcdPinza = CrearTexto("LCD_Pinza_Sub", fondoLcdPinza.transform, "Hacé clic en un tramo de Fase iluminado", 10, 72, 304, 30, 13, EstiloHud.Secundario, TextAnchor.MiddleCenter);

            Text txtEstadoPinza = CrearTexto("Estado_Pinza", panelPinza.transform, "LISTA PARA ABRAZAR CONDUCTOR", 16, 158, 324, 28, 15, EstiloHud.Exito, TextAnchor.MiddleCenter);
            txtEstadoPinza.fontStyle = FontStyle.Bold;

            Text txtBarraTerm = CrearTexto("Label_BarraTermica", panelPinza.transform, "CARGA TÉRMICA BIMETAL: 0%", 16, 194, 324, 22, 13, EstiloHud.Secundario, TextAnchor.MiddleLeft);
            txtBarraTerm.fontStyle = FontStyle.Bold;
            Image barraTermBg = CrearImagen("BarraTermica_Fondo", panelPinza.transform, 16, 220, 324, 20, new Color(0.05f, 0.07f, 0.10f, 1f));
            barraTermBg.raycastTarget = false;
            Image barraTermFill = CrearImagen("BarraTermica_Relleno", barraTermBg.transform, 0, 0, 0, 0, EstiloHud.Exito);
            barraTermFill.raycastTarget = false;
            barraTermFill.rectTransform.anchorMin = Vector2.zero;
            barraTermFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            barraTermFill.rectTransform.offsetMin = Vector2.zero;
            barraTermFill.rectTransform.offsetMax = Vector2.zero;

            CrearTexto("Ayuda_Pinza", panelPinza.transform,
                "• Abrazá Cabecera C25, C1, C2 o C3 en 3D\n• Si I > In, observá la curva térmica progresiva",
                16, 250, 324, 44, 13, EstiloHud.Secundario, TextAnchor.MiddleLeft);

            Button btnSoltarPinza = CrearBoton("Boton_SoltarPinza", panelPinza.transform, "Soltar Pinza", 16, 312, 156, 46, EstiloHud.Control);
            Button btnCerrarPinza = CrearBoton("Boton_CerrarPinza", panelPinza.transform, "Cerrar [Esc]", 184, 312, 156, 46, new Color(0.20f, 0.28f, 0.38f, 1f));
            btnSoltarPinza.GetComponentInChildren<Text>(true).fontSize = 15;
            btnCerrarPinza.GetComponentInChildren<Text>(true).fontSize = 15;
            panelPinza.gameObject.SetActive(false);

            // Panel Compacto de Cargas de la Vivienda [C] (abajo derecha, sin solapar Pinza ni barra inferior)
            Image panelCargas = CrearImagen("Panel_CargasVivienda", enVivo, 0, 0, 356, 446, new Color(0.08f, 0.11f, 0.16f, 0.96f));
            panelCargas.rectTransform.anchorMin = panelCargas.rectTransform.anchorMax = Vector2.one;
            panelCargas.rectTransform.pivot = Vector2.one;
            panelCargas.rectTransform.anchoredPosition = new Vector2(-16, -468);

            CrearImagen("Borde_Cargas", panelCargas.transform, 0, 0, 356, 4, EstiloHud.Acento).raycastTarget = false;
            Text titCargas = CrearTexto("Titulo_Cargas", panelCargas.transform, "CARGAS DE LA VIVIENDA [C]", 14, 10, 274, 26, 14, EstiloHud.Acento, TextAnchor.MiddleLeft);
            titCargas.fontStyle = FontStyle.Bold;
            Button btnCerrarCargas = CrearBoton("Cerrar_Cargas", panelCargas.transform, "[X]", 302, 8, 40, 28, EstiloHud.Control);
            btnCerrarCargas.GetComponentInChildren<Text>(true).fontSize = 13;

            Button[] btnsArtefactos = new Button[CatalogoCargas220V.TotalArtefactos];
            for (int i = 0; i < btnsArtefactos.Length; i++)
            {
                ArtefactoDomiciliario220V art = CatalogoCargas220V.Artefactos[i];
                btnsArtefactos[i] = CrearBoton("Carga_Art_" + i, panelCargas.transform, art.Nombre, 14, 44 + i * 48, 328, 42, EstiloHud.Control);
                Text ta = btnsArtefactos[i].GetComponentInChildren<Text>(true);
                ta.fontSize = 13;
                ta.alignment = TextAnchor.MiddleLeft;
            }

            Image cajaResCargas = CrearImagen("Caja_ResumenCargas", panelCargas.transform, 14, 384, 328, 48, new Color(0.04f, 0.07f, 0.11f, 0.96f));
            cajaResCargas.raycastTarget = false;
            Text txtResCargas = CrearTexto("Texto_ResumenCargas", cajaResCargas.transform, "Cabecera: 0,0 A~", 8, 4, 312, 40, 12, EstiloHud.Exito, TextAnchor.MiddleCenter);
            txtResCargas.fontStyle = FontStyle.Bold;
            panelCargas.gameObject.SetActive(false);

            // Tooltip flotante dinámico de 3 líneas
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

            Image cajaAyuda = CrearImagen("Tarjeta_Ayuda", panelAyuda.transform, 0, 0, 980, 580, EstiloHud.Panel);
            CentrarRect(cajaAyuda.rectTransform);
            Text titAyuda = CrearTexto("Titulo_Ayuda", cajaAyuda.transform, "GUÍA RÁPIDA DE TALLER Y CONTROLES [H]", 36, 26, 908, 38, 28, EstiloHud.Acento);
            titAyuda.fontStyle = FontStyle.Bold;

            CrearTexto("Bloque_Herramientas", cajaAyuda.transform,
                "1. HERRAMIENTAS DE TALLER (AEA 90364)\n" +
                "• [1] MANO (Operar): Subir/bajar ITM General C25, Disyuntor Diferencial, Térmicas C1/C2/C3 y presionar botón Test (T).\n" +
                "• [2] TESTER (Multímetro): Elegí V~ 600V o Ω CONT. Clic derecho fija Punta Negra; clic izquierdo mide con Roja.\n" +
                "• [3] REEMPLAZAR MÓDULO: Cambia una térmica dañada. ¡Bajá primero la ITM General C25 y verificá 0 V!\n" +
                "• [4] PINZA (A~) y [C] CARGAS: Abrazá los conductores de Fase para medir Amperes y probá la curva térmica.",
                36, 80, 908, 175, 18, EstiloHud.Texto);

            CrearTexto("Bloque_Camara", cajaAyuda.transform,
                "2. VISTAS DIDÁCTICAS, CÁMARA Y ESCAPE UNIVERSAL\n" +
                "• [F] Visión Flujo 220V (Práctica)   ·   [U] Esquema Unifilar AEA   ·   [O] Colapsar Objetivos\n" +
                "• Alt + Arrastrar: Orbitar   ·   Rueda: Zoom   ·   [V]: Centrar   ·   [Esc] o Clic der. en fondo: Salir de herramienta",
                36, 268, 908, 110, 19, EstiloHud.Texto);

            CrearTexto("Bloque_Colores", cajaAyuda.transform,
                "3. CÓDIGO DE COLORES NORMATIVO ARGENTINO (AEA 90364 / IRAM 2183)\n" +
                "• MARRÓN = Fase Viva (L · 220 V~)    ·    CELESTE = Neutro (N · 0 V~)    ·    VERDE-AMARILLO = Bornera PAT / PE (0 V)",
                36, 392, 908, 78, 19, EstiloHud.Alerta);

            Button btnCerrarAyuda = CrearBoton("Cerrar_Ayuda", cajaAyuda.transform, "Entendido · Volver al Tablero [Esc / H]", 36, 496, 440, 50, EstiloHud.Acento);
            Text txtCerrarAyuda = btnCerrarAyuda.GetComponentInChildren<Text>(true);
            txtCerrarAyuda.color = EstiloHud.Fondo;
            txtCerrarAyuda.fontStyle = FontStyle.Bold;
            txtCerrarAyuda.fontSize = 19;
            panelAyuda.gameObject.SetActive(false);

            enVivo.gameObject.SetActive(true);

            ser.FindProperty("_pantallaEnVivo").objectReferenceValue = enVivo.gameObject;
            ser.FindProperty("_textoOrdenTrabajo").objectReferenceValue = orden;
            ser.FindProperty("_textoCronometro").objectReferenceValue = crono;
            ser.FindProperty("_botonFlujo220V").objectReferenceValue = btnFlujo;
            ser.FindProperty("_botonUnifilar").objectReferenceValue = btnUnifilar;
            ser.FindProperty("_botonCargas").objectReferenceValue = btnCargas;
            ser.FindProperty("_botonAyuda").objectReferenceValue = btnAyuda;
            ser.FindProperty("_botonPista").objectReferenceValue = btnPista;
            ser.FindProperty("_botonReiniciar").objectReferenceValue = btnReiniciar;
            ser.FindProperty("_botonEscenarios").objectReferenceValue = btnEscenarios;
            ser.FindProperty("_botonMenuPrincipal").objectReferenceValue = btnMenu;
            ser.FindProperty("_botonAudio").objectReferenceValue = btnAudio;
            ser.FindProperty("_textoAudio").objectReferenceValue = txtAud;
            ser.FindProperty("_botonAbrirDictamen").objectReferenceValue = btnDictamen;

            ser.FindProperty("_panelObjetivos").objectReferenceValue = panelObj.gameObject;
            ser.FindProperty("_textoTituloObjetivos").objectReferenceValue = titObj;
            ser.FindProperty("_botonColapsarObjetivos").objectReferenceValue = btnColObj;
            ser.FindProperty("_textoBotonColapsarObjetivos").objectReferenceValue = txtBtnColObj;
            ser.FindProperty("_cuerpoObjetivos").objectReferenceValue = cuerpoObj.gameObject;
            ser.FindProperty("_barraProgresoObjetivos").objectReferenceValue = barraRellenoObj;
            AsignarArrayReferencias(ser, "_textosFilasObjetivos", filasObj);
            ser.FindProperty("_textoDetalleObjetivoActivo").objectReferenceValue = txtDetObj;
            ser.FindProperty("_placaEvaluacionActiva").objectReferenceValue = placaEval.gameObject;

            ser.FindProperty("_panelUnifilar").objectReferenceValue = panelUni.gameObject;
            ser.FindProperty("_uniLineaRed").objectReferenceValue = uniLineaRed;
            ser.FindProperty("_uniCajaItmGeneral").objectReferenceValue = uniCajaGen;
            ser.FindProperty("_uniTextoItmGeneral").objectReferenceValue = uniTxtGen;
            ser.FindProperty("_uniLineaGenDiff").objectReferenceValue = uniLineaGenDiff;
            ser.FindProperty("_uniCajaDisyuntor").objectReferenceValue = uniCajaDiff;
            ser.FindProperty("_uniTextoDisyuntor").objectReferenceValue = uniTxtDiff;
            ser.FindProperty("_uniBarraPeine").objectReferenceValue = uniBarraPeine;
            AsignarArrayReferencias(ser, "_uniCajasTermicas", uniCajasC);
            AsignarArrayReferencias(ser, "_uniTextosTermicas", uniTxtsC);
            AsignarArrayReferencias(ser, "_uniLineasCargas", uniLineasC);
            AsignarArrayReferencias(ser, "_uniTextosCargas", uniTxtsCarga);

            ser.FindProperty("_fondoBannerHerramienta").objectReferenceValue = bannerHerr;
            ser.FindProperty("_bordeBannerHerramienta").objectReferenceValue = bordeBannerHerr;
            ser.FindProperty("_textoBannerHerramienta").objectReferenceValue = txtBannerHerr;
            ser.FindProperty("_tarjetaPistaCriterio").objectReferenceValue = tarjetaPista.gameObject;
            ser.FindProperty("_textoPistaCriterio").objectReferenceValue = txtPista;
            ser.FindProperty("_botonCerrarPista").objectReferenceValue = btnCerrarPista;

            ser.FindProperty("_panelAyudaControles").objectReferenceValue = panelAyuda.gameObject;
            ser.FindProperty("_botonCerrarAyuda").objectReferenceValue = btnCerrarAyuda;
            ser.FindProperty("_fondoCerrarAyuda").objectReferenceValue = fondoCerrarAyuda;

            ser.FindProperty("_panelFichaObra1B").objectReferenceValue = panelFichaObra.gameObject;
            ser.FindProperty("_textoFichaObra1B").objectReferenceValue = txtFichaObra;
            ser.FindProperty("_cajaTablaReferenciaObra1B").objectReferenceValue = cajaTablaAea.gameObject;

            ser.FindProperty("_barraHerramientasNormal").objectReferenceValue = barraTools.gameObject;
            ser.FindProperty("_botonMano").objectReferenceValue = btnMano;
            ser.FindProperty("_botonTester").objectReferenceValue = btnTester;
            ser.FindProperty("_botonReemplazar").objectReferenceValue = btnReemplazar;
            ser.FindProperty("_botonPinza").objectReferenceValue = btnPinza;
            ser.FindProperty("_panelBandejaArmadoDin").objectReferenceValue = panelBandejaDin.gameObject;
            AsignarArrayReferencias(ser, "_botonesModulosBandejaDin", botonesBandejaDin);
            AsignarArrayReferencias(ser, "_botonesCalibresBandejaDin", botonesCalibresDin);
            ser.FindProperty("_botonVerificarArmadoDin").objectReferenceValue = btnVerificarArmado;
            ser.FindProperty("_panelBarraCableadoObra").objectReferenceValue = panelCableado.gameObject;
            ser.FindProperty("_botonColorMarron").objectReferenceValue = btnColMarron;
            ser.FindProperty("_botonColorCeleste").objectReferenceValue = btnColCeleste;
            ser.FindProperty("_botonColorPat").objectReferenceValue = btnColPat;
            ser.FindProperty("_botonSeccion1_5").objectReferenceValue = btnSec15;
            ser.FindProperty("_botonSeccion2_5").objectReferenceValue = btnSec25;
            ser.FindProperty("_botonSeccion4_0").objectReferenceValue = btnSec40;
            ser.FindProperty("_botonDeshacerCable").objectReferenceValue = btnDeshacerCable;
            ser.FindProperty("_botonLimpiarCables").objectReferenceValue = btnLimpiarCables;
            ser.FindProperty("_botonEnergizarObra").objectReferenceValue = btnEnergizarObra;
            ser.FindProperty("_textoContadorCablesObra").objectReferenceValue = txtContCables;
            ser.FindProperty("_tarjetaResultadoArmadoDin").objectReferenceValue = tarjetaArmadoErr.gameObject;
            ser.FindProperty("_textoTituloResultadoArmadoDin").objectReferenceValue = titArmadoErr;
            ser.FindProperty("_textoResultadoArmadoDin").objectReferenceValue = txtArmadoErr;
            ser.FindProperty("_botonCerrarResultadoArmadoDin").objectReferenceValue = btnCerrarArmadoErr;
            ser.FindProperty("_bordeFeedback").objectReferenceValue = bordeFb;
            ser.FindProperty("_textoFeedback").objectReferenceValue = txtFb;
            ser.FindProperty("_panelToast").objectReferenceValue = panelToast.gameObject;
            ser.FindProperty("_bordeToast").objectReferenceValue = bordeToast;
            ser.FindProperty("_textoToast").objectReferenceValue = txtToast;

            ser.FindProperty("_panelPinzaAmperometrica").objectReferenceValue = panelPinza.gameObject;
            ser.FindProperty("_fondoLcdPinza").objectReferenceValue = fondoLcdPinza;
            ser.FindProperty("_textoLcdPinza").objectReferenceValue = txtLcdPinza;
            ser.FindProperty("_textoSubLcdPinza").objectReferenceValue = txtSubLcdPinza;
            ser.FindProperty("_textoEstadoPinza").objectReferenceValue = txtEstadoPinza;
            ser.FindProperty("_barraTermicaPinza").objectReferenceValue = barraTermFill;
            ser.FindProperty("_textoBarraTermicaPinza").objectReferenceValue = txtBarraTerm;
            ser.FindProperty("_botonSoltarPinza").objectReferenceValue = btnSoltarPinza;
            ser.FindProperty("_botonCerrarPinza").objectReferenceValue = btnCerrarPinza;

            ser.FindProperty("_panelCargasVivienda").objectReferenceValue = panelCargas.gameObject;
            AsignarArrayReferencias(ser, "_botonesArtefactos", btnsArtefactos);
            ser.FindProperty("_textoResumenCargas").objectReferenceValue = txtResCargas;
            ser.FindProperty("_botonCerrarCargas").objectReferenceValue = btnCerrarCargas;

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

            Image caja = CrearImagen("Tarjeta_Dictamen", modal.transform, 0, 0, 960, 742, EstiloHud.Panel);
            CentrarRect(caja.rectTransform);

            Text tit = CrearTexto("Titulo_Dictamen", caja.transform, "EMITIR DICTAMEN TÉCNICO Y CERRAR ORDEN", 36, 24, 888, 38, 27, EstiloHud.Acento);
            tit.fontStyle = FontStyle.Bold;
            CrearTexto("Sub_Dictamen", caja.transform, "Seleccioná el diagnóstico técnico respaldado por tus mediciones y maniobras:", 36, 66, 888, 28, 18, EstiloHud.Secundario);

            DictamenTecnico220V[] opciones = CatalogoTextosMonofasico220V.DictamenesModal;
            Button[] botones = new Button[opciones.Length];
            for (int i = 0; i < opciones.Length; i++)
            {
                string textoOp = (i + 1) + ". " + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(opciones[i]);
                botones[i] = CrearBoton("Opcion_Dictamen_" + i, caja.transform, textoOp, 36, 108 + i * 74, 888, 60, EstiloHud.Control);
                Text t = botones[i].GetComponentInChildren<Text>(true);
                t.alignment = TextAnchor.MiddleLeft;
                t.fontSize = 19;
            }

            Button cancelar = CrearBoton("Cancelar_Dictamen", caja.transform, "Volver al tablero [Esc]", 36, 650, 320, 52, EstiloHud.Control);
            cancelar.GetComponentInChildren<Text>(true).fontSize = 19;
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
            Image tarjeta = CrearImagen("Tarjeta_Briefing", pantalla.transform, 0, 0, 1140, 968, EstiloHud.Panel);
            CentrarRect(tarjeta.rectTransform);

            Text titulo = CrearTexto("Titulo", tarjeta.transform, "MÓDULO 1 · TABLERO SECCIONAL MONOFÁSICO 220 V", 44, 24, 880, 44, 32, EstiloHud.Acento);
            titulo.fontStyle = FontStyle.Bold;

            Button btnVolverMenu = CrearBoton("Boton_VolverMenuBriefing", tarjeta.transform, "← Menú Principal", 936, 26, 160, 40, new Color(0.24f, 0.17f, 0.16f, 1f));
            btnVolverMenu.GetComponentInChildren<Text>(true).fontSize = 15;

            CrearTexto("Subtitulo", tarjeta.transform,
                "CURRÍCULA PROGRESIVA (9 NIVELES · OBRA COMPLETA 1B + PINZA A~) + PLANTILLAS JSON · AEA 90364 / IRAM 2183",
                44, 72, 1052, 26, 16, EstiloHud.Secundario);

            InputField nombre = CrearEntrada("Nombre", tarjeta.transform, "NOMBRE DEL OPERARIO", "Operario Demo", 44, 112, 506);
            InputField legajo = CrearEntrada("Legajo", tarjeta.transform, "LEGAJO / DNI", "LEG-001", 590, 112, 506);
            InputField inst = CrearEntrada("Institucion", tarjeta.transform, "INSTITUCIÓN / ESCUELA TÉCNICA", "Centro de Capacitación", 44, 206, 506);
            InputField cohorte = CrearEntrada("Cohorte", tarjeta.transform, "COHORTE / CURSO", "Cohorte 2026", 590, 206, 506);

            Dropdown modo = CrearSelector("Modo", tarjeta.transform, "MODO DE SESIÓN", 44, 304, 356,
                "Práctica (checks ✓ + Flujo 220V + Pista)", "Evaluación (autónoma · sin pistas)");

            string[] nombresNiveles = new string[CatalogoTextosMonofasico220V.NivelesProgresivos.Length];
            for (int i = 0; i < nombresNiveles.Length; i++)
            {
                nombresNiveles[i] = CatalogoTextosMonofasico220V.ObtenerNombreEscenario(CatalogoTextosMonofasico220V.NivelesProgresivos[i]);
            }

            Dropdown escenario = CrearSelector("Escenario", tarjeta.transform, "NIVEL OFICIAL (9 NIVELES · NIVEL 0 AL 7 + OBRA COMPLETA 1B)", 420, 304, 676, nombresNiveles);

            // Sección Exámenes / Plantillas de Institución (.json)
            Dropdown selectorPlantilla = CrearSelector("Selector_PlantillaJson", tarjeta.transform,
                "EXÁMENES / PLANTILLAS DE INSTITUCIÓN (.JSON)", 44, 404, 726,
                "— Usar nivel oficial seleccionado arriba —");

            Button btnAbrirPlantillas = CrearBoton("Boton_AbrirCarpetaPlantillas", tarjeta.transform, "Abrir Carpeta Plantillas", 784, 436, 208, 50, EstiloHud.Control);
            btnAbrirPlantillas.GetComponentInChildren<Text>(true).fontSize = 15;

            Button btnRecargarPlantillas = CrearBoton("Boton_RecargarPlantillas", tarjeta.transform, "Recargar", 1002, 436, 94, 50, new Color(0.14f, 0.36f, 0.46f, 1f));
            btnRecargarPlantillas.GetComponentInChildren<Text>(true).fontSize = 15;

            Text estadoPlantillas = CrearTexto("Texto_EstadoPlantillas", tarjeta.transform,
                "Escaneando plantillas institucionales...", 784, 404, 312, 26, 14, EstiloHud.Exito, TextAnchor.MiddleRight);

            Image cajaEsc = CrearImagen("Caja_ResumenEscenario", tarjeta.transform, 44, 506, 1052, 114, new Color(0.05f, 0.08f, 0.12f, 0.96f));
            CrearImagen("Borde_ResumenEsc", cajaEsc.transform, 0, 0, 6, 114, EstiloHud.Acento).raycastTarget = false;
            CrearTexto("Lbl_ResumenEsc", cajaEsc.transform, "SITUACIÓN DE TALLER / CONSIGNA", 18, 10, 1010, 24, 15, EstiloHud.Acento).fontStyle = FontStyle.Bold;
            Text descEscenario = CrearTexto("Desc_Escenario", cajaEsc.transform,
                CatalogoTextosMonofasico220V.ObtenerResumenCotidianoEscenario(EscenarioMonofasico220V.Nivel0_ExploracionYFlujo),
                18, 36, 1016, 72, 17, EstiloHud.Texto);

            Image cajaModo = CrearImagen("Caja_ResumenModo", tarjeta.transform, 44, 634, 1052, 64, new Color(0.05f, 0.08f, 0.12f, 0.96f));
            CrearImagen("Borde_ResumenModo", cajaModo.transform, 0, 0, 6, 64, EstiloHud.Exito).raycastTarget = false;
            Text descModo = CrearTexto("Desc_Modo", cajaModo.transform,
                CatalogoTextosMonofasico220V.ObtenerDescripcionModo(ModoSimulacion.Guiado),
                18, 8, 1016, 48, 16, EstiloHud.Secundario, TextAnchor.MiddleLeft);

            CrearTexto("ResumenControles", tarjeta.transform,
                "CONTROLES: [1] Mano · [2] Tester · [3] Reemplazar · [4] Pinza (A~) · [C] Cargas · [F] Flujo · [U] Unifilar · [H] Ayuda\n" +
                "OBRA 1B Y CÁMARA: [Z] Deshacer cable · Alt+Arrastrar orbitar · Rueda zoom · [V] centrar · [M] audio · [Esc] salir.",
                44, 712, 1052, 66, 16, EstiloHud.Secundario);

            Text err = CrearTexto("ErrorInicio", tarjeta.transform, string.Empty, 44, 790, 1052, 34, 19, EstiloHud.Peligro);
            Button iniciar = CrearBoton("Iniciar_Orden", tarjeta.transform, "Iniciar Nivel Seleccionado", 44, 842, 1052, 64, EstiloHud.Acento);
            Text txtIni = iniciar.GetComponentInChildren<Text>(true);
            txtIni.color = EstiloHud.Fondo;
            txtIni.fontStyle = FontStyle.Bold;

            pantalla.gameObject.SetActive(false);

            ser.FindProperty("_pantallaInicio").objectReferenceValue = pantalla.gameObject;
            ser.FindProperty("_nombre").objectReferenceValue = nombre;
            ser.FindProperty("_legajo").objectReferenceValue = legajo;
            ser.FindProperty("_institucion").objectReferenceValue = inst;
            ser.FindProperty("_cohorte").objectReferenceValue = cohorte;
            ser.FindProperty("_modo").objectReferenceValue = modo;
            ser.FindProperty("_escenario").objectReferenceValue = escenario;
            ser.FindProperty("_selectorPlantilla").objectReferenceValue = selectorPlantilla;
            ser.FindProperty("_botonAbrirCarpetaPlantillas").objectReferenceValue = btnAbrirPlantillas;
            ser.FindProperty("_botonRecargarPlantillas").objectReferenceValue = btnRecargarPlantillas;
            ser.FindProperty("_botonVolverMenuBriefing").objectReferenceValue = btnVolverMenu;
            ser.FindProperty("_textoEstadoPlantillasBriefing").objectReferenceValue = estadoPlantillas;
            ser.FindProperty("_textoDescripcionEscenarioBriefing").objectReferenceValue = descEscenario;
            ser.FindProperty("_textoDescripcionModoBriefing").objectReferenceValue = descModo;
            ser.FindProperty("_errorInicio").objectReferenceValue = err;
            ser.FindProperty("_botonIniciar").objectReferenceValue = iniciar;
        }

        private static void ConstruirPantallaDebriefing220V(Transform canvas, SerializedObject ser)
        {
            Image pantalla = CrearImagen("Pantalla_Cierre_220V", canvas, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(pantalla.rectTransform);
            Image tarjeta = CrearImagen("Tarjeta_Debriefing", pantalla.transform, 0, 0, 1380, 930, EstiloHud.Panel);
            CentrarRect(tarjeta.rectTransform);

            Image banner = CrearImagen("Banner_Veredicto", tarjeta.transform, 40, 28, 1300, 106, EstiloHud.Control);
            Text veredicto = CrearTexto("Veredicto", banner.transform, "RESULTADO", 20, 10, 1260, 86, 30, EstiloHud.Texto, TextAnchor.MiddleCenter);
            veredicto.fontStyle = FontStyle.Bold;

            Text resumen = CrearTexto("ResumenFinal", tarjeta.transform, string.Empty, 40, 148, 1300, 42, 21, EstiloHud.Texto, TextAnchor.MiddleCenter);

            Text[] dims = new Text[4];
            Image[] barras = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                Image box = CrearImagen("Dim_" + i, tarjeta.transform, 40 + i * 329, 206, 312, 122, EstiloHud.Control);
                dims[i] = CrearTexto("Val_" + i, box.transform, string.Empty, 12, 10, 288, 72, 19, EstiloHud.Texto, TextAnchor.MiddleCenter);
                dims[i].fontStyle = FontStyle.Bold;

                Image fondoBarra = CrearImagen("BarraFondo_" + i, box.transform, 16, 92, 280, 16, new Color(0.05f, 0.07f, 0.10f, 1f));
                fondoBarra.raycastTarget = false;
                Image rellenoBarra = CrearImagen("BarraRelleno_" + i, fondoBarra.transform, 0, 0, 0, 0, EstiloHud.Exito);
                rellenoBarra.raycastTarget = false;
                EstirarRect(rellenoBarra.rectTransform);
                barras[i] = rellenoBarra;
            }

            CrearTexto("TituloHallazgos", tarjeta.transform, "HITOS VERIFICADOS (✓ / ✕) Y HALLAZGOS DE EVALUACIÓN", 40, 348, 1300, 32, 20, EstiloHud.Secundario);
            Image scrollFondo = CrearImagen("Scroll_Hallazgos", tarjeta.transform, 40, 388, 1300, 260, EstiloHud.Fondo);
            ScrollRect scroll = scrollFondo.gameObject.AddComponent<ScrollRect>();
            Image viewport = CrearImagen("Viewport", scrollFondo.transform, 0, 0, 0, 0, EstiloHud.Fondo);
            EstirarRect(viewport.rectTransform, 16, 12, 16, 12);
            viewport.gameObject.AddComponent<RectMask2D>();
            Text hallazgos = CrearTexto("Texto_Hallazgos", viewport.transform, string.Empty, 0, 0, 0, 220, 19, EstiloHud.Texto);
            EstirarHorizontal(hallazgos.rectTransform, 0, 220);
            scroll.viewport = viewport.rectTransform;
            scroll.content = hallazgos.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;

            Text ruta = CrearTexto("RutaTelemetria", tarjeta.transform, string.Empty, 40, 666, 1300, 110, 18, EstiloHud.Exito);

            Button siguiente = CrearBoton("Boton_SiguienteNivel", tarjeta.transform, "Siguiente Nivel ▶", 40, 816, 310, 62, EstiloHud.Exito);
            Text txtSig = siguiente.GetComponentInChildren<Text>(true);
            txtSig.color = EstiloHud.Fondo;
            txtSig.fontStyle = FontStyle.Bold;
            txtSig.fontSize = 20;

            Button reintentar = CrearBoton("Boton_Reintentar", tarjeta.transform, "Reintentar Nivel", 370, 816, 290, 62, EstiloHud.Acento);
            Text txtReint = reintentar.GetComponentInChildren<Text>(true);
            txtReint.color = EstiloHud.Fondo;
            txtReint.fontStyle = FontStyle.Bold;
            txtReint.fontSize = 20;

            Button nueva = CrearBoton("NuevaSesion", tarjeta.transform, "Elegir Nivel", 680, 816, 290, 62, EstiloHud.Control);
            nueva.GetComponentInChildren<Text>(true).fontSize = 20;

            Button abrir = CrearBoton("AbrirCarpeta", tarjeta.transform, "Abrir Carpeta JSON", 990, 816, 350, 62, EstiloHud.Control);
            abrir.GetComponentInChildren<Text>(true).fontSize = 20;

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
            ser.FindProperty("_botonSiguienteNivel").objectReferenceValue = siguiente;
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
            Renderer? rendererPad,
            int indiceSlotDin = 0,
            PuntoConexionObra220V puntoConexionObra = PuntoConexionObra220V.BorneraPAT,
            PuntoPinza220V puntoPinza = PuntoPinza220V.CabeceraGeneral)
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
            ser.FindProperty("_indiceSlotDin").intValue = indiceSlotDin;
            ser.FindProperty("_puntoConexionObra").enumValueIndex = (int)puntoConexionObra;
            ser.FindProperty("_puntoPinza").enumValueIndex = (int)puntoPinza;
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

        private static void CablearConfiguradorMR(
            ConfiguradorRealidadMixta220V configMR,
            Camera camara,
            CamaraInspeccion220V camInspeccion,
            Transform raizTablero)
        {
            SerializedObject ser = new SerializedObject(configMR);
            ser.FindProperty("modoPassthroughMR").boolValue = false;
            ser.FindProperty("autoDetectarVisorXR").boolValue = true;
            ser.FindProperty("escalaMetricaUnidadPorMetro").floatValue = 1.0f;
            ser.FindProperty("_camaraPrincipal").objectReferenceValue = camara;
            ser.FindProperty("_camaraInspeccion").objectReferenceValue = camInspeccion;
            ser.FindProperty("_raizTablero").objectReferenceValue = raizTablero;
            ser.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CablearFeedbackVisual(
            FeedbackVisualTablero220V fb,
            TableroMonofasicoController controlador,
            Transform[] modulosDinRoots,
            Transform[] pivotesPalancas,
            Renderer[] ventanasEstado,
            Transform? botonTestVisual,
            Text? textoEstadoDiferencial,
            Text textoEtiquetaModuloGeneral,
            Text textoEtiquetaModuloC1,
            Text textoEtiquetaModuloC2,
            Text textoEtiquetaModuloC3,
            GameObject raizCableadoCurvo,
            GameObject raizRanurasArmadoDin,
            Renderer[] renderersRanurasDin,
            LineRenderer[] poolCablesObra,
            Transform[] puntosSalidaPatObra,
            GameObject[] objsSalidaPatObra,
            Material matCableMarron,
            Material matCableCeleste,
            Material matCablePat,
            Transform indicadorMordazaPinza3D,
            Transform[] puntosPinza3D,
            GameObject[] objsPuntoPinza,
            Renderer testigoC1,
            Renderer testigoC2,
            Renderer testigoC3,
            Text textoNombreC1,
            Text textoNombreC2,
            Text textoNombreC3,
            Text textoEstadoC1,
            Text textoEstadoC2,
            Text textoEstadoC3,
            GruposFlujoFase gruposFlujo,
            Transform[] puntosBornes,
            Transform perillaMultimetro3D,
            Text textoLcd3D,
            Text textoSubLcd3D,
            Transform jackCom3D,
            Transform jackVOhm3D,
            Transform puntaNegra3D,
            Transform puntaRoja3D,
            LineRenderer cablePuntaNegra,
            LineRenderer cablePuntaRoja)
        {
            SerializedObject ser = new SerializedObject(fb);
            ser.FindProperty("_controlador").objectReferenceValue = controlador;
            AsignarArrayReferencias(ser, "_modulosDinRoots", modulosDinRoots);
            AsignarArrayReferencias(ser, "_pivotesPalancas", pivotesPalancas);
            AsignarArrayReferencias(ser, "_ventanasEstado", ventanasEstado);
            ser.FindProperty("_botonTestVisual").objectReferenceValue = botonTestVisual;
            ser.FindProperty("_textoEstadoDiferencial").objectReferenceValue = textoEstadoDiferencial;
            ser.FindProperty("_textoEtiquetaModuloGeneral").objectReferenceValue = textoEtiquetaModuloGeneral;
            ser.FindProperty("_textoEtiquetaModuloC1").objectReferenceValue = textoEtiquetaModuloC1;
            ser.FindProperty("_textoEtiquetaModuloC2").objectReferenceValue = textoEtiquetaModuloC2;
            ser.FindProperty("_textoEtiquetaModuloC3").objectReferenceValue = textoEtiquetaModuloC3;
            ser.FindProperty("_raizCableadoCurvo").objectReferenceValue = raizCableadoCurvo;
            ser.FindProperty("_raizRanurasArmadoDin").objectReferenceValue = raizRanurasArmadoDin;
            AsignarArrayReferencias(ser, "_renderersRanurasDin", renderersRanurasDin);
            AsignarArrayReferencias(ser, "_poolCablesObra", poolCablesObra);
            AsignarArrayReferencias(ser, "_puntosSalidaPatObra", puntosSalidaPatObra);
            AsignarArrayReferencias(ser, "_objetosSalidaPatObra", objsSalidaPatObra);
            ser.FindProperty("_matCableMarron").objectReferenceValue = matCableMarron;
            ser.FindProperty("_matCableCeleste").objectReferenceValue = matCableCeleste;
            ser.FindProperty("_matCablePat").objectReferenceValue = matCablePat;
            ser.FindProperty("_indicadorMordazaPinza3D").objectReferenceValue = indicadorMordazaPinza3D;
            AsignarArrayReferencias(ser, "_puntosPinza3D", puntosPinza3D);
            AsignarArrayReferencias(ser, "_objetosPuntoPinza", objsPuntoPinza);
            ser.FindProperty("_testigoCargaC1").objectReferenceValue = testigoC1;
            ser.FindProperty("_testigoCargaC2").objectReferenceValue = testigoC2;
            ser.FindProperty("_testigoCargaC3").objectReferenceValue = testigoC3;
            ser.FindProperty("_textoNombreTestigoC1").objectReferenceValue = textoNombreC1;
            ser.FindProperty("_textoNombreTestigoC2").objectReferenceValue = textoNombreC2;
            ser.FindProperty("_textoNombreTestigoC3").objectReferenceValue = textoNombreC3;
            ser.FindProperty("_textoEstadoTestigoC1").objectReferenceValue = textoEstadoC1;
            ser.FindProperty("_textoEstadoTestigoC2").objectReferenceValue = textoEstadoC2;
            ser.FindProperty("_textoEstadoTestigoC3").objectReferenceValue = textoEstadoC3;

            AsignarArrayReferencias(ser, "_cablesFaseAcometida", gruposFlujo.Acometida.ToArray());
            AsignarArrayReferencias(ser, "_cablesFaseGeneralADisyuntor", gruposFlujo.GeneralADisyuntor.ToArray());
            AsignarArrayReferencias(ser, "_cablesFasePeineDistribucion", gruposFlujo.PeineDistribucion.ToArray());
            AsignarArrayReferencias(ser, "_cablesFaseSalidaC1", gruposFlujo.SalidaC1.ToArray());
            AsignarArrayReferencias(ser, "_cablesFaseSalidaC2", gruposFlujo.SalidaC2.ToArray());
            AsignarArrayReferencias(ser, "_cablesFaseSalidaC3", gruposFlujo.SalidaC3.ToArray());

            AsignarArrayReferencias(ser, "_puntosBornes", puntosBornes);
            ser.FindProperty("_perillaMultimetro3D").objectReferenceValue = perillaMultimetro3D;
            ser.FindProperty("_textoLcdMultimetro3D").objectReferenceValue = textoLcd3D;
            ser.FindProperty("_textoSubLcdMultimetro3D").objectReferenceValue = textoSubLcd3D;
            ser.FindProperty("_jackComMultimetro3D").objectReferenceValue = jackCom3D;
            ser.FindProperty("_jackVOhmMultimetro3D").objectReferenceValue = jackVOhm3D;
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
            sCam.FindProperty("_pivoteObjetivo").vector3Value = new Vector3(0.06f, 1.25f, -0.01f);
            sCam.FindProperty("_pitchInicial").floatValue = 2f;
            sCam.FindProperty("_distanciaInicial").floatValue = 1.04f;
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

        private static GameObject CrearObjetoMalla(string nombre, Mesh malla, Transform padre, Vector3 pos, Vector3 euler, Material mat)
        {
            GameObject o = new GameObject(nombre);
            o.transform.SetParent(padre, false);
            o.transform.localPosition = pos;
            o.transform.localEulerAngles = euler;
            MeshFilter mf = o.AddComponent<MeshFilter>();
            mf.sharedMesh = malla;
            MeshRenderer mr = o.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return o;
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
            Text txt = CrearTexto("Etiqueta", img.transform, etiqueta, 0, 0, 0, 0, 20, EstiloHud.Texto, TextAnchor.MiddleCenter);
            EstirarRect(txt.rectTransform, 10, 4, 10, 4);
            return btn;
        }

        private static InputField CrearEntrada(string nombre, Transform padre, string etiqueta, string valor, float x, float y, float w)
        {
            CrearTexto(nombre + "_Lbl", padre, etiqueta, x, y, w, 28, 19, EstiloHud.Secundario);
            Image img = CrearImagen(nombre, padre, x, y + 32, w, 50, EstiloHud.Control);
            InputField inp = img.gameObject.AddComponent<InputField>();
            inp.targetGraphic = img;
            Text txt = CrearTexto("Texto", img.transform, string.Empty, 0, 0, 0, 0, 21, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(txt.rectTransform, 12, 6, 12, 6);
            inp.textComponent = txt;
            inp.text = valor;
            return inp;
        }

        private static Dropdown CrearSelector(string nombre, Transform padre, string etiqueta, float x, float y, float w, params string[] opciones)
        {
            CrearTexto(nombre + "_Lbl", padre, etiqueta, x, y, w, 28, 19, EstiloHud.Secundario);
            Image img = CrearImagen(nombre, padre, x, y + 32, w, 50, EstiloHud.Control);
            Dropdown dd = img.gameObject.AddComponent<Dropdown>();
            dd.targetGraphic = img;
            Text cap = CrearTexto("Label", img.transform, string.Empty, 0, 0, 0, 0, 18, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(cap.rectTransform, 12, 6, 40, 6);
            Text arr = CrearTexto("Flecha", img.transform, "v", w - 34, 8, 24, 34, 19, EstiloHud.Acento, TextAnchor.MiddleCenter);
            arr.raycastTarget = false;

            float alturaTemplate = Mathf.Min(330f, opciones.Length * 46f + 12f);
            Image tpl = CrearImagen("Template", img.transform, 0, 0, w, alturaTemplate, EstiloHud.Panel);
            tpl.rectTransform.anchorMin = Vector2.zero;
            tpl.rectTransform.anchorMax = Vector2.right;
            tpl.rectTransform.pivot = new Vector2(0, 1);
            tpl.rectTransform.anchoredPosition = new Vector2(0, -4);
            tpl.rectTransform.sizeDelta = new Vector2(0, alturaTemplate);
            ScrollRect sr = tpl.gameObject.AddComponent<ScrollRect>();
            Image vp = CrearImagen("Viewport", tpl.transform, 0, 0, 0, 0, EstiloHud.Panel);
            EstirarRect(vp.rectTransform);
            vp.gameObject.AddComponent<RectMask2D>();
            RectTransform content = CrearRect("Content", vp.transform, 0, 0, 0, 46);
            EstirarHorizontal(content, 0, 46);
            Image item = CrearImagen("Item", content, 0, 0, 0, 46, EstiloHud.Control);
            EstirarHorizontal(item.rectTransform, 0, 46);
            Toggle tog = item.gameObject.AddComponent<Toggle>();
            tog.targetGraphic = item;
            Image marca = CrearImagen("Marca", item.transform, 10, 16, 14, 14, EstiloHud.Acento);
            marca.raycastTarget = false;
            tog.graphic = marca;
            tog.isOn = true;
            Text itemTxt = CrearTexto("ItemText", item.transform, string.Empty, 0, 0, 0, 0, 18, EstiloHud.Texto, TextAnchor.MiddleLeft);
            EstirarRect(itemTxt.rectTransform, 34, 4, 12, 4);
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
