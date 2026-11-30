#nullable enable
using System.IO;
using System.Text;
using TableroSimulador.Domain.Monofasico220V;
using UnityEditor;
using UnityEngine;

namespace TableroSimulador.Editor
{
    /// <summary>
    /// Genera de forma idempotente las 2 plantillas JSON institucionales de ejemplo en
    /// <c>Assets/StreamingAssets/PlantillasEscenarios/</c> para que se detecten en el Editor y en la build Windows x64.
    /// </summary>
    public static class GeneradorPlantillasEjemploEditor
    {
        public const string CarpetaRelativaStreaming = "Assets/StreamingAssets/PlantillasEscenarios";

        public static void AsegurarPlantillasEjemplo()
        {
            string rutaCarpeta = Path.GetFullPath(CarpetaRelativaStreaming);
            if (!Directory.Exists(rutaCarpeta))
            {
                Directory.CreateDirectory(rutaCarpeta);
            }

            PlantillaEscenario220V tallerSoldadura = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = "et-taller-soldadura-c3",
                Institucion = "E.E.S.T. N° 1 · Taller de Electromecánica",
                Titulo = "Taller de Soldadura: Cortocircuito en Fuerza Motriz",
                Consigna = "Al encender el equipo de soldadura disparó únicamente la Térmica C3 (TUE C20) mientras Iluminación Taller y Tomacorrientes Banco siguen con 220 V y el Disyuntor no cayó. Comprobá 220 V en la distribución, verificá la falla, aislá C3 y emití dictamen.",
                ModoSugerido = "Evaluacion",
                NombreC1 = "Iluminación Taller",
                CalibreC1 = "IUG C10",
                NombreC2 = "Tomacorrientes Banco",
                CalibreC2 = "TUG C16",
                NombreC3 = "Soldadora / Fuerza",
                CalibreC3 = "TUE C20",
                TipoFalla = "CortocircuitoC3",
                DictamenEsperado = string.Empty
            };

            PlantillaEscenario220V comercioHeladeras = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = "comercio-heladeras-fuga-c2",
                Institucion = "Centro de Formación Profesional · Instalaciones Eléctricas",
                Titulo = "Comercio: Salta el Disyuntor al Conectar Heladeras",
                Consigna = "El comercio quedó sin energía porque salta el Disyuntor Diferencial (ID 40A / 30mA) al intentar subirlo. Aplicá el método de descarte bajando las 3 térmicas terminales, aislá el circuito de Heladeras Comerciales (C2), restituí Salón y Aire Acondicionado y emití dictamen.",
                ModoSugerido = "Practica",
                NombreC1 = "Iluminación Salón",
                CalibreC1 = "IUG C10",
                NombreC2 = "Heladeras Comerciales",
                CalibreC2 = "TUG C16",
                NombreC3 = "Aire Acondicionado",
                CalibreC3 = "TUE C20",
                TipoFalla = "FugaTierraC2",
                DictamenEsperado = string.Empty
            };

            bool cambio = false;
            cambio |= EscribirSiDistinto(
                Path.Combine(rutaCarpeta, "escuela_tecnica_taller_soldadura.json"),
                JsonUtility.ToJson(tallerSoldadura, true));
            cambio |= EscribirSiDistinto(
                Path.Combine(rutaCarpeta, "comercio_heladeras_fuga_tierra.json"),
                JsonUtility.ToJson(comercioHeladeras, true));

            if (cambio)
            {
                AssetDatabase.Refresh();
                Debug.Log("[GeneradorPlantillasEjemploEditor] Plantillas JSON de ejemplo actualizadas en " + CarpetaRelativaStreaming);
            }
        }

        private static bool EscribirSiDistinto(string rutaCompleta, string contenido)
        {
            if (File.Exists(rutaCompleta))
            {
                string actual = File.ReadAllText(rutaCompleta, Encoding.UTF8);
                if (string.Equals(actual, contenido, System.StringComparison.Ordinal))
                {
                    return false;
                }
            }

            File.WriteAllText(rutaCompleta, contenido, new UTF8Encoding(false));
            return true;
        }
    }
}
