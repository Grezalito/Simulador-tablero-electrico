#nullable enable
using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;

namespace TableroSimulador.Domain.Monofasico220V
{
    /// <summary>
    /// Motor de dominio puro del Módulo 1: Tablero Seccional Monofásico 220 V ~ 50 Hz (AEA 90364 / IRAM 2183).
    /// Gestiona los 7 niveles progresivos (Nivel 0 al 6), topología física real, multímetro digital (V~ y Continuidad con fusible real),
    /// validación positiva en vivo (✓), intervenciones seguras, snapshot unifilar Zero-GC y telemetría JSON v1.0.
    /// </summary>
    public sealed class MotorTableroMonofasico
    {
        private readonly IProveedorTiempo _reloj;
        private readonly EvaluadorElectrico220V _evaluador = new EvaluadorElectrico220V();
        private readonly EvaluadorCorrienteYSobrecarga220V _motorCorriente = new EvaluadorCorrienteYSobrecarga220V();
        private readonly Dictionary<ModuloTablero220V, EstadoLlave220V> _llaves = new Dictionary<ModuloTablero220V, EstadoLlave220V>();
        private readonly Dictionary<ModuloTablero220V, CalibreTermica220V> _calibresSeleccionados = new Dictionary<ModuloTablero220V, CalibreTermica220V>();
        private readonly List<ConexionCable220V> _cablesObra = new List<ConexionCable220V>();
        private readonly HashSet<ModuloTablero220V> _modulosVerificadosCeroVoltsTrasCorte = new HashSet<ModuloTablero220V>();
        private readonly List<RegistroInfraccion> _infracciones = new List<RegistroInfraccion>();
        private readonly List<EventoTelemetria> _lineaDeTiempo = new List<EventoTelemetria>();
        private readonly List<ObjetivoPractica220V> _objetivosActuales = new List<ObjetivoPractica220V>();
        private readonly List<ObjetivoPractica220V> _objetivosRecienCompletados = new List<ObjetivoPractica220V>();
        private readonly EstadoMultimetro _multimetro = new EstadoMultimetro();
        private readonly ModuloTablero220V?[] _slotsArmadoDin = new ModuloTablero220V?[ValidadorArmadoDinAEA.CantidadRanuras];

        private MetadatosSesion _metadatos = new MetadatosSesion(simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico);
        private DateTime _inicioUtc;
        private bool _sesionActiva;
        private bool _fallaReparada;
        private bool _ocurrioAccidenteFatal;
        private RegistroAccidente? _accidente;
        private ResultadoEvaluacion220V? _ultimoResultado;
        private bool _armadoDinValidado = true;
        private int _intentosArmadoDinInvalidos;
        private ResultadoValidacionArmadoDin? _ultimaValidacionArmadoDin;
        private PlantillaValidada220V? _plantillaActiva;

        // Estado Obra Completa 1B (3 Etapas + Cableado Real + Radiografía AI-Ready)
        private EspecificacionObra220V _especificacionObra = EspecificacionObra220V.CrearViviendaGradoMedioAEA();
        private bool _requiereCableadoInteractivo;
        private bool _cableadoObraValidado = true;
        private EtapaObra1B _etapaObra1B = EtapaObra1B.Etapa3_PuestaEnMarcha;
        private int _siguienteIdCable = 1;
        private int _intentosCableadoInvalidos;
        private int _cortocircuitosPorCableado;
        private ResultadoValidacionCableado220V? _ultimaValidacionCableado;

        // Estado Pinza Amperométrica y Nivel 7 (Sobrecarga Térmica)
        private PuntoPinza220V? _puntoPinzaActual;
        private ResultadoPinzaAmperometrica? _ultimaMedicionPinza;
        private bool _midioSobrecargaC2ConPinza;
        private bool _observoDisparoTermicoC2;
        private bool _redujoCargaC2ZonaSegura;
        private bool _verificoC2EstableConPinza;

        // Hitos observados para los 7 niveles
        private bool _bajoGeneralEnNivel0;
        private bool _subioGeneralTrasCorteEnNivel0;
        private bool _proboSelectividadC1EnNivel0;
        private bool _seleccionoModoVoltajeAC;
        private bool _verificoCeroVoltsLadoCargaConGeneralBaja;
        private bool _midioContinuidadConTableroEnCeroVolts;
        private bool _midioFaseNeutro220V;
        private bool _midioFaseTierra220V;
        private bool _midioNeutroTierra0V;
        private bool _proboBotonTestDiferencial;
        private bool _ultimoIntentoBotonTestSinTension;
        private bool _bajoLasTresTermicasTerminales;
        private bool _restablecioDisyuntorEstableEnFugaC2;
        private bool _aplicoMetodoDescarte;
        private int _intentosRearmeSinDescarte;
        private bool _comproboTensionNormalEnC1C2OC3Entrada;
        private bool _verificoComportamientoCortocircuitoC3;
        private bool _midioC2SalidaLContraPAT220V;
        private bool _midioC2SalidaLContraSalidaN0V;
        private bool _midioC2ConNeutroEntrada220V;
        private bool _midioEntradaC1ConTension;
        private bool _midioSalidaC1SinTension;
        private bool _diagnosticoC1ConTester;
        private bool _verificoCeroVoltsAntesDeReemplazar;
        private int _vecesIntervencionSinVerificarCeroVolts;
        private int _vecesCambiapiezas;
        private int _totalMedicionesValidas;
        private int _totalAyudasSolicitadas;
        private int _totalIntentosAyudaBloqueados;
        private bool _emitioDictamenCorrecto;

        public EscenarioMonofasico220V EscenarioActual { get; private set; }
        public TipoFalla220V FallaActiva { get; private set; }
        public ModoSimulacion ModoActual { get; private set; }
        public bool EsNivelConSeguridadActiva => EscenarioActual != EscenarioMonofasico220V.Nivel0_ExploracionYFlujo;
        public bool SesionActiva => _sesionActiva;
        public bool FallaReparada => _fallaReparada;
        public bool OcurrioAccidenteFatal => _ocurrioAccidenteFatal;
        public EstadoMultimetro Multimetro => _multimetro;
        public ResultadoEvaluacion220V? UltimoResultado => _ultimoResultado;
        public IReadOnlyList<ObjetivoPractica220V> ObjetivosActuales => _objetivosActuales;
        public IReadOnlyList<ObjetivoPractica220V> ObjetivosRecienCompletados => _objetivosRecienCompletados;
        public bool CargaC1Activa => _evaluador.CargaC1Activa;
        public bool CargaC2Activa => _evaluador.CargaC2Activa;
        public bool CargaC3Activa => _evaluador.CargaC3Activa;

        public bool BajoGeneralEnNivel0 => _bajoGeneralEnNivel0;
        public bool SubioGeneralTrasCorteEnNivel0 => _subioGeneralTrasCorteEnNivel0;
        public bool ProboSelectividadC1EnNivel0 => _proboSelectividadC1EnNivel0;
        public bool SeleccionoModoVoltajeAC => _seleccionoModoVoltajeAC;
        public bool VerificoCeroVoltsLadoCargaConGeneralBaja => _verificoCeroVoltsLadoCargaConGeneralBaja;
        public bool MidioContinuidadConTableroEnCeroVolts => _midioContinuidadConTableroEnCeroVolts;
        public bool MidioFaseNeutro220V => _midioFaseNeutro220V;
        public bool MidioFaseTierra220V => _midioFaseTierra220V;
        public bool MidioNeutroTierra0V => _midioNeutroTierra0V;
        public bool UltimoIntentoBotonTestSinTension => _ultimoIntentoBotonTestSinTension;
        public bool BajoLasTresTermicasTerminales => _bajoLasTresTermicasTerminales;
        public bool RestablecioDisyuntorEstableEnFugaC2 => _restablecioDisyuntorEstableEnFugaC2;
        public bool AplicoMetodoDescarte => _aplicoMetodoDescarte;
        public int IntentosRearmeSinDescarte => _intentosRearmeSinDescarte;
        public bool ProboBotonTestDiferencial => _proboBotonTestDiferencial;
        public bool ComproboTensionNormalEnC1C2OC3Entrada => _comproboTensionNormalEnC1C2OC3Entrada;
        public bool VerificoComportamientoCortocircuitoC3 => _verificoComportamientoCortocircuitoC3;
        public bool MidioC2SalidaLContraPAT220V => _midioC2SalidaLContraPAT220V;
        public bool MidioC2SalidaLContraSalidaN0V => _midioC2SalidaLContraSalidaN0V;
        public bool MidioC2ConNeutroEntrada220V => _midioC2ConNeutroEntrada220V;
        public bool DiagnosticoNeutroCortadoC2 => _midioC2SalidaLContraPAT220V && _midioC2SalidaLContraSalidaN0V && _midioC2ConNeutroEntrada220V;
        public bool DiagnosticoC1ConTester => _diagnosticoC1ConTester;
        public bool VerificoCeroVoltsAntesDeReemplazar => _verificoCeroVoltsAntesDeReemplazar;
        public int VecesIntervencionSinVerificarCeroVolts => _vecesIntervencionSinVerificarCeroVolts;
        public int VecesCambiapiezas => _vecesCambiapiezas;
        public int TotalPistasSolicitadas => _totalAyudasSolicitadas;
        public int TotalIntentosPistaBloqueados => _totalIntentosAyudaBloqueados;
        public bool EmitioDictamenCorrecto => _emitioDictamenCorrecto;
        public bool RequiereArmadoDin => EscenarioActual == EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN;
        public bool ArmadoDinValidado => _armadoDinValidado;
        public int IntentosArmadoDinInvalidos => _intentosArmadoDinInvalidos;
        public ResultadoValidacionArmadoDin? UltimaValidacionArmadoDin => _ultimaValidacionArmadoDin;
        public bool ModoObraCompleta1BActivo => _requiereCableadoInteractivo;
        public bool CableadoObraValidado => _cableadoObraValidado;
        public EtapaObra1B EtapaObra1BActual => _etapaObra1B;
        public EspecificacionObra220V EspecificacionObraActual => _especificacionObra;
        public IReadOnlyList<ConexionCable220V> CablesObraActuales => _cablesObra;
        public ResultadoValidacionCableado220V? UltimaValidacionCableado => _ultimaValidacionCableado;
        public int IntentosCableadoInvalidos => _intentosCableadoInvalidos;
        public int CortocircuitosPorCableado => _cortocircuitosPorCableado;

        public double CorrienteGeneralAmperes => _motorCorriente.CorrienteGeneralAmperes;
        public double CorrienteDisyuntorAmperes => _motorCorriente.CorrienteDisyuntorAmperes;
        public double CorrienteC1Amperes => _motorCorriente.CorrienteC1Amperes;
        public double CorrienteC2Amperes => _motorCorriente.CorrienteC2Amperes;
        public double CorrienteC3Amperes => _motorCorriente.CorrienteC3Amperes;
        public PuntoPinza220V? PuntoPinzaActual => _puntoPinzaActual;
        public ResultadoPinzaAmperometrica? UltimaMedicionPinza => _ultimaMedicionPinza;
        public bool MidioSobrecargaC2ConPinza => _midioSobrecargaC2ConPinza;
        public bool ObservoDisparoTermicoC2 => _observoDisparoTermicoC2;
        public bool RedujoCargaC2ZonaSegura => _redujoCargaC2ZonaSegura;
        public bool VerificoC2EstableConPinza => _verificoC2EstableConPinza;

        public PlantillaValidada220V? PlantillaActiva => _plantillaActiva;
        public RazonDiagnostico220V UltimaRazonDiagnostico { get; private set; }
        public string UltimoMensajeDiagnostico { get; private set; } = string.Empty;

        public ModuloTablero220V? ObtenerModuloEnSlotDin(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slotsArmadoDin.Length)
            {
                return null;
            }
            return _slotsArmadoDin[slotIndex];
        }

        public bool EstaModuloColocadoEnDin(ModuloTablero220V modulo)
        {
            for (int i = 0; i < _slotsArmadoDin.Length; i++)
            {
                if (_slotsArmadoDin[i].HasValue && _slotsArmadoDin[i]!.Value == modulo)
                {
                    return true;
                }
            }
            return false;
        }

        public string ObtenerNombreEscenarioActual()
        {
            if (_plantillaActiva != null)
            {
                return "[Plantilla:" + _plantillaActiva.Id + "] " + _plantillaActiva.Titulo;
            }
            return CatalogoTextosMonofasico220V.ObtenerNombreEscenario(EscenarioActual);
        }

