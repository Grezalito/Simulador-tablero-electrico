using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Reporte consolidado e inmutable de telemetría y desempeño de una sesión de entrenamiento.
    /// </summary>
    public sealed class ReporteTelemetriaSesion
    {
        /// <summary>Metadatos identificatorios y de contexto de la sesión.</summary>
        public MetadatosSesion Metadatos { get; }

        /// <summary>Marca temporal UTC de inicio del registro.</summary>
        public DateTime InicioUtc { get; }

        /// <summary>Marca temporal UTC de cierre o generación del reporte.</summary>
        public DateTime FinUtc { get; }

        /// <summary>Duración total de la sesión en segundos.</summary>
        public double DuracionTotalSegundos { get; }

        /// <summary>Cantidad de ayudas concedidas durante la sesión (modo Guiado).</summary>
        public int TotalAyudasSolicitadas { get; }

        /// <summary>Cantidad de intentos de ayuda bloqueados durante la sesión (modo Evaluación).</summary>
        public int TotalIntentosAyudaBloqueados { get; }

        /// <summary>Indicadores normalizados de desempeño (0..100).</summary>
        public DimensionesDesempeno Dimensiones { get; }

        /// <summary>Evaluación final o parcial emitida por el motor de dominio.</summary>
        public ResultadoEvaluacion Evaluacion { get; }

        /// <summary>Métricas desglosadas para cada una de las 5 Reglas de Oro.</summary>
        public IReadOnlyList<MetricaRegla> MetricasPorRegla { get; }

        /// <summary>Línea de tiempo cronológica de eventos ocurridos en la sesión.</summary>
        public IReadOnlyList<EventoTelemetria> LineaDeTiempo { get; }

        /// <summary>
        /// Inicializa una nueva instancia inmutable de <see cref="ReporteTelemetriaSesion"/>.
        /// </summary>
        public ReporteTelemetriaSesion(
            MetadatosSesion metadatos,
            DateTime inicioUtc,
            DateTime finUtc,
            double duracionTotalSegundos,
            int totalAyudasSolicitadas,
            int totalIntentosAyudaBloqueados,
            DimensionesDesempeno dimensiones,
            ResultadoEvaluacion evaluacion,
            IEnumerable<MetricaRegla> metricasPorRegla,
            IEnumerable<EventoTelemetria> lineaDeTiempo)
        {
            if (metadatos == null)
            {
                throw new ArgumentNullException(nameof(metadatos));
            }

            if (dimensiones == null)
            {
                throw new ArgumentNullException(nameof(dimensiones));
            }

            if (evaluacion == null)
            {
                throw new ArgumentNullException(nameof(evaluacion));
            }

            if (metricasPorRegla == null)
            {
                throw new ArgumentNullException(nameof(metricasPorRegla));
            }

            if (lineaDeTiempo == null)
            {
                throw new ArgumentNullException(nameof(lineaDeTiempo));
            }

            if (double.IsNaN(duracionTotalSegundos) || double.IsInfinity(duracionTotalSegundos) || duracionTotalSegundos < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(duracionTotalSegundos),
                    "La duración total no puede ser negativa ni inválida.");
            }

            if (totalAyudasSolicitadas < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalAyudasSolicitadas));
            }

            if (totalIntentosAyudaBloqueados < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalIntentosAyudaBloqueados));
            }

            Metadatos = metadatos;
            InicioUtc = inicioUtc;
            FinUtc = finUtc;
            DuracionTotalSegundos = duracionTotalSegundos;
            TotalAyudasSolicitadas = totalAyudasSolicitadas;
            TotalIntentosAyudaBloqueados = totalIntentosAyudaBloqueados;
            Dimensiones = dimensiones;
            Evaluacion = evaluacion;
            MetricasPorRegla = new ReadOnlyCollection<MetricaRegla>(new List<MetricaRegla>(metricasPorRegla));
            LineaDeTiempo = new ReadOnlyCollection<EventoTelemetria>(new List<EventoTelemetria>(lineaDeTiempo));
        }
    }
}
