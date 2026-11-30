#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using TableroSimulador.Presentation.Monofasico220V;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.MenuPrincipal
{
    /// <summary>
    /// Controlador uGUI Zero-GC (sin Update) del Menú Principal Unificado del Simulador Eléctrico AR.
    /// Conecta Módulo 1 (220 V), Módulo 2 (380 V · 5 Reglas de Oro), carpetas de plantillas JSON y telemetría.
    /// </summary>
    public sealed class MenuPrincipalController : MonoBehaviour
    {
        private const string EscenaModulo1 = "TableroMonofasico220V";
        private const string EscenaModulo2 = "TableroElectrico";

        [Header("Navegación de Módulos")]
        [SerializeField] private Button _botonModulo1 = null!;
        [SerializeField] private Button _botonModulo2 = null!;

        [Header("Utilidades Institucionales")]
        [SerializeField] private Button _botonCarpetaPlantillas = null!;
        [SerializeField] private Button _botonCarpetaTelemetria = null!;
        [SerializeField] private Button _botonSalir = null!;

        [Header("Indicadores de Estado")]
        [SerializeField] private Text _textoEstadoPlantillas = null!;
        [SerializeField] private Text _textoFeedbackMenu = null!;

        private void OnEnable()
        {
            if (_botonModulo1 != null) _botonModulo1.onClick.AddListener(IngresarModulo1);
            if (_botonModulo2 != null) _botonModulo2.onClick.AddListener(IngresarModulo2);
            if (_botonCarpetaPlantillas != null) _botonCarpetaPlantillas.onClick.AddListener(AbrirCarpetaPlantillas);
            if (_botonCarpetaTelemetria != null) _botonCarpetaTelemetria.onClick.AddListener(AbrirCarpetaTelemetria);
            if (_botonSalir != null) _botonSalir.onClick.AddListener(SalirAplicacion);

            ActualizarEstadoPlantillas();
        }

        private void OnDisable()
        {
            if (_botonModulo1 != null) _botonModulo1.onClick.RemoveListener(IngresarModulo1);
            if (_botonModulo2 != null) _botonModulo2.onClick.RemoveListener(IngresarModulo2);
            if (_botonCarpetaPlantillas != null) _botonCarpetaPlantillas.onClick.RemoveListener(AbrirCarpetaPlantillas);
            if (_botonCarpetaTelemetria != null) _botonCarpetaTelemetria.onClick.RemoveListener(AbrirCarpetaTelemetria);
            if (_botonSalir != null) _botonSalir.onClick.RemoveListener(SalirAplicacion);
        }

        private void ActualizarEstadoPlantillas()
        {
            List<EntradaPlantillaDetectada> validas = CargadorPlantillasUnity220V.CargarTodas(out int invalidas);
            if (_textoEstadoPlantillas != null)
            {
                string sufijo = invalidas > 0
                    ? " (" + invalidas + " ignorada(s) por formato inválido)"
                    : " (listas para usar en Módulo 1)";
                _textoEstadoPlantillas.text = "Plantillas institucionales detectadas: " + validas.Count + sufijo;
            }

            bool puedeAbrir = CargadorPlantillasUnity220V.PuedeAbrirCarpeta;
            if (_botonCarpetaPlantillas != null) _botonCarpetaPlantillas.gameObject.SetActive(puedeAbrir);
            if (_botonCarpetaTelemetria != null) _botonCarpetaTelemetria.gameObject.SetActive(puedeAbrir);
        }

        private void IngresarModulo1()
        {
            CargarEscenaSegura(EscenaModulo1, "Módulo 1 (Tablero Monofásico 220 V)");
        }

        private void IngresarModulo2()
        {
            CargarEscenaSegura(EscenaModulo2, "Módulo 2 (Seguridad Industrial 380 V)");
        }

        private void CargarEscenaSegura(string nombreEscena, string titulo)
        {
            if (Application.CanStreamedLevelBeLoaded(nombreEscena))
            {
                SceneManager.LoadScene(nombreEscena);
                return;
            }

            if (_textoFeedbackMenu != null)
            {
                _textoFeedbackMenu.text = "No se encontró '" + nombreEscena + "' en Build Settings. Ejecutá 'Simulador/Configurar Build Settings' en Unity.";
            }
            Debug.LogWarning("[MenuPrincipalController] Escena no registrada en Build Settings para " + titulo + ": " + nombreEscena);
        }

        private void AbrirCarpetaPlantillas()
        {
            string carpeta = CargadorPlantillasUnity220V.AsegurarCarpetaUsuario();
            CargadorPlantillasUnity220V.AbrirCarpetaPlantillasUsuario();
            if (_textoFeedbackMenu != null)
            {
                _textoFeedbackMenu.text = "Carpeta de plantillas (.json): " + carpeta;
            }
        }

        private void AbrirCarpetaTelemetria()
        {
            string carpeta = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "Telemetria"));
            try
            {
                if (!Directory.Exists(carpeta))
                {
                    Directory.CreateDirectory(carpeta);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MenuPrincipalController] No se pudo crear carpeta Telemetria: " + ex.Message);
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Directory.Exists(carpeta))
            {
                Application.OpenURL(new Uri(carpeta + Path.DirectorySeparatorChar).AbsoluteUri);
            }
#endif
            if (_textoFeedbackMenu != null)
            {
                _textoFeedbackMenu.text = "Carpeta de reportes JSON v1.0: " + carpeta;
            }
        }

        private void SalirAplicacion()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
