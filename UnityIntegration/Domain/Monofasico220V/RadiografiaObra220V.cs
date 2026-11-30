#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Slot del riel DIN montado por el alumno dentro de la Radiografía AI-Ready.
    /// </summary>
    public sealed class SlotMontadoRadiografia
    {
        public int Posicion { get; }
        public string ModuloCodigo { get; }
        public string NombreArgentino { get; }
        public string Calibre { get; }

        public SlotMontadoRadiografia(int posicion, string moduloCodigo, string nombreArgentino, string calibre)
        {
            Posicion = posicion;
            ModuloCodigo = moduloCodigo ?? string.Empty;
            NombreArgentino = nombreArgentino ?? string.Empty;
            Calibre = calibre ?? string.Empty;
        }
    }

    /// <summary>
    /// Cable tendido dentro de la Radiografía AI-Ready.
    /// </summary>
    public sealed class CableTendidoRadiografia
    {
        public int Id { get; }
        public string Origen { get; }
        public string Destino { get; }
        public string ColorIram { get; }
        public double SeccionMm2 { get; }
        public double CorrienteAdmisibleA { get; }

        public CableTendidoRadiografia(
            int id,
            string origen,
            string destino,
            string colorIram,
            double seccionMm2,
            double corrienteAdmisibleA)
        {
            Id = id;
            Origen = origen ?? string.Empty;
            Destino = destino ?? string.Empty;
            ColorIram = colorIram ?? string.Empty;
            SeccionMm2 = seccionMm2;
            CorrienteAdmisibleA = corrienteAdmisibleA;
        }
    }

    /// <summary>
    /// Resumen eléctrico del comportamiento del tablero cableado en Obra 1B.
    /// </summary>
    public sealed class ResultadoElectricoRadiografia
    {
        public bool EsNormativamenteAprobado { get; }
        public bool HayCortocircuito { get; }
        public string? ModuloDisparadoPorCorto { get; }
        public bool TieneBypassDiferencial { get; }
        public bool TienePuestaATierraCompleta { get; }
        public bool CircuitoC1Energizado { get; }
        public bool CircuitoC2Energizado { get; }
        public bool CircuitoC3Energizado { get; }
        public bool CircuitoC1ProtegidoDiferencial { get; }
        public bool CircuitoC2ProtegidoDiferencial { get; }
        public bool CircuitoC3ProtegidoDiferencial { get; }

        public ResultadoElectricoRadiografia(
            bool esNormativamenteAprobado,
            bool hayCortocircuito,
            string? moduloDisparadoPorCorto,
            bool tieneBypassDiferencial,
            bool tienePuestaATierraCompleta,
            bool circuitoC1Energizado,
            bool circuitoC2Energizado,
            bool circuitoC3Energizado,
            bool circuitoC1ProtegidoDiferencial,
            bool circuitoC2ProtegidoDiferencial,
            bool circuitoC3ProtegidoDiferencial)
        {
            EsNormativamenteAprobado = esNormativamenteAprobado;
            HayCortocircuito = hayCortocircuito;
            ModuloDisparadoPorCorto = moduloDisparadoPorCorto;
            TieneBypassDiferencial = tieneBypassDiferencial;
            TienePuestaATierraCompleta = tienePuestaATierraCompleta;
            CircuitoC1Energizado = circuitoC1Energizado;
            CircuitoC2Energizado = circuitoC2Energizado;
            CircuitoC3Energizado = circuitoC3Energizado;
            CircuitoC1ProtegidoDiferencial = circuitoC1ProtegidoDiferencial;
            CircuitoC2ProtegidoDiferencial = circuitoC2ProtegidoDiferencial;
            CircuitoC3ProtegidoDiferencial = circuitoC3ProtegidoDiferencial;
        }
    }

    /// <summary>
    /// Indicadores consolidados de competencias técnicas alcanzadas en Obra 1B (aptos para Tutor IA).
    /// </summary>
    public sealed class ResumenCompetenciasObra
    {
        public bool ArmadoDinAprobado { get; }
        public bool CableadoNormativoAprobado { get; }
        public bool PruebaBotonTestAprobada { get; }
        public int IntentosArmadoInvalidos { get; }
        public int IntentosCableadoInvalidos { get; }
        public int CortocircuitosPorCableado { get; }
        public int TotalCablesTendidos { get; }
        public int PuntajeEstimadoObra { get; }

        public ResumenCompetenciasObra(
            bool armadoDinAprobado,
            bool cableadoNormativoAprobado,
            bool pruebaBotonTestAprobada,
            int intentosArmadoInvalidos,
            int intentosCableadoInvalidos,
            int cortocircuitosPorCableado,
            int totalCablesTendidos,
            int puntajeEstimadoObra)
        {
            ArmadoDinAprobado = armadoDinAprobado;
            CableadoNormativoAprobado = cableadoNormativoAprobado;
            PruebaBotonTestAprobada = pruebaBotonTestAprobada;
            IntentosArmadoInvalidos = intentosArmadoInvalidos;
            IntentosCableadoInvalidos = intentosCableadoInvalidos;
            CortocircuitosPorCableado = cortocircuitosPorCableado;
            TotalCablesTendidos = totalCablesTendidos;
            PuntajeEstimadoObra = puntajeEstimadoObra;
        }
    }

    /// <summary>
    /// Radiografía estructurada AI-Ready (schemaVersion 1.0) del armado y cableado real de Obra 1B.
    /// Diseñada para que un Tutor IA evalúe decisiones técnicas y explique errores AEA 90364 sin inventar física.
    /// </summary>
    public sealed class RadiografiaObra220V
    {
        public const string SchemaVersionActual = "1.0";
        public const string TipoDocumentoActual = "radiografia-obra-220v-ai-ready";

        public string SchemaVersion { get; }
        public string Tipo { get; }
        public DateTime GeneradoUtc { get; }
        public EspecificacionObra220V EspecificacionObra { get; }
        public IReadOnlyList<SlotMontadoRadiografia> SlotsMontados { get; }
        public IReadOnlyList<CableTendidoRadiografia> CablesTendido { get; }
        public ResultadoElectricoRadiografia ResultadoElectrico { get; }
        public IReadOnlyList<HallazgoCableadoAEA> HallazgosAEA { get; }
        public ResumenCompetenciasObra ResumenCompetencias { get; }

        public RadiografiaObra220V(
            DateTime generadoUtc,
            EspecificacionObra220V especificacionObra,
            IEnumerable<SlotMontadoRadiografia> slotsMontados,
            IEnumerable<CableTendidoRadiografia> cablesTendido,
            ResultadoElectricoRadiografia resultadoElectrico,
            IEnumerable<HallazgoCableadoAEA> hallazgosAEA,
            ResumenCompetenciasObra resumenCompetencias)
        {
            if (especificacionObra == null) throw new ArgumentNullException(nameof(especificacionObra));
            if (slotsMontados == null) throw new ArgumentNullException(nameof(slotsMontados));
            if (cablesTendido == null) throw new ArgumentNullException(nameof(cablesTendido));
            if (resultadoElectrico == null) throw new ArgumentNullException(nameof(resultadoElectrico));
            if (hallazgosAEA == null) throw new ArgumentNullException(nameof(hallazgosAEA));
            if (resumenCompetencias == null) throw new ArgumentNullException(nameof(resumenCompetencias));

            SchemaVersion = SchemaVersionActual;
            Tipo = TipoDocumentoActual;
            GeneradoUtc = generadoUtc;
            EspecificacionObra = especificacionObra;
            SlotsMontados = new ReadOnlyCollection<SlotMontadoRadiografia>(new List<SlotMontadoRadiografia>(slotsMontados));
            CablesTendido = new ReadOnlyCollection<CableTendidoRadiografia>(new List<CableTendidoRadiografia>(cablesTendido));
            ResultadoElectrico = resultadoElectrico;
            HallazgosAEA = new ReadOnlyCollection<HallazgoCableadoAEA>(new List<HallazgoCableadoAEA>(hallazgosAEA));
            ResumenCompetencias = resumenCompetencias;
        }
    }

    /// <summary>
    /// Serializador JSON RFC-8259 en C# puro (sin dependencias externas) para <see cref="RadiografiaObra220V"/>.
    /// </summary>
    public static class SerializadorRadiografiaObraJson
    {
        private const string IndentUnit = "  ";

        public static string Serializar(RadiografiaObra220V radiografia, bool indentado = true)
        {
            if (radiografia == null) throw new ArgumentNullException(nameof(radiografia));

            StringBuilder sb = new StringBuilder(2048);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadString(sb, "schemaVersion", radiografia.SchemaVersion, indentado, 1, false);
            EscribirPropiedadString(sb, "tipo", radiografia.Tipo, indentado, 1, false);
            EscribirPropiedadString(sb, "generadoUtc", FormatearFechaUtc(radiografia.GeneradoUtc), indentado, 1, false);
            EscribirEspecificacionObra(sb, radiografia.EspecificacionObra, indentado, 1, false);
            EscribirSlotsMontados(sb, radiografia.SlotsMontados, indentado, 1, false);
            EscribirCablesTendido(sb, radiografia.CablesTendido, indentado, 1, false);
            EscribirResultadoElectrico(sb, radiografia.ResultadoElectrico, indentado, 1, false);
            EscribirHallazgosAEA(sb, radiografia.HallazgosAEA, indentado, 1, false);
            EscribirResumenCompetencias(sb, radiografia.ResumenCompetencias, indentado, 1, true);

            CerrarBloque(sb, '}', indentado, 0);
            return sb.ToString();
        }

        private static void EscribirEspecificacionObra(StringBuilder sb, EspecificacionObra220V esp, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "especificacionObra", indentado, nivel);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadString(sb, "titulo", esp.TituloObra, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "normativa", esp.NormativaReferencia, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "calibreGeneralRequerido", esp.CalibreGeneralRequerido.ToString(), indentado, nivel + 1, false);
            EscribirPropiedadDouble(sb, "seccionMinimaGeneralMm2", ValidadorCableadoAEA.ObtenerSeccionMm2(esp.SeccionMinimaGeneral), indentado, nivel + 1, false);
            EscribirPropiedadDouble(sb, "seccionMinimaPatMm2", ValidadorCableadoAEA.ObtenerSeccionMm2(esp.SeccionMinimaPAT), indentado, nivel + 1, false);

            EscribirClave(sb, "circuitos", indentado, nivel + 1);
            if (esp.Circuitos.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, true);
            }
            else
            {
                AbrirBloque(sb, '[', indentado);
                for (int i = 0; i < esp.Circuitos.Count; i++)
                {
                    EspecificacionCircuitoObra220V c = esp.Circuitos[i];
                    bool ultimo = i == esp.Circuitos.Count - 1;
                    EscribirIndentacion(sb, indentado, nivel + 2);
                    AbrirBloque(sb, '{', indentado);
                    EscribirPropiedadString(sb, "codigo", c.CodigoCircuito, indentado, nivel + 3, false);
                    EscribirPropiedadString(sb, "tipoAEA", c.TipoCircuitoAEA, indentado, nivel + 3, false);
                    EscribirPropiedadString(sb, "descripcion", c.Descripcion, indentado, nivel + 3, false);
                    EscribirPropiedadInt(sb, "cantidadBocas", c.CantidadBocas, indentado, nivel + 3, false);
                    EscribirPropiedadString(sb, "calibreRequerido", c.CalibreRequerido.ToString(), indentado, nivel + 3, false);
                    EscribirPropiedadDouble(sb, "seccionMinimaMm2", ValidadorCableadoAEA.ObtenerSeccionMm2(c.SeccionMinima), indentado, nivel + 3, false);
                    EscribirPropiedadDouble(sb, "corrienteAdmisibleMinimaA", c.CorrienteAdmisibleMinimaA, indentado, nivel + 3, true);
                    CerrarBloqueConComa(sb, '}', indentado, nivel + 2, ultimo);
                }
                CerrarBloqueConComa(sb, ']', indentado, nivel + 1, true);
            }

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirSlotsMontados(StringBuilder sb, IReadOnlyList<SlotMontadoRadiografia> slots, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "slotsMontados", indentado, nivel);
            if (slots.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '[', indentado);
            for (int i = 0; i < slots.Count; i++)
            {
                SlotMontadoRadiografia s = slots[i];
                bool ultimo = i == slots.Count - 1;
                EscribirIndentacion(sb, indentado, nivel + 1);
                AbrirBloque(sb, '{', indentado);
                EscribirPropiedadInt(sb, "posicion", s.Posicion, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "modulo", s.ModuloCodigo, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "nombreArgentino", s.NombreArgentino, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "calibre", s.Calibre, indentado, nivel + 2, true);
                CerrarBloqueConComa(sb, '}', indentado, nivel + 1, ultimo);
            }
            CerrarBloqueConComa(sb, ']', indentado, nivel, esUltima);
        }

        private static void EscribirCablesTendido(StringBuilder sb, IReadOnlyList<CableTendidoRadiografia> cables, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "cablesTendido", indentado, nivel);
            if (cables.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '[', indentado);
            for (int i = 0; i < cables.Count; i++)
            {
                CableTendidoRadiografia c = cables[i];
                bool ultimo = i == cables.Count - 1;
                EscribirIndentacion(sb, indentado, nivel + 1);
                AbrirBloque(sb, '{', indentado);
                EscribirPropiedadInt(sb, "id", c.Id, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "origen", c.Origen, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "destino", c.Destino, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "colorIram", c.ColorIram, indentado, nivel + 2, false);
                EscribirPropiedadDouble(sb, "seccionMm2", c.SeccionMm2, indentado, nivel + 2, false);
                EscribirPropiedadDouble(sb, "corrienteAdmisibleA", c.CorrienteAdmisibleA, indentado, nivel + 2, true);
                CerrarBloqueConComa(sb, '}', indentado, nivel + 1, ultimo);
            }
            CerrarBloqueConComa(sb, ']', indentado, nivel, esUltima);
        }

        private static void EscribirResultadoElectrico(StringBuilder sb, ResultadoElectricoRadiografia res, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "resultadoElectrico", indentado, nivel);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadBool(sb, "esNormativamenteAprobado", res.EsNormativamenteAprobado, indentado, nivel + 1, false);
            EscribirPropiedadBool(sb, "hayCortocircuito", res.HayCortocircuito, indentado, nivel + 1, false);
            EscribirPropiedadNullableString(sb, "moduloDisparadoPorCorto", res.ModuloDisparadoPorCorto, indentado, nivel + 1, false);
            EscribirPropiedadBool(sb, "tieneBypassDiferencial", res.TieneBypassDiferencial, indentado, nivel + 1, false);
            EscribirPropiedadBool(sb, "tienePuestaATierraCompleta", res.TienePuestaATierraCompleta, indentado, nivel + 1, false);

            EscribirClave(sb, "circuitosEnergizados", indentado, nivel + 1);
            AbrirBloque(sb, '{', indentado);
            EscribirPropiedadBool(sb, "c1", res.CircuitoC1Energizado, indentado, nivel + 2, false);
            EscribirPropiedadBool(sb, "c2", res.CircuitoC2Energizado, indentado, nivel + 2, false);
            EscribirPropiedadBool(sb, "c3", res.CircuitoC3Energizado, indentado, nivel + 2, true);
            CerrarBloqueConComa(sb, '}', indentado, nivel + 1, false);

            EscribirClave(sb, "circuitosProtegidosPorDiferencial", indentado, nivel + 1);
            AbrirBloque(sb, '{', indentado);
            EscribirPropiedadBool(sb, "c1", res.CircuitoC1ProtegidoDiferencial, indentado, nivel + 2, false);
            EscribirPropiedadBool(sb, "c2", res.CircuitoC2ProtegidoDiferencial, indentado, nivel + 2, false);
            EscribirPropiedadBool(sb, "c3", res.CircuitoC3ProtegidoDiferencial, indentado, nivel + 2, true);
            CerrarBloqueConComa(sb, '}', indentado, nivel + 1, true);

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirHallazgosAEA(StringBuilder sb, IReadOnlyList<HallazgoCableadoAEA> hallazgos, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "hallazgosAEA", indentado, nivel);
            if (hallazgos.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '[', indentado);
            for (int i = 0; i < hallazgos.Count; i++)
            {
                HallazgoCableadoAEA h = hallazgos[i];
                bool ultimo = i == hallazgos.Count - 1;
                EscribirIndentacion(sb, indentado, nivel + 1);
                AbrirBloque(sb, '{', indentado);
                EscribirPropiedadString(sb, "codigo", h.Codigo.ToString(), indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "severidad", h.Severidad.ToString(), indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "descripcionTecnica", h.DescripcionTecnica, indentado, nivel + 2, false);
                EscribirArrayStrings(sb, "bornesAfectados", h.BornesAfectados, indentado, nivel + 2, true);
                CerrarBloqueConComa(sb, '}', indentado, nivel + 1, ultimo);
            }
            CerrarBloqueConComa(sb, ']', indentado, nivel, esUltima);
        }

        private static void EscribirResumenCompetencias(StringBuilder sb, ResumenCompetenciasObra comp, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "resumenCompetencias", indentado, nivel);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadBool(sb, "armadoDinAprobado", comp.ArmadoDinAprobado, indentado, nivel + 1, false);
            EscribirPropiedadBool(sb, "cableadoNormativoAprobado", comp.CableadoNormativoAprobado, indentado, nivel + 1, false);
            EscribirPropiedadBool(sb, "pruebaBotonTestAprobada", comp.PruebaBotonTestAprobada, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "intentosArmadoInvalidos", comp.IntentosArmadoInvalidos, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "intentosCableadoInvalidos", comp.IntentosCableadoInvalidos, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "cortocircuitosPorCableado", comp.CortocircuitosPorCableado, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "totalCablesTendidos", comp.TotalCablesTendidos, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "puntajeEstimadoObra", comp.PuntajeEstimadoObra, indentado, nivel + 1, true);

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirArrayStrings(StringBuilder sb, string clave, IReadOnlyList<string> items, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            if (items.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            sb.Append('[');
            for (int i = 0; i < items.Count; i++)
            {
                if (i > 0) sb.Append(indentado ? ", " : ",");
                EscribirStringEscapado(sb, items[i]);
            }
            sb.Append(']');
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void AbrirBloque(StringBuilder sb, char apertura, bool indentado)
        {
            sb.Append(apertura);
            if (indentado) sb.Append('\n');
        }

        private static void CerrarBloque(StringBuilder sb, char cierre, bool indentado, int nivel)
        {
            EscribirIndentacion(sb, indentado, nivel);
            sb.Append(cierre);
        }

        private static void CerrarBloqueConComa(StringBuilder sb, char cierre, bool indentado, int nivel, bool esUltima)
        {
            EscribirIndentacion(sb, indentado, nivel);
            sb.Append(cierre);
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void EscribirClave(StringBuilder sb, string clave, bool indentado, int nivel)
        {
            EscribirIndentacion(sb, indentado, nivel);
            EscribirStringEscapado(sb, clave);
            sb.Append(indentado ? ": " : ":");
        }

        private static void EscribirPropiedadString(StringBuilder sb, string clave, string valor, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            EscribirStringEscapado(sb, valor);
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void EscribirPropiedadNullableString(StringBuilder sb, string clave, string? valor, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            if (valor == null) sb.Append("null");
            else EscribirStringEscapado(sb, valor);
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void EscribirPropiedadInt(StringBuilder sb, string clave, int valor, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            sb.Append(valor.ToString(CultureInfo.InvariantCulture));
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void EscribirPropiedadDouble(StringBuilder sb, string clave, double valor, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            sb.Append(valor.ToString("0.###", CultureInfo.InvariantCulture));
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void EscribirPropiedadBool(StringBuilder sb, string clave, bool valor, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            sb.Append(valor ? "true" : "false");
            FinalizarElemento(sb, indentado, esUltima);
        }

        private static void FinalizarElemento(StringBuilder sb, bool indentado, bool esUltima)
        {
            if (!esUltima) sb.Append(',');
            if (indentado) sb.Append('\n');
        }

        private static void EscribirIndentacion(StringBuilder sb, bool indentado, int nivel)
        {
            if (!indentado) return;
            for (int i = 0; i < nivel; i++) sb.Append(IndentUnit);
        }

        private static void EscribirStringEscapado(StringBuilder sb, string texto)
        {
            sb.Append('"');
            for (int i = 0; i < texto.Length; i++)
            {
                char c = texto[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private static string FormatearFechaUtc(DateTime fecha)
        {
            DateTime utc = fecha.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
                : fecha.ToUniversalTime();
            return utc.ToString("O", CultureInfo.InvariantCulture);
        }
    }
}
