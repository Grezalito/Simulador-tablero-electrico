using System;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Resultado devuelto al ejecutar una acción sobre el tablero eléctrico.
    /// </summary>
    public sealed class ResultadoAccion
    {
        /// <summary>Indica si la acción se ejecutó y avanzó correctamente según las reglas.</summary>
        public bool Exito { get; }

        /// <summary>Indica si la acción fue bloqueada porque la simulación no está en progreso.</summary>
        public bool AccionBloqueada { get; }

        /// <summary>Mensaje descriptivo para retroalimentación inmediata en UI o VR.</summary>
        public string Mensaje { get; }

        /// <summary>Infracción registrada si la acción violó la secuencia o fue repetida.</summary>
        public RegistroInfraccion? Infraccion { get; }

        /// <summary>Accidente fatal ocurrido si la acción provocó un contacto eléctrico inseguro.</summary>
        public RegistroAccidente? Accidente { get; }

        private ResultadoAccion(
            bool exito,
            bool accionBloqueada,
            string mensaje,
            RegistroInfraccion? infraccion,
            RegistroAccidente? accidente)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
            {
                throw new ArgumentException("El mensaje del resultado es obligatorio.", nameof(mensaje));
            }

            Exito = exito;
            AccionBloqueada = accionBloqueada;
            Mensaje = mensaje;
            Infraccion = infraccion;
            Accidente = accidente;
        }

        /// <summary>Crea un resultado satisfactorio.</summary>
        public static ResultadoAccion Satisfactorio(string mensaje)
        {
            return new ResultadoAccion(true, false, mensaje, null, null);
        }

        /// <summary>Crea un resultado bloqueado porque la simulación no acepta acciones en su estado actual.</summary>
        public static ResultadoAccion Bloqueado(string mensaje)
        {
            return new ResultadoAccion(false, true, mensaje, null, null);
        }

        /// <summary>Crea un resultado fallido asociado a una infracción de secuencia o repetición.</summary>
        public static ResultadoAccion ConInfraccion(RegistroInfraccion infraccion)
        {
            if (infraccion == null)
            {
                throw new ArgumentNullException(nameof(infraccion));
            }

            return new ResultadoAccion(false, false, infraccion.Descripcion, infraccion, null);
        }

        /// <summary>Crea un resultado crítico asociado a un accidente fatal.</summary>
        public static ResultadoAccion ConAccidente(RegistroAccidente accidente)
        {
            if (accidente == null)
            {
                throw new ArgumentNullException(nameof(accidente));
            }

            return new ResultadoAccion(false, false, accidente.Descripcion, null, accidente);
        }
    }
}
