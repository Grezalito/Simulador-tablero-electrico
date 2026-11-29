#nullable enable
using System;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;

namespace TableroSimulador.Presentation.Monofasico220V
{
    public enum ModoHerramienta220V
    {
        ManoOperar = 1,
        TesterMultimetro = 2,
        ReemplazarModulo = 3
    }

    /// <summary>
    /// Controlador central de Unity para el Módulo 1 (Tablero Monofásico 220 V ~ 50 Hz).
    /// Orquesta el motor de dominio puro <see cref="MotorTableroMonofasico"/>, el modo de herramienta activa,
    /// feedback vivo en español simple y exportación offline de telemetría JSON v1.0.
    /// </summary>
    public sealed class TableroMonofasicoController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private ExportadorTelemetriaLocal? _exportador;
        [SerializeField] private bool _iniciarAutomaticamenteEnStart = false;

        private readonly MotorTableroMonofasico _motor = new MotorTableroMonofasico();
        private ModoHerramienta220V _herramientaActual = ModoHerramienta220V.ManoOperar;
        private MetadatosSesion? _ultimosMetadatos;
        private EscenarioMonofasico220V _ultimoEscenario = EscenarioMonofasico220V.Practica1_InspeccionYProtecciones;
        private ModoSimulacion _ultimoModo = ModoSimulacion.Guiado;
        private string _ultimaRutaJson = string.Empty;

        public MotorTableroMonofasico Motor => _motor;
        public ModoHerramienta220V HerramientaActual => _herramientaActual;
        public bool SesionActiva => _motor.SesionActiva;
        public EscenarioMonofasico220V EscenarioActual => _motor.EscenarioActual;
        public ModoSimulacion ModoActual => _motor.ModoActual;
        public EstadoMultimetro Multimetro => _motor.Multimetro;
        public ResultadoEvaluacion220V? UltimoResultado => _motor.UltimoResultado;
        public string UltimaRutaJson => _ultimaRutaJson;
        public double SegundosTranscurridos => _motor.SegundosTranscurridos;
        public bool CargaC1Activa => _motor.CargaC1Activa;
        public bool CargaC2Activa => _motor.CargaC2Activa;
        public bool CargaC3Activa => _motor.CargaC3Activa;
        public bool PuedeAbrirCarpetaTelemetria => _exportador != null && _exportador.PuedeAbrirCarpeta;

        public event Action? OnEstadoTableroActualizado;
        public event Action? OnSesionIniciada;
        public event Action<ModoHerramienta220V>? OnHerramientaCambiada;
        public event Action<ModuloTablero220V, EstadoLlave220V, bool>? OnLlaveAccionada;
        public event Action<bool>? OnBotonTestPresionado;
        public event Action<ResultadoMedicion>? OnMedicionRealizada;
        public event Action<ResultadoMedicion>? OnFusibleQuemado;
        public event Action<ResultadoIntervencion220V>? OnModuloIntervenido;
        public event Action<RegistroAccidente>? OnAccidenteElectrico;
        public event Action<ResultadoEvaluacion220V, string>? OnSesionFinalizada;
        public event Action<string, Color>? OnMensajeFeedback;
        public event Action<string, bool>? OnPistaSolicitada;

        private void Awake()
        {
            if (_exportador == null)
            {
                _exportador = GetComponent<ExportadorTelemetriaLocal>();
            }
        }

        private void OnEnable()
        {
            _motor.OnEstadoTableroCambiado += ManejarEstadoCambiado;
            _motor.OnLlaveCambiada += ManejarLlaveCambiada;
            _motor.OnMedicionRealizada += ManejarMedicionRealizada;
            _motor.OnFusibleQuemado += ManejarFusibleQuemado;
            _motor.OnModuloIntervenido += ManejarModuloIntervenido;
            _motor.OnAccidenteElectrico += ManejarAccidenteElectrico;
            _motor.OnSesionFinalizada += ManejarSesionFinalizada;
        }

