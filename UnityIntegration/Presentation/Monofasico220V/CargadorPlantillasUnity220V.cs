#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Entrada válida de plantilla JSON institucional detectada en StreamingAssets o persistentDataPath.
    /// </summary>
    public sealed class EntradaPlantillaDetectada
    {
        public PlantillaEscenario220V PlantillaCruda { get; }
        public PlantillaValidada220V PlantillaValidada { get; }
        public string RutaArchivo { get; }
        public bool EsEjemploIntegrado { get; }

        public string EtiquetaSelector
        {
            get
            {
                string prefijo = EsEjemploIntegrado ? "[Ejemplo] " : "[Institución] ";
                return prefijo + PlantillaValidada.Titulo + " — " + PlantillaValidada.Institucion;
            }
        }

        public EntradaPlantillaDetectada(
            PlantillaEscenario220V plantillaCruda,
            PlantillaValidada220V plantillaValidada,
            string rutaArchivo,
            bool esEjemploIntegrado)
        {
            PlantillaCruda = plantillaCruda;
            PlantillaValidada = plantillaValidada;
            RutaArchivo = rutaArchivo;
            EsEjemploIntegrado = esEjemploIntegrado;
        }
    }

    /// <summary>
    /// Escanea, deserializa y valida con tolerancia a errores las plantillas JSON institucionales del Módulo 1
    /// en <c>StreamingAssets/PlantillasEscenarios</c> y <c>persistentDataPath/PlantillasEscenarios</c>.
    /// </summary>
    public static class CargadorPlantillasUnity220V
    {
        public const string SubcarpetaPlantillas = "PlantillasEscenarios";

        public static string RutaCarpetaStreaming
        {
            get { return Path.Combine(Application.streamingAssetsPath, SubcarpetaPlantillas); }
        }

        public static string RutaCarpetaUsuario
        {
            get { return Path.GetFullPath(Path.Combine(Application.persistentDataPath, SubcarpetaPlantillas)); }
        }

        public static bool PuedeAbrirCarpeta
        {
            get
            {
#if UNITY_EDITOR || UNITY_STANDALONE
                return true;
#else
                return false;
#endif
            }
        }

        public static string AsegurarCarpetaUsuario()
        {
            string carpeta = RutaCarpetaUsuario;
            try
            {
                if (!Directory.Exists(carpeta))
                {
                    Directory.CreateDirectory(carpeta);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CargadorPlantillasUnity220V] No se pudo crear la carpeta de plantillas: " + ex.Message);
            }
            return carpeta;
        }

        public static void AbrirCarpetaPlantillasUsuario()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            string carpeta = AsegurarCarpetaUsuario();
            if (Directory.Exists(carpeta))
            {
                Application.OpenURL(new Uri(carpeta + Path.DirectorySeparatorChar).AbsoluteUri);
            }
#endif
        }

        public static List<EntradaPlantillaDetectada> CargarTodas(out int cantidadInvalidas)
        {
            cantidadInvalidas = 0;
            List<EntradaPlantillaDetectada> resultado = new List<EntradaPlantillaDetectada>();
            Dictionary<string, int> indicePorId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            string carpetaUsuario = AsegurarCarpetaUsuario();
            EscanearCarpeta(RutaCarpetaStreaming, true, resultado, indicePorId, ref cantidadInvalidas);
            EscanearCarpeta(carpetaUsuario, false, resultado, indicePorId, ref cantidadInvalidas);

            return resultado;
        }

        private static void EscanearCarpeta(
            string carpeta,
            bool esEjemploIntegrado,
            List<EntradaPlantillaDetectada> destino,
            Dictionary<string, int> indicePorId,
            ref int cantidadInvalidas)
        {
            if (string.IsNullOrWhiteSpace(carpeta))
            {
                return;
            }

            try
            {
                if (!Directory.Exists(carpeta))
                {
                    return;
                }

                string[] archivos = Directory.GetFiles(carpeta, "*.json", SearchOption.TopDirectoryOnly);
                Array.Sort(archivos, StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < archivos.Length; i++)
                {
                    string ruta = archivos[i];
                    string nombreArchivo = Path.GetFileName(ruta);

                    try
                    {
                        string contenido = File.ReadAllText(ruta, Encoding.UTF8);
                        if (string.IsNullOrWhiteSpace(contenido))
                        {
                            cantidadInvalidas++;
                            Debug.LogWarning("[CargadorPlantillasUnity220V] Plantilla vacía ignorada: " + nombreArchivo);
                            continue;
                        }

                        PlantillaEscenario220V? dto = JsonUtility.FromJson<PlantillaEscenario220V>(contenido);
                        ResultadoValidacionPlantilla220V validacion = ValidadorPlantilla220V.Validar(dto);
                        if (!validacion.EsValida || dto == null || validacion.PlantillaSanitizada == null)
                        {
                            cantidadInvalidas++;
                            Debug.LogWarning("[CargadorPlantillasUnity220V] Plantilla ignorada (" + nombreArchivo + "): " + validacion.ResumenError);
                            continue;
                        }

                        EntradaPlantillaDetectada entrada = new EntradaPlantillaDetectada(
                            dto,
                            validacion.PlantillaSanitizada,
                            ruta,
                            esEjemploIntegrado);

                        if (indicePorId.TryGetValue(validacion.PlantillaSanitizada.Id, out int idxExistente))
                        {
                            // Si el usuario tiene una versión en persistentDataPath con el mismo Id, prevalece sobre el ejemplo
                            if (!esEjemploIntegrado)
                            {
                                destino[idxExistente] = entrada;
                            }
                        }
                        else
                        {
                            indicePorId[validacion.PlantillaSanitizada.Id] = destino.Count;
                            destino.Add(entrada);
                        }
                    }
                    catch (Exception ex)
                    {
                        cantidadInvalidas++;
                        Debug.LogWarning("[CargadorPlantillasUnity220V] Error leyendo plantilla JSON (" + nombreArchivo + "): " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CargadorPlantillasUnity220V] No se pudo escanear carpeta '" + carpeta + "': " + ex.Message);
            }
        }
    }
}
