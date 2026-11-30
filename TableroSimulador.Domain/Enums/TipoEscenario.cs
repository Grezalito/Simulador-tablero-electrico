namespace TableroSimulador.Domain.Enums
{
    /// <summary>
    /// Escenarios operativos configurables para el tablero eléctrico trifásico.
    /// </summary>
    public enum TipoEscenario
    {
        /// <summary>Operación normal: al abrir el seccionador principal desaparece toda tensión en barras.</summary>
        Estandar = 1,

        /// <summary>Falla oculta: existe un retorno inesperado de tensión en una fase aun con el seccionador abierto.</summary>
        FallaRetornoTension = 2
    }
}