        private void OnDisable()
        {
            _motor.OnEstadoTableroCambiado -= ManejarEstadoCambiado;
            _motor.OnLlaveCambiada -= ManejarLlaveCambiada;
            _motor.OnMedicionRealizada -= ManejarMedicionRealizada;
            _motor.OnFusibleQuemado -= ManejarFusibleQuemado;
            _motor.OnModuloIntervenido -= ManejarModuloIntervenido;
            _motor.OnAccidenteElectrico -= ManejarAccidenteElectrico;
            _motor.OnSesionFinalizada -= ManejarSesionFinalizada;
        }

        private void Start()
        {
            if (_iniciarAutomaticamenteEnStart && !_motor.SesionActiva)
            {
                IniciarNuevaSesion(
                    EscenarioMonofasico220V.Practica1_InspeccionYProtecciones,
                    ModoSimulacion.Guiado,
                    new MetadatosSesion(simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico, modo: ModoSimulacion.Guiado));
            }
        }

        public void IniciarNuevaSesion(
            EscenarioMonofasico220V escenario,
            ModoSimulacion modo,
            MetadatosSesion metadatos)
        {
            _ultimoEscenario = escenario;
            _ultimoModo = modo;
            _ultimosMetadatos = metadatos;
            _ultimaRutaJson = string.Empty;

            _motor.IniciarSesion(escenario, metadatos, modo);
            _motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            _herramientaActual = ModoHerramienta220V.ManoOperar;

            OnHerramientaCambiada?.Invoke(_herramientaActual);
            OnSesionIniciada?.Invoke();
            OnEstadoTableroActualizado?.Invoke();
        }

        public void ReiniciarSesionActual()
        {
            MetadatosSesion baseMeta = _ultimosMetadatos ?? new MetadatosSesion(
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                modo: _ultimoModo);

            MetadatosSesion renovados = new MetadatosSesion(
                sesionId: null,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: baseMeta.NombreOperario,
                identificadorOperario: baseMeta.IdentificadorOperario,
                institucionOEmpresa: baseMeta.InstitucionOEmpresa,
                cohorteOCurso: baseMeta.CohorteOCurso,
                modo: _ultimoModo,
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(_ultimoEscenario),
                plataforma: baseMeta.Plataforma,
                versionSimulador: baseMeta.VersionSimulador);

            IniciarNuevaSesion(_ultimoEscenario, _ultimoModo, renovados);
        }

        public void EstablecerHerramienta(ModoHerramienta220V herramienta)
        {
            if (_herramientaActual == herramienta)
            {
                return;
            }

            _herramientaActual = herramienta;

            if (SesionActiva)
            {
                if (herramienta == ModoHerramienta220V.ReemplazarModulo)
                {
                    if (HayTensionEnTablero())
                    {
                        OnMensajeFeedback?.Invoke(
                            "MODO INTERVENCIÓN: ¡Atención! Aún hay 220 V en el tablero. Cortá la PIA General y verificá 0 V antes de tocar un módulo.",
                            EstiloHud.Alerta);
                    }
                    else if (!AlgunModuloVerificadoCeroVolts())
                    {
                        OnMensajeFeedback?.Invoke(
                            "MODO INTERVENCIÓN: Recordá verificar 0 V con [2] Tester antes de reemplazar el módulo.",
                            EstiloHud.Alerta);
                    }
                    else
                    {
                        OnMensajeFeedback?.Invoke(
                            "MODO INTERVENCIÓN activo: hacé clic en el módulo DIN a reemplazar ([Esc] para cancelar).",
                            EstiloHud.Alerta);
                    }
                }
                else if (herramienta == ModoHerramienta220V.TesterMultimetro && _motor.Multimetro.ModoActual == ModoMultimetro.Off)
                {
                    OnMensajeFeedback?.Invoke(
                        "El tester está en OFF: elegí V~ 600V o Ω en el panel derecho.",
                        EstiloHud.Alerta);
                }
            }

            OnHerramientaCambiada?.Invoke(_herramientaActual);
            OnEstadoTableroActualizado?.Invoke();
        }

