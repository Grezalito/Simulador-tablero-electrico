using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Config
{
    /// <summary>
    /// Configuración inmutable del escenario eléctrico en el que se ejecuta la simulación.
    /// </summary>
    public sealed class ConfiguracionEscenario
    {
        /// <summary>Tipo de escenario eléctrico configurado.</summary>
        public TipoEscenario Tipo { get; }

        /// <summary>Fase afectada por retorno de tensión cuando <see cref="Tipo"/> es <see cref="TipoEscenario.FallaRetornoTension"/>.</summary>
        public FaseElectrica? FaseConRetorno { get; }

        /// <summary>Nombre legible del escenario para UI, reportes y telemetría.</summary>
        public string NombreEscenario { get; }

        /// <summary>Descripción técnica de las condiciones del escenario.</summary>
        public string Descripcion { get; }

        /// <summary>
        /// Inicializa una nueva configuración de escenario validando la coherencia de parámetros.
        /// </summary>
        public ConfiguracionEscenario(
            TipoEscenario tipo,
            FaseElectrica? faseConRetorno,
            string nombreEscenario,
            string descripcion)
        {
            if (!Enum.IsDefined(typeof(TipoEscenario), tipo))
            {
                throw new ArgumentOutOfRangeException(nameof(tipo), "El tipo de escenario especificado no es válido.");
            }

            if (tipo == TipoEscenario.Estandar && faseConRetorno.HasValue)
            {
                throw new ArgumentException(
                    "Un escenario estándar no debe tener una fase con retorno de tensión asignada.",
                    nameof(faseConRetorno));
            }

            if (tipo == TipoEscenario.FallaRetornoTension)
            {
                if (!faseConRetorno.HasValue || !Enum.IsDefined(typeof(FaseElectrica), faseConRetorno.Value))
                {
                    throw new ArgumentException(
                        "Un escenario con falla de retorno requiere una fase eléctrica válida.",
                        nameof(faseConRetorno));
                }
            }

            if (string.IsNullOrWhiteSpace(nombreEscenario))
            {
                throw new ArgumentException("El nombre del escenario es obligatorio.", nameof(nombreEscenario));
            }

            if (string.IsNullOrWhiteSpace(descripcion))
            {
                throw new ArgumentException("La descripción del escenario es obligatoria.", nameof(descripcion));
            }

            Tipo = tipo;
            FaseConRetorno = faseConRetorno;
            NombreEscenario = nombreEscenario;
            Descripcion = descripcion;
        }

        /// <summary>
        /// Crea la configuración estándar sin fallas ocultas de retorno de tensión.
        /// </summary>
        public static ConfiguracionEscenario Estandar()
        {
            return new ConfiguracionEscenario(
                TipoEscenario.Estandar,
                null,
                "Maniobra Estándar",
                "Tablero trifásico en condición nominal: al abrir el seccionador principal se elimina toda tensión en barras.");
        }

        /// <summary>
        /// Crea un escenario de falla oculta con retorno de tensión inesperado en la fase indicada.
        /// </summary>
        public static ConfiguracionEscenario FallaRetornoEnFase(FaseElectrica fase)
        {
            if (!Enum.IsDefined(typeof(FaseElectrica), fase))
            {
                throw new ArgumentOutOfRangeException(nameof(fase), "La fase eléctrica especificada no es válida.");
            }

            return new ConfiguracionEscenario(
                TipoEscenario.FallaRetornoTension,
                fase,
                string.Format("Falla de Retorno en {0}", fase),
                string.Format(
                    "Condición insegura oculta: existe retorno de tensión inesperado en la fase {0} aun con el seccionador principal abierto.",
                    fase));
        }
    }
}
