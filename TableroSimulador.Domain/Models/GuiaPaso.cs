using System;
using TableroSimulador.Domain.Enums;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Guía pedagógica y normativa correspondiente a una de las 5 Reglas de Oro.
    /// </summary>
    public sealed class GuiaPaso
    {
        /// <summary>Regla de Oro a la que corresponde esta guía.</summary>
        public ReglaDeOro Regla { get; }

        /// <summary>Título breve del paso operativo.</summary>
        public string Titulo { get; }

        /// <summary>Instrucción operativa concreta para ejecutar en el tablero.</summary>
        public string InstruccionOperativa { get; }

        /// <summary>Fundamento técnico y normativo de seguridad eléctrica.</summary>
        public string FundamentoNormativo { get; }

        /// <summary>Elemento físico objetivo en el tablero eléctrico 3D.</summary>
        public string ElementoObjetivo { get; }

        /// <summary>
        /// Inicializa una nueva instancia inmutable de <see cref="GuiaPaso"/>.
        /// </summary>
        public GuiaPaso(
            ReglaDeOro regla,
            string titulo,
            string instruccionOperativa,
            string fundamentoNormativo,
            string elementoObjetivo)
        {
            if (!Enum.IsDefined(typeof(ReglaDeOro), regla))
            {
                throw new ArgumentOutOfRangeException(nameof(regla), "La regla especificada no es válida.");
            }

            if (string.IsNullOrWhiteSpace(titulo))
            {
                throw new ArgumentException("El título de la guía es obligatorio.", nameof(titulo));
            }

            if (string.IsNullOrWhiteSpace(instruccionOperativa))
            {
                throw new ArgumentException("La instrucción operativa es obligatoria.", nameof(instruccionOperativa));
            }

            if (string.IsNullOrWhiteSpace(fundamentoNormativo))
            {
                throw new ArgumentException("El fundamento normativo es obligatorio.", nameof(fundamentoNormativo));
            }

            if (string.IsNullOrWhiteSpace(elementoObjetivo))
            {
                throw new ArgumentException("El elemento objetivo es obligatorio.", nameof(elementoObjetivo));
            }

            Regla = regla;
            Titulo = titulo;
            InstruccionOperativa = instruccionOperativa;
            FundamentoNormativo = fundamentoNormativo;
            ElementoObjetivo = elementoObjetivo;
        }
    }
}
