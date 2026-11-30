namespace TableroSimulador.Domain.Enums
{
    /// <summary>
    /// Estados globales del ciclo de vida de la simulación de las 5 Reglas de Oro.
    /// </summary>
    public enum EstadoSimulacion
    {
        /// <summary>La simulación fue creada o reiniciada, pero aún no comenzó.</summary>
        NoIniciada = 0,

        /// <summary>La simulación está activa y acepta acciones del operador.</summary>
        EnProgreso = 1,

        /// <summary>Se completaron correctamente las 5 Reglas de Oro en orden.</summary>
        CompletadaConExito = 2,

        /// <summary>Ocurrió un accidente eléctrico fatal que detuvo la simulación inmediatamente.</summary>
        FallidaPorAccidente = 3,

        /// <summary>El operador detectó una condición insegura (ej. retorno de tensión) y detuvo la maniobra a tiempo.</summary>
        DetenidaPorCondicionInsegura = 4
    }
}
