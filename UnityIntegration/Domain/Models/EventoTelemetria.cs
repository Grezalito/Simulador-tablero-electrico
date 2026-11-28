using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Evento cronológico registrado en la línea de tiempo de telemetría de la sesión.
    /// </summary>
    public sealed class EventoTelemetria
    {
        /// <summary>Marca temporal UTC en la que ocurrió el evento.</summary>
        public DateTime TimestampUtc { get; }

        /// <summary>Segundos transcurridos desde el inicio de la sesión hasta este evento.</summary>
        public double SegundosDesdeInicio { get; }

        /// <summary>Categoría del evento registrado.</summary>
        public TipoEventoTelemetria Tipo { get; }

        /// <summary>Regla de Oro vinculada al evento, si aplica.</summary>
        public ReglaDeOro? ReglaRelacionada { get; }

        /// <summary>Detalle descriptivo del evento.</summary>
        public string Detalle { get; }

        /// <summary>
        /// Inicializa una nueva instancia inmutable de <see cref="EventoTelemetria"/>.
        /// </summary>
        public EventoTelemetria(
            DateTime timestampUtc,
            double segundosDesdeInicio,
            TipoEventoTelemetria tipo,
            ReglaDeOro? reglaRelacionada,
            string detalle)
        {
            if (double.IsNaN(segundosDesdeInicio) || double.IsInfinity(segundosDesdeInicio) || segundosDesdeInicio < 0.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(segundosDesdeInicio),
                    "Los segundos desde el inicio no pueden ser negativos ni inválidos.");
            }

            if (!Enum.IsDefined(typeof(TipoEventoTelemetria), tipo))
            {
                throw new ArgumentOutOfRangeException(nameof(tipo), "El tipo de evento de telemetría no es válido.");
            }

            if (reglaRelacionada.HasValue && !Enum.IsDefined(typeof(ReglaDeOro), reglaRelacionada.Value))
            {
                throw new ArgumentOutOfRangeException(nameof(reglaRelacionada), "La regla relacionada no es válida.");
            }

            if (string.IsNullOrWhiteSpace(detalle))
            {
                throw new ArgumentException("El detalle del evento es obligatorio.", nameof(detalle));
            }

            TimestampUtc = timestampUtc;
            SegundosDesdeInicio = segundosDesdeInicio;
            Tipo = tipo;
            ReglaRelacionada = reglaRelacionada;
            Detalle = detalle;
        }
    }
}
