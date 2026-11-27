using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Registro inmutable de un accidente eléctrico fatal ocurrido durante la simulación.
    /// </summary>
    public sealed class RegistroAccidente
    {
        /// <summary>Marca temporal UTC en que ocurrió el accidente.</summary>
        public DateTime TimestampUtc { get; }

        /// <summary>Tipo de accidente eléctrico ocurrido.</summary>
        public TipoAccidente Tipo { get; }

        /// <summary>Primera regla obligatoria pendiente que habría evitado el accidente.</summary>
        public ReglaDeOro ReglaFaltante { get; }

        /// <summary>Descripción técnica del accidente ocurrido.</summary>
        public string Descripcion { get; }

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="RegistroAccidente"/>.
        /// </summary>
        public RegistroAccidente(
            DateTime timestampUtc,
            TipoAccidente tipo,
            ReglaDeOro reglaFaltante,
            string descripcion)
        {
            if (string.IsNullOrWhiteSpace(descripcion))
            {
                throw new ArgumentException("La descripción del accidente es obligatoria.", nameof(descripcion));
            }

            TimestampUtc = timestampUtc;
            Tipo = tipo;
            ReglaFaltante = reglaFaltante;
            Descripcion = descripcion;
        }
    }
}
