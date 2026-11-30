namespace TableroSimulador.Domain.Enums
{
    /// <summary>
    /// Tipos de eventos registrados en la línea de tiempo de telemetría de una sesión.
    /// </summary>
    public enum TipoEventoTelemetria
    {
        /// <summary>Inicio del registro de la sesión de entrenamiento.</summary>
        InicioSesion = 1,

        /// <summary>Finalización satisfactoria de una de las 5 Reglas de Oro.</summary>
        PasoCompletado = 2,

        /// <summary>Verificación válida de ausencia de tensión en una fase (L1, L2 o L3).</summary>
        FaseVerificada = 3,

        /// <summary>Detección de retorno inesperado de tensión durante una falla oculta.</summary>
        TensionDetectadaEnFalla = 4,

        /// <summary>Reporte oportuno de condición insegura y detención segura de la maniobra.</summary>
        CondicionInseguraReportada = 5,

        /// <summary>Solicitud de ayuda pedagógica concedida en modo Guiado.</summary>
        AyudaSolicitada = 6,

        /// <summary>Intento de solicitar ayuda rechazado por encontrarse en modo Evaluación.</summary>
        AyudaBloqueada = 7,

        /// <summary>Infracción de secuencia, repetición o medición indebida.</summary>
        Infraccion = 8,

        /// <summary>Accidente eléctrico fatal ocurrido durante la simulación.</summary>
        AccidenteFatal = 9,

        /// <summary>Cierre definitivo de la simulación con resultado evaluado.</summary>
        SimulacionFinalizada = 10
    }
}
