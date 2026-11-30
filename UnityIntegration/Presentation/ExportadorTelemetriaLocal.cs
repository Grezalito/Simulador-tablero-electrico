#nullable enable
using System;
using System.Globalization;
using System.IO;
using System.Text;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using TableroSimulador.Domain.Services;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    public sealed class ExportadorTelemetriaLocal : MonoBehaviour
    {
        public string RutaCarpeta => Path.GetFullPath(Path.Combine(Application.persistentDataPath, "Telemetria"));

        public bool PuedeAbrirCarpeta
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

        public string Guardar(ReporteTelemetriaSesion reporte)
        {
            StringBuilder id = new StringBuilder();
            foreach (char caracter in reporte.Metadatos.SesionId)
            {
                if ((caracter >= 'a' && caracter <= 'z') || (caracter >= 'A' && caracter <= 'Z')
                    || (caracter >= '0' && caracter <= '9'))
                {
                    id.Append(caracter);
                    if (id.Length == 12) break;
                }
            }

            if (id.Length == 0) id.Append("sesion");
            string nombre = reporte.InicioUtc.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_" + id + "_" + reporte.Metadatos.Modo + ".json";
            string carpeta = RutaCarpeta;
            Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, nombre);
            string temporal = Path.Combine(carpeta, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporal, SerializadorTelemetriaJson.Serializar(reporte, true), new UTF8Encoding(false));
                File.Move(temporal, ruta);
            }
            finally
            {
                if (File.Exists(temporal)) File.Delete(temporal);
            }
            return ruta;
        }

        public string GuardarRadiografiaObra(RadiografiaObra220V radiografia)
        {
            if (radiografia == null)
            {
                throw new ArgumentNullException(nameof(radiografia));
            }

            string nombre = "radiografia_obra_"
                + radiografia.GeneradoUtc.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + ".json";
            string carpeta = RutaCarpeta;
            Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, nombre);
            string temporal = Path.Combine(carpeta, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporal, SerializadorRadiografiaObraJson.Serializar(radiografia, true), new UTF8Encoding(false));
                if (File.Exists(ruta)) File.Delete(ruta);
                File.Move(temporal, ruta);
            }
            finally
            {
                if (File.Exists(temporal)) File.Delete(temporal);
            }
            return ruta;
        }

        public void AbrirCarpeta()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            string carpeta = RutaCarpeta;
            if (Directory.Exists(carpeta)) Application.OpenURL(new Uri(carpeta + Path.DirectorySeparatorChar).AbsoluteUri);
#endif
        }
    }
}