        public void OperarPalancaModulo(ModuloTablero220V modulo)
        {
            if (!SesionActiva) return;

            if (_herramientaActual == ModoHerramienta220V.ReemplazarModulo)
            {
                EjecutarReemplazoModulo(modulo);
                return;
            }

            if (_herramientaActual == ModoHerramienta220V.TesterMultimetro)
            {
                OnMensajeFeedback?.Invoke(
                    "Modo TESTER activo: tocá los bornes iluminados (Clic der.: Negra | Clic izq.: Roja) o pulsá [Esc] / [1] MANO.",
                    EstiloHud.Alerta);
                return;
            }

            bool disparo = _motor.AlternarLlave(modulo);
            EstadoLlave220V estado = _motor.ObtenerEstadoLlave(modulo);
            if (disparo)
            {
                OnMensajeFeedback?.Invoke(
                    "¡SALTO DE DIFERENCIAL! Fuga a tierra detectada en una rama energizada.",
                    EstiloHud.Peligro);
            }
            else if (modulo == ModuloTablero220V.PiaGeneral)
            {
                OnMensajeFeedback?.Invoke(
                    estado == EstadoLlave220V.Arriba
                        ? "PIA General: ENERGIZADA (220 V aguas abajo)"
                        : "PIA General: CORTADA (0 V aguas abajo)",
                    estado == EstadoLlave220V.Arriba ? EstiloHud.Acento : EstiloHud.Exito);
            }
            else
            {
                OnMensajeFeedback?.Invoke(
                    CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                        + (estado == EstadoLlave220V.Arriba ? ": ENERGIZADA (ON)" : ": CORTADA (OFF)"),
                    EstiloHud.Acento);
            }
        }

        public void EjecutarReemplazoModulo(ModuloTablero220V modulo)
        {
            if (!SesionActiva) return;

            ResultadoIntervencion220V res = _motor.ReemplazarModulo(modulo);

            // Auto-retorno inmediato a [1] MANO tras completar un reemplazo para evitar electrocuciones accidentales
            if (SesionActiva && _herramientaActual != ModoHerramienta220V.ManoOperar)
            {
                _herramientaActual = ModoHerramienta220V.ManoOperar;
                OnHerramientaCambiada?.Invoke(_herramientaActual);
                OnEstadoTableroActualizado?.Invoke();
            }

            Color color = res.OcurrioAccidenteFatal
                ? EstiloHud.Peligro
                : (res.InfraccionSinVerificarCeroVolts || res.PenalizacionCambiapiezas ? EstiloHud.Alerta : EstiloHud.Exito);
            OnMensajeFeedback?.Invoke(res.Mensaje, color);
        }

        public void PresionarBotonTest()
        {
            if (!SesionActiva) return;
            bool disparo = _motor.PresionarBotonTestDiferencial();
            OnBotonTestPresionado?.Invoke(disparo);
            OnMensajeFeedback?.Invoke(
                disparo
                    ? "¡Prueba exitosa! El botón Test (T) disparó el Diferencial correctamente."
                    : _motor.UltimoMensajeDiagnostico,
                disparo ? EstiloHud.Exito : EstiloHud.Alerta);
        }

        public void SeleccionarModoMultimetro(ModoMultimetro modo)
        {
            _motor.SeleccionarModoMultimetro(modo);

            if (modo == ModoMultimetro.Off)
            {
                if (SesionActiva)
                {
                    OnMensajeFeedback?.Invoke("Multímetro en OFF. Elegí V~ 600V o Ω CONT. para medir.", EstiloHud.Secundario);
                }
                return;
            }

            if (_herramientaActual != ModoHerramienta220V.TesterMultimetro)
            {
                EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }

            // Si ambas puntas ya estaban apoyadas, refrescar lectura inmediata en la nueva escala
            if (SesionActiva
                && _motor.Multimetro.PuntaNegraFijada.HasValue
                && _motor.Multimetro.PuntaRojaActual.HasValue)
            {
                ResultadoMedicion med = _motor.Medir(
                    _motor.Multimetro.PuntaNegraFijada.Value,
                    _motor.Multimetro.PuntaRojaActual.Value);
                EmitirFeedbackMedicion(med);
            }
        }

