namespace TableroSimulador.Domain.Enums
{
    /// <summary>
    /// Clasificación de infracciones operativas registradas durante la simulación.
    /// </summary>
    public enum TipoInfraccion
    {
        /// <summary>Se intentó ejecutar una regla sin haber completado sus prerrequisitos.</summary>
        AccionFueraDeOrden = 1,

        /// <summary>Se repitió innecesariamente un paso o verificación ya completada.</summary>
        AccionRepetida = 2,

        /// <summary>Se utilizó el detector de tensión con el seccionador principal aún cerrado.</summary>
        MedicionConTensionPresente = 3,

        /// <summary>Se intentó interactuar con las barras puestas a tierra antes de delimitar la zona (Regla 5).</summary>
        InteraccionSinDelimitacion = 4
    }
}
