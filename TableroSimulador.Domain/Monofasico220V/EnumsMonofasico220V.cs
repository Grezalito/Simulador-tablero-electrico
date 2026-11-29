#nullable enable
namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Módulos DIN bipolares del tablero seccional monofásico 220 V ~ 50 Hz (AEA 90364 / IRAM 2183).
    /// </summary>
    public enum ModuloTablero220V
    {
        /// <summary>PIA General C25 — Corte general de entrada 220 V de red.</summary>
        PiaGeneral = 0,

        /// <summary>Interruptor Diferencial ID 40A / 30mA con palanca y botón T Test.</summary>
        Diferencial = 1,

        /// <summary>PIA Seccional C10 — Circuito 1: Iluminación.</summary>
        PiaC1Iluminacion = 2,

        /// <summary>PIA Seccional C16 — Circuito 2: Tomas Generales.</summary>
        PiaC2Tomas = 3,

        /// <summary>PIA Seccional C20 — Circuito 3: Taller / Carga Especial.</summary>
        PiaC3Taller = 4
    }

    /// <summary>
    /// Estado mecánico/eléctrico de la palanca de un módulo DIN.
    /// </summary>
    public enum EstadoLlave220V
    {
        /// <summary>Llave abierta (OFF).</summary>
        Abajo = 0,

        /// <summary>Llave cerrada (ON).</summary>
        Arriba = 1,

        /// <summary>Llave disparada automáticamente por protección o botón Test.</summary>
        Disparada = 2
    }

    /// <summary>
    /// Identificador único de los 21 bornes reales medibles del tablero monofásico (5 módulos x 4 bornes + Barra PE).
    /// </summary>
    public enum BorneMonofasicoId
    {
        PiaGeneral_EntradaL = 0,
        PiaGeneral_EntradaN = 1,
        PiaGeneral_SalidaL = 2,
        PiaGeneral_SalidaN = 3,

        Diferencial_EntradaL = 4,
        Diferencial_EntradaN = 5,
        Diferencial_SalidaL = 6,
        Diferencial_SalidaN = 7,

        PiaC1_EntradaL = 8,
        PiaC1_EntradaN = 9,
        PiaC1_SalidaL = 10,
        PiaC1_SalidaN = 11,

        PiaC2_EntradaL = 12,
        PiaC2_EntradaN = 13,
        PiaC2_SalidaL = 14,
        PiaC2_SalidaN = 15,

        PiaC3_EntradaL = 16,
        PiaC3_EntradaN = 17,
        PiaC3_SalidaL = 18,
        PiaC3_SalidaN = 19,

        BarraPE = 20
    }

    /// <summary>
    /// Falla eléctrica física inyectada en el escenario del tablero 220 V.
    /// </summary>
    public enum TipoFalla220V
    {
        /// <summary>Sin fallas: tablero sano.</summary>
        Ninguna = 0,

        /// <summary>Fuga a tierra (>30 mA) en el circuito C2 (Tomas Generales).</summary>
        FugaTierraC2 = 1,

        /// <summary>Contacto interno de fase abierto en PIA C1 (Iluminación) aunque la palanca esté arriba.</summary>
        TermicaC1Danada = 2
    }

    /// <summary>
    /// Los 3 escenarios prácticos jugables del Módulo 1.
    /// </summary>
    public enum EscenarioMonofasico220V
    {
        /// <summary>Práctica 1: Inspección de tensiones L-N, L-PE, N-PE y prueba real de protecciones (Tablero Sano).</summary>
        Practica1_InspeccionYProtecciones = 0,

        /// <summary>Práctica 2: Disparo del diferencial por fuga a tierra en C2 (Método de descarte).</summary>
        Practica2_FugaTierraC2 = 1,

        /// <summary>Práctica 3: Circuito C1 apagado por térmica dañada + intervención segura con corte y verificación 0 V.</summary>
        Practica3_TermicaC1Danada = 2
    }

    /// <summary>
    /// Escala seleccionada en el multímetro digital industrial.
    /// </summary>
    public enum ModoMultimetro
    {
        Off = 0,
        VoltajeAC = 1,
        Continuidad = 2
    }

    /// <summary>
    /// Las 5 opciones realistas de dictamen técnico para cerrar la orden de trabajo.
    /// </summary>
    public enum DictamenTecnico220V
    {
        TableroSanoYProteccionesVerificadas = 0,
        FugaATierraAisladaEnC2Tomas = 1,
        TermicaC1DanadaReemplazadaConCorteSeguro = 2,
        DiferencialDefectuosoRequiereReemplazo = 3,
        SobrecargaEnCircuitoC3Taller = 4
    }

    /// <summary>
    /// Infracciones técnicas y de seguridad específicas del Módulo 1 (220 V).
    /// </summary>
    public enum TipoInfraccion220V
    {
        IntervencionSinVerificarAusenciaTension = 1,
        MedicionContinuidadConTension = 2,
        RearmeRepetidoDiferencialConFugaActiva = 3,
        ReemplazoModuloSanoCambiapiezas = 4,
        DictamenIncorrecto = 5,
        CircuitoSanoSinServicioAlCierre = 6,
        CircuitoEnFallaConectadoAlCierre = 7
    }

    /// <summary>
    /// Razón diagnóstica explícita de la última interacción o medición en el tablero monofásico 220 V.
    /// </summary>
    public enum RazonDiagnostico220V
    {
        Ninguna = 0,
        ManiobraLlaveNormal = 1,
        DisparoPorFugaTierra = 2,
        DisparoPorBotonTest = 3,
        BotonTestSinTension = 4,
        MedicionNormal = 5,
        TesterApagado = 6,
        FusibleQuemado = 7,
        FusibleReemplazado = 8,
        PuntasDesconectadas = 9,
        IntervencionSegura = 10,
        IntervencionSinVerificarCeroVolts = 11,
        IntervencionCambiapiezas = 12,
        AccidenteElectrocucion = 13
    }
}