        public void SoltarPuntasTester()
        {
            if (!SesionActiva) return;
            if (!_motor.Multimetro.PuntaNegraFijada.HasValue && !_motor.Multimetro.PuntaRojaActual.HasValue)
            {
                return;
            }

            _motor.SoltarPuntas();
            OnMensajeFeedback?.Invoke("Puntas del tester desconectadas del tablero.", EstiloHud.Secundario);
        }

        public void CerrarTesterAVolverMano()
        {
            if (!SesionActiva) return;
            if (_motor.Multimetro.PuntaNegraFijada.HasValue || _motor.Multimetro.PuntaRojaActual.HasValue)
            {
                _motor.SoltarPuntas();
            }

            if (_herramientaActual != ModoHerramienta220V.ManoOperar)
            {
                _herramientaActual = ModoHerramienta220V.ManoOperar;
                OnHerramientaCambiada?.Invoke(_herramientaActual);
                OnEstadoTableroActualizado?.Invoke();
            }

            OnMensajeFeedback?.Invoke("Tester guardado. Herramienta activa: [1] MANO.", EstiloHud.Secundario);
        }

        public void FijarOSoltarPuntaNegra(BorneMonofasicoId borne)
        {
            if (!SesionActiva) return;

            if (_herramientaActual != ModoHerramienta220V.TesterMultimetro)
            {
                EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }

            if (_motor.Multimetro.PuntaNegraFijada.HasValue && _motor.Multimetro.PuntaNegraFijada.Value == borne)
            {
                _motor.FijarPuntaNegra(null);
                OnMensajeFeedback?.Invoke("Punta Negra desconectada.", EstiloHud.Secundario);
                return;
            }

            if (_motor.Multimetro.ModoActual == ModoMultimetro.Off)
            {
                _motor.FijarPuntaNegra(borne);
                OnMensajeFeedback?.Invoke("El tester está en OFF: elegí V~ 600V o Ω en el panel derecho.", EstiloHud.Alerta);
                return;
            }

            _motor.FijarPuntaNegra(borne);
            if (_motor.Multimetro.PuntaRojaActual.HasValue && _motor.Multimetro.UltimaMedicion != null)
            {
                EmitirFeedbackMedicion(_motor.Multimetro.UltimaMedicion);
            }
            else
            {
                OnMensajeFeedback?.Invoke(
                    "Punta Negra fijada en " + CatalogoTextosMonofasico220V.ObtenerNombreBorne(borne) + ". Tocá un borne con clic izq. para medir.",
                    EstiloHud.Acento);
            }
        }

        public void ApoyarPuntaRoja(BorneMonofasicoId borne)
        {
            if (!SesionActiva) return;

            if (_herramientaActual != ModoHerramienta220V.TesterMultimetro)
            {
                EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }

            if (_motor.Multimetro.ModoActual == ModoMultimetro.Off)
            {
                _motor.ApoyarPuntaRoja(borne);
                OnMensajeFeedback?.Invoke("El tester está en OFF: elegí V~ 600V o Ω en el panel derecho.", EstiloHud.Alerta);
                return;
            }

            if (!_motor.Multimetro.PuntaNegraFijada.HasValue)
            {
                _motor.ApoyarPuntaRoja(borne);
                OnMensajeFeedback?.Invoke(
                    "Punta Roja en " + CatalogoTextosMonofasico220V.ObtenerNombreBorne(borne)
                        + ". Fijá primero la Punta Negra con clic derecho en Neutro o Barra PE.",
                    EstiloHud.Alerta);
                return;
            }

            ResultadoMedicion? med = _motor.ApoyarPuntaRoja(borne);
            if (med != null)
            {
                EmitirFeedbackMedicion(med);
            }
        }

