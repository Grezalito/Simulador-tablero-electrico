using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Reporte consolidado de evaluación de la sesión de simulación.
    /// </summary>
    public sealed class ResultadoEvaluacion
    {
        /// <summary>Estado de la simulación al momento de generar la evaluación.</summary>
        public EstadoSimulacion EstadoFinal { get; }

        /// <summary>Puntaje inicial configurado para la simulación.</summary>
        public int PuntajeInicial { get; }

        /// <summary>Puntaje final obtenido (0 en caso de accidente fatal).</summary>
        public int PuntajeFinal { get; }

        /// <summary>Puntaje mínimo necesario para aprobar.</summary>
        public int PuntajeMinimoAprobacion { get; }

        /// <summary>Indica si el operador aprobó la práctica sin accidentes y alcanzando el puntaje mínimo.</summary>
        public bool EsAprobado { get; }

        /// <summary>Lista de las Reglas de Oro completadas en orden.</summary>
        public IReadOnlyList<ReglaDeOro> PasosCompletados { get; }

        /// <summary>Fases trifásicas verificadas válidamente durante la Regla 3.</summary>
        public IReadOnlyList<FaseElectrica> FasesVerificadas { get; }

        /// <summary>Historial completo de infracciones cometidas durante la sesión.</summary>
        public IReadOnlyList<RegistroInfraccion> Infracciones { get; }

        /// <summary>Detalle del accidente fatal si la simulación finalizó en estado fallido.</summary>
        public RegistroAccidente? Accidente { get; }

        /// <summary>Veredicto final resumido de la evaluación.</summary>
        public string VeredictoFinal { get; }

        /// <summary>
        /// Inicializa una nueva instancia inmutable de <see cref="ResultadoEvaluacion"/>.
        /// </summary>
        public ResultadoEvaluacion(
            EstadoSimulacion estadoFinal,
            int puntajeInicial,
            int puntajeFinal,
            int puntajeMinimoAprobacion,
            IEnumerable<ReglaDeOro> pasosCompletados,
            IEnumerable<FaseElectrica> fasesVerificadas,
            IEnumerable<RegistroInfraccion> infracciones,
            RegistroAccidente? accidente,
            string veredictoFinal)
        {
            if (pasosCompletados == null)
            {
                throw new ArgumentNullException(nameof(pasosCompletados));
            }

            if (fasesVerificadas == null)
            {
                throw new ArgumentNullException(nameof(fasesVerificadas));
            }

            if (infracciones == null)
            {
                throw new ArgumentNullException(nameof(infracciones));
            }

            if (string.IsNullOrWhiteSpace(veredictoFinal))
            {
                throw new ArgumentException("El veredicto final es obligatorio.", nameof(veredictoFinal));
            }

            EstadoFinal = estadoFinal;
            PuntajeInicial = puntajeInicial;
            PuntajeFinal = puntajeFinal;
            PuntajeMinimoAprobacion = puntajeMinimoAprobacion;
            EsAprobado = (estadoFinal == EstadoSimulacion.CompletadaConExito || estadoFinal == EstadoSimulacion.DetenidaPorCondicionInsegura)
                && puntajeFinal >= puntajeMinimoAprobacion;
            PasosCompletados = new ReadOnlyCollection<ReglaDeOro>(new List<ReglaDeOro>(pasosCompletados));
            FasesVerificadas = new ReadOnlyCollection<FaseElectrica>(new List<FaseElectrica>(fasesVerificadas));
            Infracciones = new ReadOnlyCollection<RegistroInfraccion>(new List<RegistroInfraccion>(infracciones));
            Accidente = accidente;
            VeredictoFinal = veredictoFinal;
        }
    }
}
