namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Identifica el elemento físico del tablero eléctrico trifásico con el que interactúa el operador.
    /// </summary>
    public enum TipoElementoTablero
    {
        /// <summary>Palanca del seccionador principal (Regla 1).</summary>
        SeccionadorPrincipal = 0,

        /// <summary>Zona de colocación de candado y tarjeta de bloqueo (Regla 2).</summary>
        BloqueoCandado = 1,

        /// <summary>Punto de medición con detector de tensión para la fase L1 (Regla 3).</summary>
        PuntoMedicionL1 = 2,

        /// <summary>Punto de medición con detector de tensión para la fase L2 (Regla 3).</summary>
        PuntoMedicionL2 = 3,

        /// <summary>Punto de medición con detector de tensión para la fase L3 (Regla 3).</summary>
        PuntoMedicionL3 = 4,

        /// <summary>Punto de colocación de pinzas de puesta a tierra y en cortocircuito (Regla 4).</summary>
        PinzasPuestaATierra = 5,

        /// <summary>Zona de colocación de vallado y cartel de delimitación segura (Regla 5).</summary>
        ValladoSeguridad = 6,

        /// <summary>Barras colectoras trifásicas donde se realiza el trabajo eléctrico.</summary>
        BarrasColectoras = 7
    }
}
