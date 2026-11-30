#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// DTO serializable para que escuelas técnicas e instituciones definan sus propias prácticas y exámenes en JSON.
    /// Usa campos públicos para compatibilidad directa con JsonUtility de Unity y deserialización en .NET Standard 2.1.
    /// </summary>
    [Serializable]
    public sealed class PlantillaEscenario220V
    {
        public string SchemaVersion = "1.0";
        public string Id = string.Empty;
        public string Institucion = string.Empty;
        public string Titulo = string.Empty;
        public string Consigna = string.Empty;
        public string ModoSugerido = "Practica";
        public string NombreC1 = string.Empty;
        public string CalibreC1 = string.Empty;
        public string NombreC2 = string.Empty;
        public string CalibreC2 = string.Empty;
        public string NombreC3 = string.Empty;
        public string CalibreC3 = string.Empty;
        public string TipoFalla = "Ninguna";
        public string DictamenEsperado = string.Empty;
    }

    /// <summary>
    /// Representación validada, sanitizada e inmutable de una plantilla institucional lista para iniciar el motor 220 V.
    /// </summary>
    public sealed class PlantillaValidada220V
    {
        public string SchemaVersion { get; }
        public string Id { get; }
        public string Institucion { get; }
        public string Titulo { get; }
        public string Consigna { get; }
        public ModoSimulacion ModoSugerido { get; }
        public string NombreC1 { get; }
        public string CalibreC1 { get; }
        public string NombreC2 { get; }
        public string CalibreC2 { get; }
        public string NombreC3 { get; }
        public string CalibreC3 { get; }
        public TipoFalla220V TipoFalla { get; }
        public DictamenTecnico220V DictamenEsperado { get; }
        public EscenarioMonofasico220V EscenarioBase { get; }

        public PlantillaValidada220V(
            string schemaVersion,
            string id,
            string institucion,
            string titulo,
            string consigna,
            ModoSimulacion modoSugerido,
            string nombreC1,
            string calibreC1,
            string nombreC2,
            string calibreC2,
            string nombreC3,
            string calibreC3,
            TipoFalla220V tipoFalla,
            DictamenTecnico220V dictamenEsperado,
            EscenarioMonofasico220V escenarioBase)
        {
            SchemaVersion = schemaVersion;
            Id = id;
            Institucion = institucion;
            Titulo = titulo;
            Consigna = consigna;
            ModoSugerido = modoSugerido;
            NombreC1 = nombreC1;
            CalibreC1 = calibreC1;
            NombreC2 = nombreC2;
            CalibreC2 = calibreC2;
            NombreC3 = nombreC3;
            CalibreC3 = calibreC3;
            TipoFalla = tipoFalla;
            DictamenEsperado = dictamenEsperado;
            EscenarioBase = escenarioBase;
        }
    }

    /// <summary>
    /// Resultado de validación tolerante a errores para una plantilla JSON institucional del Módulo 1.
    /// </summary>
    public sealed class ResultadoValidacionPlantilla220V
    {
        public bool EsValida { get; }
        public PlantillaValidada220V? PlantillaSanitizada { get; }
        public IReadOnlyList<string> Errores { get; }
        public string ResumenError { get; }

        public ResultadoValidacionPlantilla220V(
            bool esValida,
            PlantillaValidada220V? plantillaSanitizada,
            IEnumerable<string> errores)
        {
            if (errores == null)
            {
                throw new ArgumentNullException(nameof(errores));
            }

            List<string> lista = new List<string>(errores);
            EsValida = esValida;
            PlantillaSanitizada = plantillaSanitizada;
            Errores = new ReadOnlyCollection<string>(lista);
            ResumenError = lista.Count > 0 ? lista[0] : string.Empty;
        }
    }

    /// <summary>
    /// Validador y sanitizador puro (sin dependencias externas ni excepciones no controladas) de plantillas JSON 220 V.
    /// </summary>
    public static class ValidadorPlantilla220V
    {
        public const string SchemaVersionSoportada = "1.0";
        public const int MaxLongitudId = 64;
        public const int MaxLongitudTitulo = 120;
        public const int MaxLongitudConsigna = 400;
        public const int MaxLongitudCircuito = 64;

        public static ResultadoValidacionPlantilla220V Validar(PlantillaEscenario220V? plantilla)
        {
            List<string> errores = new List<string>();

            if (plantilla == null)
            {
                errores.Add("La plantilla de escenario es nula o no pudo interpretarse.");
                return new ResultadoValidacionPlantilla220V(false, null, errores);
            }

            string schema = SanitizarTexto(plantilla.SchemaVersion, 16);
            if (string.IsNullOrEmpty(schema))
            {
                schema = SchemaVersionSoportada;
            }
            else if (!string.Equals(schema, SchemaVersionSoportada, StringComparison.Ordinal))
            {
                errores.Add("Versión de esquema '" + schema + "' no soportada; se requiere SchemaVersion '" + SchemaVersionSoportada + "'.");
            }

            string id = SanitizarTexto(plantilla.Id, MaxLongitudId);
            if (string.IsNullOrEmpty(id))
            {
                errores.Add("El campo 'Id' de la plantilla es obligatorio.");
            }

            string institucion = SanitizarTexto(plantilla.Institucion, MaxLongitudTitulo);
            if (string.IsNullOrEmpty(institucion))
            {
                errores.Add("El campo 'Institucion' de la plantilla es obligatorio.");
            }

            string titulo = SanitizarTexto(plantilla.Titulo, MaxLongitudTitulo);
            if (string.IsNullOrEmpty(titulo))
            {
                errores.Add("El campo 'Titulo' de la plantilla es obligatorio.");
            }

            string consigna = SanitizarTexto(plantilla.Consigna, MaxLongitudConsigna);
            if (string.IsNullOrEmpty(consigna))
            {
                errores.Add("El campo 'Consigna' de la plantilla es obligatorio.");
            }

            ModoSimulacion modoSugerido = ModoSimulacion.Guiado;
            string rawModo = SanitizarTexto(plantilla.ModoSugerido, 32);
            if (!IntentarParsearModo(rawModo, out modoSugerido))
            {
                errores.Add("El campo 'ModoSugerido' ('" + rawModo + "') es inválido. Usá 'Practica' o 'Evaluacion'.");
            }

            string nombreC1 = SanitizarTexto(plantilla.NombreC1, MaxLongitudCircuito);
            if (string.IsNullOrEmpty(nombreC1)) nombreC1 = "Iluminación";
            string calibreC1 = SanitizarTexto(plantilla.CalibreC1, MaxLongitudCircuito);
            if (string.IsNullOrEmpty(calibreC1)) calibreC1 = "IUG C10";

            string nombreC2 = SanitizarTexto(plantilla.NombreC2, MaxLongitudCircuito);
            if (string.IsNullOrEmpty(nombreC2)) nombreC2 = "Tomacorrientes";
            string calibreC2 = SanitizarTexto(plantilla.CalibreC2, MaxLongitudCircuito);
            if (string.IsNullOrEmpty(calibreC2)) calibreC2 = "TUG C16";

            string nombreC3 = SanitizarTexto(plantilla.NombreC3, MaxLongitudCircuito);
            if (string.IsNullOrEmpty(nombreC3)) nombreC3 = "Taller";
            string calibreC3 = SanitizarTexto(plantilla.CalibreC3, MaxLongitudCircuito);
            if (string.IsNullOrEmpty(calibreC3)) calibreC3 = "TUE C20";

            TipoFalla220V tipoFalla = TipoFalla220V.Ninguna;
            string rawFalla = SanitizarTexto(plantilla.TipoFalla, 64);
            bool fallaValida = IntentarParsearTipoFalla(rawFalla, out tipoFalla);
            if (!fallaValida)
            {
                errores.Add("TipoFalla inválido ('" + rawFalla + "'). Valores válidos: Ninguna, FugaTierraC2, CortocircuitoC3, NeutroCortadoC2, TermicaC1Danada.");
            }

            DictamenTecnico220V dictamenEsperado = InferirDictamenPorFalla(tipoFalla);
            string rawDictamen = SanitizarTexto(plantilla.DictamenEsperado, 96);
            if (!string.IsNullOrEmpty(rawDictamen))
            {
                if (!IntentarParsearDictamen(rawDictamen, out dictamenEsperado))
                {
                    errores.Add("DictamenEsperado inválido ('" + rawDictamen + "'). Dejalo vacío para inferirlo según TipoFalla o usá un valor de DictamenTecnico220V.");
                }
            }

            if (errores.Count > 0)
            {
                return new ResultadoValidacionPlantilla220V(false, null, errores);
            }

            EscenarioMonofasico220V escenarioBase = MapearEscenarioBase(tipoFalla);
            PlantillaValidada220V validada = new PlantillaValidada220V(
                schema,
                id,
                institucion,
                titulo,
                consigna,
                modoSugerido,
                nombreC1,
                calibreC1,
                nombreC2,
                calibreC2,
                nombreC3,
                calibreC3,
                tipoFalla,
                dictamenEsperado,
                escenarioBase);

            return new ResultadoValidacionPlantilla220V(true, validada, errores);
        }

        public static DictamenTecnico220V InferirDictamenPorFalla(TipoFalla220V falla)
        {
            switch (falla)
            {
                case TipoFalla220V.Ninguna:
                    return DictamenTecnico220V.TableroSanoYProteccionesVerificadas;
                case TipoFalla220V.FugaTierraC2:
                    return DictamenTecnico220V.FugaATierraAisladaEnC2Tomas;
                case TipoFalla220V.CortocircuitoC3:
                    return DictamenTecnico220V.CortocircuitoAisladoEnC3Taller;
                case TipoFalla220V.NeutroCortadoC2:
                    return DictamenTecnico220V.NeutroCortadoEnSalidaC2Tomas;
                case TipoFalla220V.TermicaC1Danada:
                    return DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro;
                default:
                    return DictamenTecnico220V.TableroSanoYProteccionesVerificadas;
            }
        }

        public static EscenarioMonofasico220V MapearEscenarioBase(TipoFalla220V falla)
        {
            switch (falla)
            {
                case TipoFalla220V.Ninguna:
                    return EscenarioMonofasico220V.Practica1_InspeccionYProtecciones;
                case TipoFalla220V.FugaTierraC2:
                    return EscenarioMonofasico220V.Practica2_FugaTierraC2;
                case TipoFalla220V.CortocircuitoC3:
                    return EscenarioMonofasico220V.Practica4_CortocircuitoC3;
                case TipoFalla220V.NeutroCortadoC2:
                    return EscenarioMonofasico220V.Practica5_NeutroCortadoC2;
                case TipoFalla220V.TermicaC1Danada:
                    return EscenarioMonofasico220V.Practica3_TermicaC1Danada;
                default:
                    return EscenarioMonofasico220V.Practica1_InspeccionYProtecciones;
            }
        }

        public static string SanitizarTexto(string? texto, int longitudMaxima)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(Math.Min(texto.Length, longitudMaxima));
            bool espacioPendiente = false;

            for (int i = 0; i < texto.Length; i++)
            {
                char c = texto[i];
                if (c == '\r' || c == '\n' || c == '\t' || char.IsWhiteSpace(c))
                {
                    if (sb.Length > 0)
                    {
                        espacioPendiente = true;
                    }
                    continue;
                }

                if (c < 0x20 || c == 0x7F)
                {
                    continue;
                }

                if (espacioPendiente)
                {
                    if (sb.Length + 1 >= longitudMaxima)
                    {
                        break;
                    }
                    sb.Append(' ');
                    espacioPendiente = false;
                }

                if (sb.Length >= longitudMaxima)
                {
                    break;
                }

                sb.Append(c);
            }

            return sb.ToString().Trim();
        }

        private static bool IntentarParsearModo(string raw, out ModoSimulacion modo)
        {
            if (string.IsNullOrEmpty(raw)
                || string.Equals(raw, "Practica", StringComparison.OrdinalIgnoreCase)
                || string.Equals(raw, "Práctica", StringComparison.OrdinalIgnoreCase)
                || string.Equals(raw, "Guiado", StringComparison.OrdinalIgnoreCase))
            {
                modo = ModoSimulacion.Guiado;
                return true;
            }

            if (string.Equals(raw, "Evaluacion", StringComparison.OrdinalIgnoreCase)
                || string.Equals(raw, "Evaluación", StringComparison.OrdinalIgnoreCase))
            {
                modo = ModoSimulacion.Evaluacion;
                return true;
            }

            modo = ModoSimulacion.Guiado;
            return false;
        }

        private static bool IntentarParsearTipoFalla(string raw, out TipoFalla220V falla)
        {
            if (string.IsNullOrEmpty(raw))
            {
                falla = TipoFalla220V.Ninguna;
                return false;
            }

            if (string.Equals(raw, "Ninguna", StringComparison.OrdinalIgnoreCase))
            {
                falla = TipoFalla220V.Ninguna;
                return true;
            }
            if (string.Equals(raw, "FugaTierraC2", StringComparison.OrdinalIgnoreCase))
            {
                falla = TipoFalla220V.FugaTierraC2;
                return true;
            }
            if (string.Equals(raw, "CortocircuitoC3", StringComparison.OrdinalIgnoreCase))
            {
                falla = TipoFalla220V.CortocircuitoC3;
                return true;
            }
            if (string.Equals(raw, "NeutroCortadoC2", StringComparison.OrdinalIgnoreCase))
            {
                falla = TipoFalla220V.NeutroCortadoC2;
                return true;
            }
            if (string.Equals(raw, "TermicaC1Danada", StringComparison.OrdinalIgnoreCase))
            {
                falla = TipoFalla220V.TermicaC1Danada;
                return true;
            }

            falla = TipoFalla220V.Ninguna;
            return false;
        }

        private static bool IntentarParsearDictamen(string raw, out DictamenTecnico220V dictamen)
        {
            if (Enum.TryParse<DictamenTecnico220V>(raw, true, out DictamenTecnico220V parsed)
                && Enum.IsDefined(typeof(DictamenTecnico220V), parsed))
            {
                // Evitar que un string puramente numérico no representativo pase como válido
                int num;
                if (int.TryParse(raw, out num))
                {
                    dictamen = DictamenTecnico220V.TableroSanoYProteccionesVerificadas;
                    return false;
                }

                dictamen = parsed;
                return true;
            }

            dictamen = DictamenTecnico220V.TableroSanoYProteccionesVerificadas;
            return false;
        }
    }
}
