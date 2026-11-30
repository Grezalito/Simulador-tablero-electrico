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
        ReemplazarModulo = 3,
        PinzaAmperometrica = 4
    }

    /// <summary>
    /// Controlador central de Unity para el Módulo 1 (Tablero Monofásico 220 V ~ 50 Hz · AEA 90364).
    /// Orquesta los 7 niveles del motor <see cref="MotorTableroMonofasico"/>, la visión de Flujo 220 V [F],
    /// los objetivos en vivo (✓), el multímetro 3D y la exportación offline de telemetría JSON v1.0.
    /// </summary>
    public sealed class TableroMonofasicoController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private ExportadorTelemetriaLocal? _exportador;
        [SerializeField] private bool _iniciarAutomaticamenteEnStart = false;

        private readonly MotorTableroMonofasico _motor = new MotorTableroMonofasico();
        private ModoHerramienta220V _herramientaActual = ModoHerramienta220V.ManoOperar;
        private MetadatosSesion? _ultimosMetadatos;
        private EscenarioMonofasico220V _ultimoEscenario = EscenarioMonofasico220V.Nivel0_ExploracionYFlujo;
        private PlantillaEscenario220V? _ultimaPlantilla;
        private ModoSimulacion _ultimoModo = ModoSimulacion.Guiado;
        private string _ultimaRutaJson = string.Empty;
        private string _ultimaRutaRadiografiaJson = string.Empty;
        private bool _visionFlujo220VActiva;
        private ModuloTablero220V? _moduloSeleccionadoParaArmado;
        private ColorConductorIRAM _colorCableSeleccionado = ColorConductorIRAM.MarronFase;
        private SeccionConductorMm2 _seccionCableSeleccionada = SeccionConductorMm2.Seccion4_0;
        private PuntoConexionObra220V? _borneOrigenCableadoSeleccionado;

        public MotorTableroMonofasico Motor => _motor;
        public ModoHerramienta220V HerramientaActual => _herramientaActual;
        public bool SesionActiva => _motor.SesionActiva;
        public EscenarioMonofasico220V EscenarioActual => _motor.EscenarioActual;
        public ModoSimulacion ModoActual => _motor.ModoActual;
        public bool ModoArmadoDinActivo => _motor.SesionActiva && _motor.RequiereArmadoDin && _motor.EtapaObra1BActual == EtapaObra1B.Etapa1_SeleccionYMontajeDin;
        public bool ModoCableadoObraActivo => _motor.SesionActiva && _motor.RequiereArmadoDin && _motor.EtapaObra1BActual == EtapaObra1B.Etapa2_CableadoPuntoAPunto;
        public ModuloTablero220V? ModuloSeleccionadoParaArmado => _moduloSeleccionadoParaArmado;
        public ColorConductorIRAM ColorCableSeleccionado => _colorCableSeleccionado;
        public SeccionConductorMm2 SeccionCableSeleccionada => _seccionCableSeleccionada;
        public PuntoConexionObra220V? BorneOrigenCableadoSeleccionado => _borneOrigenCableadoSeleccionado;
        public PlantillaValidada220V? PlantillaActiva => _motor.PlantillaActiva;
        public bool VisionFlujo220VActiva => _visionFlujo220VActiva && _motor.ModoActual == ModoSimulacion.Guiado && !ModoArmadoDinActivo && !ModoCableadoObraActivo;
        public EstadoMultimetro Multimetro => _motor.Multimetro;
        public ResultadoEvaluacion220V? UltimoResultado => _motor.UltimoResultado;
        public string UltimaRutaJson => _ultimaRutaJson;
        public string UltimaRutaRadiografiaJson => _ultimaRutaRadiografiaJson;
        public double SegundosTranscurridos => _motor.SegundosTranscurridos;
        public bool CargaC1Activa => _motor.CargaC1Activa;
        public bool CargaC2Activa => _motor.CargaC2Activa;
        public bool CargaC3Activa => _motor.CargaC3Activa;
        public bool PuedeAbrirCarpetaTelemetria => _exportador != null && _exportador.PuedeAbrirCarpeta;
        public bool TieneSiguienteNivel => _ultimaPlantilla == null && CatalogoTextosMonofasico220V.ObtenerSiguienteNivel(_ultimoEscenario).HasValue;

        public event Action? OnEstadoTableroActualizado;
        public event Action? OnSesionIniciada;
        public event Action<ModoHerramienta220V>? OnHerramientaCambiada;
        public event Action<bool>? OnVisionFlujo220VCambiada;
        public event Action<ModuloTablero220V, EstadoLlave220V, bool>? OnLlaveAccionada;
        public event Action<bool>? OnBotonTestPresionado;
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
            _motor.OnObjetivoCompletado += ManejarObjetivoCompletado;
            _motor.OnArmadoDinValidado += ManejarArmadoDinValidado;
            _motor.OnEtapaObra1BCambiada += ManejarEtapaObra1BCambiada;
            _motor.OnCableadoObraModificado += ManejarCableadoObraModificado;
            _motor.OnCableadoObraValidado += ManejarCableadoObraValidado;
            _motor.OnCortocircuitoPorCableado += ManejarCortocircuitoPorCableado;
            _motor.OnDisparoPorSobrecargaTermica += ManejarDisparoPorSobrecargaTermica;
            _motor.OnPinzaMedicionRealizada += ManejarPinzaMedicionRealizada;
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
            _motor.OnObjetivoCompletado -= ManejarObjetivoCompletado;
            _motor.OnArmadoDinValidado -= ManejarArmadoDinValidado;
            _motor.OnEtapaObra1BCambiada -= ManejarEtapaObra1BCambiada;
            _motor.OnCableadoObraModificado -= ManejarCableadoObraModificado;
            _motor.OnCableadoObraValidado -= ManejarCableadoObraValidado;
            _motor.OnCortocircuitoPorCableado -= ManejarCortocircuitoPorCableado;
            _motor.OnDisparoPorSobrecargaTermica -= ManejarDisparoPorSobrecargaTermica;
            _motor.OnPinzaMedicionRealizada -= ManejarPinzaMedicionRealizada;
            _motor.OnSesionFinalizada -= ManejarSesionFinalizada;
        }

        private void Update()
        {
            if (_motor.SesionActiva && !ModoArmadoDinActivo && !ModoCableadoObraActivo)
            {
                _motor.AvanzarTiempo(Time.deltaTime);
            }
        }

        private void Start()
        {
            if (_iniciarAutomaticamenteEnStart && !_motor.SesionActiva)
            {
                IniciarNuevaSesion(
                    EscenarioMonofasico220V.Nivel0_ExploracionYFlujo,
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
            _ultimaPlantilla = null;
            _ultimoModo = modo;
            _ultimosMetadatos = metadatos;
            _ultimaRutaJson = string.Empty;
            _ultimaRutaRadiografiaJson = string.Empty;
            _moduloSeleccionadoParaArmado = null;
            _borneOrigenCableadoSeleccionado = null;
            _colorCableSeleccionado = ColorConductorIRAM.MarronFase;
            _seccionCableSeleccionada = SeccionConductorMm2.Seccion4_0;

            _motor.IniciarSesion(escenario, metadatos, modo);
            if (escenario == EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN)
            {
                _motor.HabilitarCableadoInteractivoObra1B();
            }
            // En Nivel 1 arranca en Off para que el alumno practique seleccionar V~ 600V; en el resto arranca listo en V~ 600V
            if (escenario != EscenarioMonofasico220V.Nivel1_EscuelaMultimetro)
            {
                _motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            }

            _herramientaActual = escenario == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica
                ? ModoHerramienta220V.PinzaAmperometrica
                : ModoHerramienta220V.ManoOperar;
            _visionFlujo220VActiva = modo == ModoSimulacion.Guiado && escenario == EscenarioMonofasico220V.Nivel0_ExploracionYFlujo;

            OnHerramientaCambiada?.Invoke(_herramientaActual);
            OnVisionFlujo220VCambiada?.Invoke(VisionFlujo220VActiva);
            OnSesionIniciada?.Invoke();
            OnEstadoTableroActualizado?.Invoke();
        }

        public ResultadoValidacionPlantilla220V IniciarNuevaSesionDesdePlantilla(
            PlantillaEscenario220V plantilla,
            ModoSimulacion modo,
            MetadatosSesion metadatos)
        {
            ResultadoValidacionPlantilla220V val = _motor.IniciarDesdePlantilla(plantilla, modo, metadatos);
            if (!val.EsValida || val.PlantillaSanitizada == null)
            {
                return val;
            }

            _ultimaPlantilla = plantilla;
            _ultimoEscenario = val.PlantillaSanitizada.EscenarioBase;
            _ultimoModo = modo;
            _ultimosMetadatos = metadatos;
            _ultimaRutaJson = string.Empty;
            _moduloSeleccionadoParaArmado = null;

            _motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            _herramientaActual = ModoHerramienta220V.ManoOperar;
            _visionFlujo220VActiva = false;

            OnHerramientaCambiada?.Invoke(_herramientaActual);
            OnVisionFlujo220VCambiada?.Invoke(false);
            OnSesionIniciada?.Invoke();
            OnEstadoTableroActualizado?.Invoke();
            return val;
        }

        public void ReiniciarSesionActual()
        {
            if (_ultimaPlantilla != null)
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
                    escenario: baseMeta.Escenario,
                    plataforma: baseMeta.Plataforma,
                    versionSimulador: baseMeta.VersionSimulador);

                IniciarNuevaSesionDesdePlantilla(_ultimaPlantilla, _ultimoModo, renovados);
                return;
            }

            IniciarConEscenario(_ultimoEscenario);
        }

        public void SeleccionarModuloBandejaArmado(ModuloTablero220V modulo)
        {
            if (!ModoArmadoDinActivo) return;

            if (_moduloSeleccionadoParaArmado.HasValue && _moduloSeleccionadoParaArmado.Value == modulo)
            {
                _moduloSeleccionadoParaArmado = null;
                OnMensajeFeedback?.Invoke("Selección de módulo cancelada.", EstiloHud.Secundario);
                OnEstadoTableroActualizado?.Invoke();
                return;
            }

            _moduloSeleccionadoParaArmado = modulo;
            OnMensajeFeedback?.Invoke(
                "Módulo elegido: " + ObtenerNombreModuloDinamico(modulo) + ". Hacé clic en una ranura POS 1..POS 5 del riel DIN.",
                EstiloHud.Acento);
            OnEstadoTableroActualizado?.Invoke();
        }

        public void InteractuarRanuraDin(int slotIndex)
        {
            if (!ModoArmadoDinActivo) return;
            if (slotIndex < 0 || slotIndex >= ValidadorArmadoDinAEA.CantidadRanuras) return;

            if (_moduloSeleccionadoParaArmado.HasValue)
            {
                ModuloTablero220V mod = _moduloSeleccionadoParaArmado.Value;
                _motor.ColocarModuloEnSlotDin(slotIndex, mod);
                _moduloSeleccionadoParaArmado = null;
                OnMensajeFeedback?.Invoke(
                    ObtenerNombreModuloDinamico(mod) + " montado en POS " + (slotIndex + 1) + ".",
                    EstiloHud.Acento);
                return;
            }

            ModuloTablero220V? actual = _motor.ObtenerModuloEnSlotDin(slotIndex);
            if (actual.HasValue)
            {
                _motor.QuitarModuloDeSlotDin(slotIndex);
                OnMensajeFeedback?.Invoke(
                    ObtenerNombreModuloDinamico(actual.Value) + " devuelto a la bandeja inferior.",
                    EstiloHud.Secundario);
            }
            else
            {
                OnMensajeFeedback?.Invoke(
                    "Elegí primero un módulo de la bandeja inferior y luego hacé clic en POS " + (slotIndex + 1) + ".",
                    EstiloHud.Alerta);
            }
        }

        public void InteractuarModuloEnArmadoDin(ModuloTablero220V modulo)
        {
            if (!ModoArmadoDinActivo) return;

            int slotActual = -1;
            for (int i = 0; i < ValidadorArmadoDinAEA.CantidadRanuras; i++)
            {
                ModuloTablero220V? enSlot = _motor.ObtenerModuloEnSlotDin(i);
                if (enSlot.HasValue && enSlot.Value == modulo)
                {
                    slotActual = i;
                    break;
                }
            }

            if (slotActual < 0) return;

            if (_moduloSeleccionadoParaArmado.HasValue)
            {
                ModuloTablero220V seleccionado = _moduloSeleccionadoParaArmado.Value;
                if (seleccionado == modulo)
                {
                    _motor.QuitarModuloDeSlotDin(slotActual);
                    _moduloSeleccionadoParaArmado = null;
                    OnMensajeFeedback?.Invoke(
                        ObtenerNombreModuloDinamico(modulo) + " devuelto a la bandeja inferior.",
                        EstiloHud.Secundario);
                    return;
                }

                // Si el seleccionado ya estaba en otro slot, intercambiamos ambos; si estaba en bandeja, reemplaza este slot
                int slotOtro = -1;
                for (int i = 0; i < ValidadorArmadoDinAEA.CantidadRanuras; i++)
                {
                    ModuloTablero220V? enSlot = _motor.ObtenerModuloEnSlotDin(i);
                    if (enSlot.HasValue && enSlot.Value == seleccionado)
                    {
                        slotOtro = i;
                        break;
                    }
                }

                if (slotOtro >= 0)
                {
                    _motor.IntercambiarSlotsDin(slotActual, slotOtro);
                    OnMensajeFeedback?.Invoke(
                        "Intercambiados POS " + (slotActual + 1) + " y POS " + (slotOtro + 1) + ".",
                        EstiloHud.Acento);
                }
                else
                {
                    _motor.ColocarModuloEnSlotDin(slotActual, seleccionado);
                    OnMensajeFeedback?.Invoke(
                        ObtenerNombreModuloDinamico(seleccionado) + " montado en POS " + (slotActual + 1) + " (el anterior volvió a la bandeja).",
                        EstiloHud.Acento);
                }

                _moduloSeleccionadoParaArmado = null;
                return;
            }

            _motor.QuitarModuloDeSlotDin(slotActual);
            OnMensajeFeedback?.Invoke(
                ObtenerNombreModuloDinamico(modulo) + " devuelto a la bandeja inferior para reubicar.",
                EstiloHud.Secundario);
        }

        public void ValidarArmadoDin()
        {
            if (!ModoArmadoDinActivo) return;

            ResultadoValidacionArmadoDin res = _motor.ModoObraCompleta1BActivo
                ? _motor.ConfirmarMontajeYPasarACableado()
                : _motor.ValidarArmadoDinActual();

            if (res.EsValido)
            {
                _moduloSeleccionadoParaArmado = null;
                string msg = _motor.ModoObraCompleta1BActivo
                    ? "✓ Etapa 1 aprobada. Pasás a Etapa 2: elegí Color IRAM + Sección y hacé clic en Borne Origen → Borne Destino."
                    : res.ResumenTecnico + " Ahora energizá las llaves y probá el botón Test (T).";
                OnMensajeFeedback?.Invoke(msg, EstiloHud.Exito);
            }
            else
            {
                OnMensajeFeedback?.Invoke(res.ResumenTecnico, EstiloHud.Peligro);
            }
        }

        public void CiclarCalibreModuloObra1B(ModuloTablero220V modulo)
        {
            if (!ModoArmadoDinActivo || modulo == ModuloTablero220V.Diferencial) return;

            CalibreTermica220V actual = _motor.ObtenerCalibreSeleccionado(modulo);
            CalibreTermica220V siguiente = actual == CalibreTermica220V.C10
                ? CalibreTermica220V.C16
                : (actual == CalibreTermica220V.C16
                    ? CalibreTermica220V.C20
                    : (actual == CalibreTermica220V.C20 ? CalibreTermica220V.C25 : CalibreTermica220V.C10));

            _motor.SeleccionarCalibreModulo(modulo, siguiente);
            OnMensajeFeedback?.Invoke(
                "Calibre elegido para " + ObtenerNombreModuloDinamico(modulo) + ": " + siguiente + ".",
                EstiloHud.Acento);
        }

        public void SeleccionarColorCableado(ColorConductorIRAM color)
        {
            _colorCableSeleccionado = color;
            OnMensajeFeedback?.Invoke(
                "Color IRAM 2183 seleccionado: " + ValidadorCableadoAEA.ObtenerEtiquetaColorIRAM(color) + ".",
                EstiloHud.Acento);
            OnEstadoTableroActualizado?.Invoke();
        }

        public void SeleccionarSeccionCableado(SeccionConductorMm2 seccion)
        {
            _seccionCableSeleccionada = seccion;
            OnMensajeFeedback?.Invoke(
                "Sección seleccionada: " + ValidadorCableadoAEA.ObtenerEtiquetaSeccion(seccion)
                    + " (Iz = " + ValidadorCableadoAEA.ObtenerCorrienteAdmisible(seccion) + " A).",
                EstiloHud.Acento);
            OnEstadoTableroActualizado?.Invoke();
        }

        public void InteractuarBorneEnCableado(PuntoConexionObra220V punto)
        {
            if (!ModoCableadoObraActivo) return;

            if (!_borneOrigenCableadoSeleccionado.HasValue)
            {
                _borneOrigenCableadoSeleccionado = punto;
                OnMensajeFeedback?.Invoke(
                    "Borne origen fijado: " + ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(punto)
                        + ". Hacé clic en el borne destino para tender el cable.",
                    EstiloHud.Acento);
                OnEstadoTableroActualizado?.Invoke();
                return;
            }

            PuntoConexionObra220V origen = _borneOrigenCableadoSeleccionado.Value;
            if (origen == punto)
            {
                _borneOrigenCableadoSeleccionado = null;
                OnMensajeFeedback?.Invoke("Selección de borne origen cancelada.", EstiloHud.Secundario);
                OnEstadoTableroActualizado?.Invoke();
                return;
            }

            bool agregado = _motor.AgregarCable(origen, punto, _colorCableSeleccionado, _seccionCableSeleccionada);
            _borneOrigenCableadoSeleccionado = null;
            if (agregado)
            {
                OnMensajeFeedback?.Invoke(
                    "Cable tendido (" + ValidadorCableadoAEA.ObtenerEtiquetaColorIRAM(_colorCableSeleccionado)
                        + " · " + ValidadorCableadoAEA.ObtenerEtiquetaSeccion(_seccionCableSeleccionada) + "): "
                        + ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(origen) + " ↔ "
                        + ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(punto) + ".",
                    EstiloHud.Exito);
            }
            else
            {
                OnMensajeFeedback?.Invoke("Esa conexión ya existe o no es válida.", EstiloHud.Alerta);
            }
            OnEstadoTableroActualizado?.Invoke();
        }

        public void DeshacerUltimoCableObra()
        {
            if (!ModoCableadoObraActivo) return;
            _borneOrigenCableadoSeleccionado = null;
            if (_motor.QuitarUltimoCable())
            {
                OnMensajeFeedback?.Invoke("Último cable retirado del tablero.", EstiloHud.Secundario);
            }
            else
            {
                OnMensajeFeedback?.Invoke("No hay cables tendidos para deshacer.", EstiloHud.Secundario);
            }
        }

        public void VaciarCablesObra()
        {
            if (!ModoCableadoObraActivo) return;
            _borneOrigenCableadoSeleccionado = null;
            _motor.VaciarCablesObra();
            OnMensajeFeedback?.Invoke("Se quitaron todos los cables de Etapa 2.", EstiloHud.Secundario);
        }

        public void EnergizarYProbarObra()
        {
            if (!ModoCableadoObraActivo) return;
            _borneOrigenCableadoSeleccionado = null;
            ResultadoValidacionCableado220V res = _motor.EnergizarYProbarObra();
            if (res.EsNormativamenteAprobado)
            {
                OnMensajeFeedback?.Invoke(
                    "✓ Cableado AEA 90364 aprobado. Etapa 3: subí las llaves, probá Test (T) y emití dictamen.",
                    EstiloHud.Exito);
            }
            else
            {
                OnMensajeFeedback?.Invoke(res.ResumenTecnico, EstiloHud.Peligro);
            }
        }

        public void MedirTramoConPinza(PuntoPinza220V punto)
        {
            if (!SesionActiva || ModoArmadoDinActivo || ModoCableadoObraActivo) return;

            if (_herramientaActual != ModoHerramienta220V.PinzaAmperometrica)
            {
                EstablecerHerramienta(ModoHerramienta220V.PinzaAmperometrica);
            }

            ResultadoPinzaAmperometrica res = _motor.MedirCorrientePinza(punto);
            OnMensajeFeedback?.Invoke(
                "PINZA A~: " + res.TextoDisplay + " — " + res.DescripcionTecnica,
                res.EnSobrecarga ? EstiloHud.Peligro : EstiloHud.Acento);
        }

        public void SoltarPinzaAmperometrica()
        {
            if (!SesionActiva) return;
            _motor.SoltarPinzaAmperometrica();
            OnMensajeFeedback?.Invoke("Pinza Amperométrica retirada del conductor.", EstiloHud.Secundario);
        }

        public void CerrarPinzaAVolverMano()
        {
            if (!SesionActiva) return;
            _motor.SoltarPinzaAmperometrica();
            EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
            OnMensajeFeedback?.Invoke("Pinza guardada. Herramienta activa: [1] MANO.", EstiloHud.Secundario);
        }

        public void AlternarArtefactoVivienda(int indiceArtefacto)
        {
            if (!SesionActiva) return;
            if (indiceArtefacto < 0 || indiceArtefacto >= CatalogoCargas220V.TotalArtefactos) return;

            _motor.AlternarArtefacto(indiceArtefacto);
            ArtefactoDomiciliario220V art = CatalogoCargas220V.Artefactos[indiceArtefacto];
            bool enc = _motor.EstaArtefactoEncendido(indiceArtefacto);
            OnMensajeFeedback?.Invoke(
                art.Nombre + ": " + (enc ? "ENCENDIDO (" + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(art.CorrienteAmperes) + ")" : "APAGADO")
                    + " · Cabecera: " + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(_motor.CorrienteGeneralAmperes),
                EstiloHud.Acento);
        }

        public string ObtenerNombreCircuito(int numeroCircuito)
        {
            PlantillaValidada220V? p = _motor.PlantillaActiva;
            if (p != null)
            {
                if (numeroCircuito == 1) return p.NombreC1;
                if (numeroCircuito == 2) return p.NombreC2;
                if (numeroCircuito == 3) return p.NombreC3;
            }

            if (numeroCircuito == 1) return "Luces";
            if (numeroCircuito == 2) return "Tomas";
            return "Taller";
        }

        public string ObtenerCalibreCircuito(int numeroCircuito)
        {
            PlantillaValidada220V? p = _motor.PlantillaActiva;
            if (p != null)
            {
                if (numeroCircuito == 1) return p.CalibreC1;
                if (numeroCircuito == 2) return p.CalibreC2;
                if (numeroCircuito == 3) return p.CalibreC3;
            }

            if (numeroCircuito == 1) return "IUG C10";
            if (numeroCircuito == 2) return "TUG C16";
            return "TUE C20";
        }

        public string ObtenerNombreModuloDinamico(ModuloTablero220V modulo)
        {
            if (_motor.PlantillaActiva == null)
            {
                return CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo);
            }

            switch (modulo)
            {
                case ModuloTablero220V.PiaC1Iluminacion:
                    return "Térmica C1 " + _motor.PlantillaActiva.NombreC1 + " (" + _motor.PlantillaActiva.CalibreC1 + ")";
                case ModuloTablero220V.PiaC2Tomas:
                    return "Térmica C2 " + _motor.PlantillaActiva.NombreC2 + " (" + _motor.PlantillaActiva.CalibreC2 + ")";
                case ModuloTablero220V.PiaC3Taller:
                    return "Térmica C3 " + _motor.PlantillaActiva.NombreC3 + " (" + _motor.PlantillaActiva.CalibreC3 + ")";
                default:
                    return CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo);
            }
        }

        public string ObtenerNombreBorneDinamico(BorneMonofasicoId borne)
        {
            PlantillaValidada220V? p = _motor.PlantillaActiva;
            if (p == null)
            {
                return CatalogoTextosMonofasico220V.ObtenerNombreBorne(borne);
            }

            int id = (int)borne;
            if (id >= 8 && id <= 19)
            {
                int circ = (id - 8) / 4 + 1;
                int sub = (id - 8) % 4;
                string nom = ObtenerNombreCircuito(circ);
                string suf = sub == 0 ? "Entrada L (Marrón)"
                    : (sub == 1 ? "Entrada N (Celeste)"
                    : (sub == 2 ? "Salida L (Marrón)" : "Salida N (Celeste)"));
                return "Térmica C" + circ + " " + nom + " · " + suf;
            }

            return CatalogoTextosMonofasico220V.ObtenerNombreBorne(borne);
        }

        public void IniciarSiguienteNivel()
        {
            EscenarioMonofasico220V? siguiente = CatalogoTextosMonofasico220V.ObtenerSiguienteNivel(_ultimoEscenario);
            if (siguiente.HasValue)
            {
                IniciarConEscenario(siguiente.Value);
            }
        }

        private void IniciarConEscenario(EscenarioMonofasico220V escenario)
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
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario),
                plataforma: baseMeta.Plataforma,
                versionSimulador: baseMeta.VersionSimulador);

            IniciarNuevaSesion(escenario, _ultimoModo, renovados);
        }

        public void AlternarVisionFlujo220V()
        {
            if (!SesionActiva) return;

            if (_motor.ModoActual != ModoSimulacion.Guiado)
            {
                _visionFlujo220VActiva = false;
                OnMensajeFeedback?.Invoke(
                    "Modo Evaluación: la vista Flujo 220V [F] está deshabilitada. Medí con el multímetro.",
                    EstiloHud.Alerta);
                OnVisionFlujo220VCambiada?.Invoke(false);
                return;
            }

            _visionFlujo220VActiva = !_visionFlujo220VActiva;
            OnVisionFlujo220VCambiada?.Invoke(_visionFlujo220VActiva);
            OnEstadoTableroActualizado?.Invoke();
            OnMensajeFeedback?.Invoke(
                _visionFlujo220VActiva
                    ? "Visión Flujo 220V [F] ACTIVADA: los cables de Fase L con 220 V reales se iluminan en vivo."
                    : "Visión Flujo 220V [F] DESACTIVADA.",
                EstiloHud.Acento);
        }

        public void AlternarEscalaMultimetroDesde3D()
        {
            if (!SesionActiva) return;

            if (_herramientaActual != ModoHerramienta220V.TesterMultimetro)
            {
                EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
                if (_motor.Multimetro.ModoActual == ModoMultimetro.Off)
                {
                    SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
                }
                return;
            }

            ModoMultimetro siguiente = _motor.Multimetro.ModoActual == ModoMultimetro.Off
                ? ModoMultimetro.VoltajeAC
                : (_motor.Multimetro.ModoActual == ModoMultimetro.VoltajeAC
                    ? ModoMultimetro.Continuidad
                    : ModoMultimetro.Off);

            SeleccionarModoMultimetro(siguiente);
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
                    if (!_motor.EsNivelConSeguridadActiva)
                    {
                        OnMensajeFeedback?.Invoke(
                            "Nivel 0 (Exploración): No hay módulos para reemplazar. Practicá con [1] Mano y Flujo 220V [F].",
                            EstiloHud.Acento);
                    }
                    else if (HayTensionEnTablero())
                    {
                        OnMensajeFeedback?.Invoke(
                            "MODO INTERVENCIÓN: ¡Atención! Aún hay 220 V en el tablero. Bajá la ITM General C25 y verificá 0 V antes de tocar un módulo.",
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
                else if (herramienta == ModoHerramienta220V.PinzaAmperometrica)
                {
                    OnMensajeFeedback?.Invoke(
                        "PINZA AMPEROMÉTRICA [4]: hacé clic en uno de los 4 tramos de Fase iluminados para medir corriente (A~).",
                        EstiloHud.Acento);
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

            if (_herramientaActual == ModoHerramienta220V.PinzaAmperometrica)
            {
                OnMensajeFeedback?.Invoke(
                    "Modo PINZA (A~) activo: abrazá los tramos de Fase iluminados o pulsá [Esc] / [1] MANO para operar llaves.",
                    EstiloHud.Alerta);
                return;
            }

            bool disparo = _motor.AlternarLlave(modulo);
            EstadoLlave220V estado = _motor.ObtenerEstadoLlave(modulo);
            if (disparo)
            {
                OnMensajeFeedback?.Invoke(_motor.UltimoMensajeDiagnostico, EstiloHud.Peligro);
            }
            else if (modulo == ModuloTablero220V.PiaGeneral)
            {
                OnMensajeFeedback?.Invoke(
                    estado == EstadoLlave220V.Arriba
                        ? "ITM General C25: ENERGIZADA (220 V en lado carga)"
                        : "ITM General C25: DESENERGIZADA (0 V en lado carga)",
                    estado == EstadoLlave220V.Arriba ? EstiloHud.Acento : EstiloHud.Exito);
            }
            else
            {
                OnMensajeFeedback?.Invoke(
                    CatalogoTextosMonofasico220V.ObtenerNombreModulo(modulo)
                        + (estado == EstadoLlave220V.Arriba ? ": ENERGIZADO (ON)" : ": DESENERGIZADO (OFF)"),
                    EstiloHud.Acento);
            }
        }

        public void EjecutarReemplazoModulo(ModuloTablero220V modulo)
        {
            if (!SesionActiva) return;

            ResultadoIntervencion220V res = _motor.ReemplazarModulo(modulo);

            if (SesionActiva && _herramientaActual != ModoHerramienta220V.ManoOperar)
            {
                _herramientaActual = ModoHerramienta220V.ManoOperar;
                OnHerramientaCambiada?.Invoke(_herramientaActual);
                OnEstadoTableroActualizado?.Invoke();
            }

            Color color = res.OcurrioAccidenteFatal
                ? EstiloHud.Peligro
                : (res.InfraccionSinVerificarCeroVolts || res.PenalizacionCambiapiezas || !res.Exito ? EstiloHud.Alerta : EstiloHud.Exito);
            OnMensajeFeedback?.Invoke(res.Mensaje, color);
        }

        public void PresionarBotonTest()
        {
            if (!SesionActiva) return;
            bool disparo = _motor.PresionarBotonTestDiferencial();
            OnBotonTestPresionado?.Invoke(disparo);
            OnMensajeFeedback?.Invoke(
                disparo
                    ? "¡Prueba exitosa! El botón Test (T) disparó el Disyuntor Diferencial correctamente."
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
                        + ". Fijá primero la Punta Negra con clic derecho en Neutro o Bornera PAT / PE.",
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

        private void ManejarObjetivoCompletado(ObjetivoPractica220V objetivo)
        {
            OnObjetivoCompletado?.Invoke(objetivo);
        }

        private void ManejarArmadoDinValidado(ResultadoValidacionArmadoDin resultado)
        {
            OnArmadoDinValidado?.Invoke(resultado);
        }

        private void ManejarEtapaObra1BCambiada(EtapaObra1B etapa)
        {
            OnEtapaObra1BCambiada?.Invoke(etapa);
        }

        private void ManejarCableadoObraModificado()
        {
            OnCableadoObraModificado?.Invoke();
        }

        private void ManejarCableadoObraValidado(ResultadoValidacionCableado220V resultado)
        {
            OnCableadoObraValidado?.Invoke(resultado);
        }

        private void ManejarCortocircuitoPorCableado(ResultadoValidacionCableado220V resultado)
        {
            OnCortocircuitoPorCableado?.Invoke(resultado);
        }

        private void ManejarDisparoPorSobrecargaTermica(ModuloTablero220V modulo)
        {
            OnDisparoPorSobrecargaTermica?.Invoke(modulo);
            OnMensajeFeedback?.Invoke(_motor.UltimoMensajeDiagnostico, EstiloHud.Peligro);
        }

        private void ManejarPinzaMedicionRealizada(ResultadoPinzaAmperometrica lectura)
        {
            OnPinzaMedicionRealizada?.Invoke(lectura);
        }

        private void ManejarSesionFinalizada(ResultadoEvaluacion220V resultado)
        {
            _ultimaRutaJson = string.Empty;
            _ultimaRutaRadiografiaJson = string.Empty;
            if (_exportador != null)
            {
                try
                {
                    _ultimaRutaJson = _exportador.Guardar(resultado.ReporteTelemetria);
                    if (_motor.ModoObraCompleta1BActivo)
                    {
                        _ultimaRutaRadiografiaJson = _exportador.GuardarRadiografiaObra(_motor.GenerarRadiografiaObra());
                    }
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
