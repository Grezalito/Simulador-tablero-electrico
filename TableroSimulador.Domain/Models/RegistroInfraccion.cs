using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Registro inmutable de una infracción cometida durante la simulación (error de secuencia o repetición).
    /// </summary>
    public sealed class RegistroInfraccion
    {
        /// <summary>Marca temporal UTC en que ocurrió la infracción.</summary>
        public DateTime TimestampUtc { get; }

        /// <summary>Regla de Oro asociada a la acción que provocó la infracción.</summary>
        public ReglaDeOro PasoRelacionado { get; }

        /// <summary>Clasificación de la infracción.</summary>
        public TipoInfraccion Tipo { get; }

        /// <summary>Descripción clara y orientada al entrenamiento sobre qué falló.</summary>
        public string Descripcion { get; }

        /// <summary>Cantidad de puntos descontados por esta infracción.</summary>
        public int PenalizacionPuntos { get; }

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="RegistroInfraccion"/>.
        /// </summary>
        public RegistroInfraccion(
            DateTime timestampUtc,
            ReglaDeOro pasoRelacionado,
            TipoInfraccion tipo,
            string descripcion,
            int penalizacionPuntos)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
            {
                throw new ArgumentException("La descripción de la infracción es obligatoria.", nameof(descripcion));
            }

            if (penalizacionPuntos < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(penalizacionPuntos),
                    "La penalización de puntos no puede ser negativa.");
            }

            TimestampUtc = timestampUtc;
            PasoRelacionado = pasoRelacionado;
            Tipo = tipo;
            Descripcion = descripcion;
            PenalizacionPuntos = penalizacionPuntos;
        }
    }
}
