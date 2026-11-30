namespace TableroSimulador.Domain.Enums
{
    /// <summary>
    /// Modos operativos de la sesión de entrenamiento en el simulador.
    /// </summary>
    public enum ModoSimulacion
    {
        /// <summary>Permite solicitar guías paso a paso y asistencia pedagógica durante la práctica.</summary>
        Guiado = 1,

        /// <summary>Evalúa la autonomía del operador bloqueando la asistencia durante la sesión.</summary>
        Evaluacion = 2
    }
}