        public void ReemplazarFusibleTester()
        {
            if (!SesionActiva) return;
            if (_motor.ReemplazarFusible())
            {
                OnMensajeFeedback?.Invoke(
                    "Fusible reemplazado. Elegí escala V~ 600V si vas a medir con tensión viva.",
                    EstiloHud.Exito);
            }
        }

        public void SolicitarPista()
        {
            if (!SesionActiva) return;
            string pista = _motor.SolicitarPista(out bool concedida);
            OnPistaSolicitada?.Invoke(pista, concedida);
            OnMensajeFeedback?.Invoke(pista, concedida ? EstiloHud.Acento : EstiloHud.Alerta);
        }

        public void EmitirDictamen(DictamenTecnico220V dictamen)
        {
            if (!SesionActiva) return;
            _motor.EmitirDictamen(dictamen);
        }

        public void AbrirCarpetaTelemetria()
        {
            _exportador?.AbrirCarpeta();
        }

        public EstadoLlave220V ObtenerEstadoLlave(ModuloTablero220V modulo)
        {
            return _motor.ObtenerEstadoLlave(modulo);
        }

        public bool HayTensionEnTablero()
        {
            return _motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaGeneral_SalidaL).TieneFase;
        }

        private bool AlgunModuloVerificadoCeroVolts()
        {
            return _motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.Diferencial)
                || _motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.PiaC1Iluminacion)
                || _motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.PiaC2Tomas)
                || _motor.EstaModuloVerificadoCeroVolts(ModuloTablero220V.PiaC3Taller);
        }

        private void EmitirFeedbackMedicion(ResultadoMedicion med)
        {
            if (med.RazonDiagnostico == RazonDiagnostico220V.FusibleQuemado)
            {
                OnMensajeFeedback?.Invoke(
                    "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos. Presioná 'Reemplazar Fusible' en el tester.",
                    EstiloHud.Peligro);
                return;
            }

            if (med.RazonDiagnostico == RazonDiagnostico220V.TesterApagado)
            {
                OnMensajeFeedback?.Invoke(
                    "El tester está en OFF: elegí V~ 600V o Ω en el panel derecho.",
                    EstiloHud.Alerta);
                return;
            }

            Color c = med.VoltajeMedido >= 200.0 ? EstiloHud.Alerta : EstiloHud.Exito;
            OnMensajeFeedback?.Invoke("TESTER: " + med.TextoDisplay + " — " + med.DescripcionTecnica, c);
        }

        private void ManejarEstadoCambiado()
        {
            OnEstadoTableroActualizado?.Invoke();
        }

        private void ManejarLlaveCambiada(ModuloTablero220V modulo, EstadoLlave220V estado, bool disparo)
        {
            OnLlaveAccionada?.Invoke(modulo, estado, disparo);
        }

        private void ManejarMedicionRealizada(ResultadoMedicion medicion)
        {
            OnMedicionRealizada?.Invoke(medicion);
        }

        private void ManejarFusibleQuemado(ResultadoMedicion medicion)
        {
            OnFusibleQuemado?.Invoke(medicion);
        }

        private void ManejarModuloIntervenido(ResultadoIntervencion220V intervencion)
        {
            OnModuloIntervenido?.Invoke(intervencion);
        }

        private void ManejarAccidenteElectrico(RegistroAccidente accidente)
        {
            OnAccidenteElectrico?.Invoke(accidente);
        }

        private void ManejarSesionFinalizada(ResultadoEvaluacion220V resultado)
        {
            _ultimaRutaJson = string.Empty;
            if (_exportador != null)
            {
                try
                {
                    _ultimaRutaJson = _exportador.Guardar(resultado.ReporteTelemetria);
                }
                catch (Exception ex)
                {
                    Debug.LogError("[TableroMonofasicoController] Error exportando telemetría JSON v1.0: " + ex.Message);
                }
            }

            OnSesionFinalizada?.Invoke(resultado, _ultimaRutaJson);
        }
    }
}
