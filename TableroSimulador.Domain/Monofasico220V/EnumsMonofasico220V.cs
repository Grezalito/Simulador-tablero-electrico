#nullable enable
namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Módulos DIN bipolares del tablero seccional monofásico 220 V ~ 50 Hz (AEA 90364 / IRAM 2183).
    /// </summary>
    public enum ModuloTablero220V
    {
        /// <summary>ITM General C25 — Corte general de entrada 220 V de red.</summary>
        PiaGeneral = 0,

        /// <summary>Disyuntor Diferencial ID 40A / 30mA con palanca y botón Test (T).</summary>
        Diferencial = 1,

        /// <summary>Térmica C1 Iluminación (IUG C10).</summary>
        PiaC1Iluminacion = 2,

        /// <summary>Térmica C2 Tomas (TUG C16).</summary>
        PiaC2Tomas = 3,

        /// <summary>Térmica C3 Taller (TUE C20).</summary>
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

        /// <summary>Llave disparada automáticamente por protección o botón Test (T).</summary>
        Disparada = 2
    }

    /// <summary>
    /// Identificador único de los 21 bornes reales medibles del tablero monofásico (5 módulos x 4 bornes + Bornera PAT / PE).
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

        /// <summary>Fuga a tierra (>30 mA) en el circuito terminal C2 (Tomas TUG C16).</summary>
        FugaTierraC2 = 1,

        /// <summary>Contacto interno de fase abierto en Térmica C1 Iluminación (IUG C10) aunque la palanca esté arriba.</summary>
        TermicaC1Danada = 2,

        /// <summary>Cortocircuito franco entre Fase y Neutro en salida de Térmica C3 Taller (TUE C20).</summary>
        CortocircuitoC3 = 3,

        /// <summary>Conductor Neutro cortado/abierto en salida de Térmica C2 Tomas (TUG C16).</summary>
        NeutroCortadoC2 = 4,

        /// <summary>Sobrecarga térmica sostenida en circuito C2 Tomas (&gt; 16 A) sin cortocircuito ni fuga a tierra.</summary>
        SobrecargaTermicaC2 = 5
    }

    /// <summary>
    /// Los 9 niveles progresivos del Módulo 1 (Nivel 0, Nivel 1, Nivel 1B Obra Completa y Niveles 2 al 7).
    /// </summary>
    public enum EscenarioMonofasico220V
    {
        /// <summary>Nivel 2: Inspección de tensiones L-N, L-PAT, N-PAT y prueba real de protecciones (Tablero Sano).</summary>
        Practica1_InspeccionYProtecciones = 0,

        /// <summary>Nivel 3: Disparo del Disyuntor Diferencial por fuga a tierra en C2 (Método de descarte).</summary>
        Practica2_FugaTierraC2 = 1,

        /// <summary>Nivel 6: Falla oculta en Térmica C1 + intervención segura con corte y verificación de 0 V.</summary>
        Practica3_TermicaC1Danada = 2,

        /// <summary>Nivel 0: Anatomía y Flujo 220 V (Exploración sin falla y sin accidentes bloqueantes).</summary>
        Nivel0_ExploracionYFlujo = 3,

        /// <summary>Nivel 1: Escuela de Multímetro Paso a Paso (V~ 600V y Ω Continuidad segura en 0 V).</summary>
        Nivel1_EscuelaMultimetro = 4,

        /// <summary>Nivel 4: Cortocircuito en C3 Taller (Disparo magnético selectivo de ITM sin caer el Disyuntor).</summary>
        Practica4_CortocircuitoC3 = 5,

        /// <summary>Nivel 5: Neutro cortado/abierto en salida de C2 Tomas (Fase viva 220 V~ respecto a PAT).</summary>
        Practica5_NeutroCortadoC2 = 6,

        /// <summary>Nivel 1B: Desafío de Obra Completa en 3 Etapas (Calibres DIN + Cableado IRAM/AEA + Puesta en marcha).</summary>
        Nivel1B_ArmadoTableroDIN = 7,

        /// <summary>Nivel 7: Sobrecarga térmica en C2 Tomas (&gt; 16 A) vs. Cortocircuito, Pinza Amperométrica y gestión de cargas.</summary>
        Nivel7_SobrecargaYPinzaAmperometrica = 8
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
    /// Opciones realistas de dictamen técnico para cerrar la orden de trabajo.
    /// </summary>
    public enum DictamenTecnico220V
    {
        TableroSanoYProteccionesVerificadas = 0,
        FugaATierraAisladaEnC2Tomas = 1,
        TermicaC1DanadaReemplazadaConCorteSeguro = 2,
        DiferencialDefectuosoRequiereReemplazo = 3,
        CortocircuitoAisladoEnC3Taller = 4,
        NeutroCortadoEnSalidaC2Tomas = 5,
        SobrecargaEnCircuitoC3Taller = 6,
        SobrecargaTermicaEnC2ExcesoConsumo = 7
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
        CircuitoEnFallaConectadoAlCierre = 7,
        CortocircuitoPorCableadoObra = 8,
        BypassProteccionDiferencial = 9,
        CoordinacionTermicaInvalidaConductor = 10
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
        AccidenteElectrocucion = 13,
        DisparoPorCortocircuito = 14,
        IntervencionBloqueadaNivelExploracion = 15,
        ArmadoDinInvalido = 16,
        ArmadoDinAprobado = 17,
        TableroSinArmarBloqueado = 18,
        DisparoPorSobrecargaTermica = 19,
        CortocircuitoPorCableado = 20,
        CableadoObraInvalido = 21,
        CableadoObraAprobado = 22,
        MedicionPinzaAmperometrica = 23
    }

    /// <summary>
    /// Etapas progresivas del Desafío de Obra Completo (Nivel 1B).
    /// </summary>
    public enum EtapaObra1B
    {
        Etapa1_SeleccionYMontajeDin = 0,
        Etapa2_CableadoPuntoAPunto = 1,
        Etapa3_PuestaEnMarcha = 2
    }

    /// <summary>
    /// Calibres nominales (In en Amperes) seleccionables para protecciones termomagnéticas en obra.
    /// </summary>
    public enum CalibreTermica220V
    {
        C10 = 10,
        C16 = 16,
        C20 = 20,
        C25 = 25
    }

    /// <summary>
    /// Código de colores reglamentario para conductores monofásicos según IRAM 2183 / AEA 90364.
    /// </summary>
    public enum ColorConductorIRAM
    {
        MarronFase = 0,
        CelesteNeutro = 1,
        VerdeAmarilloPAT = 2
    }

    /// <summary>
    /// Secciones normalizadas de conductores de cobre unipolares en tableros domiciliarios (AEA 90364-7-770).
    /// </summary>
    public enum SeccionConductorMm2
    {
        Seccion1_5 = 0,
        Seccion2_5 = 1,
        Seccion4_0 = 2
    }

    /// <summary>
    /// Severidad técnica de un hallazgo en la auditoría normativa AEA 90364 / IRAM 2183 del cableado.
    /// </summary>
    public enum SeveridadHallazgoAEA
    {
        Observacion = 0,
        ErrorNormativo = 1,
        CriticoSeguridad = 2
    }

    /// <summary>
    /// Código estructurado de hallazgo de cableado y dimensionado en Obra 1B.
    /// </summary>
    public enum CodigoHallazgoCableadoAEA
    {
        CortocircuitoPorCableado = 1,
        BypassDiferencial = 2,
        CoordinacionTermicaInvalida = 3,
        ColorIramIncorrecto = 4,
        FaltaPuestaATierra = 5,
        CircuitoSinAlimentar = 6,
        CalibreProteccionInadecuado = 7
    }

    /// <summary>
    /// Puntos físicos de conexión en Etapa 2 de cableado interactivo (0..20 equivalen 1:1 a BorneMonofasicoId + 3 bajadas PAT).
    /// </summary>
    public enum PuntoConexionObra220V
    {
        ItmGeneral_EntradaL = 0,
        ItmGeneral_EntradaN = 1,
        ItmGeneral_SalidaL = 2,
        ItmGeneral_SalidaN = 3,

        Disyuntor_EntradaL = 4,
        Disyuntor_EntradaN = 5,
        Disyuntor_SalidaL = 6,
        Disyuntor_SalidaN = 7,

        TermicaC1_EntradaL = 8,
        TermicaC1_EntradaN = 9,
        TermicaC1_SalidaL = 10,
        TermicaC1_SalidaN = 11,

        TermicaC2_EntradaL = 12,
        TermicaC2_EntradaN = 13,
        TermicaC2_SalidaL = 14,
        TermicaC2_SalidaN = 15,

        TermicaC3_EntradaL = 16,
        TermicaC3_EntradaN = 17,
        TermicaC3_SalidaL = 18,
        TermicaC3_SalidaN = 19,

        BorneraPAT = 20,
        SalidaPAT_C1 = 21,
        SalidaPAT_C2 = 22,
        SalidaPAT_C3 = 23
    }

    /// <summary>
    /// Tramos de conductor de Fase (L) abrazables con la Pinza Amperométrica (A~).
    /// </summary>
    public enum PuntoPinza220V
    {
        CabeceraGeneral = 0,
        CircuitoC1 = 1,
        CircuitoC2 = 2,
        CircuitoC3 = 3
    }
}
