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
    /// Motor de dominio puro del Módulo 1: Tablero Seccional Monofásico 220 V ~ 50 Hz.
    /// Gestiona la topología física real, el multímetro digital (V~ y Continuidad con fusible real),
    /// intervenciones de reemplazo con reglas vivas de seguridad, dictamen técnico y telemetría JSON v1.0.
    /// </summary>
    public sealed class MotorTableroMonofasico
    {
        private readonly IProveedorTiempo _reloj;
        private readonly EvaluadorElectrico220V _evaluador = new EvaluadorElectrico220V();
        private readonly Dictionary<ModuloTablero220V, EstadoLlave220V> _llaves = new Dictionary<ModuloTablero220V, EstadoLlave220V>();
        private readonly HashSet<ModuloTablero220V> _modulosVerificadosCeroVoltsTrasCorte = new HashSet<ModuloTablero220V>();
        private readonly List<RegistroInfraccion> _infracciones = new List<RegistroInfraccion>();
        private readonly List<EventoTelemetria> _lineaDeTiempo = new List<EventoTelemetria>();
        private readonly EstadoMultimetro _multimetro = new EstadoMultimetro();

        private MetadatosSesion _metadatos = new MetadatosSesion(simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico);
        private DateTime _inicioUtc;
        private bool _sesionActiva;
        private bool _fallaReparada;
        private bool _ocurrioAccidenteFatal;
        private RegistroAccidente? _accidente;
        private ResultadoEvaluacion220V? _ultimoResultado;

        // Hitos observados para diagnóstico y evaluación
        private bool _midioFaseNeutro220V;
        private bool _midioFaseTierra220V;
        private bool _midioNeutroTierra0V;
        private bool _proboBotonTestDiferencial;
        private bool _aplicoMetodoDescarte;
        private int _intentosRearmeSinDescarte;
        private bool _midioEntradaC1ConTension;
        private bool _midioSalidaC1SinTension;
        private bool _diagnosticoC1ConTester;
        private bool _verificoCeroVoltsAntesDeReemplazar;
        private int _vecesIntervencionSinVerificarCeroVolts;
        private int _vecesCambiapiezas;
        private int _totalMedicionesValidas;
        private int _totalAyudasSolicitadas;
        private int _totalIntentosAyudaBloqueados;

        public EscenarioMonofasico220V EscenarioActual { get; private set; }
        public TipoFalla220V FallaActiva { get; private set; }
        public ModoSimulacion ModoActual { get; private set; }
        public bool SesionActiva => _sesionActiva;
        public bool FallaReparada => _fallaReparada;
        public bool OcurrioAccidenteFatal => _ocurrioAccidenteFatal;
        public EstadoMultimetro Multimetro => _multimetro;
        public ResultadoEvaluacion220V? UltimoResultado => _ultimoResultado;
        public bool CargaC1Activa => _evaluador.CargaC1Activa;
        public bool CargaC2Activa => _evaluador.CargaC2Activa;
        public bool CargaC3Activa => _evaluador.CargaC3Activa;
        public bool AplicoMetodoDescarte => _aplicoMetodoDescarte;
        public int IntentosRearmeSinDescarte => _intentosRearmeSinDescarte;
        public bool ProboBotonTestDiferencial => _proboBotonTestDiferencial;
        public bool DiagnosticoC1ConTester => _diagnosticoC1ConTester;
        public bool VerificoCeroVoltsAntesDeReemplazar => _verificoCeroVoltsAntesDeReemplazar;
        public int VecesIntervencionSinVerificarCeroVolts => _vecesIntervencionSinVerificarCeroVolts;
        public int VecesCambiapiezas => _vecesCambiapiezas;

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
        public event Action<ResultadoEvaluacion220V>? OnSesionFinalizada;

        public MotorTableroMonofasico(IProveedorTiempo? reloj = null)
        {
            _reloj = reloj ?? new ProveedorTiempoSistema();
            InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
            _evaluador.Evaluar(_llaves, TipoFalla220V.Ninguna, false);
        }

        public void IniciarSesion(
            EscenarioMonofasico220V escenario,
            MetadatosSesion? metadatos = null,
            ModoSimulacion? modoOverride = null)
        {
            EscenarioActual = escenario;
            ModoSimulacion modoEfectivo = modoOverride ?? (metadatos != null ? metadatos.Modo : ModoSimulacion.Evaluacion);
            ModoActual = modoEfectivo;

            MetadatosSesion baseMeta = metadatos ?? new MetadatosSesion(
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                modo: modoEfectivo,
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario));

            _metadatos = new MetadatosSesion(
                sesionId: baseMeta.SesionId,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: baseMeta.NombreOperario,
                identificadorOperario: baseMeta.IdentificadorOperario,
                institucionOEmpresa: baseMeta.InstitucionOEmpresa,
                cohorteOCurso: baseMeta.CohorteOCurso,
                modo: modoEfectivo,
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario),
                plataforma: baseMeta.Plataforma,
                versionSimulador: baseMeta.VersionSimulador);

            _inicioUtc = _reloj.UtcNow;
            _sesionActiva = true;
            _fallaReparada = false;
            _ocurrioAccidenteFatal = false;
            _accidente = null;
            _ultimoResultado = null;

            _modulosVerificadosCeroVoltsTrasCorte.Clear();
            _infracciones.Clear();
            _lineaDeTiempo.Clear();
            _multimetro.Reiniciar();

            _midioFaseNeutro220V = false;
            _midioFaseTierra220V = false;
            _midioNeutroTierra0V = false;
            _proboBotonTestDiferencial = false;
            _aplicoMetodoDescarte = false;
            _intentosRearmeSinDescarte = 0;
            _midioEntradaC1ConTension = false;
            _midioSalidaC1SinTension = false;
            _diagnosticoC1ConTester = false;
            _verificoCeroVoltsAntesDeReemplazar = false;
            _vecesIntervencionSinVerificarCeroVolts = 0;
            _vecesCambiapiezas = 0;
            _totalMedicionesValidas = 0;
            _totalAyudasSolicitadas = 0;
            _totalIntentosAyudaBloqueados = 0;

            switch (escenario)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    FallaActiva = TipoFalla220V.Ninguna;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    break;

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    FallaActiva = TipoFalla220V.FugaTierraC2;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    // Como lo encuentra un electricista real al llegar: Diferencial disparado y las 3 seccionales arriba
                    _llaves[ModuloTablero220V.Diferencial] = EstadoLlave220V.Disparada;
                    break;

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    FallaActiva = TipoFalla220V.TermicaC1Danada;
                    InicializarDiccionarioLlaves(EstadoLlave220V.Arriba);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(escenario));
            }

            _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);

            RegistrarEvento(
                TipoEventoTelemetria.InicioSesion,
                null,
                "Inicio de sesión Módulo 1 (" + CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario) + ").");

            OnEstadoTableroCambiado?.Invoke();
        }

        public EstadoLlave220V ObtenerEstadoLlave(ModuloTablero220V modulo)
        {
            return _llaves[modulo];
        }

        public EstadoElectricoBorne ObtenerEstadoBorne(BorneMonofasicoId borne)
        {
            return _evaluador.ObtenerEstadoBorne(borne);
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
        /// Devuelve <c>true</c> si se produjo un disparo automático del diferencial durante la maniobra.
        /// </summary>
        public bool CambiarEstadoLlave(ModuloTablero220V modulo, EstadoLlave220V nuevoEstado)
        {
            if (!_sesionActiva)
            {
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

            // Si vuelve a energizar el corte general o diferencial, debe volver a verificar 0 V antes de intervenir
            if ((modulo == ModuloTablero220V.PiaGeneral || modulo == ModuloTablero220V.Diferencial)
                && nuevoEstado == EstadoLlave220V.Arriba)
            {
                _modulosVerificadosCeroVoltsTrasCorte.Clear();
            }

            bool disparoAutomatico = _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);

            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                null,
                "Maniobra " + CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo) + " -> " + _llaves[modulo]
                    + (disparoAutomatico ? " (DISPARO AUTOMÁTICO DIFERENCIAL >30mA)" : string.Empty));

            // Seguimiento de método de descarte en Práctica 2
            if (EscenarioActual == EscenarioMonofasico220V.Practica2_FugaTierraC2)
            {
                if (modulo == ModuloTablero220V.Diferencial && nuevoEstado == EstadoLlave220V.Arriba)
                {
                    if (disparoAutomatico && todasSeccionalesArribaAntes)
                    {
                        _intentosRearmeSinDescarte++;
                        RegistrarInfraccion(
                            TipoInfraccion220V.RearmeRepetidoDiferencialConFugaActiva,
                            ReglaDeOro.CortarFuentesTension,
                            TipoInfraccion.AccionFueraDeOrden,
                            15,
                            "Intento de rearmar el diferencial con todas las térmicas seccionales arriba; aplicá descarte bajando C1, C2 y C3 primero.");
                    }
                    else if (!disparoAutomatico && (todasSeccionalesAbajoAntes || _llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Abajo))
                    {
                        _aplicoMetodoDescarte = true;
                    }
                }
            }

            OnLlaveCambiada?.Invoke(modulo, _llaves[modulo], disparoAutomatico);
            if (disparoAutomatico && modulo != ModuloTablero220V.Diferencial)
            {
                OnLlaveCambiada?.Invoke(ModuloTablero220V.Diferencial, EstadoLlave220V.Disparada, true);
            }

            OnEstadoTableroCambiado?.Invoke();
            return disparoAutomatico;
        }

        /// <summary>
        /// Presiona el botón azul 'T' (Test) del interruptor diferencial.
        /// Solo dispara si el diferencial está Arriba Y recibe 220 V reales en su entrada.
        /// </summary>
        public bool PresionarBotonTestDiferencial()
        {
            if (!_sesionActiva)
            {
                return false;
            }

            EstadoElectricoBorne inL = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaL);
            EstadoElectricoBorne inN = _evaluador.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaN);
            bool tieneAlimentacion = inL.TieneFase && inN.TieneNeutro;

            if (_llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba && tieneAlimentacion)
            {
                _llaves[ModuloTablero220V.Diferencial] = EstadoLlave220V.Disparada;
                _evaluador.Evaluar(_llaves, FallaActiva, _fallaReparada);
                _proboBotonTestDiferencial = true;

                RegistrarEvento(
                    TipoEventoTelemetria.PasoCompletado,
                    null,
                    "Botón Test (T) presionado con 220 V presentes: el diferencial disparó correctamente.");

                OnLlaveCambiada?.Invoke(ModuloTablero220V.Diferencial, EstadoLlave220V.Disparada, true);
                OnEstadoTableroCambiado?.Invoke();
                return true;
            }

            RegistrarEvento(
                TipoEventoTelemetria.FaseVerificada,
                null,
                "Botón Test (T) presionado sin tensión en entrada o diferencial abierto: no dispara (comportamiento físico real).");

            OnEstadoTableroCambiado?.Invoke();
            return false;
        }

        public void SeleccionarModoMultimetro(ModoMultimetro modo)
        {
            _multimetro.ModoActual = modo;
            if (_sesionActiva)
            {
                RegistrarEvento(TipoEventoTelemetria.FaseVerificada, null, "Selector multímetro cambiado a " + modo + ".");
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
                    "Fusible del multímetro quemado. Reemplazá el fusible para volver a medir.");
                _multimetro.UltimaMedicion = err;
                OnMedicionRealizada?.Invoke(err);
                OnEstadoTableroCambiado?.Invoke();
                return err;
            }

            if (_multimetro.ModoActual == ModoMultimetro.Off)
            {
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
                    "Multímetro apagado. Seleccioná V~ 600V o Continuidad (Ω).");
                _multimetro.UltimaMedicion = apagado;
                OnMedicionRealizada?.Invoke(apagado);
                OnEstadoTableroCambiado?.Invoke();
                return apagado;
            }

            EstadoElectricoBorne eNegro = _evaluador.ObtenerEstadoBorne(borneNegro);
            EstadoElectricoBorne eRojo = _evaluador.ObtenerEstadoBorne(borneRojo);

            bool hay220VEntreBornes =
                (eNegro.TieneFase && (eRojo.TieneNeutro || eRojo.EsTierra))
                || (eRojo.TieneFase && (eNegro.TieneNeutro || eNegro.EsTierra));

            bool algunoFlotante = eNegro.EstaFlotante || eRojo.EstaFlotante;

            if (_multimetro.ModoActual == ModoMultimetro.VoltajeAC)
            {
                double voltaje = hay220VEntreBornes ? EvaluadorElectrico220V.TensionNominalFaseVolts : 0.0;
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
                RegistrarHitosMedicionVoltaje(borneNegro, borneRojo, eNegro, eRojo, voltaje);

                RegistrarEvento(
                    TipoEventoTelemetria.FaseVerificada,
                    ReglaDeOro.VerificarAusenciaTension,
                    "Medición V~ [" + borneNegro + " <-> " + borneRojo + "] = " + textoDisplay);

                OnMedicionRealizada?.Invoke(resultadoV);
                OnEstadoTableroCambiado?.Invoke();
                return resultadoV;
            }

            // Modo Continuidad (Ω / BEEP)
            bool peligroTensionEnContinuidad = hay220VEntreBornes || eNegro.TieneFase || eRojo.TieneFase;
            if (peligroTensionEnContinuidad)
            {
                _multimetro.FusibleQuemado = true;
                _multimetro.VecesFusibleQuemado++;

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
                    "¡FUSIBLE QUEMADO! Jamás midas continuidad (Ω) sobre un circuito energizado con 220 V.");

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

            // Detección de falla de C1 mediante prueba de continuidad sin tensión (palanca C1 arriba -> OL)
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

            OnMedicionRealizada?.Invoke(resultadoOhm);
            OnEstadoTableroCambiado?.Invoke();
            return resultadoOhm;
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

            RegistrarEvento(
                TipoEventoTelemetria.PasoCompletado,
                null,
                "Fusible del multímetro reemplazado (penalización registrada en telemetría).");

            OnEstadoTableroCambiado?.Invoke();
            return true;
        }

        /// <summary>
        /// Ejecuta la intervención de reemplazo de un módulo DIN validando reglas vivas de seguridad eléctrica.
        /// </summary>
        public ResultadoIntervencion220V ReemplazarModulo(ModuloTablero220V modulo)
        {
            if (!_sesionActiva)
            {
                return new ResultadoIntervencion220V(modulo, false, false, false, false, _fallaReparada, "No hay una sesión activa.");
            }

            BorneMonofasicoId borneEntradaL = EvaluadorElectrico220V.ObtenerBorneEntradaL(modulo);
            EstadoElectricoBorne estadoEntradaL = _evaluador.ObtenerEstadoBorne(borneEntradaL);

            // 1. REGLA VIVA DE SEGURIDAD: Si EntradaL tiene tensión (> 0 V), ACCIDENTE ELÉCTRICO FATAL
            if (estadoEntradaL.PotencialRespectoTierra > 0.0)
            {
                _ocurrioAccidenteFatal = true;
                string desc = "ACCIDENTE ELÉCTRICO (Electrocución): Intentaste reemplazar "
                    + CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                    + " con 220 V activos en su borne de entrada.";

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
                        + " sin verificar previamente 0 V en su entrada con el multímetro tras cortar PIA General.");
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

                mensaje = infraccionSinVerificar
                    ? "Térmica C1 reemplazada y reparada, pero se registró infracción grave por NO verificar 0 V antes de intervenir."
                    : "Térmica C1 dañada reemplazada con corte y verificación segura de 0 V. Podés rearmar el tablero y probar las cargas.";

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

            OnModuloIntervenido?.Invoke(resultado);
            OnEstadoTableroCambiado?.Invoke();
            return resultado;
        }

        /// <summary>
        /// Solicita una pista técnica contextual (permitida en Modo Guiado / Práctica; bloqueada en Modo Evaluación).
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
            string pista = ConstruirPistaContextual();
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

            DictamenTecnico220V correcto = EvaluadorTelemetria220V.ObtenerDictamenCorrecto(EscenarioActual);
            if (dictamen != correcto)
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
                MidioFaseNeutro220V = _midioFaseNeutro220V,
                MidioFaseTierra220V = _midioFaseTierra220V,
                MidioNeutroTierra0V = _midioNeutroTierra0V,
                ProboBotonTestDiferencial = _proboBotonTestDiferencial,
                AplicoMetodoDescarte = _aplicoMetodoDescarte,
                IntentosRearmeSinDescarte = _intentosRearmeSinDescarte,
                DiagnosticoC1ConTester = _diagnosticoC1ConTester,
                VerificoCeroVoltsAntesDeReemplazar = _verificoCeroVoltsAntesDeReemplazar,
                VecesIntervencionSinVerificarCeroVolts = _vecesIntervencionSinVerificarCeroVolts,
                VecesCambiapiezas = _vecesCambiapiezas,
                VecesFusibleQuemado = _multimetro.VecesFusibleQuemado,
                TotalMedicionesValidas = _totalMedicionesValidas,
                TotalAyudasSolicitadas = _totalAyudasSolicitadas,
                TotalIntentosAyudaBloqueados = _totalIntentosAyudaBloqueados,
                Infracciones = _infracciones,
                LineaDeTiempo = _lineaDeTiempo
            };

            _ultimoResultado = EvaluadorTelemetria220V.Evaluar(ctx);
            OnSesionFinalizada?.Invoke(_ultimoResultado);
            OnEstadoTableroCambiado?.Invoke();
            return _ultimoResultado;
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
            }
            else
            {
                bool esNPE = (eNegro.TieneNeutro && eRojo.EsTierra) || (eRojo.TieneNeutro && eNegro.EsTierra);
                if (esNPE) _midioNeutroTierra0V = true;

                // En Práctica 3: detectar 0 V en Salida L de C1 contra Neutro o PE con la llave arriba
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
                    // El peine superior alimenta las entradas de C1, C2 y C3 directamente
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC1Iluminacion);
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC2Tomas);
                    _modulosVerificadosCeroVoltsTrasCorte.Add(ModuloTablero220V.PiaC3Taller);
                    break;
            }
        }

        private string ConstruirPistaContextual()
        {
            if (_multimetro.FusibleQuemado)
            {
                return "El fusible del multímetro está quemado (FUSE ERR). Usá 'Reemplazar Fusible' y cambiá la escala a V~ 600V para medir con tensión.";
            }

            switch (EscenarioActual)
            {
                case EscenarioMonofasico220V.Practica1_InspeccionYProtecciones:
                    if (!_midioFaseNeutro220V) return "Activá [2] TESTER en V~ 600V. Fijá Punta Negra (clic der.) en un borne Neutro (Celeste) y tocá Fase (Marrón) con clic izq.";
                    if (!_midioFaseTierra220V) return "Ahora fijá Punta Negra (clic der.) en la Barra PE y medí Fase (Marrón) para comprobar 220 V~ respecto a tierra.";
                    if (!_midioNeutroTierra0V) return "Medí entre un borne Neutro (Celeste) y Barra PE para confirmar 0 V~.";
                    if (!_proboBotonTestDiferencial) return "Cambiá a [1] MANO y presioná el botón azul 'T' (Test) del Diferencial para comprobar su disparo real.";
                    if (!CargaC1Activa || !CargaC2Activa || !CargaC3Activa) return "Rearmá el Diferencial para dejar los 3 circuitos con servicio activo antes de emitir dictamen.";
                    return "Todas las comprobaciones están listas. Presioná 'Emitir Dictamen' arriba.";

                case EscenarioMonofasico220V.Practica2_FugaTierraC2:
                    if (_llaves[ModuloTablero220V.Diferencial] != EstadoLlave220V.Arriba)
                        return "Aplicá método de descarte: bajá C1, C2 y C3 primero, luego subí el Diferencial y probá subir cada circuito de a uno.";
                    if (!CargaC1Activa || !CargaC3Activa)
                        return "El Diferencial ya sostiene. Subí de a uno los circuitos sanos (C1 y C3) para identificar cuál provoca el disparo.";
                    return "Circuito en falla (C2 Tomas) aislado y C1 + C3 con servicio. Ya podés 'Emitir Dictamen'.";

                case EscenarioMonofasico220V.Practica3_TermicaC1Danada:
                    if (!_diagnosticoC1ConTester)
                        return "Usá [2] TESTER en V~ 600V para medir Entrada L y Salida L de PIA C1 (Luces) contra Neutro o Barra PE.";
                    if (!_fallaReparada)
                    {
                        if (_llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba)
                            return "Antes de reemplazar C1, cortá la PIA General (C25) para trabajar sin tensión.";
                        if (!_modulosVerificadosCeroVoltsTrasCorte.Contains(ModuloTablero220V.PiaC1Iluminacion))
                            return "Confirmá 0 V~ con el tester en C1 Entrada L respecto a Neutro o Barra PE antes de reemplazar el módulo.";
                        return "Ausencia de tensión verificada. Activá [3] REEMPLAZAR MÓDULO y hacé clic en PIA C1.";
                    }
                    if (!CargaC1Activa || !CargaC2Activa || !CargaC3Activa)
                        return "PIA C1 reemplazada. Subí PIA General, Diferencial y C1/C2/C3 para verificar que los 3 testigos enciendan.";
                    return "Falla reparada y servicio restituido. Presioná 'Emitir Dictamen'.";

                default:
                    return "Inspeccioná el tablero y emití dictamen técnico.";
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
