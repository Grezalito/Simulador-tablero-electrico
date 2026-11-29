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
    /// Orquesta el motor de dominio puro <see cref="MotorTableroMonofasico"/>, el modo de herramienta activa
    /// y la exportación offline de telemetría JSON v1.0 mediante <see cref="ExportadorTelemetriaLocal"/>.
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
            EstablecerHerramienta(ModoHerramienta220V.ManoOperar);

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
            if (herramienta == ModoHerramienta220V.TesterMultimetro && _motor.Multimetro.ModoActual == ModoMultimetro.Off)
            {
                _motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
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
                    "Modo TESTER activo: hacé clic en los bornes (Clic der.: Punta Negra | Clic izq.: Punta Roja) o cambiá a [1] MANO.",
                    EstiloHud.Alerta);
                return;
            }

            bool disparo = _motor.AlternarLlave(modulo);
            EstadoLlave220V estado = _motor.ObtenerEstadoLlave(modulo);
            if (disparo)
            {
                OnMensajeFeedback?.Invoke(
                    "¡DISPARO DIFERENCIAL (>30 mA)! El disyuntor saltó al energizar circuito con fuga a tierra.",
                    EstiloHud.Peligro);
            }
            else
            {
                OnMensajeFeedback?.Invoke(
                    CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo) + " -> " + (estado == EstadoLlave220V.Arriba ? "ON (Arriba)" : "OFF (Abajo)"),
                    EstiloHud.Acento);
            }
        }

        public void EjecutarReemplazoModulo(ModuloTablero220V modulo)
        {
            if (!SesionActiva) return;
            ResultadoIntervencion220V res = _motor.ReemplazarModulo(modulo);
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
                    ? "Botón Test (T): Disparo mecánico/eléctrico verificado (Diferencial en estado DISPARADA)."
                    : "Botón Test (T): Sin disparo (el diferencial no está arriba o no recibe 220 V en su entrada).",
                disparo ? EstiloHud.Exito : EstiloHud.Alerta);
        }

        public void SeleccionarModoMultimetro(ModoMultimetro modo)
        {
            _motor.SeleccionarModoMultimetro(modo);
            if (modo != ModoMultimetro.Off)
            {
                EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }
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
                OnMensajeFeedback?.Invoke("Punta Negra (cocodrilo) desconectada.", EstiloHud.Secundario);
                return;
            }

            _motor.FijarPuntaNegra(borne);
            OnMensajeFeedback?.Invoke(
                "Punta Negra (cocodrilo) fijada en: " + CatalogoTextosMonofasico220V.ObtenerNombreBorne(borne),
                EstiloHud.Acento);
        }

        public void ApoyarPuntaRoja(BorneMonofasicoId borne)
        {
            if (!SesionActiva) return;

            if (_herramientaActual != ModoHerramienta220V.TesterMultimetro)
            {
                EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }

            if (!_motor.Multimetro.PuntaNegraFijada.HasValue)
            {
                _motor.ApoyarPuntaRoja(borne);
                OnMensajeFeedback?.Invoke(
                    "Fijá la Punta Negra (cocodrilo) con CLIC DERECHO en un borne de referencia (ej. Neutro Celeste o Barra PE).",
                    EstiloHud.Alerta);
                return;
            }

            ResultadoMedicion? med = _motor.ApoyarPuntaRoja(borne);
            if (med != null)
            {
                Color c = med.FusibleQuemadoActivo ? EstiloHud.Peligro : (med.VoltajeMedido >= 200.0 ? EstiloHud.Alerta : EstiloHud.Exito);
                OnMensajeFeedback?.Invoke("TESTER: " + med.TextoDisplay + " — " + med.DescripcionTecnica, c);
            }
        }

        public void ReemplazarFusibleTester()
        {
            if (!SesionActiva) return;
            if (_motor.ReemplazarFusibleMultimetro())
            {
                OnMensajeFeedback?.Invoke("Fusible del multímetro reemplazado. Verificá la escala antes de medir.", EstiloHud.Alerta);
            }
        }

        public void SolicitarPista()
        {
            if (!SesionActiva) return;
            string pista = _motor.SolicitarPista(out bool concedida);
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
