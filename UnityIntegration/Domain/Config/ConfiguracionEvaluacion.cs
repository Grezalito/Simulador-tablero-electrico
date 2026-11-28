using System;

namespace TableroSimulador.Domain.Config
{
    /// <summary>
    /// Parámetros configurables del sistema de evaluación y penalizaciones de la simulación.
    /// </summary>
    public sealed class ConfiguracionEvaluacion
    {
        /// <summary>Puntaje inicial por defecto (100 puntos).</summary>
        public const int PuntajeInicialPorDefecto = 100;

        /// <summary>Penalización por defecto para errores de secuencia.</summary>
        public const int PenalizacionErrorSecuenciaPorDefecto = 10;

        /// <summary>Penalización por defecto para acciones repetidas innecesariamente.</summary>
        public const int PenalizacionAccionRepetidaPorDefecto = 5;

        /// <summary>Puntaje mínimo por defecto para aprobar una simulación completada sin accidentes.</summary>
        public const int PuntajeMinimoAprobacionPorDefecto = 70;

        /// <summary>Tiempo objetivo total por defecto en segundos para completar la maniobra con eficiencia óptima.</summary>
        public const double TiempoObjetivoTotalSegundosPorDefecto = 120.0;

        /// <summary>Penalización por defecto en la dimensión de autonomía por cada solicitud de ayuda.</summary>
        public const int PenalizacionPorAyudaPorDefecto = 5;

        /// <summary>Puntaje con el que inicia cada sesión de simulación.</summary>
        public int PuntajeInicial { get; }

        /// <summary>Puntos descontados ante un error de secuencia u omisión de prerrequisitos.</summary>
        public int PenalizacionErrorSecuencia { get; }

        /// <summary>Puntos descontados al repetir innecesariamente un paso o fase ya completada.</summary>
        public int PenalizacionAccionRepetida { get; }

        /// <summary>Puntaje mínimo requerido para considerar aprobada la evaluación.</summary>
        public int PuntajeMinimoAprobacion { get; }

        /// <summary>Tiempo objetivo total en segundos utilizado para evaluar la eficiencia operativa.</summary>
        public double TiempoObjetivoTotalSegundos { get; }

        /// <summary>Puntos descontados sobre la autonomía por cada ayuda solicitada o intentada.</summary>
        public int PenalizacionPorAyuda { get; }

        /// <summary>
        /// Crea una configuración de evaluación con valores por defecto o personalizados.
        /// </summary>
        public ConfiguracionEvaluacion(
            int puntajeInicial = PuntajeInicialPorDefecto,
            int penalizacionErrorSecuencia = PenalizacionErrorSecuenciaPorDefecto,
            int penalizacionAccionRepetida = PenalizacionAccionRepetidaPorDefecto,
            int puntajeMinimoAprobacion = PuntajeMinimoAprobacionPorDefecto,
            double tiempoObjetivoTotalSegundos = TiempoObjetivoTotalSegundosPorDefecto,
            int penalizacionPorAyuda = PenalizacionPorAyudaPorDefecto)
        {
            if (puntajeInicial <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(puntajeInicial),
                    "El puntaje inicial debe ser mayor que cero.");
            }

            if (penalizacionErrorSecuencia < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(penalizacionErrorSecuencia),
                    "La penalización por error de secuencia no puede ser negativa.");
            }

            if (penalizacionAccionRepetida < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(penalizacionAccionRepetida),
                    "La penalización por acción repetida no puede ser negativa.");
            }

            if (puntajeMinimoAprobacion < 0 || puntajeMinimoAprobacion > puntajeInicial)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(puntajeMinimoAprobacion),
                    "El puntaje mínimo de aprobación debe estar entre 0 y el puntaje inicial.");
            }

            if (double.IsNaN(tiempoObjetivoTotalSegundos) || double.IsInfinity(tiempoObjetivoTotalSegundos) || tiempoObjetivoTotalSegundos <= 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(tiempoObjetivoTotalSegundos),
                    "El tiempo objetivo total debe ser un número finito mayor que cero.");
            }

            if (penalizacionPorAyuda < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(penalizacionPorAyuda),
                    "La penalización por ayuda no puede ser negativa.");
            }

            PuntajeInicial = puntajeInicial;
            PenalizacionErrorSecuencia = penalizacionErrorSecuencia;
            PenalizacionAccionRepetida = penalizacionAccionRepetida;
            PuntajeMinimoAprobacion = puntajeMinimoAprobacion;
            TiempoObjetivoTotalSegundos = tiempoObjetivoTotalSegundos;
            PenalizacionPorAyuda = penalizacionPorAyuda;
        }

        /// <summary>
        /// Devuelve una nueva instancia con los valores estándar recomendados.
        /// </summary>
        public static ConfiguracionEvaluacion PorDefecto()
        {
            return new ConfiguracionEvaluacion();
        }
    }
}
