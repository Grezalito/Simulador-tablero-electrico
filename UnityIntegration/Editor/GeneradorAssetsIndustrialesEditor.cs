#nullable enable
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Perfil normativo centralizado para Argentina (AEA 90364 / IRAM 2183 / IRAM 10005 / Ley 19.587),
    /// preparado para escalar a otros perfiles normativos de Latam sin tocar la lógica de dominio.
    /// </summary>
    public static class PerfilNormativoArgentina
    {
        public const string TensionNominal = "380 V ~ 50 Hz";
        public const string TituloRiesgo = "PELIGRO - RIESGO ELÉCTRICO";
        public const string SubtituloRiesgo = "380 V ~ 50 Hz · 5 REGLAS DE ORO";
        public const string PieMural = "Protocolo de Seguridad Eléctrica — Ref. Ley 19.587 / Dec. 351/79 Anexo VI / AEA";
        public const string EtiquetaBarras = "BARRAS COLECTORAS - PELIGRO 380V";
        public const string EtiquetaLotoTitulo = "NO OPERAR";
        public const string EtiquetaLotoSubtitulo = "EQUIPO BLOQUEADO";
        public const string EtiquetaZonaSegura = "ZONA DE TRABAJO SIN TENSIÓN";
        public const string EtiquetaPuestaATierra = "PE - PUESTA A TIERRA";

        // Código de colores IRAM 2183 / AEA 90364 (NO usar gris europeo para L3)
        public static readonly Color FaseL1Marron = new Color(0.46f, 0.24f, 0.11f, 1f);
        public static readonly Color FaseL2Negro = new Color(0.11f, 0.11f, 0.13f, 1f);
        public static readonly Color FaseL3Rojo = new Color(0.80f, 0.12f, 0.12f, 1f);
        public static readonly Color VerdePE = new Color(0.12f, 0.68f, 0.22f, 1f);
        public static readonly Color AmarilloPE = new Color(0.96f, 0.82f, 0.08f, 1f);
    }

    public sealed class AssetsIndustrialesGenerados
    {
        public Material AceroGabinete { get; set; } = null!;
        public Material AceroMarco { get; set; } = null!;
        public Material PlacaMontaje { get; set; } = null!;
        public Material MetalGalvanizado { get; set; } = null!;
        public Material CobreCepillado { get; set; } = null!;
        public Material PisoHormigon { get; set; } = null!;
        public Material ParedSala { get; set; } = null!;
        public Material AlfombraDielectrica { get; set; } = null!;
        public Material CintaPeligro { get; set; } = null!;
        public Material TierraPE { get; set; } = null!;
        public Material SenalIram10005 { get; set; } = null!;
        public Material TarjetaLoto { get; set; } = null!;
        public Material FaseL1Marron { get; set; } = null!;
        public Material FaseL2Negro { get; set; } = null!;
        public Material FaseL3Rojo { get; set; } = null!;
        public Material ResinaEpoxiRoja { get; set; } = null!;
        public Material PalancaRoja { get; set; } = null!;
        public Material EscudoAmarillo { get; set; } = null!;
        public Material CandadoRojoLoto { get; set; } = null!;
        public Material PilotoTension { get; set; } = null!;
        public Material IndicadorBorne { get; set; } = null!;
        public Material TuboLedEmisivo { get; set; } = null!;
        public Material AcrilicoProtector { get; set; } = null!;
        public Material DetectorCuerpoAmarillo { get; set; } = null!;
        public Material DetectorGripNegro { get; set; } = null!;
        public Material DetectorLedAro { get; set; } = null!;
        public Material ChispasArco { get; set; } = null!;
        public Material HumoArco { get; set; } = null!;
        public Material IndicadorGuia3D { get; set; } = null!;
        public Material CableCanalGris { get; set; } = null!;
        public Material? SkyboxIndustrial { get; set; }
        public VolumeProfile PostProcessProfile { get; set; } = null!;
    }

    /// <summary>
    /// Genera y persiste de forma idempotente texturas PBR procedurales, empaquetado URP desde assets CC0
    /// (Poly Haven), skybox HDRI panorámico, materiales URP con GPU Instancing y el perfil Post-Processing ACES/Bloom.
    /// </summary>
    public static class GeneradorAssetsIndustrialesEditor
    {
        private const string CarpetaGenerated = "Assets/_Project/Generated";
        private const string CarpetaTexturas = CarpetaGenerated + "/Textures";
        private const string CarpetaMateriales = CarpetaGenerated + "/Materials";
        private const string RutaVolumeProfile = CarpetaGenerated + "/TableroPostProcessProfile.asset";
        private const string CarpetaExternalHdri = "Assets/_Project/ExternalCC0/HDRI";
        private const string CarpetaExternalTexturas = "Assets/_Project/ExternalCC0/Textures";
        private const string RutaHdriIndustrial = CarpetaExternalHdri + "/aerodynamics_workshop_2k.hdr";

        public static AssetsIndustrialesGenerados GenerarTodo()
        {
            AsegurarCarpetas();

            Texture2D texAceroAlbedo = ObtenerOCrearTextura(
                "Tex_AceroPintado_Albedo.png", 256, 256, false, true, false, CrearTexturaAceroAlbedo);
            Texture2D texAceroNormal = ObtenerOCrearTextura(
                "Tex_AceroPintado_Normal.png", 256, 256, true, true, false, CrearTexturaAceroNormal);
            Texture2D texCobreAlbedo = ObtenerOCrearTextura(
                "Tex_CobreCepillado_Albedo.png", 256, 256, false, true, false, CrearTexturaCobreCepillado);
            Texture2D texCobreNormal = ObtenerOCrearTextura(
                "Tex_CobreCepillado_Normal.png", 256, 256, true, true, false, CrearTexturaCobreCepilladoNormal);
            Texture2D texHormigonAlbedo = ObtenerOCrearTextura(
                "Tex_HormigonPiso_Albedo.png", 512, 512, false, true, false, CrearTexturaHormigonAlbedo);
            Texture2D texHormigonNormal = ObtenerOCrearTextura(
                "Tex_HormigonPiso_Normal.png", 512, 512, true, true, false, CrearTexturaHormigonNormal);
            Texture2D texAlfombraAlbedo = ObtenerOCrearTextura(
                "Tex_AlfombraDielectrica_Albedo.png", 256, 256, false, true, false, CrearTexturaAlfombraAlbedo);
            Texture2D texAlfombraNormal = ObtenerOCrearTextura(
                "Tex_AlfombraDielectrica_Normal.png", 256, 256, true, true, false, CrearTexturaAlfombraNormal);
            Texture2D texCintaPeligro = ObtenerOCrearTextura(
                "Tex_CintaPeligro_Albedo.png", 256, 256, false, true, false, CrearTexturaCintaPeligro);
            Texture2D texTierraPE = ObtenerOCrearTextura(
                "Tex_TierraPE_VerdeAmarillo_Albedo.png", 256, 256, false, true, false, CrearTexturaTierraPE);
            Texture2D texSenalIram = ObtenerOCrearTextura(
                "Tex_SenalRiesgoElectrico_IRAM10005.png", 512, 512, false, false, false, CrearTexturaSenalIram10005);
            Texture2D texTarjetaLoto = ObtenerOCrearTextura(
                "Tex_TarjetaLOTO.png", 256, 512, false, false, false, CrearTexturaTarjetaLoto);
            Texture2D texParticula = ObtenerOCrearTextura(
                "Tex_ParticulaCircular.png", 64, 64, false, false, true, CrearTexturaParticulaCircular);

            // Texturas PBR CC0 externas (Poly Haven) con fallback limpio a procedural si faltaran.
            Texture2D? cc0PisoDiff = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/concrete_floor_02/concrete_floor_02_diff_1k.png", false, false);
            Texture2D? cc0PisoNormal = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/concrete_floor_02/concrete_floor_02_nor_gl_1k.png", true, true);
            string rutaPisoRough = CarpetaExternalTexturas + "/concrete_floor_02/concrete_floor_02_rough_1k.png";
            Texture2D? cc0PisoMetSmooth = GenerarMapaMetallicSmoothnessUrp(
                "Tex_PisoHormigon_MetallicSmoothness.png", rutaPisoRough, null,
                0.03f, 0f, 0.03f, 0.03f, 0.65f, 0.08f, 0.72f);

            Texture2D? cc0ParedDiff = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/concrete_wall_008/concrete_wall_008_diff_1k.png", false, false);
            Texture2D? cc0ParedNormal = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/concrete_wall_008/concrete_wall_008_nor_gl_1k.png", true, true);
            string rutaParedRough = CarpetaExternalTexturas + "/concrete_wall_008/concrete_wall_008_rough_1k.png";
            Texture2D? cc0ParedMetSmooth = GenerarMapaMetallicSmoothnessUrp(
                "Tex_ParedSala_MetallicSmoothness.png", rutaParedRough, null,
                0.02f, 0f, 0.02f, 0.02f, 0.50f, 0.06f, 0.55f);

            Texture2D? cc0MetalDiff = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/metal_plate_02/metal_plate_02_diff_1k.png", false, false);
            Texture2D? cc0MetalNormal = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/metal_plate_02/metal_plate_02_nor_gl_1k.png", true, true);
            string rutaMetalRough = CarpetaExternalTexturas + "/metal_plate_02/metal_plate_02_rough_1k.png";
            string rutaMetalMetal = CarpetaExternalTexturas + "/metal_plate_02/metal_plate_02_metal_1k.png";
            Texture2D? cc0GabineteMetSmooth = GenerarMapaMetallicSmoothnessUrp(
                "Tex_AceroGabinete_MetallicSmoothness.png", rutaMetalRough, rutaMetalMetal,
                0.28f, 0.35f, 0.16f, 0.38f, 0.75f, 0.25f, 0.70f);
            Texture2D? cc0MarcoMetSmooth = GenerarMapaMetallicSmoothnessUrp(
                "Tex_AceroMarco_MetallicSmoothness.png", rutaMetalRough, rutaMetalMetal,
                0.42f, 0.50f, 0.28f, 0.55f, 0.78f, 0.28f, 0.74f);
            Texture2D? cc0GalvMetSmooth = GenerarMapaMetallicSmoothnessUrp(
                "Tex_MetalGalvanizado_MetallicSmoothness.png", rutaMetalRough, rutaMetalMetal,
                0.85f, 0.95f, 0.78f, 0.92f, 0.85f, 0.38f, 0.84f);

            Texture2D? cc0AlfombraDiff = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/rubber_tiles/rubber_tiles_diff_1k.png", false, false);
            Texture2D? cc0AlfombraNormal = CargarTexturaExternaOpcional(
                CarpetaExternalTexturas + "/rubber_tiles/rubber_tiles_nor_gl_1k.png", true, true);
            string rutaAlfombraRough = CarpetaExternalTexturas + "/rubber_tiles/rubber_tiles_rough_1k.png";
            Texture2D? cc0AlfombraMetSmooth = GenerarMapaMetallicSmoothnessUrp(
                "Tex_AlfombraDielectrica_MetallicSmoothness.png", rutaAlfombraRough, null,
                0.02f, 0f, 0.02f, 0.02f, 0.55f, 0.08f, 0.62f);

            Shader shaderLit = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("No se encontró el shader 'Universal Render Pipeline/Lit'.");
            Shader shaderParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? throw new InvalidOperationException("No se encontró el shader 'Universal Render Pipeline/Particles/Unlit'.");

            AssetsIndustrialesGenerados assets = new AssetsIndustrialesGenerados();

            assets.AceroGabinete = CrearOActualizarMaterialLit(
                shaderLit, "Mat_AceroGabinete_RAL7035", new Color(0.76f, 0.78f, 0.77f, 1f),
                0.28f, cc0GabineteMetSmooth != null ? 0.68f : 0.42f,
                texAceroAlbedo, cc0MetalNormal ?? texAceroNormal,
                cc0MetalNormal != null ? 0.18f : 0.35f, new Vector2(2f, 2f), Color.black, cc0GabineteMetSmooth);

            assets.AceroMarco = CrearOActualizarMaterialLit(
                shaderLit, "Mat_AceroMarco_Grafito",
                cc0MetalDiff != null ? new Color(0.28f, 0.31f, 0.35f, 1f) : new Color(0.22f, 0.25f, 0.28f, 1f),
                0.42f, cc0MarcoMetSmooth != null ? 0.76f : 0.48f,
                cc0MetalDiff ?? texAceroAlbedo, cc0MetalNormal ?? texAceroNormal,
                cc0MetalNormal != null ? 0.28f : 0.25f, new Vector2(2f, 2f), Color.black, cc0MarcoMetSmooth);

            assets.PlacaMontaje = CrearOActualizarMaterialLit(
                shaderLit, "Mat_PlacaMontaje_Naranja", new Color(0.82f, 0.40f, 0.11f, 1f),
                0.20f, 0.44f, texAceroAlbedo, cc0MetalNormal ?? texAceroNormal,
                cc0MetalNormal != null ? 0.14f : 0.20f, new Vector2(2f, 2f), Color.black);

            assets.MetalGalvanizado = CrearOActualizarMaterialLit(
                shaderLit, "Mat_MetalGalvanizado",
                cc0MetalDiff != null ? new Color(0.82f, 0.85f, 0.88f, 1f) : new Color(0.62f, 0.65f, 0.68f, 1f),
                0.85f, cc0GalvMetSmooth != null ? 0.82f : 0.56f,
                cc0MetalDiff, cc0MetalNormal, cc0MetalNormal != null ? 0.20f : 0f,
                new Vector2(2f, 2f), Color.black, cc0GalvMetSmooth);

            assets.CobreCepillado = CrearOActualizarMaterialLit(
                shaderLit, "Mat_CobreCepillado", new Color(1.0f, 0.90f, 0.82f, 1f),
                0.92f, 0.74f, texCobreAlbedo, texCobreNormal, 0.32f, new Vector2(1f, 3f), Color.black);

            assets.PisoHormigon = CrearOActualizarMaterialLit(
                shaderLit, "Mat_PisoHormigon",
                cc0PisoDiff != null ? new Color(0.88f, 0.90f, 0.92f, 1f) : Color.white,
                0.03f, cc0PisoMetSmooth != null ? 0.68f : 0.24f,
                cc0PisoDiff ?? texHormigonAlbedo, cc0PisoNormal ?? texHormigonNormal,
                cc0PisoNormal != null ? 0.75f : 0.55f,
                cc0PisoDiff != null ? new Vector2(4f, 4f) : new Vector2(6f, 6f),
                Color.black, cc0PisoMetSmooth);

            assets.ParedSala = CrearOActualizarMaterialLit(
                shaderLit, "Mat_ParedSala",
                cc0ParedDiff != null ? new Color(0.76f, 0.79f, 0.82f, 1f) : new Color(0.62f, 0.65f, 0.68f, 1f),
                0.02f, cc0ParedMetSmooth != null ? 0.58f : 0.20f,
                cc0ParedDiff ?? texAceroAlbedo, cc0ParedNormal ?? texAceroNormal,
                cc0ParedNormal != null ? 0.45f : 0.18f,
                cc0ParedDiff != null ? new Vector2(3.2f, 1.8f) : new Vector2(6f, 3f),
                Color.black, cc0ParedMetSmooth);

            assets.AlfombraDielectrica = CrearOActualizarMaterialLit(
                shaderLit, "Mat_AlfombraDielectrica",
                cc0AlfombraDiff != null ? new Color(0.32f, 0.34f, 0.38f, 1f) : Color.white,
                0.02f, cc0AlfombraMetSmooth != null ? 0.62f : 0.28f,
                cc0AlfombraDiff ?? texAlfombraAlbedo, cc0AlfombraNormal ?? texAlfombraNormal,
                cc0AlfombraNormal != null ? 0.65f : 0.70f,
                cc0AlfombraDiff != null ? new Vector2(2f, 1.2f) : new Vector2(1f, 2f),
                Color.black, cc0AlfombraMetSmooth);

            assets.CintaPeligro = CrearOActualizarMaterialLit(
                shaderLit, "Mat_CintaPeligro", Color.white,
                0.05f, 0.42f, texCintaPeligro, null, 0f, new Vector2(4f, 1f), Color.black);

            assets.TierraPE = CrearOActualizarMaterialLit(
                shaderLit, "Mat_TierraPE", Color.white,
                0.15f, 0.45f, texTierraPE, null, 0f, new Vector2(3f, 1f), Color.black);

            assets.SenalIram10005 = CrearOActualizarMaterialLit(
                shaderLit, "Mat_SenalIRAM10005", Color.white,
                0.0f, 0.32f, texSenalIram, null, 0f, Vector2.one, Color.black);

            assets.TarjetaLoto = CrearOActualizarMaterialLit(
                shaderLit, "Mat_TarjetaLOTO", Color.white,
                0.0f, 0.30f, texTarjetaLoto, null, 0f, Vector2.one, Color.black);

            assets.FaseL1Marron = CrearOActualizarMaterialLit(
                shaderLit, "Mat_FaseL1_Marron", PerfilNormativoArgentina.FaseL1Marron,
                0.08f, 0.46f, null, null, 0f, Vector2.one, Color.black);

            assets.FaseL2Negro = CrearOActualizarMaterialLit(
                shaderLit, "Mat_FaseL2_Negro", PerfilNormativoArgentina.FaseL2Negro,
                0.08f, 0.48f, null, null, 0f, Vector2.one, Color.black);

            assets.FaseL3Rojo = CrearOActualizarMaterialLit(
                shaderLit, "Mat_FaseL3_Rojo", PerfilNormativoArgentina.FaseL3Rojo,
                0.08f, 0.46f, null, null, 0f, Vector2.one, Color.black);

            assets.ResinaEpoxiRoja = CrearOActualizarMaterialLit(
                shaderLit, "Mat_ResinaEpoxiRoja", new Color(0.58f, 0.11f, 0.11f, 1f),
                0.0f, 0.62f, null, null, 0f, Vector2.one, Color.black);

            assets.PalancaRoja = CrearOActualizarMaterialLit(
                shaderLit, "Mat_PalancaRoja", new Color(0.84f, 0.14f, 0.12f, 1f),
                0.12f, 0.54f, null, null, 0f, Vector2.one, Color.black);

            assets.EscudoAmarillo = CrearOActualizarMaterialLit(
                shaderLit, "Mat_EscudoAmarillo", new Color(0.95f, 0.77f, 0.09f, 1f),
                0.08f, 0.45f, null, null, 0f, Vector2.one, Color.black);

            assets.CandadoRojoLoto = CrearOActualizarMaterialLit(
                shaderLit, "Mat_CandadoRojoLOTO", new Color(0.85f, 0.12f, 0.12f, 1f),
                0.28f, 0.52f, null, null, 0f, Vector2.one, Color.black);

            assets.PilotoTension = CrearOActualizarMaterialLit(
                shaderLit, "Mat_PilotoTension", new Color(1f, 0.45f, 0.08f, 1f),
                0.10f, 0.78f, null, null, 0f, Vector2.one, new Color(2.4f, 0.72f, 0.12f, 1f));

            assets.IndicadorBorne = CrearOActualizarMaterialLit(
                shaderLit, "Mat_IndicadorBorne", new Color(0.92f, 0.72f, 0.12f, 1f),
                0.10f, 0.72f, null, null, 0f, Vector2.one, Color.black);

            assets.TuboLedEmisivo = CrearOActualizarMaterialLit(
                shaderLit, "Mat_TuboLedEmisivo", Color.white,
                0.0f, 0.4f, null, null, 0f, Vector2.one, new Color(1.9f, 1.95f, 2.05f, 1f));

            assets.AcrilicoProtector = CrearOActualizarMaterialTransparente(
                shaderLit, "Mat_AcrilicoProtector", new Color(0.75f, 0.88f, 0.96f, 0.16f), 0.88f);

            assets.DetectorCuerpoAmarillo = CrearOActualizarMaterialLit(
                shaderLit, "Mat_DetectorAmarillo", new Color(0.96f, 0.74f, 0.08f, 1f),
                0.05f, 0.48f, null, null, 0f, Vector2.one, Color.black);

            assets.DetectorGripNegro = CrearOActualizarMaterialLit(
                shaderLit, "Mat_DetectorGripNegro", new Color(0.11f, 0.12f, 0.14f, 1f),
                0.0f, 0.34f, null, null, 0f, Vector2.one, Color.black);

            assets.DetectorLedAro = CrearOActualizarMaterialLit(
                shaderLit, "Mat_DetectorLedAro", new Color(0.18f, 0.20f, 0.22f, 1f),
                0.05f, 0.75f, null, null, 0f, Vector2.one, Color.black);

            assets.ChispasArco = CrearOActualizarMaterialParticulas(
                shaderParticles, "Mat_ChispasArco_Particles", texParticula,
                new Color(1f, 0.90f, 0.65f, 1f), new Color(2.2f, 1.9f, 1.3f, 1f), true);

            assets.HumoArco = CrearOActualizarMaterialParticulas(
                shaderParticles, "Mat_HumoArco_Particles", texParticula,
                new Color(0.16f, 0.17f, 0.19f, 0.55f), Color.black, false);

            assets.IndicadorGuia3D = CrearOActualizarMaterialLit(
                shaderLit, "Mat_IndicadorGuia3D", new Color(0.18f, 0.88f, 1.0f, 1f),
                0.15f, 0.78f, null, null, 0f, Vector2.one, new Color(0.35f, 1.7f, 2.2f, 1f));

            assets.CableCanalGris = CrearOActualizarMaterialLit(
                shaderLit, "Mat_CableCanalGris", new Color(0.38f, 0.42f, 0.46f, 1f),
                0.05f, 0.38f, null, null, 0f, Vector2.one, Color.black);

            assets.SkyboxIndustrial = CrearOActualizarSkyboxIndustrial();
            assets.PostProcessProfile = CrearOActualizarVolumeProfile();

            AssetDatabase.SaveAssets();
            return assets;
        }

        private static void AsegurarCarpetas()
        {
            AsegurarCarpeta("Assets", "_Project");
            AsegurarCarpeta("Assets/_Project", "Generated");
            AsegurarCarpeta(CarpetaGenerated, "Textures");
            AsegurarCarpeta(CarpetaGenerated, "Materials");
        }

        private static void AsegurarCarpeta(string padre, string nombre)
        {
            string ruta = padre + "/" + nombre;
            if (!AssetDatabase.IsValidFolder(ruta))
            {
                AssetDatabase.CreateFolder(padre, nombre);
            }
        }

        private static Texture2D ObtenerOCrearTextura(
            string nombreArchivo,
            int ancho,
            int alto,
            bool esNormalMap,
            bool repetir,
            bool tieneAlfa,
            Func<int, int, Texture2D> generador)
        {
            string rutaAsset = CarpetaTexturas + "/" + nombreArchivo;
            string rutaFisica = Path.GetFullPath(rutaAsset);

            if (!File.Exists(rutaFisica))
            {
                Texture2D textura = generador(ancho, alto);
                byte[] png = textura.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(textura);
                File.WriteAllBytes(rutaFisica, png);
                AssetDatabase.ImportAsset(rutaAsset, ImportAssetOptions.ForceSynchronousImport);
            }

            ConfigurarImportadorTextura(rutaAsset, esNormalMap, repetir, tieneAlfa);
            Texture2D resultado = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaAsset);
            if (resultado == null)
            {
                throw new InvalidOperationException("No se pudo cargar la textura generada: " + rutaAsset);
            }

            return resultado;
        }

        private static void ConfigurarImportadorTextura(string rutaAsset, bool esNormalMap, bool repetir, bool tieneAlfa)
        {
            TextureImporter? importador = AssetImporter.GetAtPath(rutaAsset) as TextureImporter;
            if (importador == null) return;

            TextureImporterType tipoEsperado = esNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            TextureWrapMode wrapEsperado = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            bool srgbEsperado = !esNormalMap;
            bool alfaEsperado = !esNormalMap && tieneAlfa;
            int anisoEsperado = repetir ? 4 : 1;

            bool cambio =
                importador.textureType != tipoEsperado
                || importador.wrapMode != wrapEsperado
                || importador.sRGBTexture != srgbEsperado
                || importador.alphaIsTransparency != alfaEsperado
                || importador.filterMode != FilterMode.Bilinear
                || importador.anisoLevel != anisoEsperado;

            if (!cambio) return;

            importador.textureType = tipoEsperado;
            importador.wrapMode = wrapEsperado;
            importador.sRGBTexture = srgbEsperado;
            importador.alphaIsTransparency = alfaEsperado;
            importador.filterMode = FilterMode.Bilinear;
            importador.mipmapEnabled = true;
            importador.anisoLevel = anisoEsperado;
            importador.SaveAndReimport();
        }

        private static Texture2D? CargarTexturaExternaOpcional(string rutaAsset, bool esNormalMap, bool esLineal)
        {
            string rutaFisica = Path.GetFullPath(rutaAsset);
            if (!File.Exists(rutaFisica))
            {
                return null;
            }

            AssetDatabase.ImportAsset(rutaAsset, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter? importador = AssetImporter.GetAtPath(rutaAsset) as TextureImporter;
            if (importador != null)
            {
                TextureImporterType tipoEsperado = esNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                bool srgbEsperado = !esNormalMap && !esLineal;
                bool cambio =
                    importador.textureType != tipoEsperado
                    || importador.wrapMode != TextureWrapMode.Repeat
                    || importador.sRGBTexture != srgbEsperado
                    || importador.alphaIsTransparency
                    || importador.filterMode != FilterMode.Bilinear
                    || importador.anisoLevel != 4
                    || importador.maxTextureSize != 1024;
                if (cambio)
                {
                    importador.textureType = tipoEsperado;
                    importador.wrapMode = TextureWrapMode.Repeat;
                    importador.sRGBTexture = srgbEsperado;
                    importador.alphaIsTransparency = false;
                    importador.filterMode = FilterMode.Bilinear;
                    importador.mipmapEnabled = true;
                    importador.anisoLevel = 4;
                    importador.maxTextureSize = 1024;
                    importador.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(rutaAsset);
        }

        private static Texture2D? GenerarMapaMetallicSmoothnessUrp(
            string nombreSalida,
            string? rutaRoughness,
            string? rutaMetallic,
            float metalicoConstante,
            float escalaMetalico,
            float minMetalico,
            float maxMetalico,
            float escalaSmoothness,
            float minSmoothness,
            float maxSmoothness)
        {
            if (string.IsNullOrEmpty(rutaRoughness)) return null;
            string rutaFisicaRough = Path.GetFullPath(rutaRoughness);
            if (!File.Exists(rutaFisicaRough)) return null;

            string rutaAssetSalida = CarpetaTexturas + "/" + nombreSalida;
            string rutaFisicaSalida = Path.GetFullPath(rutaAssetSalida);

            if (!File.Exists(rutaFisicaSalida))
            {
                Texture2D texRough = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                Texture2D? texMetal = null;
                try
                {
                    byte[] bytesRough = File.ReadAllBytes(rutaFisicaRough);
                    if (!ImageConversion.LoadImage(texRough, bytesRough, false))
                    {
                        return null;
                    }

                    int ancho = texRough.width;
                    int alto = texRough.height;
                    Color32[] pixRough = texRough.GetPixels32();
                    Color32[]? pixMetal = null;
                    bool mismoTamano = false;

                    if (!string.IsNullOrEmpty(rutaMetallic))
                    {
                        string rutaFisicaMetal = Path.GetFullPath(rutaMetallic);
                        if (File.Exists(rutaFisicaMetal))
                        {
                            texMetal = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                            if (ImageConversion.LoadImage(texMetal, File.ReadAllBytes(rutaFisicaMetal), false))
                            {
                                mismoTamano = texMetal.width == ancho && texMetal.height == alto;
                                if (mismoTamano) pixMetal = texMetal.GetPixels32();
                            }
                            else
                            {
                                UnityEngine.Object.DestroyImmediate(texMetal);
                                texMetal = null;
                            }
                        }
                    }

                    Color32[] empaquetados = new Color32[ancho * alto];
                    for (int y = 0; y < alto; y++)
                    {
                        int fila = y * ancho;
                        float v = alto > 1 ? y / (float)(alto - 1) : 0f;
                        for (int x = 0; x < ancho; x++)
                        {
                            int idx = fila + x;
                            float rough = pixRough[idx].g / 255f;
                            float smoothness = Mathf.Clamp((1f - rough) * escalaSmoothness, minSmoothness, maxSmoothness);

                            float metal = metalicoConstante;
                            if (pixMetal != null)
                            {
                                metal = Mathf.Clamp((pixMetal[idx].r / 255f) * escalaMetalico, minMetalico, maxMetalico);
                            }
                            else if (texMetal != null && !mismoTamano)
                            {
                                float u = ancho > 1 ? x / (float)(ancho - 1) : 0f;
                                metal = Mathf.Clamp(texMetal.GetPixelBilinear(u, v).r * escalaMetalico, minMetalico, maxMetalico);
                            }

                            byte mByte = (byte)Mathf.RoundToInt(Mathf.Clamp01(metal) * 255f);
                            byte sByte = (byte)Mathf.RoundToInt(Mathf.Clamp01(smoothness) * 255f);
                            empaquetados[idx] = new Color32(mByte, mByte, mByte, sByte);
                        }
                    }

                    Texture2D texSalida = new Texture2D(ancho, alto, TextureFormat.RGBA32, false, true);
                    try
                    {
                        texSalida.SetPixels32(empaquetados);
                        texSalida.Apply(false, false);
                        File.WriteAllBytes(rutaFisicaSalida, texSalida.EncodeToPNG());
                    }
                    finally
                    {
                        UnityEngine.Object.DestroyImmediate(texSalida);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(texRough);
                    if (texMetal != null) UnityEngine.Object.DestroyImmediate(texMetal);
                }

                AssetDatabase.ImportAsset(rutaAssetSalida, ImportAssetOptions.ForceSynchronousImport);
            }

            TextureImporter? impSalida = AssetImporter.GetAtPath(rutaAssetSalida) as TextureImporter;
            if (impSalida != null)
            {
                bool cambio =
                    impSalida.textureType != TextureImporterType.Default
                    || impSalida.sRGBTexture
                    || impSalida.alphaIsTransparency
                    || impSalida.alphaSource != TextureImporterAlphaSource.FromInput
                    || impSalida.wrapMode != TextureWrapMode.Repeat
                    || impSalida.anisoLevel != 4
                    || impSalida.maxTextureSize != 1024;
                if (cambio)
                {
                    impSalida.textureType = TextureImporterType.Default;
                    impSalida.sRGBTexture = false;
                    impSalida.alphaIsTransparency = false;
                    impSalida.alphaSource = TextureImporterAlphaSource.FromInput;
                    impSalida.wrapMode = TextureWrapMode.Repeat;
                    impSalida.filterMode = FilterMode.Bilinear;
                    impSalida.mipmapEnabled = true;
                    impSalida.anisoLevel = 4;
                    impSalida.maxTextureSize = 1024;
                    impSalida.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(rutaAssetSalida);
        }

        private static Material? CrearOActualizarSkyboxIndustrial()
        {
            string rutaFisicaHdri = Path.GetFullPath(RutaHdriIndustrial);
            if (!File.Exists(rutaFisicaHdri)) return null;

            AssetDatabase.ImportAsset(RutaHdriIndustrial, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter? importador = AssetImporter.GetAtPath(RutaHdriIndustrial) as TextureImporter;
            if (importador != null)
            {
                bool cambio =
                    importador.textureType != TextureImporterType.Default
                    || importador.textureShape != TextureImporterShape.Texture2D
                    || importador.sRGBTexture
                    || importador.npotScale != TextureImporterNPOTScale.None
                    || importador.maxTextureSize != 2048
                    || importador.wrapModeU != TextureWrapMode.Repeat
                    || importador.wrapModeV != TextureWrapMode.Clamp;
                if (cambio)
                {
                    importador.textureType = TextureImporterType.Default;
                    importador.textureShape = TextureImporterShape.Texture2D;
                    importador.sRGBTexture = false;
                    importador.mipmapEnabled = true;
                    importador.npotScale = TextureImporterNPOTScale.None;
                    importador.maxTextureSize = 2048;
                    importador.wrapModeU = TextureWrapMode.Repeat;
                    importador.wrapModeV = TextureWrapMode.Clamp;
                    importador.SaveAndReimport();
                }
            }

            Texture2D? hdri = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaHdriIndustrial);
            Shader? shaderSkybox = Shader.Find("Skybox/Panoramic");
            if (hdri == null || shaderSkybox == null) return null;

            string rutaMat = CarpetaMateriales + "/Mat_Skybox_IndustrialHDRI.mat";
            Material? material = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
            bool nuevo = material == null;
            if (material == null)
            {
                material = new Material(shaderSkybox);
                material.name = "Mat_Skybox_IndustrialHDRI";
            }
            else
            {
                material.shader = shaderSkybox;
            }

            material.SetTexture("_MainTex", hdri);
            material.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));
            material.SetFloat("_Exposure", 0.82f);
            material.SetFloat("_Rotation", 35f);
            material.SetFloat("_Mapping", 1f);
            material.SetFloat("_ImageType", 0f);

            if (nuevo) AssetDatabase.CreateAsset(material, rutaMat);
            else EditorUtility.SetDirty(material);

            return material;
        }

        private static Material CrearOActualizarMaterialLit(
            Shader shader,
            string nombreArchivo,
            Color colorBase,
            float metallic,
            float smoothness,
            Texture2D? albedo,
            Texture2D? normalMap,
            float bumpScale,
            Vector2 tiling,
            Color emisionInicial,
            Texture2D? metallicSmoothnessMap = null)
        {
            string rutaAsset = CarpetaMateriales + "/" + nombreArchivo + ".mat";
            Material? material = AssetDatabase.LoadAssetAtPath<Material>(rutaAsset);
            bool nuevo = material == null;
            if (material == null)
            {
                material = new Material(shader);
                material.name = nombreArchivo;
            }
            else
            {
                material.shader = shader;
            }

            material.enableInstancing = true;
            material.SetFloat("_Surface", 0f);
            material.SetFloat("_Cull", 2f);
            material.SetFloat("_ZWrite", 1f);
            material.renderQueue = -1;
            material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");

            material.SetColor("_BaseColor", colorBase);
            if (metallicSmoothnessMap != null)
            {
                material.SetTexture("_MetallicGlossMap", metallicSmoothnessMap);
                material.SetTextureScale("_MetallicGlossMap", tiling);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Metallic", 1f);
                material.SetFloat("_Smoothness", smoothness);
            }
            else
            {
                material.SetTexture("_MetallicGlossMap", null);
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", smoothness);
            }
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiling);

            if (normalMap != null)
            {
                material.SetTexture("_BumpMap", normalMap);
                material.SetTextureScale("_BumpMap", tiling);
                material.SetFloat("_BumpScale", bumpScale);
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }

            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emisionInicial);

            if (nuevo) AssetDatabase.CreateAsset(material, rutaAsset);
            else EditorUtility.SetDirty(material);

            return material;
        }

        private static Material CrearOActualizarMaterialTransparente(
            Shader shader,
            string nombreArchivo,
            Color colorBase,
            float smoothness)
        {
            string rutaAsset = CarpetaMateriales + "/" + nombreArchivo + ".mat";
            Material? material = AssetDatabase.LoadAssetAtPath<Material>(rutaAsset);
            bool nuevo = material == null;
            if (material == null)
            {
                material = new Material(shader);
                material.name = nombreArchivo;
            }
            else
            {
                material.shader = shader;
            }

            material.enableInstancing = true;
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;
            material.SetColor("_BaseColor", colorBase);
            material.SetFloat("_Metallic", 0.05f);
            material.SetFloat("_Smoothness", smoothness);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);

            if (nuevo) AssetDatabase.CreateAsset(material, rutaAsset);
            else EditorUtility.SetDirty(material);

            return material;
        }

        private static Material CrearOActualizarMaterialParticulas(
            Shader shader,
            string nombreArchivo,
            Texture2D textura,
            Color colorBase,
            Color emision,
            bool aditivo)
        {
            string rutaAsset = CarpetaMateriales + "/" + nombreArchivo + ".mat";
            Material? material = AssetDatabase.LoadAssetAtPath<Material>(rutaAsset);
            bool nuevo = material == null;
            if (material == null)
            {
                material = new Material(shader);
                material.name = nombreArchivo;
            }
            else
            {
                material.shader = shader;
            }

            material.enableInstancing = true;
            material.SetTexture("_BaseMap", textura);
            material.SetColor("_BaseColor", colorBase);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", aditivo ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", aditivo ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = 3000;

            if (emision != Color.black)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emision);
            }
            else
            {
                material.DisableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
            }

            if (nuevo) AssetDatabase.CreateAsset(material, rutaAsset);
            else EditorUtility.SetDirty(material);

            return material;
        }

        private static VolumeProfile CrearOActualizarVolumeProfile()
        {
            VolumeProfile? profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RutaVolumeProfile);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "TableroPostProcessProfile";
                AssetDatabase.CreateAsset(profile, RutaVolumeProfile);
            }

            if (!profile.TryGet(out Tonemapping? tonemapping) || tonemapping == null)
            {
                tonemapping = profile.Add<Tonemapping>(true);
            }
            tonemapping.active = true;
            tonemapping.mode.overrideState = true;
            tonemapping.mode.value = TonemappingMode.ACES;
            AsegurarSubAsset(tonemapping, profile);

            if (!profile.TryGet(out Bloom? bloom) || bloom == null)
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.0f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.45f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.68f;
            AsegurarSubAsset(bloom, profile);

            if (!profile.TryGet(out Vignette? vignette) || vignette == null)
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.active = true;
            vignette.intensity.overrideState = true;
            vignette.intensity.value = 0.18f;
            vignette.smoothness.overrideState = true;
            vignette.smoothness.value = 0.35f;
            AsegurarSubAsset(vignette, profile);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void AsegurarSubAsset(VolumeComponent componente, VolumeProfile profile)
        {
            if (!AssetDatabase.Contains(componente))
            {
                AssetDatabase.AddObjectToAsset(componente, profile);
            }
            EditorUtility.SetDirty(componente);
        }

        private static Texture2D CrearTexturaAceroAlbedo(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];
            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    float grano = Hash01(x, y, 17) * 0.045f - 0.022f;
                    float v = Mathf.Clamp01(0.96f + grano);
                    pixeles[y * ancho + x] = new Color(v, v, v, 1f);
                }
            }
            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaAceroNormal(int ancho, int alto)
        {
            float[,] alturas = new float[ancho, alto];
            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    alturas[x, y] = Hash01(x, y, 17) * 0.35f;
                }
            }
            return NormalMapDesdeAlturas(alturas, ancho, alto, 1.4f);
        }

        private static Texture2D CrearTexturaCobreCepillado(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];
            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    float veta = Hash01(x, 0, 53) * 0.12f + Hash01(x, y / 4, 89) * 0.05f - 0.08f;
                    float r = Mathf.Clamp01(0.84f + veta);
                    float g = Mathf.Clamp01(0.47f + veta * 0.65f);
                    float b = Mathf.Clamp01(0.22f + veta * 0.35f);
                    pixeles[y * ancho + x] = new Color(r, g, b, 1f);
                }
            }
            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaCobreCepilladoNormal(int ancho, int alto)
        {
            float[,] alturas = new float[ancho, alto];
            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    alturas[x, y] = Hash01(x, 0, 53) * 0.5f + Hash01(x, y / 4, 89) * 0.25f;
                }
            }
            return NormalMapDesdeAlturas(alturas, ancho, alto, 1.3f);
        }

        private static Texture2D CrearTexturaHormigonAlbedo(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];
            int mitad = ancho / 2;

            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    int modX = x % mitad;
                    int modY = y % mitad;
                    bool junta = modX < 3 || modY < 3;
                    float ruido = Hash01(x, y, 211) * 0.06f + Hash01(x / 4, y / 4, 307) * 0.05f - 0.055f;
                    float baseVal = junta ? 0.17f : 0.27f + ruido;
                    pixeles[y * ancho + x] = new Color(baseVal, baseVal * 1.02f, baseVal * 1.05f, 1f);
                }
            }
            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaHormigonNormal(int ancho, int alto)
        {
            float[,] alturas = new float[ancho, alto];
            int mitad = ancho / 2;

            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    int modX = x % mitad;
                    int modY = y % mitad;
                    bool junta = modX < 4 || modY < 4;
                    float micro = Hash01(x, y, 211) * 0.25f;
                    alturas[x, y] = junta ? 0.1f : 0.7f + micro;
                }
            }
            return NormalMapDesdeAlturas(alturas, ancho, alto, 2.0f);
        }

        private static Texture2D CrearTexturaAlfombraAlbedo(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];
            for (int y = 0; y < alto; y++)
            {
                float onda = 0.5f + 0.5f * Mathf.Sin(y * Mathf.PI * 2f / 16f);
                for (int x = 0; x < ancho; x++)
                {
                    bool bordeAmarillo = x < 14 || x >= ancho - 14;
                    if (bordeAmarillo)
                    {
                        pixeles[y * ancho + x] = new Color(0.94f, 0.76f, 0.08f, 1f);
                    }
                    else
                    {
                        float v = 0.09f + onda * 0.05f + Hash01(x, y, 401) * 0.015f;
                        pixeles[y * ancho + x] = new Color(v, v, v * 1.05f, 1f);
                    }
                }
            }
            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaAlfombraNormal(int ancho, int alto)
        {
            float[,] alturas = new float[ancho, alto];
            for (int y = 0; y < alto; y++)
            {
                float onda = 0.5f + 0.5f * Mathf.Sin(y * Mathf.PI * 2f / 16f);
                for (int x = 0; x < ancho; x++)
                {
                    alturas[x, y] = onda;
                }
            }
            return NormalMapDesdeAlturas(alturas, ancho, alto, 2.4f);
        }

        private static Texture2D CrearTexturaCintaPeligro(int ancho, int alto)
        {
            return CrearTexturaFranjasDiagonales(
                ancho,
                alto,
                new Color(0.96f, 0.78f, 0.06f, 1f),
                new Color(0.08f, 0.08f, 0.09f, 1f));
        }

        private static Texture2D CrearTexturaTierraPE(int ancho, int alto)
        {
            return CrearTexturaFranjasDiagonales(
                ancho,
                alto,
                PerfilNormativoArgentina.VerdePE,
                PerfilNormativoArgentina.AmarilloPE);
        }

        private static Texture2D CrearTexturaFranjasDiagonales(int ancho, int alto, Color colorA, Color colorB)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];
            int periodo = 64;

            for (int y = 0; y < alto; y++)
            {
                for (int x = 0; x < ancho; x++)
                {
                    int mod = (x + y) % periodo;
                    pixeles[y * ancho + x] = mod < periodo / 2 ? colorA : colorB;
                }
            }

            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaSenalIram10005(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color fondoAmarillo = new Color(0.96f, 0.78f, 0.06f, 1f);
            Color negro = new Color(0.07f, 0.07f, 0.08f, 1f);
            Color bandaInferior = new Color(0.11f, 0.12f, 0.14f, 1f);
            Color[] pixeles = new Color[ancho * alto];

            // Triángulo en la mitad superior (y de 0.34 a 0.92 en coordenadas normalizadas)
            Vector2 vTop = new Vector2(0.50f, 0.90f);
            Vector2 vLeft = new Vector2(0.16f, 0.35f);
            Vector2 vRight = new Vector2(0.84f, 0.35f);

            Vector2 vTopInt = new Vector2(0.50f, 0.82f);
            Vector2 vLeftInt = new Vector2(0.24f, 0.40f);
            Vector2 vRightInt = new Vector2(0.76f, 0.40f);

            for (int y = 0; y < alto; y++)
            {
                float v = y / (float)(alto - 1);
                for (int x = 0; x < ancho; x++)
                {
                    float u = x / (float)(ancho - 1);
                    bool bordeExterno = u < 0.03f || u > 0.97f || v < 0.03f || v > 0.97f;
                    if (bordeExterno)
                    {
                        pixeles[y * ancho + x] = negro;
                        continue;
                    }

                    if (v < 0.28f)
                    {
                        pixeles[y * ancho + x] = bandaInferior;
                        continue;
                    }

                    Vector2 p = new Vector2(u, v);
                    Color c = fondoAmarillo;
                    if (PuntoEnTriangulo(p, vTop, vLeft, vRight))
                    {
                        c = PuntoEnTriangulo(p, vTopInt, vLeftInt, vRightInt) ? fondoAmarillo : negro;
                        if (PuntoEnRayoElectrico(u, v))
                        {
                            c = negro;
                        }
                    }

                    pixeles[y * ancho + x] = c;
                }
            }

            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaTarjetaLoto(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color rojo = new Color(0.82f, 0.11f, 0.11f, 1f);
            Color blanco = new Color(0.95f, 0.95f, 0.94f, 1f);
            Color negro = new Color(0.09f, 0.09f, 0.10f, 1f);
            Color metal = new Color(0.66f, 0.69f, 0.72f, 1f);
            Color[] pixeles = new Color[ancho * alto];

            for (int y = 0; y < alto; y++)
            {
                float v = y / (float)(alto - 1);
                for (int x = 0; x < ancho; x++)
                {
                    float u = x / (float)(ancho - 1);
                    Color c = v > 0.62f ? rojo : blanco;

                    if (u < 0.04f || u > 0.96f || v < 0.02f || v > 0.98f)
                    {
                        c = negro;
                    }
                    else if (v >= 0.56f && v <= 0.62f)
                    {
                        c = (((x + y) % 32) < 16) ? rojo : blanco;
                    }

                    // Ojal metálico superior
                    float dx = u - 0.5f;
                    float dy = (v - 0.90f) * 2f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist < 0.095f && dist > 0.045f)
                    {
                        c = metal;
                    }
                    else if (dist <= 0.045f)
                    {
                        c = negro;
                    }

                    pixeles[y * ancho + x] = c;
                }
            }

            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D CrearTexturaParticulaCircular(int ancho, int alto)
        {
            Texture2D tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];

            for (int y = 0; y < alto; y++)
            {
                float dy = (y / (float)(alto - 1)) * 2f - 1f;
                for (int x = 0; x < ancho; x++)
                {
                    float dx = (x / (float)(ancho - 1)) * 2f - 1f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float alfa = Mathf.Pow(Mathf.Clamp01(1f - r), 1.8f);
                    pixeles[y * ancho + x] = new Color(1f, 1f, 1f, alfa);
                }
            }

            tex.SetPixels(pixeles);
            tex.Apply();
            return tex;
        }

        private static Texture2D NormalMapDesdeAlturas(float[,] alturas, int ancho, int alto, float fuerza)
        {
            Texture2D normal = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
            Color[] pixeles = new Color[ancho * alto];

            for (int y = 0; y < alto; y++)
            {
                int yMenos = (y - 1 + alto) % alto;
                int yMas = (y + 1) % alto;
                for (int x = 0; x < ancho; x++)
                {
                    int xMenos = (x - 1 + ancho) % ancho;
                    int xMas = (x + 1) % ancho;

                    float dx = (alturas[xMas, y] - alturas[xMenos, y]) * fuerza;
                    float dy = (alturas[x, yMas] - alturas[x, yMenos]) * fuerza;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    pixeles[y * ancho + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            normal.SetPixels(pixeles);
            normal.Apply();
            return normal;
        }

        private static bool PuntoEnTriangulo(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = SignoTriangulo(p, a, b);
            float d2 = SignoTriangulo(p, b, c);
            float d3 = SignoTriangulo(p, c, a);
            bool tieneNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
            bool tienePos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
            return !(tieneNeg && tienePos);
        }

        private static float SignoTriangulo(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static bool PuntoEnRayoElectrico(float u, float v)
        {
            // Rayo compuesto por dos triángulos + punta inferior dentro del triángulo de advertencia
            Vector2 p = new Vector2(u, v);
            bool tramoSuperior = PuntoEnTriangulo(p, new Vector2(0.51f, 0.74f), new Vector2(0.43f, 0.58f), new Vector2(0.52f, 0.58f))
                || PuntoEnTriangulo(p, new Vector2(0.51f, 0.74f), new Vector2(0.57f, 0.74f), new Vector2(0.52f, 0.58f));
            bool tramoMedio = PuntoEnTriangulo(p, new Vector2(0.46f, 0.61f), new Vector2(0.57f, 0.61f), new Vector2(0.45f, 0.44f));
            bool punta = PuntoEnTriangulo(p, new Vector2(0.43f, 0.48f), new Vector2(0.49f, 0.48f), new Vector2(0.44f, 0.42f));
            return tramoSuperior || tramoMedio || punta;
        }

        private static float Hash01(int x, int y, int semilla)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + semilla * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x00FFFFFF) / 16777215f;
            }
        }
    }
}