        public string ObtenerConsignaActual()
        {
            if (_plantillaActiva != null)
            {
                return _plantillaActiva.Titulo.ToUpperInvariant() + " · " + _plantillaActiva.Consigna;
            }
            return CatalogoTextosMonofasico220V.ObtenerOrdenDeTrabajo(EscenarioActual);
        }

        public bool EstaModuloVerificadoCeroVolts(ModuloTablero220V modulo)
        {
            return _modulosVerificadosCeroVoltsTrasCorte.Contains(modulo);
        }

        public double SegundosTranscurridos
        {
            get
            {
                if (!_sesionActiva && _ultimoResultado != null)
                {
                    return _ultimoResultado.ReporteTelemetria.DuracionTotalSegundos;
                }
                if (!_sesionActiva)
                {
                    return 0.0;
                }
                return Math.Max(0.0, (_reloj.UtcNow - _inicioUtc).TotalSeconds);
            }
        }

        public event Action? OnEstadoTableroCambiado;
        public event Action<ModuloTablero220V, EstadoLlave220V, bool>? OnLlaveCambiada;
        public event Action<ResultadoMedicion>? OnMedicionRealizada;
        public event Action<ResultadoMedicion>? OnFusibleQuemado;
        public event Action<ResultadoIntervencion220V>? OnModuloIntervenido;
        public event Action<RegistroAccidente>? OnAccidenteElectrico;
        public event Action<ObjetivoPractica220V>? OnObjetivoCompletado;
        public event Action<ResultadoValidacionArmadoDin>? OnArmadoDinValidado;
        public event Action<EtapaObra1B>? OnEtapaObra1BCambiada;
        public event Action? OnCableadoObraModificado;
        public event Action<ResultadoValidacionCableado220V>? OnCableadoObraValidado;
        public event Action<ResultadoValidacionCableado220V>? OnCortocircuitoPorCableado;
        public event Action<ModuloTablero220V>? OnDisparoPorSobrecargaTermica;
        public event Action<ResultadoPinzaAmperometrica>? OnPinzaMedicionRealizada;
        public event Action<ResultadoEvaluacion220V>? OnSesionFinalizada;

        public MotorTableroMonofasico(IProveedorTiempo? reloj = null)
        {
            _reloj = reloj ?? new ProveedorTiempoSistema();
            InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
            InicializarCalibresPorDefecto();
            EstablecerSlotsCanonicos();
            _evaluador.Evaluar(_llaves, TipoFalla220V.Ninguna, false);
            _motorCorriente.RecalcularCorrientes(_evaluador);
        }

        public void IniciarSesion(
            EscenarioMonofasico220V escenario,
            MetadatosSesion? metadatos = null,
            ModoSimulacion? modoOverride = null)
        {
            IniciarSesionInterna(escenario, metadatos, modoOverride, null);
        }

        /// <summary>
        /// Inicia el Nivel 1B directamente en modo Desafío de Obra Completo en 3 Etapas
        /// (Etapa 1: Calibres y Riel DIN -> Etapa 2: Cableado punto a punto -> Etapa 3: Puesta en marcha + Radiografía AI-Ready).
        /// </summary>
        public void IniciarObraCompleta1B(
            MetadatosSesion? metadatos = null,
            ModoSimulacion? modoOverride = null,
            EspecificacionObra220V? especificacion = null)
        {
            IniciarSesionInterna(EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN, metadatos, modoOverride, null);
            HabilitarCableadoInteractivoObra1B(especificacion);
        }

        /// <summary>
        /// Activa el modo de Obra Completa en 3 Etapas sobre una sesión activa de Nivel 1B.
        /// </summary>
        public void HabilitarCableadoInteractivoObra1B(EspecificacionObra220V? especificacion = null)
        {
            if (!_sesionActiva || !RequiereArmadoDin)
            {
                return;
            }

            _especificacionObra = especificacion ?? EspecificacionObra220V.CrearViviendaGradoMedioAEA();
            _requiereCableadoInteractivo = true;
            _cableadoObraValidado = false;
            _etapaObra1B = _armadoDinValidado
                ? EtapaObra1B.Etapa2_CableadoPuntoAPunto
                : EtapaObra1B.Etapa1_SeleccionYMontajeDin;
            _cablesObra.Clear();
            _siguienteIdCable = 1;
            _ultimaValidacionCableado = null;
            _intentosCableadoInvalidos = 0;
            _cortocircuitosPorCableado = 0;
            InicializarCalibresPorDefecto();

            EvaluadorObjetivos220V.InicializarObjetivos(EscenarioActual, _objetivosActuales, true);
            EvaluarObjetivosYNotificar();
            OnEtapaObra1BCambiada?.Invoke(_etapaObra1B);
            OnEstadoTableroCambiado?.Invoke();
        }

