using System;

namespace TableroSimulador.Domain.Models
{
    /// <summary>
    /// Indicadores normalizados (0 a 100) del desempeño del operario durante la sesión.
    /// </summary>
    public sealed class DimensionesDesempeno
    {
        /// <summary>Desempeño en seguridad crítica y evitación de accidentes eléctricos (0..100).</summary>
        public double SeguridadCritica { get; }

        /// <summary>Cumplimiento estricto del orden de las 5 Reglas de Oro sin infracciones (0..100).</summary>
        public double DisciplinaSecuencia { get; }

        /// <summary>Grado de autonomía operativa sin depender de ayudas pedagógicas (0..100).</summary>
        public double Autonomia { get; }

        /// <summary>Eficiencia temporal respecto al tiempo objetivo de ejecución segura (0..100).</summary>
        public double EficienciaOperativa { get; }

        /// <summary>
        /// Inicializa una instancia inmutable validando el rango 0..100 en las 4 dimensiones.
        /// </summary>
        public DimensionesDesempeno(
            double seguridadCritica,
            double disciplinaSecuencia,
            double autonomia,
            double eficienciaOperativa)
        {
            ValidarPorcentaje(seguridadCritica, nameof(seguridadCritica));
            ValidarPorcentaje(disciplinaSecuencia, nameof(disciplinaSecuencia));
            ValidarPorcentaje(autonomia, nameof(autonomia));
            ValidarPorcentaje(eficienciaOperativa, nameof(eficienciaOperativa));

            SeguridadCritica = seguridadCritica;
            DisciplinaSecuencia = disciplinaSecuencia;
            Autonomia = autonomia;
            EficienciaOperativa = eficienciaOperativa;
        }

        private static void ValidarPorcentaje(double valor, string nombreParametro)
        {
            if (double.IsNaN(valor) || double.IsInfinity(valor) || valor < 0.0 || valor > 100.0)
            {
                throw new ArgumentOutOfRangeException(
                    nombreParametro,
                    "Cada dimensión de desempeño debe estar comprendida entre 0 y 100.");
            }
        }
    }
}
