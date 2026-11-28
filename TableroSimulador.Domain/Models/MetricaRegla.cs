using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Métricas agregadas para una Regla de Oro individual dentro de la sesión.
    /// </summary>
    public sealed class MetricaRegla
    {
        /// <summary>Regla de Oro medida.</summary>
        public ReglaDeOro Regla { get; }

        /// <summary>Indica si la regla fue completada satisfactoriamente.</summary>
        public bool Completada { get; }

        /// <summary>Segundos invertidos para completar la regla desde el hito previo, o null si no se completó.</summary>
        public double? SegundosParaCompletar { get; }

        /// <summary>Cantidad de infracciones vinculadas a esta regla.</summary>
        public int InfraccionesEnRegla { get; }

        /// <summary>Cantidad de ayudas pedagógicas solicitadas durante esta regla.</summary>
        public int AyudasEnRegla { get; }

        /// <summary>
        /// Inicializa una nueva instancia inmutable de <see cref="MetricaRegla"/>.
        /// </summary>
        public MetricaRegla(
            ReglaDeOro regla,
            bool completada,
            double? segundosParaCompletar,
            int infraccionesEnRegla,
            int ayudasEnRegla)
        {
            if (!Enum.IsDefined(typeof(ReglaDeOro), regla))
            {
                throw new ArgumentOutOfRangeException(nameof(regla), "La regla especificada no es válida.");
            }

            if (segundosParaCompletar.HasValue
                && (double.IsNaN(segundosParaCompletar.Value) || double.IsInfinity(segundosParaCompletar.Value) || segundosParaCompletar.Value < 0.0))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(segundosParaCompletar),
                    "El tiempo para completar la regla no puede ser negativo ni inválido.");
            }

            if (infraccionesEnRegla < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(infraccionesEnRegla), "Las infracciones no pueden ser negativas.");
            }

            if (ayudasEnRegla < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ayudasEnRegla), "Las ayudas no pueden ser negativas.");
            }

            Regla = regla;
            Completada = completada;
            SegundosParaCompletar = segundosParaCompletar;
            InfraccionesEnRegla = infraccionesEnRegla;
            AyudasEnRegla = ayudasEnRegla;
        }
    }
}