        /// <summary>
        /// Valida e inicia una sesión personalizada a partir de una plantilla JSON institucional.
        /// Nunca lanza excepciones ante plantillas inválidas o nulas.
        /// </summary>
        public ResultadoValidacionPlantilla220V IniciarDesdePlantilla(
            PlantillaEscenario220V? plantilla,
            ModoSimulacion? modoOverride = null,
            MetadatosSesion? metadatos = null)
        {
            ResultadoValidacionPlantilla220V validacion = ValidadorPlantilla220V.Validar(plantilla);
            if (!validacion.EsValida || validacion.PlantillaSanitizada == null)
            {
                return validacion;
            }

            PlantillaValidada220V p = validacion.PlantillaSanitizada;
            ModoSimulacion modoEfectivo = modoOverride ?? p.ModoSugerido;
            string nombreEscenarioPlantilla = "[Plantilla:" + p.Id + "] " + p.Titulo;

            string institucionFinal = p.Institucion;
            if (metadatos != null
                && !string.IsNullOrWhiteSpace(metadatos.InstitucionOEmpresa)
                && !string.Equals(metadatos.InstitucionOEmpresa, "Sin especificar", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(metadatos.InstitucionOEmpresa, "Centro de Capacitación", StringComparison.OrdinalIgnoreCase))
            {
                institucionFinal = metadatos.InstitucionOEmpresa;
            }

            MetadatosSesion metaPlantilla = new MetadatosSesion(
                sesionId: metadatos != null ? metadatos.SesionId : null,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: metadatos != null ? metadatos.NombreOperario : "Operario Anónimo",
                identificadorOperario: metadatos != null ? metadatos.IdentificadorOperario : "SIN-ID",
                institucionOEmpresa: institucionFinal,
                cohorteOCurso: metadatos != null ? metadatos.CohorteOCurso : "General",
                modo: modoEfectivo,
                escenario: nombreEscenarioPlantilla,
                plataforma: metadatos != null ? metadatos.Plataforma : "Desktop",
                versionSimulador: metadatos != null ? metadatos.VersionSimulador : "3.1.0");

            IniciarSesionInterna(p.EscenarioBase, metaPlantilla, modoEfectivo, p);
            return validacion;
        }

        private void IniciarSesionInterna(
            EscenarioMonofasico220V escenario,
            MetadatosSesion? metadatos,
            ModoSimulacion? modoOverride,
            PlantillaValidada220V? plantillaActiva)
        {
            EscenarioActual = escenario;
            _plantillaActiva = plantillaActiva;
            ModoSimulacion modoEfectivo = modoOverride ?? (metadatos != null ? metadatos.Modo : ModoSimulacion.Evaluacion);
            ModoActual = modoEfectivo;

            string nombreEscenario = plantillaActiva != null
                ? "[Plantilla:" + plantillaActiva.Id + "] " + plantillaActiva.Titulo
                : CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario);

            MetadatosSesion baseMeta = metadatos ?? new MetadatosSesion(
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                modo: modoEfectivo,
                escenario: nombreEscenario);

            _metadatos = new MetadatosSesion(
                sesionId: baseMeta.SesionId,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: baseMeta.NombreOperario,
                identificadorOperario: baseMeta.IdentificadorOperario,
                institucionOEmpresa: baseMeta.InstitucionOEmpresa,
                cohorteOCurso: baseMeta.CohorteOCurso,
                modo: modoEfectivo,
                escenario: nombreEscenario,
                plataforma: baseMeta.Plataforma,
                versionSimulador: baseMeta.VersionSimulador);

            _inicioUtc = _reloj.UtcNow;
            _sesionActiva = true;
            _fallaReparada = false;
            _ocurrioAccidenteFatal = false;
            _accidente = null;
            _ultimoResultado = null;
            _intentosArmadoDinInvalidos = 0;
            _ultimaValidacionArmadoDin = null;
            _especificacionObra = EspecificacionObra220V.CrearViviendaGradoMedioAEA();
            _requiereCableadoInteractivo = false;
            _cableadoObraValidado = true;
            _etapaObra1B = EtapaObra1B.Etapa3_PuestaEnMarcha;
            _cablesObra.Clear();
            _siguienteIdCable = 1;
            _intentosCableadoInvalidos = 0;
            _cortocircuitosPorCableado = 0;
            _ultimaValidacionCableado = null;
            InicializarCalibresPorDefecto();

            _puntoPinzaActual = null;
            _ultimaMedicionPinza = null;
            _midioSobrecargaC2ConPinza = false;
            _observoDisparoTermicoC2 = false;
            _redujoCargaC2ZonaSegura = false;
            _verificoC2EstableConPinza = false;

            _modulosVerificadosCeroVoltsTrasCorte.Clear();
            _infracciones.Clear();
            _lineaDeTiempo.Clear();
            _objetivosRecienCompletados.Clear();
            _multimetro.Reiniciar();

            _bajoGeneralEnNivel0 = false;
            _subioGeneralTrasCorteEnNivel0 = false;
            _proboSelectividadC1EnNivel0 = false;
            _seleccionoModoVoltajeAC = false;
            _verificoCeroVoltsLadoCargaConGeneralBaja = false;
            _midioContinuidadConTableroEnCeroVolts = false;
            _midioFaseNeutro220V = false;
            _midioFaseTierra220V = false;
            _midioNeutroTierra0V = false;
            _proboBotonTestDiferencial = false;
            _ultimoIntentoBotonTestSinTension = false;
            _bajoLasTresTermicasTerminales = false;
            _restablecioDisyuntorEstableEnFugaC2 = false;
            _aplicoMetodoDescarte = false;
            _intentosRearmeSinDescarte = 0;
            _comproboTensionNormalEnC1C2OC3Entrada = false;
            _verificoComportamientoCortocircuitoC3 = false;
            _midioC2SalidaLContraPAT220V = false;
            _midioC2SalidaLContraSalidaN0V = false;
            _midioC2ConNeutroEntrada220V = false;
            _midioEntradaC1ConTension = false;
            _midioSalidaC1SinTension = false;
            _diagnosticoC1ConTester = false;
            _verificoCeroVoltsAntesDeReemplazar = false;
            _vecesIntervencionSinVerificarCeroVolts = 0;
            _vecesCambiapiezas = 0;
            _totalMedicionesValidas = 0;
            _totalAyudasSolicitadas = 0;
            _totalIntentosAyudaBloqueados = 0;
            _emitioDictamenCorrecto = false;
            UltimaRazonDiagnostico = RazonDiagnostico220V.Ninguna;
            UltimoMensajeDiagnostico = string.Empty;

            switch (escenario)
            {
                case EscenarioMonofasico220V.Nivel0_ExploracionYFlujo:
                case EscenarioMonofasico220V.Nivel1_EscuelaMultimetro:
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    FallaActiva = TipoFalla220V.Ninguna;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    _armadoDinValidado = true;
                    EstablecerSlotsCanonicos();
                    break;

                case EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN:
                    FallaActiva = TipoFalla220V.Ninguna;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Abajo);
                    _armadoDinValidado = false;
                    _etapaObra1B = EtapaObra1B.Etapa1_SeleccionYMontajeDin;
                    LimpiarSlotsDin();
                    break;

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    FallaActiva = TipoFalla220V.FugaTierraC2;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    _llaves[ModuloTablero220V.Diferencial] = EstadoLlave220V.Disparada;
                    _armadoDinValidado = true;
                    EstablecerSlotsCanonicos();
                    break;

                case EscenarioMonofasico220V.Practica4_CortocircuitoC3:
                    FallaActiva = TipoFalla220V.CortocircuitoC3;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    _llaves[ModuloTablero220V.PiaC3Taller] = EstadoLlave220V.Disparada;
                    _armadoDinValidado = true;
                    EstablecerSlotsCanonicos();
                    break;

                case EscenarioMonofasico220V.Practica5_NeutroCortadoC2:
                    FallaActiva = TipoFalla220V.NeutroCortadoC2;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    _armadoDinValidado = true;
                    EstablecerSlotsCanonicos();
                    break;

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    FallaActiva = TipoFalla220V.TermicaC1Danada;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    _armadoDinValidado = true;
                    EstablecerSlotsCanonicos();
                    break;

                case EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica:
                    FallaActiva = TipoFalla220V.SobrecargaTermicaC2;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    _armadoDinValidado = true;
                    EstablecerSlotsCanonicos();
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(escenario));
            }

            _motorCorriente.InicializarParaEscenario(escenario);
            _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
            _motorCorriente.RecalcularCorrientes(_evaluador);
            EvaluadorObjetivos220V.InicializarObjetivos(escenario, _objetivosActuales, _requiereCableadoInteractivo);

            string detalleInicio = plantillaActiva != null
                ? "Inicio de sesión Módulo 1 por plantilla [" + plantillaActiva.Id + "] '" + plantillaActiva.Titulo + "' (" + plantillaActiva.Institucion + ")."
                : "Inicio de sesión Módulo 1 (" + nombreEscenario + ").";

            RegistrarEvento(TipoEventoTelemetria.InicioSesion, null, detalleInicio);
            OnEstadoTableroCambiado?.Invoke();
        }

        public bool ColocarModuloEnSlotDin(int slotIndex, ModuloTablero220V modulo)
        {
            if (!_sesionActiva || !RequiereArmadoDin || _armadoDinValidado)
            {
                return false;
            }
            if (slotIndex < 0 || slotIndex >= _slotsArmadoDin.Length || !Enum.IsDefined(typeof(ModuloTablero220V), modulo))
            {
                return false;
            }

            // Si el módulo ya estaba en otra ranura, se libera esa posición para evitar duplicados accidentales
            for (int i = 0; i < _slotsArmadoDin.Length; i++)
            {
                if (_slotsArmadoDin[i].HasValue && _slotsArmadoDin[i]!.Value == modulo)
                {
                    _slotsArmadoDin[i] = null;
                }
            }

            _slotsArmadoDin[slotIndex] = modulo;
            _ultimaValidacionArmadoDin = null;
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public bool QuitarModuloDeSlotDin(int slotIndex)
        {
            if (!_sesionActiva || !RequiereArmadoDin || _armadoDinValidado)
            {
                return false;
            }
            if (slotIndex < 0 || slotIndex >= _slotsArmadoDin.Length || !_slotsArmadoDin[slotIndex].HasValue)
            {
                return false;
            }

            _slotsArmadoDin[slotIndex] = null;
            _ultimaValidacionArmadoDin = null;
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public bool IntercambiarSlotsDin(int slotA, int slotB)
        {
            if (!_sesionActiva || !RequiereArmadoDin || _armadoDinValidado)
            {
                return false;
            }
            if (slotA < 0 || slotA >= _slotsArmadoDin.Length || slotB < 0 || slotB >= _slotsArmadoDin.Length || slotA == slotB)
            {
                return false;
            }

            ModuloTablero220V? tmp = _slotsArmadoDin[slotA];
            _slotsArmadoDin[slotA] = _slotsArmadoDin[slotB];
            _slotsArmadoDin[slotB] = tmp;
            _ultimaValidacionArmadoDin = null;
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public ResultadoValidacionArmadoDin ValidarArmadoDinActual()
        {
            return ValidarArmadoDin(_slotsArmadoDin);
        }

        public ResultadoValidacionArmadoDin ValidarArmadoDin(ModuloTablero220V?[]? slots)
        {
            ResultadoValidacionArmadoDin resultado = ValidadorArmadoDinAEA.Validar(slots);
            _ultimaValidacionArmadoDin = resultado;

            if (slots != null && slots.Length == _slotsArmadoDin.Length)
            {
                for (int i = 0; i < _slotsArmadoDin.Length; i++)
                {
                    _slotsArmadoDin[i] = slots[i];
                }
            }

            if (!_sesionActiva)
            {
                return resultado;
            }

            if (resultado.EsValido)
            {
                _armadoDinValidado = true;
                _etapaObra1B = _requiereCableadoInteractivo
                    ? EtapaObra1B.Etapa2_CableadoPuntoAPunto
                    : EtapaObra1B.Etapa3_PuestaEnMarcha;
                UltimaRazonDiagnostico = RazonDiagnostico220V.ArmadoDinAprobado;
                UltimoMensajeDiagnostico = resultado.ResumenTecnico;
                RegistrarEvento(
                    TipoEventoTelemetria.PasoCompletado,
                    ReglaDeOro.CortarFuentesTension,
                    "Armado normativo DIN AEA 90364 aprobado.");
            }
            else
            {
                _intentosArmadoDinInvalidos++;
                UltimaRazonDiagnostico = RazonDiagnostico220V.ArmadoDinInvalido;
                UltimoMensajeDiagnostico = resultado.ResumenTecnico;
                RegistrarEvento(
                    TipoEventoTelemetria.Infraccion,
                    ReglaDeOro.CortarFuentesTension,
                    "Armado DIN fuera de norma AEA 90364: " + resultado.ResumenTecnico);
            }

            EvaluarObjetivosYNotificar();
            OnArmadoDinValidado?.Invoke(resultado);
            if (resultado.EsValido)
            {
                OnEtapaObra1BCambiada?.Invoke(_etapaObra1B);
            }
            OnEstadoTableroCambiado?.Invoke();
            return resultado;
        }

        public CalibreTermica220V ObtenerCalibreSeleccionado(ModuloTablero220V modulo)
        {
            if (_calibresSeleccionados.TryGetValue(modulo, out CalibreTermica220V cal))
            {
                return cal;
            }
            return _especificacionObra.ObtenerCalibreRequerido(modulo);
        }

        public bool SeleccionarCalibreModulo(ModuloTablero220V modulo, CalibreTermica220V calibre)
        {
            if (!_sesionActiva || !RequiereArmadoDin || _armadoDinValidado)
            {
                return false;
            }
            if (modulo == ModuloTablero220V.Diferencial || !Enum.IsDefined(typeof(CalibreTermica220V), calibre))
            {
                return false;
            }

            _calibresSeleccionados[modulo] = calibre;
            _ultimaValidacionArmadoDin = null;
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        /// <summary>
        /// Valida disposición en riel DIN + calibres elegidos contra la ficha de vivienda (AEA 90364-7-770)
        /// y habilita Etapa 2 (Cableado punto a punto).
        /// </summary>
        public ResultadoValidacionArmadoDin ConfirmarMontajeYPasarACableado()
        {
            if (_sesionActiva && RequiereArmadoDin && !_requiereCableadoInteractivo)
            {
                _requiereCableadoInteractivo = true;
                _cableadoObraValidado = false;
                EvaluadorObjetivos220V.InicializarObjetivos(EscenarioActual, _objetivosActuales, true);
            }

            ResultadoValidacionArmadoDin resDin = ValidadorArmadoDinAEA.Validar(_slotsArmadoDin);
            List<string> erroresTotales = new List<string>(resDin.ErroresNormativos);

            ModuloTablero220V[] mods = new ModuloTablero220V[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.PiaC1Iluminacion,
                ModuloTablero220V.PiaC2Tomas,
                ModuloTablero220V.PiaC3Taller
            };

            for (int i = 0; i < mods.Length; i++)
            {
                ModuloTablero220V mod = mods[i];
                CalibreTermica220V req = _especificacionObra.ObtenerCalibreRequerido(mod);
                CalibreTermica220V elegido = ObtenerCalibreSeleccionado(mod);
                if (elegido != req)
                {
                    erroresTotales.Add("Calibre inadecuado en " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(mod)
                        + ": seleccionaste " + elegido + " y la ficha de vivienda AEA 90364-7-770 exige " + req + ".");
                }
            }

            bool aprobado = erroresTotales.Count == 0;
            string resumen = aprobado
                ? "✓ Etapa 1 aprobada (calibres y riel DIN según AEA 90364-7-770). Pasás a Etapa 2: cableado punto a punto."
                : erroresTotales[0];

            ResultadoValidacionArmadoDin finalRes = new ResultadoValidacionArmadoDin(aprobado, erroresTotales, resumen);
            _ultimaValidacionArmadoDin = finalRes;

            if (!_sesionActiva)
            {
                return finalRes;
            }

            if (aprobado)
            {
                _armadoDinValidado = true;
                _cableadoObraValidado = false;
                _etapaObra1B = EtapaObra1B.Etapa2_CableadoPuntoAPunto;
                UltimaRazonDiagnostico = RazonDiagnostico220V.ArmadoDinAprobado;
                UltimoMensajeDiagnostico = resumen;
                RegistrarEvento(TipoEventoTelemetria.PasoCompletado, ReglaDeOro.CortarFuentesTension, "Etapa 1 Obra 1B aprobada: calibres y riel DIN AEA 90364.");
            }
            else
            {
                _intentosArmadoDinInvalidos++;
                UltimaRazonDiagnostico = RazonDiagnostico220V.ArmadoDinInvalido;
                UltimoMensajeDiagnostico = resumen;
                RegistrarEvento(TipoEventoTelemetria.Infraccion, ReglaDeOro.CortarFuentesTension, "Etapa 1 Obra 1B rechazada: " + resumen);
            }

            EvaluarObjetivosYNotificar();
            OnArmadoDinValidado?.Invoke(finalRes);
            if (aprobado)
            {
                OnEtapaObra1BCambiada?.Invoke(_etapaObra1B);
            }
            OnEstadoTableroCambiado?.Invoke();
            return finalRes;
        }

        public bool AgregarCable(
            BorneMonofasicoId origen,
            BorneMonofasicoId destino,
            ColorConductorIRAM color,
            SeccionConductorMm2 seccion)
        {
            return AgregarCable((PuntoConexionObra220V)(int)origen, (PuntoConexionObra220V)(int)destino, color, seccion);
        }

        public bool AgregarCable(
            PuntoConexionObra220V origen,
            PuntoConexionObra220V destino,
            ColorConductorIRAM color,
            SeccionConductorMm2 seccion)
        {
            if (!_sesionActiva || !RequiereArmadoDin || !_armadoDinValidado || !_requiereCableadoInteractivo || _cableadoObraValidado)
            {
                return false;
            }
            if (origen == destino)
            {
                return false;
            }
            if (!Enum.IsDefined(typeof(PuntoConexionObra220V), origen)
                || !Enum.IsDefined(typeof(PuntoConexionObra220V), destino)
                || !Enum.IsDefined(typeof(ColorConductorIRAM), color)
                || !Enum.IsDefined(typeof(SeccionConductorMm2), seccion))
            {
                return false;
            }

            for (int i = 0; i < _cablesObra.Count; i++)
            {
                ConexionCable220V ex = _cablesObra[i];
                if ((ex.Origen == origen && ex.Destino == destino) || (ex.Origen == destino && ex.Destino == origen))
                {
                    return false;
                }
            }

            _cablesObra.Add(new ConexionCable220V(_siguienteIdCable++, origen, destino, color, seccion));
            _ultimaValidacionCableado = null;
            OnCableadoObraModificado?.Invoke();
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public bool QuitarUltimoCable()
        {
            if (!_sesionActiva || !_requiereCableadoInteractivo || _cableadoObraValidado || _cablesObra.Count == 0)
            {
                return false;
            }

            _cablesObra.RemoveAt(_cablesObra.Count - 1);
            _ultimaValidacionCableado = null;
            OnCableadoObraModificado?.Invoke();
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public bool QuitarCable(int cableId)
        {
            if (!_sesionActiva || !_requiereCableadoInteractivo || _cableadoObraValidado)
            {
                return false;
            }

            for (int i = 0; i < _cablesObra.Count; i++)
            {
                if (_cablesObra[i].Id == cableId)
                {
                    _cablesObra.RemoveAt(i);
                    _ultimaValidacionCableado = null;
                    OnCableadoObraModificado?.Invoke();
                    OnEstadoTableroCambiado?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public void VaciarCablesObra()
        {
            if (!_sesionActiva || !_requiereCableadoInteractivo || _cableadoObraValidado)
            {
                return;
            }

            _cablesObra.Clear();
            _ultimaValidacionCableado = null;
            OnCableadoObraModificado?.Invoke();
            OnEstadoTableroCambiado?.Invoke();
        }

        /// <summary>
        /// Carga el cableado normativo canónico completo (útil para pruebas automatizadas).
        /// </summary>
        public void CompletarCableadoNormativoParaPrueba()
        {
            if (!_sesionActiva || !RequiereArmadoDin || !_armadoDinValidado)
            {
                return;
            }

            if (!_requiereCableadoInteractivo)
            {
                _requiereCableadoInteractivo = true;
                _cableadoObraValidado = false;
                _etapaObra1B = EtapaObra1B.Etapa2_CableadoPuntoAPunto;
                EvaluadorObjetivos220V.InicializarObjetivos(EscenarioActual, _objetivosActuales, true);
            }

            _cablesObra.Clear();
            List<ConexionCable220V> canon = ValidadorCableadoAEA.CrearCableadoNormativoCanonico();
            for (int i = 0; i < canon.Count; i++)
            {
                _cablesObra.Add(canon[i]);
            }
            _siguienteIdCable = canon.Count + 1;
            _ultimaValidacionCableado = null;
            OnCableadoObraModificado?.Invoke();
            OnEstadoTableroCambiado?.Invoke();
        }

        public ResultadoValidacionCableado220V EnergizarYProbarObra()
        {
            return ValidarCableadoObra();
        }

        public ResultadoValidacionCableado220V ValidarCableadoObra()
        {
            ResultadoValidacionCableado220V res = ValidadorCableadoAEA.Evaluar(_cablesObra, _especificacionObra, _calibresSeleccionados);
            _ultimaValidacionCableado = res;

            if (!_sesionActiva)
            {
                return res;
            }

            if (res.HayCortocircuito)
            {
                _cortocircuitosPorCableado++;
                _intentosCableadoInvalidos++;
                ModuloTablero220V disparado = res.ModuloDisparadoPorCorto ?? ModuloTablero220V.PiaGeneral;
                _llaves[disparado] = EstadoLlave220V.Disparada;
                UltimaRazonDiagnostico = RazonDiagnostico220V.CortocircuitoPorCableado;
                UltimoMensajeDiagnostico = res.ResumenTecnico;

                RegistrarInfraccion(
                    TipoInfraccion220V.CortocircuitoPorCableadoObra,
                    ReglaDeOro.CortarFuentesTension,
                    TipoInfraccion.AccionFueraDeOrden,
                    25,
                    res.ResumenTecnico);

                OnCortocircuitoPorCableado?.Invoke(res);
                OnLlaveCambiada?.Invoke(disparado, EstadoLlave220V.Disparada, true);
                OnCableadoObraValidado?.Invoke(res);
                OnEstadoTableroCambiado?.Invoke();
                return res;
            }

            if (!res.EsNormativamenteAprobado)
            {
                _intentosCableadoInvalidos++;
                UltimaRazonDiagnostico = RazonDiagnostico220V.CableadoObraInvalido;
                UltimoMensajeDiagnostico = res.ResumenTecnico;

                if (res.TieneBypassDiferencial)
                {
                    RegistrarInfraccion(
                        TipoInfraccion220V.BypassProteccionDiferencial,
                        ReglaDeOro.CortarFuentesTension,
                        TipoInfraccion.AccionFueraDeOrden,
                        30,
                        "Bypass del Disyuntor Diferencial detectado en cableado de Obra 1B.");
                }
                else
                {
                    RegistrarEvento(TipoEventoTelemetria.Infraccion, null, "Observación normativa en cableado Obra 1B: " + res.ResumenTecnico);
                }

                OnCableadoObraValidado?.Invoke(res);
                OnEstadoTableroCambiado?.Invoke();
                return res;
            }

            // Aprobado normativamente -> Etapa 3 (Puesta en Marcha Real)
            _cableadoObraValidado = true;
            _etapaObra1B = EtapaObra1B.Etapa3_PuestaEnMarcha;
            InicializarDiccionarioLlaves(EstadoLlave220V.Abajo);
            _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
            _motorCorriente.RecalcularCorrientes(_evaluador);
            UltimaRazonDiagnostico = RazonDiagnostico220V.CableadoObraAprobado;
            UltimoMensajeDiagnostico = res.ResumenTecnico;

            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                ReglaDeOro.CortarFuentesTension,
                "Etapa 2 Obra 1B aprobada: cableado normativo AEA 90364 / IRAM 2183 verificado.");

            EvaluarObjetivosYNotificar();
            OnCableadoObraValidado?.Invoke(res);
            OnEtapaObra1BCambiada?.Invoke(_etapaObra1B);
            OnEstadoTableroCambiado?.Invoke();
            return res;
        }

        public RadiografiaObra220V GenerarRadiografiaObra()
        {
            ResultadoValidacionCableado220V evalCable = _ultimaValidacionCableado
                ?? ValidadorCableadoAEA.Evaluar(_cablesObra, _especificacionObra, _calibresSeleccionados);

            List<SlotMontadoRadiografia> slots = new List<SlotMontadoRadiografia>(ValidadorArmadoDinAEA.CantidadRanuras);
            for (int i = 0; i < _slotsArmadoDin.Length; i++)
            {
                ModuloTablero220V? mod = _slotsArmadoDin[i];
                if (!mod.HasValue)
                {
                    slots.Add(new SlotMontadoRadiografia(i + 1, "VACIO", "Ranura libre", "N/A"));
                }
                else
                {
                    string calibreTxt = mod.Value == ModuloTablero220V.Diferencial
                        ? "ID 40A / 30mA"
                        : ObtenerCalibreSeleccionado(mod.Value).ToString();
                    slots.Add(new SlotMontadoRadiografia(
                        i + 1,
                        ValidadorCableadoAEA.ObtenerCodigoModuloArgentino(mod.Value),
                        CatalogoTextosMonofasico220V.ObtenerNombreModulo(mod.Value),
                        calibreTxt));
                }
            }

            List<CableTendidoRadiografia> cablesDto = new List<CableTendidoRadiografia>(_cablesObra.Count);
            for (int i = 0; i < _cablesObra.Count; i++)
            {
                ConexionCable220V c = _cablesObra[i];
                cablesDto.Add(new CableTendidoRadiografia(
                    c.Id,
                    ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(c.Origen),
                    ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(c.Destino),
                    ValidadorCableadoAEA.ObtenerEtiquetaColorIRAM(c.Color),
                    ValidadorCableadoAEA.ObtenerSeccionMm2(c.Seccion),
                    ValidadorCableadoAEA.ObtenerCorrienteAdmisible(c.Seccion)));
            }

            ResultadoElectricoRadiografia resElec = new ResultadoElectricoRadiografia(
                evalCable.EsNormativamenteAprobado,
                evalCable.HayCortocircuito,
                evalCable.ModuloDisparadoPorCorto.HasValue
                    ? ValidadorCableadoAEA.ObtenerCodigoModuloArgentino(evalCable.ModuloDisparadoPorCorto.Value)
                    : null,
                evalCable.TieneBypassDiferencial,
                evalCable.TienePuestaATierraCompleta,
                evalCable.CircuitosEnergizados[0],
                evalCable.CircuitosEnergizados[1],
                evalCable.CircuitosEnergizados[2],
                evalCable.CircuitosProtegidosPorDiferencial[0],
                evalCable.CircuitosProtegidosPorDiferencial[1],
                evalCable.CircuitosProtegidosPorDiferencial[2]);

            int puntajeEst = 100
                - (_armadoDinValidado ? 0 : 30)
                - (_cableadoObraValidado ? 0 : 40)
                - (_proboBotonTestDiferencial ? 0 : 10)
                - Math.Min(20, _intentosArmadoDinInvalidos * 5)
                - Math.Min(30, _cortocircuitosPorCableado * 15)
                - Math.Min(20, _intentosCableadoInvalidos * 5);
            if (puntajeEst < 0) puntajeEst = 0;

            ResumenCompetenciasObra comp = new ResumenCompetenciasObra(
                _armadoDinValidado,
                _cableadoObraValidado,
                _proboBotonTestDiferencial,
                _intentosArmadoDinInvalidos,
                _intentosCableadoInvalidos,
                _cortocircuitosPorCableado,
                _cablesObra.Count,
                puntajeEst);

            return new RadiografiaObra220V(
                _reloj.UtcNow,
                _especificacionObra,
                slots,
                cablesDto,
                resElec,
                evalCable.HallazgosAEA,
                comp);
        }

        public string ExportarRadiografiaObraJson(bool indentado = true)
        {
            return SerializadorRadiografiaObraJson.Serializar(GenerarRadiografiaObra(), indentado);
        }

        public EstadoLlave220V ObtenerEstadoLlave(ModuloTablero220V modulo)
        {
            return _llaves[modulo];
        }

        public EstadoElectricoBorne ObtenerEstadoBorne(BorneMonofasicoId borne)
        {
            return _evaluador.ObtenerEstadoBorne(borne);
        }

        /// <summary>
        /// Devuelve una instantánea Zero-GC (struct) del estado del esquema unifilar AEA y Flujo 220 V.
        /// </summary>
        public EstadoUnifilar220V ObtenerEstadoUnifilar()
        {
            EstadoUnifilar220V estado = new EstadoUnifilar220V();
            estado.AcometidaEnergizada = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.PiaGeneral_EntradaL).TieneFase;
            estado.EstadoItmGeneral = _llaves[ModuloTablero220V.PiaGeneral];
            estado.TramoGeneralADisyuntorEnergizado = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaL).TieneFase;
            estado.EstadoDisyuntor = _llaves[ModuloTablero220V.Diferencial];
            estado.BarraDistribucionEnergizada = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_SalidaL).TieneFase;
            estado.EstadoTermicaC1 = _llaves[ModuloTablero220V.PiaC1Iluminacion];
            estado.EstadoTermicaC2 = _llaves[ModuloTablero220V.PiaC2Tomas];
            estado.EstadoTermicaC3 = _llaves[ModuloTablero220V.PiaC3Taller];
            estado.SalidaFaseC1Energizada = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaL).TieneFase;
            estado.SalidaFaseC2Energizada = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.PiaC2_SalidaL).TieneFase;
            estado.SalidaFaseC3Energizada = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.PiaC3_SalidaL).TieneFase;
            estado.SalidaNeutroC2Abierta = FallaActiva == TipoFalla220V.NeutroCortadoC2 && !_fallaReparada;
            estado.CargaC1Activa = _evaluador.CargaC1Activa;
            estado.CargaC2Activa = _evaluador.CargaC2Activa;
            estado.CargaC3Activa = _evaluador.CargaC3Activa;
            estado.CorrienteGeneralA = _motorCorriente.CorrienteGeneralAmperes;
            estado.CorrienteC1A = _motorCorriente.CorrienteC1Amperes;
            estado.CorrienteC2A = _motorCorriente.CorrienteC2Amperes;
            estado.CorrienteC3A = _motorCorriente.CorrienteC3Amperes;
            estado.CargaTermicaC2 = _motorCorriente.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC2Tomas).CargaTermica;
            return estado;
        }

        public bool EstaArtefactoEncendido(int indiceArtefacto)
        {
            return _motorCorriente.EstaArtefactoEncendido(indiceArtefacto);
        }

        public bool AlternarArtefacto(int indiceArtefacto)
        {
            bool nuevo = !_motorCorriente.EstaArtefactoEncendido(indiceArtefacto);
            return CambiarEstadoArtefacto(indiceArtefacto, nuevo);
        }

        public bool CambiarEstadoArtefacto(int indiceArtefacto, bool encendido)
        {
            if (!_sesionActiva)
            {
                return false;
            }

            if (!_motorCorriente.EstablecerArtefacto(indiceArtefacto, encendido))
            {
                return false;
            }

            _motorCorriente.RecalcularCorrientes(_evaluador);

            if (EscenarioActual == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica)
            {
                double sumaC2 = _motorCorriente.ObtenerSumaCorrienteConectadaCircuito(ModuloTablero220V.PiaC2Tomas);
                if (sumaC2 <= CatalogoCargas220V.ObtenerCorrienteNominalProteccion(ModuloTablero220V.PiaC2Tomas) + 1e-6)
                {
                    _redujoCargaC2ZonaSegura = true;
                }
            }

            ArtefactoDomiciliario220V art = CatalogoCargas220V.Artefactos[indiceArtefacto];
            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                null,
                "Artefacto '" + art.Nombre + "' -> " + (encendido ? "ENCENDIDO" : "APAGADO")
                    + " (I_C2=" + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(_motorCorriente.CorrienteC2Amperes) + ").");

            if (_puntoPinzaActual.HasValue)
            {
                _ultimaMedicionPinza = _motorCorriente.MedirConPinza(_puntoPinzaActual.Value);
            }

            EvaluarObjetivosYNotificar();
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public EstadoCargaCircuito220V ObtenerEstadoCargaCircuito(ModuloTablero220V circuito)
        {
            return _motorCorriente.ObtenerEstadoCargaCircuito(circuito);
        }

        public EstadoTermicoCircuito220V ObtenerEstadoTermicoCircuito(ModuloTablero220V circuito)
        {
            return _motorCorriente.ObtenerEstadoTermicoCircuito(circuito);
        }

        /// <summary>
        /// Avanza la simulación térmica progresiva de sobrecarga (Zero-GC en el camino normal sin disparo).
        /// Devuelve true si se produjo un disparo térmico progresivo en alguna térmica terminal.
        /// </summary>
        public bool AvanzarTiempo(float deltaSegundos)
        {
            if (!_sesionActiva || deltaSegundos <= 0f)
            {
                return false;
            }

            if (RequiereArmadoDin && (!_armadoDinValidado || (_requiereCableadoInteractivo && !_cableadoObraValidado)))
            {
                return false;
            }

            bool disparo = _motorCorriente.AvanzarTiempo(deltaSegundos, _llaves, _evaluador, out ModuloTablero220V? moduloDisparado);
            if (!disparo || !moduloDisparado.HasValue)
            {
                return false;
            }

            // Re-evaluar con la falla real del escenario para mantener invariantes intactos
            _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
            _motorCorriente.RecalcularCorrientes(_evaluador);

            ModuloTablero220V mod = moduloDisparado.Value;
            UltimaRazonDiagnostico = RazonDiagnostico220V.DisparoPorSobrecargaTermica;
            UltimoMensajeDiagnostico = "¡DISPARO TÉRMICO POR SOBRECARGA EN "
                + CatalogoTextosMonofasico220V.ObtenerNombreModulo(mod)
                + "! El consumo superó el calibre nominal (el Disyuntor permanece arriba).";

            if (mod == ModuloTablero220V.PiaC2Tomas
                && _llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba)
            {
                _observoDisparoTermicoC2 = true;
            }

            if (_puntoPinzaActual.HasValue)
            {
                _ultimaMedicionPinza = _motorCorriente.MedirConPinza(_puntoPinzaActual.Value);
            }

            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                null,
                "Disparo térmico progresivo por sobrecarga en " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(mod) + ".");

            EvaluarObjetivosYNotificar();
            OnDisparoPorSobrecargaTermica?.Invoke(mod);
            OnLlaveCambiada?.Invoke(mod, EstadoLlave220V.Disparada, true);
            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public ResultadoPinzaAmperometrica MedirCorrientePinza(PuntoPinza220V punto)
        {
            _puntoPinzaActual = punto;
            ResultadoPinzaAmperometrica res = _motorCorriente.MedirConPinza(punto);
            _ultimaMedicionPinza = res;

            if (_sesionActiva)
            {
                _totalMedicionesValidas++;
                UltimaRazonDiagnostico = RazonDiagnostico220V.MedicionPinzaAmperometrica;
                UltimoMensajeDiagnostico = "PINZA A~: " + res.TextoDisplay + " — " + res.DescripcionTecnica;

                if (punto == PuntoPinza220V.CircuitoC2)
                {
                    if (res.EnSobrecarga)
                    {
                        _midioSobrecargaC2ConPinza = true;
                    }
                    else if (_redujoCargaC2ZonaSegura && CargaC1Activa && CargaC2Activa && CargaC3Activa)
                    {
                        _verificoC2EstableConPinza = true;
                    }
                }

                RegistrarEvento(
                    TipoEventoTelemetria.FaseVerificada,
                    null,
                    "Medición Pinza A~ [" + res.NombreTramo + "] = " + res.TextoDisplay);

                EvaluarObjetivosYNotificar();
                OnPinzaMedicionRealizada?.Invoke(res);
                OnEstadoTableroCambiado?.Invoke();
            }

            return res;
        }

        public void SoltarPinzaAmperometrica()
        {
            _puntoPinzaActual = null;
            _ultimaMedicionPinza = null;
            OnEstadoTableroCambiado?.Invoke();
        }

        public bool AlternarLlave(ModuloTablero220V modulo)
        {
            EstadoLlave220V actual = _llaves[modulo];
            EstadoLlave220V objetivo = actual == EstadoLlave220V.Arriba
                ? EstadoLlave220V.Abajo
                : EstadoLlave220V.Arriba;

            return CambiarEstadoLlave(modulo, objetivo);
        }

        /// <summary>
        /// Cambia el estado de una llave DIN y re-evalúa inmediatamente la red eléctrica real.
        /// Devuelve <c>true</c> si se produjo un disparo automático (Disyuntor por fuga o Térmica C3 por cortocircuito).
        /// </summary>
        public bool CambiarEstadoLlave(ModuloTablero220V modulo, EstadoLlave220V nuevoEstado)
        {
            if (!_sesionActiva)
            {
                return false;
            }

            if (RequiereArmadoDin && !_armadoDinValidado)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.TableroSinArmarBloqueado;
                UltimoMensajeDiagnostico = "Completá y validá primero el armado normativo en el riel DIN (AEA 90364) antes de energizar las llaves.";
                OnEstadoTableroCambiado?.Invoke();
                return false;
            }

            if (RequiereArmadoDin && _requiereCableadoInteractivo && !_cableadoObraValidado)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.CableadoObraInvalido;
                UltimoMensajeDiagnostico = "Completá y aprobá primero el cableado normativo AEA 90364 en Etapa 2 antes de energizar las llaves.";
                OnEstadoTableroCambiado?.Invoke();
                return false;
            }

            if (nuevoEstado == EstadoLlave220V.Disparada)
            {
                throw new ArgumentException("Un operario no puede poner manualmente una llave en estado Disparada.", nameof(nuevoEstado));
            }

            bool todasSeccionalesArribaAntes =
                _llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Arriba
                && _llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Arriba
                && _llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Arriba;

            bool todasSeccionalesAbajoAntes =
                _llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Abajo
                && _llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Abajo
                && _llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Abajo;

            _llaves[modulo] = nuevoEstado;
            if (nuevoEstado == EstadoLlave220V.Arriba)
            {
                _motorCorriente.NotificarLlaveSubida(modulo);
            }

            // Si vuelve a energizar ITM General o Disyuntor, debe volver a verificar 0 V antes de intervenir
            if ((modulo == ModuloTablero220V.PiaGeneral || modulo == ModuloTablero220V.Diferencial)
                && nuevoEstado == EstadoLlave220V.Arriba)
            {
                _modulosVerificadosCeroVoltsTrasCorte.Clear();
            }

            bool disparoAutomatico = _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
            _motorCorriente.RecalcularCorrientes(_evaluador);
            if (_puntoPinzaActual.HasValue)
            {
                _ultimaMedicionPinza = _motorCorriente.MedirConPinza(_puntoPinzaActual.Value);
            }
            bool disparoDiferencial = _evaluador.UltimoDisparoDiferencial;
            bool disparoCortoC3 = _evaluador.UltimoDisparoCortocircuitoC3;

            if (disparoDiferencial)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.DisparoPorFugaTierra;
                UltimoMensajeDiagnostico = "¡DISPARO DEL DISYUNTOR DIFERENCIAL! Fuga a tierra detectada en un circuito terminal energizado.";
            }
            else if (disparoCortoC3)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.DisparoPorCortocircuito;
                UltimoMensajeDiagnostico = "¡DISPARO MAGNÉTICO EN TÉRMICA C3! Cortocircuito franco en Taller (el Disyuntor permanece arriba).";
                _verificoComportamientoCortocircuitoC3 = true;
            }
            else
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.ManiobraLlaveNormal;
                if (modulo == ModuloTablero220V.PiaGeneral)
                {
                    UltimoMensajeDiagnostico = nuevoEstado == EstadoLlave220V.Arriba
                        ? "ITM General C25: ENERGIZADA (220 V en lado carga)"
                        : "ITM General C25: DESENERGIZADA (0 V en lado carga)";
                }
                else
                {
                    UltimoMensajeDiagnostico = CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                        + ": " + (nuevoEstado == EstadoLlave220V.Arriba ? "ENERGIZADO (ON)" : "DESENERGIZADO (OFF)");
                }
            }

            string detalleDisparo = disparoDiferencial
                ? " (DISPARO AUTOMÁTICO DISYUNTOR >30mA)"
                : (disparoCortoC3 ? " (DISPARO MAGNÉTICO CORTOCIRCUITO TÉRMICA C3)" : string.Empty);

            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                null,
                "Maniobra " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo) + " -> " + _llaves[modulo] + detalleDisparo);

            // Hitos de Nivel 0 (Anatomía y Flujo 220 V)
            if (EscenarioActual == EscenarioMonofasico220V.Nivel0_ExploracionYFlujo)
            {
                if (modulo == ModuloTablero220V.PiaGeneral && nuevoEstado == EstadoLlave220V.Abajo
                    && !CargaC1Activa && !CargaC2Activa && !CargaC3Activa)
                {
                    _bajoGeneralEnNivel0 = true;
                }
                else if (modulo == ModuloTablero220V.PiaGeneral && nuevoEstado == EstadoLlave220V.Arriba
                    && _bajoGeneralEnNivel0 && CargaC1Activa && CargaC2Activa && CargaC3Activa)
                {
                    _subioGeneralTrasCorteEnNivel0 = true;
                }

                if (modulo == ModuloTablero220V.PiaC1Iluminacion && nuevoEstado == EstadoLlave220V.Abajo
                    && !CargaC1Activa && CargaC2Activa && CargaC3Activa)
                {
                    _proboSelectividadC1EnNivel0 = true;
                }
            }

            // Seguimiento de método de descarte en Nivel 3 (Fuga a tierra en C2)
            if (EscenarioActual == EscenarioMonofasico220V.Practica2_FugaTierraC2)
            {
                bool todasAbajoAhora =
                    _llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Abajo
                    && _llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Abajo
                    && _llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Abajo;

                if (todasAbajoAhora)
                {
                    _bajoLasTresTermicasTerminales = true;
                }

                if (modulo == ModuloTablero220V.Diferencial && nuevoEstado == EstadoLlave220V.Arriba)
                {
                    if (disparoDiferencial && todasSeccionalesArribaAntes)
                    {
                        _intentosRearmeSinDescarte++;
                        RegistrarInfraccion(
                            TipoInfraccion220V.RearmeRepetidoDiferencialConFugaActiva,
                            ReglaDeOro.CortarFuentesTension,
                            TipoInfraccion.AccionFueraDeOrden,
                            15,
                            "Intento de restablecer el Disyuntor con las 3 térmicas terminales arriba; aplicá descarte bajando C1, C2 y C3 primero.");
                    }
                    else if (!disparoDiferencial && (todasSeccionalesAbajoAntes || _llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Abajo))
                    {
                        _aplicoMetodoDescarte = true;
                        _restablecioDisyuntorEstableEnFugaC2 = true;
                    }
                }
            }

            EvaluarObjetivosYNotificar();

            OnLlaveCambiada?.Invoke(modulo, _llaves[modulo], disparoAutomatico);
            if (disparoDiferencial && modulo != ModuloTablero220V.Diferencial)
            {
                OnLlaveCambiada?.Invoke(ModuloTablero220V.Diferencial, EstadoLlave220V.Disparada, true);
            }
            if (disparoCortoC3 && modulo != ModuloTablero220V.PiaC3Taller)
            {
                OnLlaveCambiada?.Invoke(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Disparada, true);
            }

            OnEstadoTableroCambiado?.Invoke();
            return disparoAutomatico;
        }

        /// <summary>
        /// Presiona el botón azul 'Test (T)' del Disyuntor Diferencial.
        /// Solo dispara si el Disyuntor está Arriba Y recibe 220 V reales en su Entrada (lado línea).
        /// </summary>
        public bool PresionarBotonTestDiferencial()
        {
            if (!_sesionActiva)
            {
                return false;
            }

            if (RequiereArmadoDin && !_armadoDinValidado)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.TableroSinArmarBloqueado;
                UltimoMensajeDiagnostico = "Completá y validá primero el armado normativo en el riel DIN (AEA 90364) antes de probar el botón Test (T).";
                OnEstadoTableroCambiado?.Invoke();
                return false;
            }

            if (RequiereArmadoDin && _requiereCableadoInteractivo && !_cableadoObraValidado)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.CableadoObraInvalido;
                UltimoMensajeDiagnostico = "Completá y aprobá primero el cableado normativo AEA 90364 en Etapa 2 antes de probar el botón Test (T).";
                OnEstadoTableroCambiado?.Invoke();
                return false;
            }

            EstadoElectricoBorne inL = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaL);
            EstadoElectricoBorne inN = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaN);
            bool tieneAlimentacion = inL.TieneFase && inN.TieneNeutro;

            if (_llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba && tieneAlimentacion)
            {
                _llaves[ModuloTablero220V.Diferencial] = EstadoLlave220V.Disparada;
                _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
                _motorCorriente.RecalcularCorrientes(_evaluador);
                _proboBotonTestDiferencial = true;
                _ultimoIntentoBotonTestSinTension = false;
                UltimaRazonDiagnostico = RazonDiagnostico220V.DisparoPorBotonTest;
                UltimoMensajeDiagnostico = "¡Disparo de prueba exitoso! El botón Test (T) abrió el Disyuntor Diferencial correctamente.";

                RegistrarEvento(
                    TipoEventoTelemetria.PasoCompletado,
                    null,
                    "Botón Test (T) presionado con 220 V presentes: el Disyuntor Diferencial disparó correctamente.");

                EvaluarObjetivosYNotificar();
                OnLlaveCambiada?.Invoke(ModuloTablero220V.Diferencial, EstadoLlave220V.Disparada, true);
                OnEstadoTableroCambiado?.Invoke();
                return true;
            }

            _ultimoIntentoBotonTestSinTension = !tieneAlimentacion;
            UltimaRazonDiagnostico = RazonDiagnostico220V.BotonTestSinTension;
            UltimoMensajeDiagnostico = !tieneAlimentacion
                ? "El botón Test (T) solo dispara si llegan 220 V a la entrada del Disyuntor Diferencial."
                : "El Disyuntor Diferencial ya está abajo o disparado; subilo con 220 V presentes para probar el botón Test (T).";

            RegistrarEvento(
                TipoEventoTelemetria.FaseVerificada,
                null,
                "Botón Test (T) presionado sin tensión en entrada o Disyuntor abierto: no dispara (comportamiento físico real).");

            OnEstadoTableroCambiado?.Invoke();
            return false;
        }

        public void SeleccionarModoMultimetro(ModoMultimetro modo)
        {
            _multimetro.ModoActual = modo;
            if (modo == ModoMultimetro.VoltajeAC)
            {
                _seleccionoModoVoltajeAC = true;
            }

            if (_sesionActiva)
            {
                RegistrarEvento(TipoEventoTelemetria.FaseVerificada, null, "Selector multímetro cambiado a " + modo + ".");
                EvaluarObjetivosYNotificar();
            }

            OnEstadoTableroCambiado?.Invoke();
        }

        public void FijarPuntaNegra(BorneMonofasicoId? borne)
        {
            _multimetro.PuntaNegraFijada = borne;
            if (borne.HasValue && _multimetro.PuntaRojaActual.HasValue && _sesionActiva)
            {
                Medir(borne.Value, _multimetro.PuntaRojaActual.Value);
                return;
            }
            OnEstadoTableroCambiado?.Invoke();
        }

        public ResultadoMedicion? ApoyarPuntaRoja(BorneMonofasicoId borne)
        {
            _multimetro.PuntaRojaActual = borne;
            if (!_multimetro.PuntaNegraFijada.HasValue)
            {
                OnEstadoTableroCambiado?.Invoke();
                return null;
            }
            return Medir(_multimetro.PuntaNegraFijada.Value, borne);
        }

        /// <summary>
        /// Realiza una medición eléctrica real entre dos bornes con el multímetro digital.
        /// </summary>
        public ResultadoMedicion Medir(BorneMonofasicoId borneNegro, BorneMonofasicoId borneRojo)
        {
            _multimetro.PuntaNegraFijada = borneNegro;
            _multimetro.PuntaRojaActual = borneRojo;

            if (_multimetro.FusibleQuemado)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.FusibleQuemado;
                UltimoMensajeDiagnostico = "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos. Reemplazá el fusible en el panel derecho.";
                ResultadoMedicion err = new ResultadoMedicion(
                    _multimetro.ModoActual,
                    borneNegro,
                    borneRojo,
                    null,
                    null,
                    false,
                    false,
                    false,
                    false,
                    true,
                    "FUSE ERR",
                    "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos. Reemplazá el fusible para volver a medir.");
                _multimetro.UltimaMedicion = err;
                OnMedicionRealizada?.Invoke(err);
                OnEstadoTableroCambiado?.Invoke();
                return err;
            }

            if (_multimetro.ModoActual == ModoMultimetro.Off)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.TesterApagado;
                UltimoMensajeDiagnostico = "El tester está en OFF: elegí V~ 600V o Ω en el panel derecho.";
                ResultadoMedicion apagado = new ResultadoMedicion(
                    ModoMultimetro.Off,
                    borneNegro,
                    borneRojo,
                    null,
                    null,
                    false,
                    false,
                    false,
                    false,
                    false,
                    "OFF",
                    "El tester está en OFF: elegí V~ 600V o Ω en el panel derecho.");
                _multimetro.UltimaMedicion = apagado;
                OnMedicionRealizada?.Invoke(apagado);
                OnEstadoTableroCambiado?.Invoke();
                return apagado;
            }

            EstadoElectricoBorne eNegro = _evaluador.ObtenerEstadoBorne(borneNegro);
            EstadoElectricoBorne eRojo = _evaluador.ObtenerEstadoBorne(borneRojo);

            double diferenciaPotencial = _evaluador.CalcularDiferenciaPotencial(borneNegro, borneRojo);
            bool hay220VEntreBornes = diferenciaPotencial > 0.0;
            bool algunoFlotante = eNegro.EstaFlotante || eRojo.EstaFlotante;

            if (_multimetro.ModoActual == ModoMultimetro.VoltajeAC)
            {
                double voltaje = diferenciaPotencial;
                string textoDisplay = hay220VEntreBornes ? "220 V~" : "0 V~";
                string desc = hay220VEntreBornes
                    ? "Tensión alterna presente: 220 V~ 50 Hz."
                    : (algunoFlotante
                        ? "0 V~ (al menos un borne está abierto/flotante o sin tensión)."
                        : "0 V~ (mismo potencial o circuito desenergizado).");

                ResultadoMedicion resultadoV = new ResultadoMedicion(
                    ModoMultimetro.VoltajeAC,
                    borneNegro,
                    borneRojo,
                    voltaje,
                    null,
                    false,
                    false,
                    algunoFlotante,
                    false,
                    false,
                    textoDisplay,
                    desc);

                _multimetro.UltimaMedicion = resultadoV;
                _totalMedicionesValidas++;
                UltimaRazonDiagnostico = RazonDiagnostico220V.MedicionNormal;
                UltimoMensajeDiagnostico = resultadoV.TextoDisplay + " — " + resultadoV.DescripcionTecnica;
                RegistrarHitosMedicionVoltaje(borneNegro, borneRojo, eNegro, eRojo, voltaje);

                RegistrarEvento(
                    TipoEventoTelemetria.FaseVerificada,
                    ReglaDeOro.VerificarAusenciaTension,
                    "Medición V~ [" + borneNegro + " <-> " + borneRojo + "] = " + textoDisplay);

                EvaluarObjetivosYNotificar();
                OnMedicionRealizada?.Invoke(resultadoV);
                OnEstadoTableroCambiado?.Invoke();
                return resultadoV;
            }

            // Modo Continuidad (Ω / BEEP): ley estricta — quema fusible SI Y SOLO SI existe diferencia de potencial > 0 V entre ambos bornes
            if (hay220VEntreBornes)
            {
                _multimetro.FusibleQuemado = true;
                _multimetro.VecesFusibleQuemado++;
                UltimaRazonDiagnostico = RazonDiagnostico220V.FusibleQuemado;
                UltimoMensajeDiagnostico = "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos.";

                ResultadoMedicion quemado = new ResultadoMedicion(
                    ModoMultimetro.Continuidad,
                    borneNegro,
                    borneRojo,
                    null,
                    null,
                    false,
                    false,
                    false,
                    true,
                    true,
                    "FUSE ERR",
                    "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos.");

                _multimetro.UltimaMedicion = quemado;

                RegistrarInfraccion(
                    TipoInfraccion220V.MedicionContinuidadConTension,
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.MedicionConTensionPresente,
                    35,
                    "Medición en escala de Continuidad (Ω) con 220 V presentes: se quemó el fusible del multímetro.");

                OnFusibleQuemado?.Invoke(quemado);
                OnMedicionRealizada?.Invoke(quemado);
                OnEstadoTableroCambiado?.Invoke();
                return quemado;
            }

            bool hayContinuidad = _evaluador.ExisteCaminoContinuidad(borneNegro, borneRojo, _llaves, FallaActiva, _fallaReparada);
            ResultadoMedicion resultadoOhm = new ResultadoMedicion(
                ModoMultimetro.Continuidad,
                borneNegro,
                borneRojo,
                null,
                hayContinuidad ? (double?)0.2 : null,
                hayContinuidad,
                hayContinuidad,
                !hayContinuidad,
                false,
                false,
                hayContinuidad ? "0.2 Ω · BEEP" : "OL",
                hayContinuidad
                    ? "Continuidad cerrada (0.2 Ω · BEEP)."
                    : "Circuito abierto (OL — sin continuidad entre los bornes).");

            _multimetro.UltimaMedicion = resultadoOhm;
            _totalMedicionesValidas++;
            UltimaRazonDiagnostico = RazonDiagnostico220V.MedicionNormal;
            UltimoMensajeDiagnostico = resultadoOhm.TextoDisplay + " — " + resultadoOhm.DescripcionTecnica;

            // Nivel 1: medición segura de continuidad entre entrada y salida de cualquier módulo con ITM General baja
            if (_llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Abajo
                && EsParEntradaSalidaMismoModulo(borneNegro, borneRojo))
            {
                _midioContinuidadConTableroEnCeroVolts = true;
            }

            // Nivel 4: detección de cortocircuito en C3 por continuidad directa SalidaL-SalidaN
            if (EscenarioActual == EscenarioMonofasico220V.Practica4_CortocircuitoC3
                && hayContinuidad
                && ((borneNegro == BorneMonofasicoId.PiaC3_SalidaL && borneRojo == BorneMonofasicoId.PiaC3_SalidaN)
                    || (borneNegro == BorneMonofasicoId.PiaC3_SalidaN && borneRojo == BorneMonofasicoId.PiaC3_SalidaL)))
            {
                _verificoComportamientoCortocircuitoC3 = true;
            }

            // Nivel 6: detección de falla de C1 mediante prueba de continuidad sin tensión (palanca C1 arriba -> OL)
            if (EscenarioActual == EscenarioMonofasico220V.Practica3_TermicaC1Danada
                && !hayContinuidad
                && _llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Arriba
                && ((borneNegro == BorneMonofasicoId.PiaC1_EntradaL && borneRojo == BorneMonofasicoId.PiaC1_SalidaL)
                    || (borneNegro == BorneMonofasicoId.PiaC1_SalidaL && borneRojo == BorneMonofasicoId.PiaC1_EntradaL)))
            {
                _diagnosticoC1ConTester = true;
            }

            RegistrarEvento(
                TipoEventoTelemetria.FaseVerificada,
                null,
                "Medición Ω [" + borneNegro + " <-> " + borneRojo + "] = " + resultadoOhm.TextoDisplay);

            EvaluarObjetivosYNotificar();
            OnMedicionRealizada?.Invoke(resultadoOhm);
            OnEstadoTableroCambiado?.Invoke();
            return resultadoOhm;
        }

        public bool ReemplazarFusible()
        {
            return ReemplazarFusibleMultimetro();
        }

        public bool ReemplazarFusibleMultimetro()
        {
            if (!_multimetro.FusibleQuemado)
            {
                return false;
            }

            _multimetro.FusibleQuemado = false;
            _multimetro.VecesFusibleReemplazado++;
            _multimetro.UltimaMedicion = null;
            UltimaRazonDiagnostico = RazonDiagnostico220V.FusibleReemplazado;
            UltimoMensajeDiagnostico = "Fusible reemplazado. Elegí escala V~ 600V si vas a medir con tensión viva.";

            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                null,
                "Fusible del multímetro reemplazado (penalización registrada en telemetría).");

            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        public void SoltarPuntas()
        {
            _multimetro.SoltarPuntas();
            UltimaRazonDiagnostico = RazonDiagnostico220V.PuntasDesconectadas;
            UltimoMensajeDiagnostico = "Puntas del tester desconectadas del tablero.";
            OnEstadoTableroCambiado?.Invoke();
        }

        /// <summary>
        /// Ejecuta la intervención de reemplazo de un módulo DIN validando reglas vivas de seguridad eléctrica.
        /// En Nivel 0 (Exploración) bloquea sin accidente fatal; en Niveles 1..6 electrocuta si Entrada L tiene > 0 V.
        /// </summary>
        public ResultadoIntervencion220V ReemplazarModulo(ModuloTablero220V modulo)
        {
            if (!_sesionActiva)
            {
                return new ResultadoIntervencion220V(modulo, false, false, false, false, _fallaReparada, "No hay una sesión activa.");
            }

            if (!EsNivelConSeguridadActiva)
            {
                UltimaRazonDiagnostico = RazonDiagnostico220V.IntervencionBloqueadaNivelExploracion;
                UltimoMensajeDiagnostico = "Nivel 0 (Exploración): No hay módulos dañados para reemplazar. En un tablero real, siempre bajá primero la ITM General C25 y comprobá 0 V.";
                ResultadoIntervencion220V bloqueadoN0 = new ResultadoIntervencion220V(
                    modulo,
                    false,
                    false,
                    false,
                    false,
                    _fallaReparada,
                    UltimoMensajeDiagnostico);
                OnModuloIntervenido?.Invoke(bloqueadoN0);
                OnEstadoTableroCambiado?.Invoke();
                return bloqueadoN0;
            }

            BorneMonofasicoId borneEntradaL = EvaluadorElectrico220V.ObtenerBorneEntradaL(modulo);
            EstadoElectricoBorne estadoEntradaL = _evaluador.ObtenerEstadoBorne(borneEntradaL);

            // 1. REGLA VIVA DE SEGURIDAD: Si Entrada (lado línea) tiene tensión (> 0 V), ACCIDENTE ELÉCTRICO FATAL
            if (estadoEntradaL.PotencialRespectoTierra > 0.0)
            {
                _ocurrioAccidenteFatal = true;
                UltimaRazonDiagnostico = RazonDiagnostico220V.AccidenteElectrocucion;
                string desc = "ACCIDENTE ELÉCTRICO (Electrocución): Intentaste reemplazar "
                    + CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                    + " con 220 V activos en su entrada (lado línea).";
                UltimoMensajeDiagnostico = desc;

                _accidente = new RegistroAccidente(
                    _reloj.UtcNow,
                    TipoAccidente.ElectrocucionOArcoElectrico,
                    ReglaDeOro.CortarFuentesTension,
                    desc);

                RegistrarEvento(TipoEventoTelemetria.AccidenteFatal, ReglaDeOro.CortarFuentesTension, desc);

                ResultadoIntervencion220V resAccidente = new ResultadoIntervencion220V(
                    modulo,
                    false,
                    true,
                    false,
                    false,
                    _fallaReparada,
                    desc);

                OnAccidenteElectrico?.Invoke(_accidente);
                OnModuloIntervenido?.Invoke(resAccidente);
                FinalizarSesionInterna(null);
                return resAccidente;
            }

            // 2. Sin tensión en EntradaL: verificar si comprobó 0 V con multímetro tras el corte
            bool verificoCeroVolts = _modulosVerificadosCeroVoltsTrasCorte.Contains(modulo);
            bool infraccionSinVerificar = false;
            if (!verificoCeroVolts)
            {
                infraccionSinVerificar = true;
                _vecesIntervencionSinVerificarCeroVolts++;
                RegistrarInfraccion(
                    TipoInfraccion220V.IntervencionSinVerificarAusenciaTension,
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.AccionFueraDeOrden,
                    45,
                    "Infracción grave: Reemplazaste " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                        + " sin verificar previamente 0 V en su entrada con el multímetro tras bajar ITM General C25.");
            }
            else
            {
                _verificoCeroVoltsAntesDeReemplazar = true;
            }

            // 3. Evaluar si el módulo estaba realmente dañado o si es "cambiapiezas"
            bool moduloEstabaDanado = modulo == ModuloTablero220V.PiaC1Iluminacion
                && FallaActiva == TipoFalla220V.TermicaC1Danada
                && !_fallaReparada;

            bool cambiapiezas = false;
            string mensaje;

            if (moduloEstabaDanado)
            {
                _fallaReparada = true;
                _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
                _motorCorriente.RecalcularCorrientes(_evaluador);

                mensaje = infraccionSinVerificar
                    ? "Térmica C1 reemplazada y reparada, pero se registró infracción grave por NO verificar 0 V antes de intervenir."
                    : "Térmica C1 dañada reemplazada con corte y verificación segura de 0 V. Podés subir la ITM General C25 y comprobar los testigos.";

                RegistrarEvento(TipoEventoTelemetria.PasoCompletado, ReglaDeOro.CortarFuentesTension, mensaje);
            }
            else
            {
                cambiapiezas = true;
                _vecesCambiapiezas++;
                mensaje = "Reemplazaste " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                    + ", pero ese módulo estaba sano (penalización 'cambiapiezas' en Criterio Diagnóstico).";

                RegistrarInfraccion(
                    TipoInfraccion220V.ReemplazoModuloSanoCambiapiezas,
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.AccionRepetida,
                    30,
                    mensaje);
            }

            ResultadoIntervencion220V resultado = new ResultadoIntervencion220V(
                modulo,
                true,
                false,
                infraccionSinVerificar,
                cambiapiezas,
                _fallaReparada,
                mensaje);

            UltimaRazonDiagnostico = infraccionSinVerificar
                ? RazonDiagnostico220V.IntervencionSinVerificarCeroVolts
                : (cambiapiezas ? RazonDiagnostico220V.IntervencionCambiapiezas : RazonDiagnostico220V.IntervencionSegura);
            UltimoMensajeDiagnostico = mensaje;

            EvaluarObjetivosYNotificar();
            OnModuloIntervenido?.Invoke(resultado);
            OnEstadoTableroCambiado?.Invoke();
            return resultado;
        }

        /// <summary>
        /// Solicita una pista técnica contextual (permitida en Modo Práctica; bloqueada en Modo Evaluación).
        /// </summary>
        public string SolicitarPista(out bool concedida)
        {
            if (!_sesionActiva)
            {
                concedida = false;
                return "Iniciá una sesión para operar el tablero.";
            }

            if (ModoActual == ModoSimulacion.Evaluacion)
            {
                _totalIntentosAyudaBloqueados++;
                RegistrarEvento(TipoEventoTelemetria.AyudaBloqueada, null, "Intento de ayuda bloqueado en Modo Evaluación.");
                concedida = false;
                return "Modo Evaluación: las pistas están deshabilitadas. Diagnosticá de forma autónoma.";
            }

            _totalAyudasSolicitadas++;
            string pista = ProveedorPistaCriterio220V.ObtenerPista(this);
            RegistrarEvento(TipoEventoTelemetria.AyudaSolicitada, null, "Pista solicitada: " + pista);
            concedida = true;
            return pista;
        }

        /// <summary>
        /// Cierra la orden de trabajo emitiendo el dictamen técnico elegido y generando el reporte JSON v1.0.
        /// </summary>
        public ResultadoEvaluacion220V EmitirDictamen(DictamenTecnico220V dictamen)
        {
            if (!_sesionActiva && _ultimoResultado != null)
            {
                return _ultimoResultado;
            }

            DictamenTecnico220V correcto = _plantillaActiva != null
                ? _plantillaActiva.DictamenEsperado
                : EvaluadorTelemetria220V.ObtenerDictamenCorrecto(EscenarioActual);
            if (dictamen == correcto)
            {
                _emitioDictamenCorrecto = true;
                EvaluarObjetivosYNotificar();
            }
            else
            {
                RegistrarInfraccion(
                    TipoInfraccion220V.DictamenIncorrecto,
                    ReglaDeOro.VerificarAusenciaTension,
                    TipoInfraccion.AccionFueraDeOrden,
                    50,
                    "Dictamen incorrecto: se eligió '" + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamen) + "'.");
            }

            RegistrarEvento(
                TipoEventoTelemetria.SimulacionFinalizada,
                null,
                "Dictamen emitido: " + CatalogoTextosMonofasico220V.ObtenerTextoDictamen(dictamen));

            return FinalizarSesionInterna(dictamen);
        }

        private ResultadoEvaluacion220V FinalizarSesionInterna(DictamenTecnico220V? dictamenEmitido)
        {
            _sesionActiva = false;
            ContextoEvaluacion220V ctx = new ContextoEvaluacion220V
            {
                Escenario = EscenarioActual,
                Metadatos = _metadatos,
                InicioUtc = _inicioUtc,
                FinUtc = _reloj.UtcNow,
                DictamenEmitido = dictamenEmitido,
                OcurrioAccidenteFatal = _ocurrioAccidenteFatal,
                Accidente = _accidente,
                FallaReparada = _fallaReparada,
                CargaC1Activa = _evaluador.CargaC1Activa,
                CargaC2Activa = _evaluador.CargaC2Activa,
                CargaC3Activa = _evaluador.CargaC3Activa,
                EstadoPiaC2 = _llaves[ModuloTablero220V.PiaC2Tomas],
                EstadoPiaC3 = _llaves[ModuloTablero220V.PiaC3Taller],
                BajoGeneralEnNivel0 = _bajoGeneralEnNivel0,
                SubioGeneralTrasCorteEnNivel0 = _subioGeneralTrasCorteEnNivel0,
                ProboSelectividadC1EnNivel0 = _proboSelectividadC1EnNivel0,
                VerificoCeroVoltsLadoCargaConGeneralBaja = _verificoCeroVoltsLadoCargaConGeneralBaja,
                MidioContinuidadConTableroEnCeroVolts = _midioContinuidadConTableroEnCeroVolts,
                MidioFaseNeutro220V = _midioFaseNeutro220V,
                MidioFaseTierra220V = _midioFaseTierra220V,
                MidioNeutroTierra0V = _midioNeutroTierra0V,
                ProboBotonTestDiferencial = _proboBotonTestDiferencial,
                AplicoMetodoDescarte = _aplicoMetodoDescarte,
                IntentosRearmeSinDescarte = _intentosRearmeSinDescarte,
                ComproboTensionNormalEnC1C2OC3Entrada = _comproboTensionNormalEnC1C2OC3Entrada,
                VerificoComportamientoCortocircuitoC3 = _verificoComportamientoCortocircuitoC3,
                MidioC2SalidaLContraPAT220V = _midioC2SalidaLContraPAT220V,
                MidioC2SalidaLContraSalidaN0V = _midioC2SalidaLContraSalidaN0V,
                MidioC2ConNeutroEntrada220V = _midioC2ConNeutroEntrada220V,
                DiagnosticoC1ConTester = _diagnosticoC1ConTester,
                VerificoCeroVoltsAntesDeReemplazar = _verificoCeroVoltsAntesDeReemplazar,
                VecesIntervencionSinVerificarCeroVolts = _vecesIntervencionSinVerificarCeroVolts,
                VecesCambiapiezas = _vecesCambiapiezas,
                VecesFusibleQuemado = _multimetro.VecesFusibleQuemado,
                TotalMedicionesValidas = _totalMedicionesValidas,
                TotalAyudasSolicitadas = _totalAyudasSolicitadas,
                TotalIntentosAyudaBloqueados = _totalIntentosAyudaBloqueados,
                DictamenEsperadoOverride = _plantillaActiva != null ? (DictamenTecnico220V?)_plantillaActiva.DictamenEsperado : null,
                NombreEscenarioPersonalizado = _plantillaActiva != null ? ObtenerNombreEscenarioActual() : null,
                ArmadoDinValidado = _armadoDinValidado,
                IntentosArmadoDinInvalidos = _intentosArmadoDinInvalidos,
                ModoObraCompleta1BActivo = _requiereCableadoInteractivo,
                CableadoObraValidado = _cableadoObraValidado,
                IntentosCableadoInvalidos = _intentosCableadoInvalidos,
                CortocircuitosPorCableado = _cortocircuitosPorCableado,
                MidioSobrecargaC2ConPinza = _midioSobrecargaC2ConPinza,
                ObservoDisparoTermicoC2 = _observoDisparoTermicoC2,
                RedujoCargaC2ZonaSegura = _redujoCargaC2ZonaSegura,
                VerificoC2EstableConPinza = _verificoC2EstableConPinza,
                SobrecargaActivaC2 = _motorCorriente.ObtenerSumaCorrienteConectadaCircuito(ModuloTablero220V.PiaC2Tomas)
                    > CatalogoCargas220V.ObtenerCorrienteNominalProteccion(ModuloTablero220V.PiaC2Tomas) + 1e-6,
                Infracciones = _infracciones,
                LineaDeTiempo = _lineaDeTiempo
            };

            _ultimoResultado = EvaluadorTelemetria220V.Evaluar(ctx);
            OnSesionFinalizada?.Invoke(_ultimoResultado);
            OnEstadoTableroCambiado?.Invoke();
            return _ultimoResultado;
        }

        private void EvaluarObjetivosYNotificar()
        {
            EvaluadorObjetivos220V.EvaluarYActualizar(this, _objetivosActuales, _objetivosRecienCompletados);
            for (int i = 0; i < _objetivosRecienCompletados.Count; i++)
            {
                OnObjetivoCompletado?.Invoke(_objetivosRecienCompletados[i]);
            }
        }

        private void RegistrarHitosMedicionVoltaje(
            BorneMonofasicoId borneNegro,
            BorneMonofasicoId borneRojo,
            EstadoElectricoBorne eNegro,
            EstadoElectricoBorne eRojo,
            double voltaje)
        {
            if (voltaje >= 200.0)
            {
                bool esLN = (eNegro.TieneFase && eRojo.TieneNeutro) || (eRojo.TieneFase && eNegro.TieneNeutro);
                bool esLPE = (eNegro.TieneFase && eRojo.EsTierra) || (eRojo.TieneFase && eNegro.EsTierra);
                if (esLN) _midioFaseNeutro220V = true;
                if (esLPE) _midioFaseTierra220V = true;

                if (borneNegro == BorneMonofasicoId.PiaC1_EntradaL || borneRojo == BorneMonofasicoId.PiaC1_EntradaL)
                {
                    _midioEntradaC1ConTension = true;
                }

                // Nivel 4: comprobar 220 V normales en C1, C2 o entrada de C3
                if (EsBorneDeC1C2OC3Entrada(borneNegro) || EsBorneDeC1C2OC3Entrada(borneRojo))
                {
                    _comproboTensionNormalEnC1C2OC3Entrada = true;
                }
                if (borneNegro == BorneMonofasicoId.PiaC3_EntradaL || borneRojo == BorneMonofasicoId.PiaC3_EntradaL)
                {
                    _verificoComportamientoCortocircuitoC3 = true;
                }

                // Nivel 5: Neutro cortado en salida de C2 Tomas
                if (EsParExacto(borneNegro, borneRojo, BorneMonofasicoId.PiaC2_SalidaL, BorneMonofasicoId.BarraPE))
                {
                    _midioC2SalidaLContraPAT220V = true;
                }
                if (EsParExacto(borneNegro, borneRojo, BorneMonofasicoId.PiaC2_EntradaL, BorneMonofasicoId.PiaC2_EntradaN)
                    || EsParExacto(borneNegro, borneRojo, BorneMonofasicoId.PiaC2_SalidaL, BorneMonofasicoId.PiaC2_EntradaN))
                {
                    _midioC2ConNeutroEntrada220V = true;
                }
            }
            else
            {
                bool esNPE = (eNegro.TieneNeutro && eRojo.EsTierra) || (eRojo.TieneNeutro && eNegro.EsTierra);
                if (esNPE) _midioNeutroTierra0V = true;

                // Nivel 1: verificar 0 V~ en lado carga tras bajar ITM General C25
                if (_llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Abajo
                    && (EsBorneFaseLadoCarga(borneNegro) || EsBorneFaseLadoCarga(borneRojo)))
                {
                    bool tieneRef = borneNegro == BorneMonofasicoId.BarraPE
                        || borneRojo == BorneMonofasicoId.BarraPE
                        || EvaluadorElectrico220V.EsBorneNeutro(borneNegro)
                        || EvaluadorElectrico220V.EsBorneNeutro(borneRojo);
                    if (tieneRef)
                    {
                        _verificoCeroVoltsLadoCargaConGeneralBaja = true;
                    }
                }

                // Nivel 5: detectar 0 V~ entre C2.SalidaL y C2.SalidaN estando la térmica C2 arriba
                if (_llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Arriba
                    && EsParExacto(borneNegro, borneRojo, BorneMonofasicoId.PiaC2_SalidaL, BorneMonofasicoId.PiaC2_SalidaN))
                {
                    _midioC2SalidaLContraSalidaN0V = true;
                }

                // Nivel 6: detectar 0 V en Salida L de C1 contra Neutro o PAT con la llave arriba
                bool tocoSalidaC1L = borneNegro == BorneMonofasicoId.PiaC1_SalidaL || borneRojo == BorneMonofasicoId.PiaC1_SalidaL;
                bool otroEsReferencia = eNegro.TieneNeutro || eNegro.EsTierra || eRojo.TieneNeutro || eRojo.EsTierra
                    || EvaluadorElectrico220V.EsBorneNeutro(borneNegro) || EvaluadorElectrico220V.EsBorneNeutro(borneRojo);
                if (tocoSalidaC1L && otroEsReferencia && _llaves[ModuloTablero220V.PiaC1Iluminacion] == EstadoLlave220V.Arriba)
                {
                    _midioSalidaC1SinTension = true;
                }

                // Verificación de ausencia de tensión (0 V) tras corte en entradas de módulos
                VerificarAusenciaTensionPorBorne(borneNegro, borneRojo);
            }

            if (_midioEntradaC1ConTension && _midioSalidaC1SinTension)
            {
                _diagnosticoC1ConTester = true;
            }
        }

        private static bool EsParExacto(BorneMonofasicoId a, BorneMonofasicoId b, BorneMonofasicoId x, BorneMonofasicoId y)
        {
            return (a == x && b == y) || (a == y && b == x);
        }

        private static bool EsBorneFaseLadoCarga(BorneMonofasicoId borne)
        {
            return EvaluadorElectrico220V.EsBorneFase(borne) && borne != BorneMonofasicoId.PiaGeneral_EntradaL;
        }

        private static bool EsBorneDeC1C2OC3Entrada(BorneMonofasicoId borne)
        {
            return borne == BorneMonofasicoId.PiaC1_EntradaL
                || borne == BorneMonofasicoId.PiaC1_SalidaL
                || borne == BorneMonofasicoId.PiaC2_EntradaL
                || borne == BorneMonofasicoId.PiaC2_SalidaL
                || borne == BorneMonofasicoId.PiaC3_EntradaL;
        }

        private static bool EsParEntradaSalidaMismoModulo(BorneMonofasicoId a, BorneMonofasicoId b)
        {
            int ia = (int)a;
            int ib = (int)b;
            if (ia >= 20 || ib >= 20) return false;
            int modA = ia / 4;
            int modB = ib / 4;
            if (modA != modB) return false;
            int subA = ia % 4;
            int subB = ib % 4;
            return (subA == 0 && subB == 2) || (subA == 2 && subB == 0)
                || (subA == 1 && subB == 3) || (subA == 3 && subB == 1);
        }

        private void VerificarAusenciaTensionPorBorne(BorneMonofasicoId borneA, BorneMonofasicoId borneB)
        {
            bool hayReferencia = borneA == BorneMonofasicoId.BarraPE
                || borneB == BorneMonofasicoId.BarraPE
                || EvaluadorElectrico220V.EsBorneNeutro(borneA)
                || EvaluadorElectrico220V.EsBorneNeutro(borneB);

            if (!hayReferencia)
            {
                return;
            }

            ComprobarBorneEntradaModuloSinTension(borneA);
            ComprobarBorneEntradaModuloSinTension(borneB);
        }

        private void ComprobarBorneEntradaModuloSinTension(BorneMonofasicoId borne)
        {
            if (_evaluador.ObtenerEstadoBorne(borne).PotencialRespectoTierra > 0.0)
            {
                return;
            }

            switch (borne)
            {
                case BorneMonofasicoId.Diferencial_EntradaL:
                case BorneMonofasicoId.PiaGeneral_SalidaL:
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.Diferencial);
                    break;
                case BorneMonofasicoId.PiaC1_EntradaL:
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC1Iluminacion);
                    break;
                case BorneMonofasicoId.PiaC2_EntradaL:
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC2Tomas);
                    break;
                case BorneMonofasicoId.PiaC3_EntradaL:
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC3Taller);
                    break;
                case BorneMonofasicoId.Diferencial_SalidaL:
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC1Iluminacion);
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC2Tomas);
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC3Taller);
                    break;
            }
        }

        private void InicializarDiccionarioLlaves(EstadoLlave220V estadoInicial)
        {
            _llaves[ModuloTablero220V.PiaGeneral] = estadoInicial;
            _llaves[ModuloTablero220V.Diferencial] = estadoInicial;
            _llaves[ModuloTablero220V.PiaC1Iluminacion] = estadoInicial;
            _llaves[ModuloTablero220V.PiaC2Tomas] = estadoInicial;
            _llaves[ModuloTablero220V.PiaC3Taller] = estadoInicial;
        }

        private void InicializarCalibresPorDefecto()
        {
            _calibresSeleccionados[ModuloTablero220V.PiaGeneral] = _especificacionObra.CalibreGeneralRequerido;
            _calibresSeleccionados[ModuloTablero220V.PiaC1Iluminacion] = _especificacionObra.ObtenerCalibreRequerido(ModuloTablero220V.PiaC1Iluminacion);
            _calibresSeleccionados[ModuloTablero220V.PiaC2Tomas] = _especificacionObra.ObtenerCalibreRequerido(ModuloTablero220V.PiaC2Tomas);
            _calibresSeleccionados[ModuloTablero220V.PiaC3Taller] = _especificacionObra.ObtenerCalibreRequerido(ModuloTablero220V.PiaC3Taller);
        }

        private void EstablecerSlotsCanonicos()
        {
            _slotsArmadoDin[0] = ModuloTablero220V.PiaGeneral;
            _slotsArmadoDin[1] = ModuloTablero220V.Diferencial;
            _slotsArmadoDin[2] = ModuloTablero220V.PiaC1Iluminacion;
            _slotsArmadoDin[3] = ModuloTablero220V.PiaC2Tomas;
            _slotsArmadoDin[4] = ModuloTablero220V.PiaC3Taller;
        }

        private void LimpiarSlotsDin()
        {
            for (int i = 0; i < _slotsArmadoDin.Length; i++)
            {
                _slotsArmadoDin[i] = null;
            }
        }

        private void RegistrarInfraccion(
            TipoInfraccion220V tipo220,
            ReglaDeOro pasoRelacionado,
            TipoInfraccion tipoContrato,
            int penalizacion,
            string descripcion)
        {
            DateTime ahora = _reloj.UtcNow;
            _infracciones.Add(new RegistroInfraccion(ahora, pasoRelacionado, tipoContrato, "[" + tipo220 + "] " + descripcion, penalizacion));
            RegistrarEvento(TipoEventoTelemetria.Infraccion, pasoRelacionado, "[" + tipo220 + "] " + descripcion);
        }

        private void RegistrarEvento(TipoEventoTelemetria tipo, ReglaDeOro? regla, string detalle)
        {
            DateTime ahora = _reloj.UtcNow;
            double segs = Math.Max(0.0, (ahora - _inicioUtc).TotalSeconds);
            _lineaDeTiempo.Add(new EventoTelemetria(ahora, segs, tipo, regla, detalle));
        }
    }
}
