using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Services
{
    /// <summary>
    /// Serializador JSON RFC-8259 en C# puro (sin dependencias externas) para reportes de telemetría.
    /// </summary>
    public static class SerializadorTelemetriaJson
    {
        private const string IndentUnit = "  ";

        /// <summary>
        /// Serializa un <see cref="ReporteTelemetriaSesion"/> a JSON con claves en camelCase y fechas ISO-8601 UTC.
        /// </summary>
        public static string Serializar(ReporteTelemetriaSesion reporte, bool indentado = true)
        {
            if (reporte == null)
            {
                throw new ArgumentNullException(nameof(reporte));
            }

            StringBuilder sb = new StringBuilder(2048);
            EscribirObjetoRaiz(sb, reporte, indentado, 0);
            return sb.ToString();
        }

        private static void EscribirObjetoRaiz(StringBuilder sb, ReporteTelemetriaSesion reporte, bool indentado, int nivel)
        {
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadString(sb, "schemaVersion", reporte.Metadatos.SchemaVersion, indentado, nivel + 1, false);
            EscribirPropiedadMetadatos(sb, reporte.Metadatos, indentado, nivel + 1, false);
            EscribirPropiedadResumen(sb, reporte, indentado, nivel + 1, false);
            EscribirPropiedadDimensiones(sb, reporte.Dimensiones, indentado, nivel + 1, false);
            EscribirPropiedadMetricas(sb, reporte.MetricasPorRegla, indentado, nivel + 1, false);
            EscribirPropiedadInfracciones(sb, reporte.Evaluacion.Infracciones, indentado, nivel + 1, false);
            EscribirPropiedadAccidente(sb, reporte.Evaluacion.Accidente, indentado, nivel + 1, false);
            EscribirPropiedadLineaDeTiempo(sb, reporte.LineaDeTiempo, indentado, nivel + 1, true);

            CerrarBloque(sb, '}', indentado, nivel);
        }

        private static void EscribirPropiedadMetadatos(StringBuilder sb, MetadatosSesion meta, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "metadatos", indentado, nivel);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadString(sb, "sesionId", meta.SesionId, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "simuladorId", meta.SimuladorId, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "nombreOperario", meta.NombreOperario, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "identificadorOperario", meta.IdentificadorOperario, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "institucionOEmpresa", meta.InstitucionOEmpresa, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "cohorteOCurso", meta.CohorteOCurso, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "modo", meta.Modo.ToString(), indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "escenario", meta.Escenario, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "plataforma", meta.Plataforma, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "versionSimulador", meta.VersionSimulador, indentado, nivel + 1, true);

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirPropiedadResumen(StringBuilder sb, ReporteTelemetriaSesion reporte, bool indentado, int nivel, bool esUltima)
        {
            ResultadoEvaluacion eval = reporte.Evaluacion;

            EscribirClave(sb, "resumen", indentado, nivel);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadString(sb, "estadoFinal", eval.EstadoFinal.ToString(), indentado, nivel + 1, false);
            EscribirPropiedadBool(sb, "esAprobado", eval.EsAprobado, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "puntajeInicial", eval.PuntajeInicial, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "puntajeFinal", eval.PuntajeFinal, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "puntajeMinimoAprobacion", eval.PuntajeMinimoAprobacion, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "inicioUtc", FormatearFechaUtc(reporte.InicioUtc), indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "finUtc", FormatearFechaUtc(reporte.FinUtc), indentado, nivel + 1, false);
            EscribirPropiedadDouble(sb, "duracionTotalSegundos", reporte.DuracionTotalSegundos, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "totalPasosCompletados", eval.PasosCompletados.Count, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "totalInfracciones", eval.Infracciones.Count, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "totalAyudasSolicitadas", reporte.TotalAyudasSolicitadas, indentado, nivel + 1, false);
            EscribirPropiedadInt(sb, "totalIntentosAyudaBloqueados", reporte.TotalIntentosAyudaBloqueados, indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "veredictoFinal", eval.VeredictoFinal, indentado, nivel + 1, true);

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirPropiedadDimensiones(StringBuilder sb, DimensionesDesempeno dim, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "dimensiones", indentado, nivel);
            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadDouble(sb, "seguridadCritica", dim.SeguridadCritica, indentado, nivel + 1, false);
            EscribirPropiedadDouble(sb, "disciplinaSecuencia", dim.DisciplinaSecuencia, indentado, nivel + 1, false);
            EscribirPropiedadDouble(sb, "autonomia", dim.Autonomia, indentado, nivel + 1, false);
            EscribirPropiedadDouble(sb, "eficienciaOperativa", dim.EficienciaOperativa, indentado, nivel + 1, true);

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirPropiedadMetricas(StringBuilder sb, IReadOnlyList<MetricaRegla> metricas, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "metricasPorRegla", indentado, nivel);

            if (metricas.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '[', indentado);

            for (int i = 0; i < metricas.Count; i++)
            {
                MetricaRegla m = metricas[i];
                bool esUltimoItem = i == metricas.Count - 1;

                EscribirIndentacion(sb, indentado, nivel + 1);
                AbrirBloque(sb, '{', indentado);

                EscribirPropiedadString(sb, "regla", m.Regla.ToString(), indentado, nivel + 2, false);
                EscribirPropiedadInt(sb, "orden", (int)m.Regla, indentado, nivel + 2, false);
                EscribirPropiedadBool(sb, "completada", m.Completada, indentado, nivel + 2, false);
                EscribirPropiedadNullableDouble(sb, "segundosParaCompletar", m.SegundosParaCompletar, indentado, nivel + 2, false);
                EscribirPropiedadInt(sb, "infraccionesEnRegla", m.InfraccionesEnRegla, indentado, nivel + 2, false);
                EscribirPropiedadInt(sb, "ayudasEnRegla", m.AyudasEnRegla, indentado, nivel + 2, true);

                CerrarBloqueConComa(sb, '}', indentado, nivel + 1, esUltimoItem);
            }

            CerrarBloqueConComa(sb, ']', indentado, nivel, esUltima);
        }

        private static void EscribirPropiedadInfracciones(StringBuilder sb, IReadOnlyList<RegistroInfraccion> infracciones, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "infracciones", indentado, nivel);

            if (infracciones.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '[', indentado);

            for (int i = 0; i < infracciones.Count; i++)
            {
                RegistroInfraccion inf = infracciones[i];
                bool esUltimoItem = i == infracciones.Count - 1;

                EscribirIndentacion(sb, indentado, nivel + 1);
                AbrirBloque(sb, '{', indentado);

                EscribirPropiedadString(sb, "timestampUtc", FormatearFechaUtc(inf.TimestampUtc), indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "pasoRelacionado", inf.PasoRelacionado.ToString(), indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "tipo", inf.Tipo.ToString(), indentado, nivel + 2, false);
                EscribirPropiedadInt(sb, "penalizacionPuntos", inf.PenalizacionPuntos, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "descripcion", inf.Descripcion, indentado, nivel + 2, true);

                CerrarBloqueConComa(sb, '}', indentado, nivel + 1, esUltimoItem);
            }

            CerrarBloqueConComa(sb, ']', indentado, nivel, esUltima);
        }

        private static void EscribirPropiedadAccidente(StringBuilder sb, RegistroAccidente? accidente, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "accidente", indentado, nivel);

            if (accidente == null)
            {
                sb.Append("null");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '{', indentado);

            EscribirPropiedadString(sb, "timestampUtc", FormatearFechaUtc(accidente.TimestampUtc), indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "tipo", accidente.Tipo.ToString(), indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "reglaFaltante", accidente.ReglaFaltante.ToString(), indentado, nivel + 1, false);
            EscribirPropiedadString(sb, "descripcion", accidente.Descripcion, indentado, nivel + 1, true);

            CerrarBloqueConComa(sb, '}', indentado, nivel, esUltima);
        }

        private static void EscribirPropiedadLineaDeTiempo(StringBuilder sb, IReadOnlyList<EventoTelemetria> eventos, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, "lineaDeTiempo", indentado, nivel);

            if (eventos.Count == 0)
            {
                sb.Append("[]");
                FinalizarElemento(sb, indentado, esUltima);
                return;
            }

            AbrirBloque(sb, '[', indentado);

            for (int i = 0; i < eventos.Count; i++)
            {
                EventoTelemetria ev = eventos[i];
                bool esUltimoItem = i == eventos.Count - 1;

                EscribirIndentacion(sb, indentado, nivel + 1);
                AbrirBloque(sb, '{', indentado);

                EscribirPropiedadString(sb, "timestampUtc", FormatearFechaUtc(ev.TimestampUtc), indentado, nivel + 2, false);
                EscribirPropiedadDouble(sb, "segundosDesdeInicio", ev.SegundosDesdeInicio, indentado, nivel + 2, false);
                EscribirPropiedadString(sb, "tipo", ev.Tipo.ToString(), indentado, nivel + 2, false);
                EscribirPropiedadNullableString(
                    sb,
                    "reglaRelacionada",
                    ev.ReglaRelacionada.HasValue ? ev.ReglaRelacionada.Value.ToString() : null,
                    indentado,
                    nivel + 2,
                    false);
                EscribirPropiedadString(sb, "detalle", ev.Detalle, indentado, nivel + 2, true);

                CerrarBloqueConComa(sb, '}', indentado, nivel + 1, esUltimoItem);
            }

            CerrarBloqueConComa(sb, ']', indentado, nivel, esUltima);
        }

        private static void AbrirBloque(StringBuilder sb, char apertura, bool indentado)
        {
            sb.Append(apertura);
            if (indentado)
            {
                sb.Append('\n');
            }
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
            if (valor == null)
            {
                sb.Append("null");
            }
            else
            {
                EscribirStringEscapado(sb, valor);
            }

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

        private static void EscribirPropiedadNullableDouble(StringBuilder sb, string clave, double? valor, bool indentado, int nivel, bool esUltima)
        {
            EscribirClave(sb, clave, indentado, nivel);
            if (valor.HasValue)
            {
                sb.Append(valor.Value.ToString("0.###", CultureInfo.InvariantCulture));
            }
            else
            {
                sb.Append("null");
            }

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
            if (!esUltima)
            {
                sb.Append(',');
            }

            if (indentado)
            {
                sb.Append('\n');
            }
        }

        private static void EscribirIndentacion(StringBuilder sb, bool indentado, int nivel)
        {
            if (!indentado)
            {
                return;
            }

            for (int i = 0; i < nivel; i++)
            {
                sb.Append(IndentUnit);
            }
        }

        private static void EscribirStringEscapado(StringBuilder sb, string texto)
        {
            sb.Append('"');

            for (int i = 0; i < texto.Length; i++)
            {
                char c = texto[i];
                switch (c)
                {
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '\b':
                        sb.Append("\\b");
                        break;
                    case '\f':
                        sb.Append("\\f");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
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
