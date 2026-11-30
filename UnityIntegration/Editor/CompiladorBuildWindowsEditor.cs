#nullable enable
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Configura <see cref="EditorBuildSettings.scenes"/> en el orden oficial del simulador
    /// y compila el ejecutable Windows x64 (<c>SimuladorElectricoAR.exe</c>) fuera del repositorio git.
    /// </summary>
    public static class CompiladorBuildWindowsEditor
    {
        public const string RutaEscenaMenu = "Assets/_Project/Scenes/MenuPrincipal.unity";
        public const string RutaEscenaModulo1 = "Assets/_Project/Scenes/TableroMonofasico220V.unity";
        public const string RutaEscenaModulo2 = "Assets/_Project/Scenes/TableroElectrico.unity";
        public const string RutaSalidaExe = @"C:\Users\catra\SimuladorTableroVR\Builds\Windows\SimuladorElectricoAR.exe";

        [MenuItem("Simulador/Configurar Build Settings")]
        public static bool ConfigurarBuildSettings()
        {
            string[] rutas = new string[]
            {
                RutaEscenaMenu,
                RutaEscenaModulo1,
                RutaEscenaModulo2
            };

            EditorBuildSettingsScene[] escenas = new EditorBuildSettingsScene[rutas.Length];
            bool todasExisten = true;

            for (int i = 0; i < rutas.Length; i++)
            {
                bool existe = File.Exists(Path.GetFullPath(rutas[i]));
                if (!existe)
                {
                    todasExisten = false;
                    Debug.LogWarning("[CompiladorBuildWindowsEditor] Escena faltante en disco: " + rutas[i]);
                }
                escenas[i] = new EditorBuildSettingsScene(rutas[i], existe);
            }

            EditorBuildSettings.scenes = escenas;
            Debug.Log("[CompiladorBuildWindowsEditor] EditorBuildSettings.scenes actualizado (0: MenuPrincipal, 1: TableroMonofasico220V, 2: TableroElectrico).");
            return todasExisten;
        }

        [MenuItem("Simulador/Compilar Build Windows x64 (.exe)")]
        public static void CompilarBuildWindowsX64()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[CompiladorBuildWindowsEditor] Salí de Play Mode antes de compilar la build Windows x64.");
                return;
            }

            GeneradorPlantillasEjemploEditor.AsegurarPlantillasEjemplo();
            if (!ConfigurarBuildSettings())
            {
                Debug.LogError("[CompiladorBuildWindowsEditor] No se pudo compilar: faltan escenas obligatorias. Ejecutá los generadores de escenas primero.");
                return;
            }

            EditorSceneManager.SaveOpenScenes();

            string? carpetaSalida = Path.GetDirectoryName(RutaSalidaExe);
            if (!string.IsNullOrEmpty(carpetaSalida) && !Directory.Exists(carpetaSalida))
            {
                Directory.CreateDirectory(carpetaSalida);
            }

            BuildPlayerOptions opciones = new BuildPlayerOptions
            {
                scenes = new string[] { RutaEscenaMenu, RutaEscenaModulo1, RutaEscenaModulo2 },
                locationPathName = RutaSalidaExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport reporte = BuildPipeline.BuildPlayer(opciones);
            BuildSummary resumen = reporte.summary;

            if (resumen.result == BuildResult.Succeeded && File.Exists(RutaSalidaExe))
            {
                FileInfo info = new FileInfo(RutaSalidaExe);
                double mb = info.Length / (1024.0 * 1024.0);
                Debug.Log("[CompiladorBuildWindowsEditor] Build Windows x64 EXITOSA en " + RutaSalidaExe
                    + " (" + mb.ToString("0.00") + " MB · tiempo: " + resumen.totalTime.TotalSeconds.ToString("0.1") + " s).");
            }
            else
            {
                Debug.LogError("[CompiladorBuildWindowsEditor] Build Windows x64 falló con estado: " + resumen.result
                    + " (errores: " + resumen.totalErrors + ").");
            }
        }
    }
}
