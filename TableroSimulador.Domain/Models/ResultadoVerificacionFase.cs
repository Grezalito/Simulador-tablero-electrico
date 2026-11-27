using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Resultado de utilizar el detector de tensión sobre una fase específica del tablero trifásico.
    /// </summary>
    public sealed class ResultadoVerificacionFase
    {
        /// <summary>Fase eléctrica medida (L1, L2 o L3).</summary>
        public FaseElectrica Fase { get; }

        /// <summary>Indica si el detector midió presencia de tensión eléctrica en la fase.</summary>
        public bool HayTension { get; }

        /// <summary>Indica si la verificación de ausencia de tensión fue aceptada como válida.</summary>
        public bool VerificacionValida { get; }

        /// <summary>Indica si la medición fue bloqueada porque la simulación no está en progreso.</summary>
        public bool AccionBloqueada { get; }

        /// <summary>Cantidad total de fases válidamente verificadas hasta el momento (0 a 3).</summary>
        public int FasesVerificadasTotales { get; }

        /// <summary>Mensaje descriptivo de la lectura y resultado operativo.</summary>
        public string Mensaje { get; }

        /// <summary>Infracción registrada si la medición ocurrió fuera de orden o repetida.</summary>
        public RegistroInfraccion? Infraccion { get; }

        /// <summary>
        /// Inicializa una nueva instancia de <see cref="ResultadoVerificacionFase"/>.
        /// </summary>
        public ResultadoVerificacionFase(
            FaseElectrica fase,
            bool hayTension,
            bool verificacionValida,
            bool accionBloqueada,
            int fasesVerificadasTotales,
            string mensaje,
            RegistroInfraccion? infraccion = null)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                throw new ArgumentException("El mensaje de verificación es obligatorio.", nameof(mensaje));
            }

            Fase = fase;
            HayTension = hayTension;
            VerificacionValida = verificacionValida;
            AccionBloqueada = accionBloqueada;
            FasesVerificadasTotales = fasesVerificadasTotales;
            Mensaje = mensaje;
            Infraccion = infraccion;
        }
    }
}
