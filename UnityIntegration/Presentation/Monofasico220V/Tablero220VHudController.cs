#nullable enable
using System.Collections.Generic;
using System.Text;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Controlador HUD uGUI Zero-GC (LegacyRuntime.ttf) para el Módulo 1: Tablero Seccional Monofásico 220 V (AEA 90364).
    /// Incluye Briefing de 7 Niveles (Nivel 0 al 6), Panel de Objetivos en Vivo [✓]/[●]/[ ] (Práctica) o placa Evaluación,
    /// Mini Esquema Unifilar AEA [U] dirigido por eventos, botón Visión Flujo 220V [F], Multímetro Digital,
    /// Modal Dictamen (6 opciones) y Debriefing con barras, hallazgos y botón Siguiente Nivel.
    /// </summary>
    public sealed class Tablero220VHudController : MonoBehaviour
    {
        private static readonly Color FondoLcdNormal = new Color(0.11f, 0.17f, 0.12f, 1f);
        private static readonly Color FondoLcdPeligro = new Color(0.34f, 0.06f, 0.06f, 1f);
        private static readonly Color ColorTextoLcd = new Color(0.68f, 0.98f, 0.72f, 1f);
        private static readonly Color ColorToolActiva = new Color(0.16f, 0.58f, 0.76f, 1f);
        private static readonly Color ColorToolReemplazarActiva = new Color(0.84f, 0.52f, 0.10f, 1f);
        private static readonly Color ColorFlujoActivo = new Color(0.88f, 0.44f, 0.08f, 1f);
        private static readonly Color FondoBannerMano = new Color(0.08f, 0.11f, 0.16f, 0.92f);
        private static readonly Color FondoBannerTester = new Color(0.06f, 0.22f, 0.30f, 0.95f);
        private static readonly Color FondoBannerIntervencion = new Color(0.36f, 0.20f, 0.04f, 0.96f);
        private static readonly Color ColorUnifilar220V = new Color(0.95f, 0.56f, 0.14f, 1f);
        private static readonly Color ColorUnifilar0V = new Color(0.28f, 0.33f, 0.40f, 1f);
        private static readonly Color ColorUnifilarDisparo = new Color(0.92f, 0.22f, 0.18f, 1f);
        private static readonly Color ColorToolPinzaActiva = new Color(0.86f, 0.62f, 0.10f, 1f);
        private static readonly Color ColorCableMarronBtn = new Color(0.54f, 0.28f, 0.12f, 1f);
        private static readonly Color ColorCableCelesteBtn = new Color(0.12f, 0.56f, 0.86f, 1f);
        private static readonly Color ColorCablePatBtn = new Color(0.32f, 0.66f, 0.18f, 1f);
        private static readonly string[] LecturasFluctuacion220V = new string[]
        {
            "219,3 V~", "219,8 V~", "220,2 V~", "220,6 V~", "220,9 V~",
            "220,4 V~", "219,9 V~", "219,5 V~", "219,1 V~"
        };

        private const float DuracionToastSegundos = 3.6f;
        private const float IntervaloFluctuacionLcd = 0.40f;

        [Header("Controladores")]
        [SerializeField] private TableroMonofasicoController _controlador = null!;
        [SerializeField] private DesktopInteractor220V? _interactor;
        [SerializeField] private AudioFeedback220V? _audioFeedback;
        [SerializeField] private RectTransform? _canvasRect;

        [Header("Pantallas")]
        [SerializeField] private GameObject _pantallaInicio = null!;
        [SerializeField] private GameObject _pantallaEnVivo = null!;
        [SerializeField] private GameObject _modalDictamen = null!;
        [SerializeField] private GameObject _pantallaCierre = null!;

        [Header("Briefing (Inicio — 8 Niveles + Plantillas JSON)")]
        [SerializeField] private InputField _nombre = null!;
        [SerializeField] private InputField _legajo = null!;
        [SerializeField] private InputField _institucion = null!;
        [SerializeField] private InputField _cohorte = null!;
        [SerializeField] private Dropdown _modo = null!;
        [SerializeField] private Dropdown _escenario = null!;
        [SerializeField] private Dropdown? _selectorPlantilla;
        [SerializeField] private Button? _botonAbrirCarpetaPlantillas;
        [SerializeField] private Button? _botonRecargarPlantillas;
        [SerializeField] private Button? _botonVolverMenuBriefing;
        [SerializeField] private Text? _textoEstadoPlantillasBriefing;
        [SerializeField] private Text _textoDescripcionEscenarioBriefing = null!;
        [SerializeField] private Text _textoDescripcionModoBriefing = null!;
        [SerializeField] private Text _errorInicio = null!;
        [SerializeField] private Button _botonIniciar = null!;

        [Header("En Vivo — Franja Superior")]
        [SerializeField] private Text _textoOrdenTrabajo = null!;
        [SerializeField] private Text _textoCronometro = null!;
        [SerializeField] private Button _botonFlujo220V = null!;
        [SerializeField] private Button _botonUnifilar = null!;
        [SerializeField] private Button? _botonCargas;
        [SerializeField] private Button _botonAyuda = null!;
        [SerializeField] private Button _botonPista = null!;
        [SerializeField] private Button _botonReiniciar = null!;
        [SerializeField] private Button _botonEscenarios = null!;
        [SerializeField] private Button? _botonMenuPrincipal;
        [SerializeField] private Button _botonAudio = null!;
        [SerializeField] private Text _textoAudio = null!;
        [SerializeField] private Button _botonAbrirDictamen = null!;

        [Header("En Vivo — Panel Objetivos en Vivo (Margen Izquierdo)")]
        [SerializeField] private GameObject _panelObjetivos = null!;
        [SerializeField] private Text _textoTituloObjetivos = null!;
        [SerializeField] private Button _botonColapsarObjetivos = null!;
        [SerializeField] private Text _textoBotonColapsarObjetivos = null!;
        [SerializeField] private GameObject _cuerpoObjetivos = null!;
        [SerializeField] private Image _barraProgresoObjetivos = null!;
        [SerializeField] private Text[] _textosFilasObjetivos = new Text[6];
        [SerializeField] private Text _textoDetalleObjetivoActivo = null!;
        [SerializeField] private GameObject _placaEvaluacionActiva = null!;

        [Header("En Vivo — Mini Esquema Unifilar AEA [U] (Dirigido por Eventos)")]
        [SerializeField] private GameObject _panelUnifilar = null!;
        [SerializeField] private Image _uniLineaRed = null!;
        [SerializeField] private Image _uniCajaItmGeneral = null!;
        [SerializeField] private Text _uniTextoItmGeneral = null!;
        [SerializeField] private Image _uniLineaGenDiff = null!;
        [SerializeField] private Image _uniCajaDisyuntor = null!;
        [SerializeField] private Text _uniTextoDisyuntor = null!;
        [SerializeField] private Image _uniBarraPeine = null!;
        [SerializeField] private Image[] _uniCajasTermicas = new Image[3];
        [SerializeField] private Text[] _uniTextosTermicas = new Text[3];
        [SerializeField] private Image[] _uniLineasCargas = new Image[3];
        [SerializeField] private Text[] _uniTextosCargas = new Text[3];

        [Header("En Vivo — Banner Herramienta Activa y Tarjeta Pista")]
        [SerializeField] private Image _fondoBannerHerramienta = null!;
        [SerializeField] private Image _bordeBannerHerramienta = null!;
        [SerializeField] private Text _textoBannerHerramienta = null!;
        [SerializeField] private GameObject _tarjetaPistaCriterio = null!;
        [SerializeField] private Text _textoPistaCriterio = null!;
        [SerializeField] private Button _botonCerrarPista = null!;

        [Header("En Vivo — Panel Desplegable Ayuda [H]")]
        [SerializeField] private GameObject _panelAyudaControles = null!;
        [SerializeField] private Button _botonCerrarAyuda = null!;
        [SerializeField] private Button? _fondoCerrarAyuda;

        [Header("En Vivo — Ficha de Obra 1B (Margen Izquierdo Inferior en Nivel 1B)")]
        [SerializeField] private GameObject? _panelFichaObra1B;
        [SerializeField] private Text? _textoFichaObra1B;
        [SerializeField] private GameObject? _cajaTablaReferenciaObra1B;

        [Header("En Vivo — Franja Inferior, Herramientas, Armado DIN y Cableado Obra 1B")]
        [SerializeField] private GameObject? _barraHerramientasNormal;
        [SerializeField] private Button _botonMano = null!;
        [SerializeField] private Button _botonTester = null!;
        [SerializeField] private Button _botonReemplazar = null!;
        [SerializeField] private Button? _botonPinza;
        [SerializeField] private GameObject? _panelBandejaArmadoDin;
        [SerializeField] private Button[] _botonesModulosBandejaDin = new Button[5];
        [SerializeField] private Button[] _botonesCalibresBandejaDin = new Button[4];
        [SerializeField] private Button? _botonVerificarArmadoDin;
        [SerializeField] private GameObject? _panelBarraCableadoObra;
        [SerializeField] private Button? _botonColorMarron;
        [SerializeField] private Button? _botonColorCeleste;
        [SerializeField] private Button? _botonColorPat;
        [SerializeField] private Button? _botonSeccion1_5;
        [SerializeField] private Button? _botonSeccion2_5;
        [SerializeField] private Button? _botonSeccion4_0;
        [SerializeField] private Button? _botonDeshacerCable;
        [SerializeField] private Button? _botonLimpiarCables;
        [SerializeField] private Button? _botonEnergizarObra;
        [SerializeField] private Text? _textoContadorCablesObra;
        [SerializeField] private GameObject? _tarjetaResultadoArmadoDin;
        [SerializeField] private Text? _textoTituloResultadoArmadoDin;
        [SerializeField] private Text? _textoResultadoArmadoDin;
        [SerializeField] private Button? _botonCerrarResultadoArmadoDin;
        [SerializeField] private Image _bordeFeedback = null!;
        [SerializeField] private Text _textoFeedback = null!;
        [SerializeField] private GameObject _panelToast = null!;
        [SerializeField] private Image _bordeToast = null!;
        [SerializeField] private Text _textoToast = null!;

        [Header("Panel Lateral Pinza Amperométrica (A~) y Panel de Cargas [C]")]
        [SerializeField] private GameObject? _panelPinzaAmperometrica;
        [SerializeField] private Image? _fondoLcdPinza;
        [SerializeField] private Text? _textoLcdPinza;
        [SerializeField] private Text? _textoSubLcdPinza;
        [SerializeField] private Text? _textoEstadoPinza;
        [SerializeField] private Image? _barraTermicaPinza;
        [SerializeField] private Text? _textoBarraTermicaPinza;
        [SerializeField] private Button? _botonSoltarPinza;
        [SerializeField] private Button? _botonCerrarPinza;

        [SerializeField] private GameObject? _panelCargasVivienda;
        [SerializeField] private Button[] _botonesArtefactos = new Button[7];
        [SerializeField] private Text? _textoResumenCargas;
        [SerializeField] private Button? _botonCerrarCargas;

        [Header("Panel Lateral Multímetro Digital")]
        [SerializeField] private GameObject _panelMultimetro = null!;
        [SerializeField] private Image _fondoLcd = null!;
        [SerializeField] private Text _textoLcd = null!;
        [SerializeField] private Text _textoSubLcd = null!;
        [SerializeField] private Text _textoPuntaNegra = null!;
        [SerializeField] private Text _textoPuntaRoja = null!;
        [SerializeField] private Button _botonEscalaOff = null!;
        [SerializeField] private Button _botonEscalaVoltaje = null!;
        [SerializeField] private Button _botonEscalaContinuidad = null!;
        [SerializeField] private Button _botonSoltarPuntas = null!;
        [SerializeField] private Button _botonCerrarTester = null!;
        [SerializeField] private Button _botonReemplazarFusible = null!;
        [SerializeField] private Text _textoAlertaFusible = null!;

        [Header("Tooltip Dinámico (3 líneas)")]
        [SerializeField] private RectTransform _panelTooltip = null!;
        [SerializeField] private Image _bordeTooltip = null!;
        [SerializeField] private Text _textoTooltipTitulo = null!;
        [SerializeField] private Text _textoTooltipFuncion = null!;
        [SerializeField] private Text _textoTooltipAccion = null!;

        [Header("Modal Dictamen (7 opciones)")]
        [SerializeField] private Button[] _botonesDictamen = new Button[7];
        [SerializeField] private Button _botonCancelarDictamen = null!;
        [SerializeField] private Button? _fondoCerrarDictamen;

        [Header("Debriefing (Cierre)")]
        [SerializeField] private Image _bannerVeredicto = null!;
        [SerializeField] private Text _textoVeredicto = null!;
        [SerializeField] private Text _textoResumenFinal = null!;
        [SerializeField] private Text[] _textosDimensiones = new Text[4];
        [SerializeField] private Image[] _barrasDimensiones = new Image[4];
        [SerializeField] private Text _textoHallazgos = null!;
        [SerializeField] private Text _textoRutaTelemetria = null!;
        [SerializeField] private Button _botonAbrirCarpeta = null!;
        [SerializeField] private Button _botonReintentarDebriefing = null!;
        [SerializeField] private Button _botonSiguienteNivel = null!;
        [SerializeField] private Button _botonNuevaSesion = null!;

        private readonly StringBuilder _sbHallazgos = new StringBuilder(512);
        private readonly List<EntradaPlantillaDetectada> _plantillasDetectadas = new List<EntradaPlantillaDetectada>();
        private static readonly string[] EtiquetasCortasBandejaDin = new string[]
        {
            "ITM General C25",
            "Disyuntor ID 30mA",
            "Térmica C1 (IUG)",
            "Térmica C2 (TUG)",
            "Térmica C3 (TUE)"
        };
        private Canvas? _canvas;
        private ElementoInteractuable220V? _hoverActual;
        private int _ultimoSegundo = -1;
        private float _tiempoRestanteToast;
        private bool _objetivosColapsados;
        private bool _unifilarVisible = true;
        private bool _cargasVisible;
        private float _timerFluctuacionLcd;
        private int _indiceFluctuacionLcd;
        private int _ultimoPctTermicoPinza = -1;

        private static readonly ModuloTablero220V[] ModulosCalibreOrden = new ModuloTablero220V[]
        {
            ModuloTablero220V.PiaGeneral,
            ModuloTablero220V.PiaC1Iluminacion,
            ModuloTablero220V.PiaC2Tomas,
            ModuloTablero220V.PiaC3Taller
        };

        public bool TieneModalBloqueanteAbierto
        {
            get
            {
                return (_modalDictamen != null && _modalDictamen.activeSelf)
                    || (_panelAyudaControles != null && _panelAyudaControles.activeSelf);
            }
        }

        private void Awake()
        {
            if (_canvasRect == null)
            {
                _canvas = GetComponentInParent<Canvas>();
                if (_canvas != null) _canvasRect = _canvas.transform as RectTransform;
            }
            else
            {
                _canvas = _canvasRect.GetComponent<Canvas>();
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            RecargarPlantillasInstitucionales();
            ActualizarDescripcionesBriefing();
            if (_controlador.UltimoResultado != null)
            {
                MostrarCierre(_controlador.UltimoResultado, _controlador.UltimaRutaJson);
            }
            else if (_controlador.SesionActiva)
            {
                MostrarEnVivo();
            }
            else
            {
                MostrarPantalla(_pantallaInicio);
            }
        }

        private void OnEnable()
        {
            _botonIniciar.onClick.AddListener(IniciarDesdeBriefing);
            _modo.onValueChanged.AddListener(ManejarCambioDropdownBriefing);
            _escenario.onValueChanged.AddListener(ManejarCambioEscenarioOficial);
            if (_selectorPlantilla != null) _selectorPlantilla.onValueChanged.AddListener(ManejarCambioPlantillaBriefing);
            if (_botonAbrirCarpetaPlantillas != null) _botonAbrirCarpetaPlantillas.onClick.AddListener(AbrirCarpetaPlantillas);
            if (_botonRecargarPlantillas != null) _botonRecargarPlantillas.onClick.AddListener(RecargarPlantillasInstitucionales);
            if (_botonVolverMenuBriefing != null) _botonVolverMenuBriefing.onClick.AddListener(VolverAMenuPrincipal);

            if (_botonFlujo220V != null) _botonFlujo220V.onClick.AddListener(AlternarFlujo220V);
            if (_botonUnifilar != null) _botonUnifilar.onClick.AddListener(AlternarPanelUnifilar);
            if (_botonCargas != null) _botonCargas.onClick.AddListener(AlternarPanelCargas);
            if (_botonColapsarObjetivos != null) _botonColapsarObjetivos.onClick.AddListener(AlternarColapsoObjetivos);

            _botonAyuda.onClick.AddListener(AlternarPanelAyuda);
            _botonPista.onClick.AddListener(SolicitarPista);
            _botonReiniciar.onClick.AddListener(ReiniciarSesion);
            _botonEscenarios.onClick.AddListener(VolverABriefing);
            if (_botonMenuPrincipal != null) _botonMenuPrincipal.onClick.AddListener(VolverAMenuPrincipal);
            _botonAudio.onClick.AddListener(AlternarAudio);
            _botonAbrirDictamen.onClick.AddListener(AbrirModalDictamen);

            _botonCerrarPista.onClick.AddListener(CerrarTarjetaPista);
            _botonCerrarAyuda.onClick.AddListener(CerrarPanelAyuda);
            if (_fondoCerrarAyuda != null) _fondoCerrarAyuda.onClick.AddListener(CerrarPanelAyuda);

            _botonMano.onClick.AddListener(SeleccionarMano);
            _botonTester.onClick.AddListener(SeleccionarTester);
            _botonReemplazar.onClick.AddListener(SeleccionarReemplazar);
            if (_botonPinza != null) _botonPinza.onClick.AddListener(SeleccionarPinza);

            for (int i = 0; i < _botonesModulosBandejaDin.Length && i < 5; i++)
            {
                ModuloTablero220V mod = (ModuloTablero220V)i;
                if (_botonesModulosBandejaDin[i] != null)
                {
                    _botonesModulosBandejaDin[i].onClick.AddListener(delegate { SeleccionarModuloBandejaDin(mod); });
                }
            }
            for (int i = 0; i < _botonesCalibresBandejaDin.Length && i < ModulosCalibreOrden.Length; i++)
            {
                ModuloTablero220V modCal = ModulosCalibreOrden[i];
                if (_botonesCalibresBandejaDin[i] != null)
                {
                    _botonesCalibresBandejaDin[i].onClick.AddListener(delegate { CiclarCalibreDin(modCal); });
                }
            }
            if (_botonVerificarArmadoDin != null) _botonVerificarArmadoDin.onClick.AddListener(VerificarArmadoDin);
            if (_botonCerrarResultadoArmadoDin != null) _botonCerrarResultadoArmadoDin.onClick.AddListener(CerrarTarjetaResultadoArmado);

            if (_botonColorMarron != null) _botonColorMarron.onClick.AddListener(ElegirColorMarron);
            if (_botonColorCeleste != null) _botonColorCeleste.onClick.AddListener(ElegirColorCeleste);
            if (_botonColorPat != null) _botonColorPat.onClick.AddListener(ElegirColorPat);
            if (_botonSeccion1_5 != null) _botonSeccion1_5.onClick.AddListener(ElegirSeccion1_5);
            if (_botonSeccion2_5 != null) _botonSeccion2_5.onClick.AddListener(ElegirSeccion2_5);
            if (_botonSeccion4_0 != null) _botonSeccion4_0.onClick.AddListener(ElegirSeccion4_0);
            if (_botonDeshacerCable != null) _botonDeshacerCable.onClick.AddListener(DeshacerCableObra);
            if (_botonLimpiarCables != null) _botonLimpiarCables.onClick.AddListener(VaciarCablesObra);
            if (_botonEnergizarObra != null) _botonEnergizarObra.onClick.AddListener(EnergizarYProbarObra);

            if (_botonSoltarPinza != null) _botonSoltarPinza.onClick.AddListener(SoltarPinza);
            if (_botonCerrarPinza != null) _botonCerrarPinza.onClick.AddListener(CerrarPinza);
            if (_botonCerrarCargas != null) _botonCerrarCargas.onClick.AddListener(AlternarPanelCargas);
            for (int i = 0; i < _botonesArtefactos.Length && i < CatalogoCargas220V.TotalArtefactos; i++)
            {
                int idxArt = i;
                if (_botonesArtefactos[i] != null)
                {
                    _botonesArtefactos[i].onClick.AddListener(delegate { AlternarArtefacto(idxArt); });
                }
            }

            _botonEscalaOff.onClick.AddListener(EscalaOff);
            _botonEscalaVoltaje.onClick.AddListener(EscalaVoltaje);
            _botonEscalaContinuidad.onClick.AddListener(EscalaContinuidad);
            _botonSoltarPuntas.onClick.AddListener(SoltarPuntas);
            _botonCerrarTester.onClick.AddListener(CerrarTester);
            _botonReemplazarFusible.onClick.AddListener(ReemplazarFusible);

            _botonCancelarDictamen.onClick.AddListener(CerrarModalDictamen);
            if (_fondoCerrarDictamen != null) _fondoCerrarDictamen.onClick.AddListener(CerrarModalDictamen);
            for (int i = 0; i < _botonesDictamen.Length && i < CatalogoTextosMonofasico220V.DictamenesModal.Length; i++)
            {
                DictamenTecnico220V dict = CatalogoTextosMonofasico220V.DictamenesModal[i];
                if (_botonesDictamen[i] != null)
                {
                    _botonesDictamen[i].onClick.AddListener(delegate { ElegirDictamen(dict); });
                }
            }

            _botonAbrirCarpeta.onClick.AddListener(AbrirCarpeta);
            _botonReintentarDebriefing.onClick.AddListener(ReintentarDesdeDebriefing);
            if (_botonSiguienteNivel != null) _botonSiguienteNivel.onClick.AddListener(SiguienteNivelDesdeDebriefing);
            _botonNuevaSesion.onClick.AddListener(VolverABriefing);

            _controlador.OnSesionIniciada += MostrarEnVivo;
            _controlador.OnEstadoTableroActualizado += RefrescarHudEnVivo;
            _controlador.OnHerramientaCambiada += ManejarHerramientaCambiada;
            _controlador.OnVisionFlujo220VCambiada += ManejarFlujoCambiado;
            _controlador.OnObjetivoCompletado += ManejarObjetivoCompletado;
            _controlador.OnArmadoDinValidado += ManejarArmadoDinValidado;
            _controlador.OnCableadoObraValidado += ManejarCableadoObraValidado;
            _controlador.OnMensajeFeedback += MostrarFeedbackYToast;
            _controlador.OnPistaSolicitada += ManejarPistaSolicitada;
            _controlador.OnSesionFinalizada += MostrarCierre;

            if (_interactor != null) _interactor.OnElementoHoverCambiado += ManejarHoverCambiado;
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado += ActualizarTextoAudio;

            ActualizarTextoAudio(_audioFeedback == null || _audioFeedback.AudioActivo);
            ActualizarDescripcionesBriefing();
            OcultarTooltip();
        }

        private void OnDisable()
        {
            _botonIniciar.onClick.RemoveListener(IniciarDesdeBriefing);
            _modo.onValueChanged.RemoveListener(ManejarCambioDropdownBriefing);
            _escenario.onValueChanged.RemoveListener(ManejarCambioEscenarioOficial);
            if (_selectorPlantilla != null) _selectorPlantilla.onValueChanged.RemoveListener(ManejarCambioPlantillaBriefing);
            if (_botonAbrirCarpetaPlantillas != null) _botonAbrirCarpetaPlantillas.onClick.RemoveListener(AbrirCarpetaPlantillas);
            if (_botonRecargarPlantillas != null) _botonRecargarPlantillas.onClick.RemoveListener(RecargarPlantillasInstitucionales);
            if (_botonVolverMenuBriefing != null) _botonVolverMenuBriefing.onClick.RemoveListener(VolverAMenuPrincipal);

            if (_botonFlujo220V != null) _botonFlujo220V.onClick.RemoveListener(AlternarFlujo220V);
            if (_botonUnifilar != null) _botonUnifilar.onClick.RemoveListener(AlternarPanelUnifilar);
            if (_botonCargas != null) _botonCargas.onClick.RemoveListener(AlternarPanelCargas);
            if (_botonColapsarObjetivos != null) _botonColapsarObjetivos.onClick.RemoveListener(AlternarColapsoObjetivos);

            _botonAyuda.onClick.RemoveListener(AlternarPanelAyuda);
            _botonPista.onClick.RemoveListener(SolicitarPista);
            _botonReiniciar.onClick.RemoveListener(ReiniciarSesion);
            _botonEscenarios.onClick.RemoveListener(VolverABriefing);
            if (_botonMenuPrincipal != null) _botonMenuPrincipal.onClick.RemoveListener(VolverAMenuPrincipal);
            _botonAudio.onClick.RemoveListener(AlternarAudio);
            _botonAbrirDictamen.onClick.RemoveListener(AbrirModalDictamen);

            _botonCerrarPista.onClick.RemoveListener(CerrarTarjetaPista);
            _botonCerrarAyuda.onClick.RemoveListener(CerrarPanelAyuda);
            if (_fondoCerrarAyuda != null) _fondoCerrarAyuda.onClick.RemoveListener(CerrarPanelAyuda);

            _botonMano.onClick.RemoveListener(SeleccionarMano);
            _botonTester.onClick.RemoveListener(SeleccionarTester);
            _botonReemplazar.onClick.RemoveListener(SeleccionarReemplazar);
            if (_botonPinza != null) _botonPinza.onClick.RemoveListener(SeleccionarPinza);

            for (int i = 0; i < _botonesModulosBandejaDin.Length; i++)
            {
                if (_botonesModulosBandejaDin[i] != null) _botonesModulosBandejaDin[i].onClick.RemoveAllListeners();
            }
            for (int i = 0; i < _botonesCalibresBandejaDin.Length; i++)
            {
                if (_botonesCalibresBandejaDin[i] != null) _botonesCalibresBandejaDin[i].onClick.RemoveAllListeners();
            }
            if (_botonVerificarArmadoDin != null) _botonVerificarArmadoDin.onClick.RemoveListener(VerificarArmadoDin);
            if (_botonCerrarResultadoArmadoDin != null) _botonCerrarResultadoArmadoDin.onClick.RemoveListener(CerrarTarjetaResultadoArmado);

            if (_botonColorMarron != null) _botonColorMarron.onClick.RemoveListener(ElegirColorMarron);
            if (_botonColorCeleste != null) _botonColorCeleste.onClick.RemoveListener(ElegirColorCeleste);
            if (_botonColorPat != null) _botonColorPat.onClick.RemoveListener(ElegirColorPat);
            if (_botonSeccion1_5 != null) _botonSeccion1_5.onClick.RemoveListener(ElegirSeccion1_5);
            if (_botonSeccion2_5 != null) _botonSeccion2_5.onClick.RemoveListener(ElegirSeccion2_5);
            if (_botonSeccion4_0 != null) _botonSeccion4_0.onClick.RemoveListener(ElegirSeccion4_0);
            if (_botonDeshacerCable != null) _botonDeshacerCable.onClick.RemoveListener(DeshacerCableObra);
            if (_botonLimpiarCables != null) _botonLimpiarCables.onClick.RemoveListener(VaciarCablesObra);
            if (_botonEnergizarObra != null) _botonEnergizarObra.onClick.RemoveListener(EnergizarYProbarObra);

            if (_botonSoltarPinza != null) _botonSoltarPinza.onClick.RemoveListener(SoltarPinza);
            if (_botonCerrarPinza != null) _botonCerrarPinza.onClick.RemoveListener(CerrarPinza);
            if (_botonCerrarCargas != null) _botonCerrarCargas.onClick.RemoveListener(AlternarPanelCargas);
            for (int i = 0; i < _botonesArtefactos.Length; i++)
            {
                if (_botonesArtefactos[i] != null) _botonesArtefactos[i].onClick.RemoveAllListeners();
            }

            _botonEscalaOff.onClick.RemoveListener(EscalaOff);
            _botonEscalaVoltaje.onClick.RemoveListener(EscalaVoltaje);
            _botonEscalaContinuidad.onClick.RemoveListener(EscalaContinuidad);
            _botonSoltarPuntas.onClick.RemoveListener(SoltarPuntas);
            _botonCerrarTester.onClick.RemoveListener(CerrarTester);
            _botonReemplazarFusible.onClick.RemoveListener(ReemplazarFusible);

            _botonCancelarDictamen.onClick.RemoveListener(CerrarModalDictamen);
            if (_fondoCerrarDictamen != null) _fondoCerrarDictamen.onClick.RemoveListener(CerrarModalDictamen);
            for (int i = 0; i < _botonesDictamen.Length; i++)
            {
                if (_botonesDictamen[i] != null) _botonesDictamen[i].onClick.RemoveAllListeners();
            }

            _botonAbrirCarpeta.onClick.RemoveListener(AbrirCarpeta);
            _botonReintentarDebriefing.onClick.RemoveListener(ReintentarDesdeDebriefing);
            if (_botonSiguienteNivel != null) _botonSiguienteNivel.onClick.RemoveListener(SiguienteNivelDesdeDebriefing);
            _botonNuevaSesion.onClick.RemoveListener(VolverABriefing);

            _controlador.OnSesionIniciada -= MostrarEnVivo;
            _controlador.OnEstadoTableroActualizado -= RefrescarHudEnVivo;
            _controlador.OnHerramientaCambiada -= ManejarHerramientaCambiada;
            _controlador.OnVisionFlujo220VCambiada -= ManejarFlujoCambiado;
            _controlador.OnObjetivoCompletado -= ManejarObjetivoCompletado;
            _controlador.OnArmadoDinValidado -= ManejarArmadoDinValidado;
            _controlador.OnCableadoObraValidado -= ManejarCableadoObraValidado;
            _controlador.OnMensajeFeedback -= MostrarFeedbackYToast;
            _controlador.OnPistaSolicitada -= ManejarPistaSolicitada;
            _controlador.OnSesionFinalizada -= MostrarCierre;

            if (_interactor != null) _interactor.OnElementoHoverCambiado -= ManejarHoverCambiado;
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado -= ActualizarTextoAudio;

            OcultarTooltip();
        }

        private void Update()
        {
            if (_controlador.SesionActiva)
            {
                int seg = (int)_controlador.SegundosTranscurridos;
                if (seg != _ultimoSegundo)
                {
                    _ultimoSegundo = seg;
                    _textoCronometro.text = FormatearCronometro(seg);
                }

                if (_controlador.HerramientaActual == ModoHerramienta220V.TesterMultimetro
                    && _controlador.Multimetro.ModoActual == ModoMultimetro.Off
                    && !_controlador.Multimetro.FusibleQuemado)
                {
                    float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.0f);
                    Color cPulso = Color.Lerp(EstiloHud.Control, new Color(0.24f, 0.52f, 0.64f, 1f), pulso * 0.75f);
                    if (_botonEscalaVoltaje != null && _botonEscalaVoltaje.image != null) _botonEscalaVoltaje.image.color = cPulso;
                    if (_botonEscalaContinuidad != null && _botonEscalaContinuidad.image != null) _botonEscalaContinuidad.image.color = cPulso;
                }

                // Micro-fluctuación visual Zero-GC en LCD del Multímetro HUD cuando lee 220 V~
                if (_panelMultimetro != null && _panelMultimetro.activeSelf && _textoLcd != null)
                {
                    EstadoMultimetro m = _controlador.Multimetro;
                    if (!m.FusibleQuemado
                        && m.ModoActual == ModoMultimetro.VoltajeAC
                        && m.PuntaNegraFijada.HasValue
                        && m.PuntaRojaActual.HasValue
                        && m.UltimaMedicion != null
                        && m.UltimaMedicion.VoltajeMedido.HasValue
                        && m.UltimaMedicion.VoltajeMedido.Value >= 200.0)
                    {
                        _timerFluctuacionLcd += Time.unscaledDeltaTime;
                        if (_timerFluctuacionLcd >= IntervaloFluctuacionLcd)
                        {
                            _timerFluctuacionLcd = 0f;
                            _indiceFluctuacionLcd = (_indiceFluctuacionLcd + 1) % LecturasFluctuacion220V.Length;
                            _textoLcd.text = LecturasFluctuacion220V[_indiceFluctuacionLcd];
                        }
                    }
                }

                // Actualización en vivo Zero-GC de la barra térmica en el Panel Pinza Amperométrica
                if (_panelPinzaAmperometrica != null && _panelPinzaAmperometrica.activeSelf)
                {
                    ActualizarBarraTermicaPinzaEnVivo();
                }
            }

            if (_tiempoRestanteToast > 0f)
            {
                _tiempoRestanteToast -= Time.unscaledDeltaTime;
                if (_tiempoRestanteToast <= 0f && _panelToast != null && _panelToast.activeSelf)
                {
                    _panelToast.SetActive(false);
                }
            }

            if (_hoverActual != null && _panelTooltip != null && _panelTooltip.gameObject.activeSelf)
            {
                if (!_controlador.SesionActiva || TieneModalBloqueanteAbierto || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
                {
                    OcultarTooltip();
                }
                else if (Mouse.current != null)
                {
                    PosicionarTooltip(Mouse.current.position.ReadValue());
                }
            }
        }

        public void ProcesarEscapeUniversal()
        {
            if (!_controlador.SesionActiva) return;

            if (_modalDictamen != null && _modalDictamen.activeSelf)
            {
                CerrarModalDictamen();
                return;
            }

            if (_panelAyudaControles != null && _panelAyudaControles.activeSelf)
            {
                CerrarPanelAyuda();
                return;
            }

            if (_tarjetaPistaCriterio != null && _tarjetaPistaCriterio.activeSelf)
            {
                CerrarTarjetaPista();
                return;
            }

            if (_controlador.HerramientaActual == ModoHerramienta220V.ReemplazarModulo)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
                MostrarFeedbackYToast("Modo Intervención cancelado. Volviste a [1] MANO.", EstiloHud.Secundario);
                return;
            }

            if (_controlador.HerramientaActual == ModoHerramienta220V.TesterMultimetro)
            {
                EstadoMultimetro m = _controlador.Multimetro;
                if (m.PuntaNegraFijada.HasValue || m.PuntaRojaActual.HasValue)
                {
                    _controlador.SoltarPuntasTester();
                    MostrarFeedbackYToast("Puntas desconectadas. Presioná [Esc] otra vez o 'Cerrar Tester' para volver a [1] MANO.", EstiloHud.Secundario);
                }
                else
                {
                    _controlador.CerrarTesterAVolverMano();
                }
                return;
            }

            if (_controlador.HerramientaActual == ModoHerramienta220V.PinzaAmperometrica)
            {
                if (_controlador.Motor.PuntoPinzaActual.HasValue)
                {
                    _controlador.SoltarPinzaAmperometrica();
                    MostrarFeedbackYToast("Pinza retirada del conductor. Presioná [Esc] otra vez para volver a [1] MANO.", EstiloHud.Secundario);
                }
                else
                {
                    _controlador.CerrarPinzaAVolverMano();
                }
            }
        }

        public void AlternarPanelCargas()
        {
            if (!_controlador.SesionActiva) return;
            _cargasVisible = !_cargasVisible;
            RefrescarHudEnVivo();
        }

        public void AlternarPanelAyuda()
        {
            if (!_controlador.SesionActiva || _panelAyudaControles == null) return;
            bool nuevoEstado = !_panelAyudaControles.activeSelf;
            if (nuevoEstado)
            {
                if (_modalDictamen != null) _modalDictamen.SetActive(false);
                OcultarTooltip();
            }
            _panelAyudaControles.SetActive(nuevoEstado);
        }

        public void AlternarPanelUnifilar()
        {
            if (!_controlador.SesionActiva || _panelUnifilar == null) return;
            _unifilarVisible = !_unifilarVisible;
            _panelUnifilar.SetActive(_unifilarVisible);
            ColorearBotonHerramienta(_botonUnifilar, _unifilarVisible, ColorToolActiva);
            if (_unifilarVisible)
            {
                RefrescarMiniUnifilar();
            }
        }

        public void AlternarColapsoObjetivos()
        {
            if (!_controlador.SesionActiva) return;
            _objetivosColapsados = !_objetivosColapsados;
            RefrescarPanelObjetivos();
        }

        private void CerrarPanelAyuda()
        {
            if (_panelAyudaControles != null) _panelAyudaControles.SetActive(false);
        }

        private void CerrarTarjetaPista()
        {
            if (_tarjetaPistaCriterio != null) _tarjetaPistaCriterio.SetActive(false);
        }

        private void CerrarTarjetaResultadoArmado()
        {
            if (_tarjetaResultadoArmadoDin != null) _tarjetaResultadoArmadoDin.SetActive(false);
        }

        private void ManejarCambioDropdownBriefing(int _)
        {
            ActualizarDescripcionesBriefing();
        }

        private void ManejarCambioEscenarioOficial(int _)
        {
            if (_selectorPlantilla != null && _selectorPlantilla.value != 0)
            {
                _selectorPlantilla.SetValueWithoutNotify(0);
                _selectorPlantilla.RefreshShownValue();
            }
            ActualizarDescripcionesBriefing();
        }

        private void ManejarCambioPlantillaBriefing(int idx)
        {
            if (idx > 0 && idx - 1 < _plantillasDetectadas.Count)
            {
                EntradaPlantillaDetectada sel = _plantillasDetectadas[idx - 1];
                if (_modo != null)
                {
                    int modoIdx = sel.PlantillaValidada.ModoSugerido == ModoSimulacion.Guiado ? 0 : 1;
                    _modo.SetValueWithoutNotify(modoIdx);
                    _modo.RefreshShownValue();
                }
                if (_institucion != null && string.Equals(_institucion.text.Trim(), "Centro de Capacitación", System.StringComparison.OrdinalIgnoreCase))
                {
                    _institucion.text = sel.PlantillaValidada.Institucion;
                }
            }
            ActualizarDescripcionesBriefing();
        }

        private void RecargarPlantillasInstitucionales()
        {
            _plantillasDetectadas.Clear();
            List<EntradaPlantillaDetectada> cargadas = CargadorPlantillasUnity220V.CargarTodas(out int invalidas);
            _plantillasDetectadas.AddRange(cargadas);

            if (_selectorPlantilla != null)
            {
                List<Dropdown.OptionData> opciones = new List<Dropdown.OptionData>(_plantillasDetectadas.Count + 1);
                opciones.Add(new Dropdown.OptionData("— Usar nivel oficial seleccionado arriba —"));
                for (int i = 0; i < _plantillasDetectadas.Count; i++)
                {
                    opciones.Add(new Dropdown.OptionData(_plantillasDetectadas[i].EtiquetaSelector));
                }

                _selectorPlantilla.ClearOptions();
                _selectorPlantilla.AddOptions(opciones);
                _selectorPlantilla.SetValueWithoutNotify(0);
                _selectorPlantilla.RefreshShownValue();
            }

            if (_textoEstadoPlantillasBriefing != null)
            {
                _textoEstadoPlantillasBriefing.text = _plantillasDetectadas.Count + " plantilla(s) JSON detectada(s)"
                    + (invalidas > 0 ? " · " + invalidas + " ignorada(s)" : string.Empty);
            }

            if (_botonAbrirCarpetaPlantillas != null)
            {
                _botonAbrirCarpetaPlantillas.gameObject.SetActive(CargadorPlantillasUnity220V.PuedeAbrirCarpeta);
            }

            ActualizarDescripcionesBriefing();
        }

        private EntradaPlantillaDetectada? ObtenerPlantillaSeleccionadaBriefing()
        {
            if (_selectorPlantilla == null || _selectorPlantilla.value <= 0)
            {
                return null;
            }
            int idx = _selectorPlantilla.value - 1;
            if (idx < 0 || idx >= _plantillasDetectadas.Count)
            {
                return null;
            }
            return _plantillasDetectadas[idx];
        }

        private void ActualizarDescripcionesBriefing()
        {
            EntradaPlantillaDetectada? plantilla = ObtenerPlantillaSeleccionadaBriefing();
            if (plantilla != null && _textoDescripcionEscenarioBriefing != null)
            {
                PlantillaValidada220V p = plantilla.PlantillaValidada;
                _textoDescripcionEscenarioBriefing.text = "[" + p.Institucion + "] " + p.Consigna
                    + "  (C1: " + p.NombreC1 + " · C2: " + p.NombreC2 + " · C3: " + p.NombreC3 + ")";
            }
            else if (_escenario != null && _textoDescripcionEscenarioBriefing != null)
            {
                int idx = Mathf.Clamp(_escenario.value, 0, CatalogoTextosMonofasico220V.NivelesProgresivos.Length - 1);
                EscenarioMonofasico220V esc = CatalogoTextosMonofasico220V.NivelesProgresivos[idx];
                _textoDescripcionEscenarioBriefing.text = CatalogoTextosMonofasico220V.ObtenerResumenCotidianoEscenario(esc);
            }

            if (_modo != null && _textoDescripcionModoBriefing != null)
            {
                ModoSimulacion modo = _modo.value == 0 ? ModoSimulacion.Guiado : ModoSimulacion.Evaluacion;
                _textoDescripcionModoBriefing.text = CatalogoTextosMonofasico220V.ObtenerDescripcionModo(modo);
            }

            if (_botonIniciar != null)
            {
                Text? txtIni = _botonIniciar.GetComponentInChildren<Text>(true);
                if (txtIni != null)
                {
                    txtIni.text = plantilla != null ? "Iniciar Plantilla Institucional (.json)" : "Iniciar Nivel Seleccionado";
                }
            }
        }

        private void IniciarDesdeBriefing()
        {
            if (string.IsNullOrWhiteSpace(_nombre.text) || string.IsNullOrWhiteSpace(_legajo.text)
                || string.IsNullOrWhiteSpace(_institucion.text) || string.IsNullOrWhiteSpace(_cohorte.text))
            {
                _errorInicio.text = "Completá los cuatro campos de identificación para iniciar.";
                return;
            }

            ModoSimulacion modo = _modo.value == 0 ? ModoSimulacion.Guiado : ModoSimulacion.Evaluacion;
            EntradaPlantillaDetectada? plantilla = ObtenerPlantillaSeleccionadaBriefing();

            if (plantilla != null)
            {
                MetadatosSesion metaPlantilla = new MetadatosSesion(
                    sesionId: null,
                    simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                    schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                    nombreOperario: _nombre.text,
                    identificadorOperario: _legajo.text,
                    institucionOEmpresa: _institucion.text,
                    cohorteOCurso: _cohorte.text,
                    modo: modo,
                    escenario: "[Plantilla:" + plantilla.PlantillaValidada.Id + "] " + plantilla.PlantillaValidada.Titulo,
                    plataforma: Application.platform == RuntimePlatform.Android ? "Quest/OpenXR" : "Desktop",
                    versionSimulador: "3.1.0");

                ResultadoValidacionPlantilla220V res = _controlador.IniciarNuevaSesionDesdePlantilla(plantilla.PlantillaCruda, modo, metaPlantilla);
                if (!res.EsValida)
                {
                    _errorInicio.text = "Error en plantilla: " + res.ResumenError;
                    return;
                }

                _errorInicio.text = string.Empty;
                return;
            }

            int idx = Mathf.Clamp(_escenario.value, 0, CatalogoTextosMonofasico220V.NivelesProgresivos.Length - 1);
            EscenarioMonofasico220V escenario = CatalogoTextosMonofasico220V.NivelesProgresivos[idx];

            MetadatosSesion meta = new MetadatosSesion(
                sesionId: null,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: _nombre.text,
                identificadorOperario: _legajo.text,
                institucionOEmpresa: _institucion.text,
                cohorteOCurso: _cohorte.text,
                modo: modo,
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario),
                plataforma: Application.platform == RuntimePlatform.Android ? "Quest/OpenXR" : "Desktop",
                versionSimulador: "3.1.0");

            _errorInicio.text = string.Empty;
            _controlador.IniciarNuevaSesion(escenario, modo, meta);
        }

        private void MostrarPantalla(GameObject activa)
        {
            _pantallaInicio.SetActive(activa == _pantallaInicio);
            _pantallaEnVivo.SetActive(activa == _pantallaEnVivo);
            _pantallaCierre.SetActive(activa == _pantallaCierre);
            _modalDictamen.SetActive(false);
            if (_panelAyudaControles != null) _panelAyudaControles.SetActive(false);
            if (_tarjetaPistaCriterio != null) _tarjetaPistaCriterio.SetActive(false);
            if (_tarjetaResultadoArmadoDin != null) _tarjetaResultadoArmadoDin.SetActive(false);
            if (_panelToast != null) _panelToast.SetActive(false);
            _tiempoRestanteToast = 0f;
            OcultarTooltip();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void MostrarEnVivo()
        {
            MostrarPantalla(_pantallaEnVivo);
            _ultimoSegundo = -1;
            _objetivosColapsados = false;
            _unifilarVisible = true;
            _cargasVisible = _controlador.EscenarioActual == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica;
            _ultimoPctTermicoPinza = -1;
            _textoCronometro.text = "TIEMPO  00:00";
            _textoOrdenTrabajo.text = _controlador.Motor.ObtenerConsignaActual();
            string msgInicio = _controlador.ModoArmadoDinActivo
                ? "ETAPA 1 · OBRA COMPLETA 1B: Elegí calibres, montá POS 1..POS 5 según AEA 90364 y confirmá para pasar a Cableado."
                : (_controlador.EscenarioActual == EscenarioMonofasico220V.Nivel7_SobrecargaYPinzaAmperometrica
                    ? "NIVEL 7 · SOBRECARGA C2: Abrazá Salida C2 con [4] Pinza (A~) y gestioná los artefactos en Panel de Cargas [C]."
                    : "Sesión iniciada. [1] Mano · [2] Tester · [3] Reemplazar · [4] Pinza A~ · [C] Cargas · [F] Flujo · [H] Ayuda.");
            MostrarFeedbackYToast(msgInicio, EstiloHud.Acento);
            RefrescarHudEnVivo();
        }

        private void RefrescarHudEnVivo()
        {
            bool enArmado = _controlador.ModoArmadoDinActivo;
            bool enCableado = _controlador.ModoCableadoObraActivo;
            bool enObraPreEnergia = enArmado || enCableado;

            if (_barraHerramientasNormal != null) _barraHerramientasNormal.SetActive(!enObraPreEnergia);
            if (_panelBandejaArmadoDin != null) _panelBandejaArmadoDin.SetActive(enArmado);
            if (_panelBarraCableadoObra != null) _panelBarraCableadoObra.SetActive(enCableado);

            ModoHerramienta220V h = _controlador.HerramientaActual;
            ColorearBotonHerramienta(_botonMano, h == ModoHerramienta220V.ManoOperar, ColorToolActiva);
            ColorearBotonHerramienta(_botonTester, h == ModoHerramienta220V.TesterMultimetro, ColorToolActiva);
            ColorearBotonHerramienta(_botonReemplazar, h == ModoHerramienta220V.ReemplazarModulo, ColorToolReemplazarActiva);
            ColorearBotonHerramienta(_botonPinza, h == ModoHerramienta220V.PinzaAmperometrica, ColorToolPinzaActiva);

            ActualizarBannerHerramienta(h);

            bool esPractica = _controlador.ModoActual == ModoSimulacion.Guiado;
            if (_botonPista != null) _botonPista.gameObject.SetActive(esPractica);
            if (_botonFlujo220V != null)
            {
                _botonFlujo220V.gameObject.SetActive(esPractica && !enObraPreEnergia);
                ColorearBotonHerramienta(_botonFlujo220V, _controlador.VisionFlujo220VActiva, ColorFlujoActivo);
            }
            if (_botonUnifilar != null)
            {
                ColorearBotonHerramienta(_botonUnifilar, _unifilarVisible && !enObraPreEnergia, ColorToolActiva);
            }
            if (_botonCargas != null)
            {
                _botonCargas.gameObject.SetActive(!enObraPreEnergia);
                ColorearBotonHerramienta(_botonCargas, _cargasVisible && !enObraPreEnergia, ColorToolPinzaActiva);
            }

            if (_panelFichaObra1B != null)
            {
                _panelFichaObra1B.SetActive(enObraPreEnergia);
                if (enObraPreEnergia) RefrescarPanelFichaObra1B(esPractica);
            }
            if (_panelUnifilar != null)
            {
                _panelUnifilar.SetActive(_unifilarVisible && !enObraPreEnergia);
            }

            if (_panelMultimetro != null)
            {
                _panelMultimetro.SetActive(!enObraPreEnergia && h == ModoHerramienta220V.TesterMultimetro);
            }
            if (_panelPinzaAmperometrica != null)
            {
                _panelPinzaAmperometrica.SetActive(!enObraPreEnergia && h == ModoHerramienta220V.PinzaAmperometrica);
            }
            if (_panelCargasVivienda != null)
            {
                bool mostrarCargas = _cargasVisible && !enObraPreEnergia && h != ModoHerramienta220V.TesterMultimetro;
                _panelCargasVivienda.SetActive(mostrarCargas);
                if (mostrarCargas) RefrescarPanelCargas();
            }

            if (enArmado)
            {
                RefrescarBandejaArmadoDin();
            }
            else if (enCableado)
            {
                RefrescarBarraCableadoObra();
            }

            RefrescarPanelObjetivos();
            if (_unifilarVisible && !enObraPreEnergia) RefrescarMiniUnifilar();
            RefrescarPanelMultimetro();
            if (_panelPinzaAmperometrica != null && _panelPinzaAmperometrica.activeSelf)
            {
                RefrescarPanelPinza();
            }

            if (_hoverActual != null)
            {
                ActualizarContenidoTooltip(_hoverActual);
            }
        }

        private void RefrescarBandejaArmadoDin()
        {
            int colocados = 0;
            for (int m = 0; m < 5 && m < _botonesModulosBandejaDin.Length; m++)
            {
                Button? btn = _botonesModulosBandejaDin[m];
                if (btn == null) continue;

                ModuloTablero220V modulo = (ModuloTablero220V)m;
                int slotColocado = -1;
                for (int s = 0; s < ValidadorArmadoDinAEA.CantidadRanuras; s++)
                {
                    ModuloTablero220V? enSlot = _controlador.Motor.ObtenerModuloEnSlotDin(s);
                    if (enSlot.HasValue && enSlot.Value == modulo)
                    {
                        slotColocado = s;
                        break;
                    }
                }

                if (slotColocado >= 0) colocados++;
                bool seleccionado = _controlador.ModuloSeleccionadoParaArmado.HasValue
                    && _controlador.ModuloSeleccionadoParaArmado.Value == modulo;

                if (btn.image != null)
                {
                    btn.image.color = seleccionado
                        ? ColorToolActiva
                        : (slotColocado >= 0 ? new Color(0.11f, 0.24f, 0.18f, 1f) : EstiloHud.Control);
                }

                Text? txt = btn.GetComponentInChildren<Text>(true);
                if (txt != null)
                {
                    txt.text = slotColocado >= 0
                        ? EtiquetasCortasBandejaDin[m] + " [POS " + (slotColocado + 1) + "]"
                        : EtiquetasCortasBandejaDin[m];
                    txt.color = seleccionado ? Color.white : (slotColocado >= 0 ? EstiloHud.Exito : EstiloHud.Texto);
                    txt.fontStyle = seleccionado ? FontStyle.Bold : FontStyle.Normal;
                }
            }

            for (int i = 0; i < _botonesCalibresBandejaDin.Length && i < ModulosCalibreOrden.Length; i++)
            {
                Button? btnCal = _botonesCalibresBandejaDin[i];
                if (btnCal == null) continue;
                ModuloTablero220V modCal = ModulosCalibreOrden[i];
                CalibreTermica220V cal = _controlador.Motor.ObtenerCalibreSeleccionado(modCal);
                Text? txtCal = btnCal.GetComponentInChildren<Text>(true);
                if (txtCal != null)
                {
                    txtCal.text = cal.ToString();
                }
            }

            if (_botonVerificarArmadoDin != null && _botonVerificarArmadoDin.image != null)
            {
                bool completos = colocados == ValidadorArmadoDinAEA.CantidadRanuras;
                _botonVerificarArmadoDin.image.color = completos ? EstiloHud.Exito : new Color(0.78f, 0.30f, 0.19f, 1f);
                Text? txtVer = _botonVerificarArmadoDin.GetComponentInChildren<Text>(true);
                if (txtVer != null)
                {
                    txtVer.color = completos ? EstiloHud.Fondo : Color.white;
                    txtVer.text = completos
                        ? "Confirmar Montaje → Pasar a Cableado"
                        : "Confirmar Montaje (" + colocados + "/5)";
                }
            }
        }

        private void RefrescarPanelFichaObra1B(bool esPractica)
        {
            if (_textoFichaObra1B != null)
            {
                EspecificacionObra220V esp = _controlador.Motor.EspecificacionObraActual;
                _textoFichaObra1B.text = esp.TituloObra + "\n"
                    + "• Cabecera: ITM General C25 (>= 4,0 mm²) + ID 40A/30mA\n"
                    + "• C1 IUG Luces (10 bocas): C10 · >= 1,5 mm²\n"
                    + "• C2 TUG Tomas (12 bocas): C16 · >= 2,5 mm²\n"
                    + "• C3 TUE Aire/Taller (1 boca): C20 · >= 4,0 mm²\n"
                    + "• PAT / PE: Verde-Amarillo >= 2,5 mm²";
            }

            if (_cajaTablaReferenciaObra1B != null)
            {
                _cajaTablaReferenciaObra1B.SetActive(esPractica);
            }
        }

        private void RefrescarBarraCableadoObra()
        {
            ColorConductorIRAM col = _controlador.ColorCableSeleccionado;
            SeccionConductorMm2 sec = _controlador.SeccionCableSeleccionada;

            ColorearBotonHerramienta(_botonColorMarron, col == ColorConductorIRAM.MarronFase, ColorCableMarronBtn);
            ColorearBotonHerramienta(_botonColorCeleste, col == ColorConductorIRAM.CelesteNeutro, ColorCableCelesteBtn);
            ColorearBotonHerramienta(_botonColorPat, col == ColorConductorIRAM.VerdeAmarilloPAT, ColorCablePatBtn);

            ColorearBotonHerramienta(_botonSeccion1_5, sec == SeccionConductorMm2.Seccion1_5, ColorToolActiva);
            ColorearBotonHerramienta(_botonSeccion2_5, sec == SeccionConductorMm2.Seccion2_5, ColorToolActiva);
            ColorearBotonHerramienta(_botonSeccion4_0, sec == SeccionConductorMm2.Seccion4_0, ColorToolActiva);

            int cant = _controlador.Motor.CablesObraActuales.Count;
            if (_textoContadorCablesObra != null)
            {
                _textoContadorCablesObra.text = "Cables: " + cant;
            }
            if (_botonDeshacerCable != null) _botonDeshacerCable.interactable = cant > 0;
            if (_botonLimpiarCables != null) _botonLimpiarCables.interactable = cant > 0;
        }

        private void RefrescarPanelPinza()
        {
            ResultadoPinzaAmperometrica? lect = _controlador.Motor.UltimaMedicionPinza;
            if (lect == null)
            {
                if (_fondoLcdPinza != null) _fondoLcdPinza.color = FondoLcdNormal;
                if (_textoLcdPinza != null)
                {
                    _textoLcdPinza.text = "--- A~";
                    _textoLcdPinza.color = ColorTextoLcd;
                }
                if (_textoSubLcdPinza != null) _textoSubLcdPinza.text = "Hacé clic en un tramo de Fase iluminado";
                if (_textoEstadoPinza != null)
                {
                    _textoEstadoPinza.text = "LISTA PARA ABRAZAR CONDUCTOR";
                    _textoEstadoPinza.color = EstiloHud.Secundario;
                }
                if (_botonSoltarPinza != null) _botonSoltarPinza.interactable = false;
                ActualizarBarraTermicaPinzaVisual(0f, false);
                return;
            }

            if (_botonSoltarPinza != null) _botonSoltarPinza.interactable = true;
            if (_fondoLcdPinza != null) _fondoLcdPinza.color = lect.EnSobrecarga ? FondoLcdPeligro : FondoLcdNormal;
            if (_textoLcdPinza != null)
            {
                _textoLcdPinza.text = lect.TextoDisplay;
                _textoLcdPinza.color = lect.EnSobrecarga ? EstiloHud.Peligro : ColorTextoLcd;
            }
            if (_textoSubLcdPinza != null)
            {
                _textoSubLcdPinza.text = lect.NombreTramo + " · Nominal: " + lect.CorrienteNominalProteccion.ToString("0") + " A";
            }
            if (_textoEstadoPinza != null)
            {
                int pctCarga = Mathf.RoundToInt((float)lect.PorcentajeCarga);
                _textoEstadoPinza.text = lect.EnSobrecarga
                    ? "¡SOBRECARGA TÉRMICA! (" + pctCarga + "% de In)"
                    : "NORMAL (" + pctCarga + "% de In)";
                _textoEstadoPinza.color = lect.EnSobrecarga ? EstiloHud.Peligro : EstiloHud.Exito;
            }

            ActualizarBarraTermicaPinzaEnVivo();
        }

        private void ActualizarBarraTermicaPinzaEnVivo()
        {
            PuntoPinza220V? p = _controlador.Motor.PuntoPinzaActual;
            if (!p.HasValue)
            {
                return;
            }

            double cargaTermica = 0.0;
            bool sobrecarga = false;
            if (p.Value == PuntoPinza220V.CircuitoC1)
            {
                EstadoTermicoCircuito220V t = _controlador.Motor.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC1Iluminacion);
                cargaTermica = t.CargaTermica;
                sobrecarga = t.EnSobrecarga;
            }
            else if (p.Value == PuntoPinza220V.CircuitoC2)
            {
                EstadoTermicoCircuito220V t = _controlador.Motor.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC2Tomas);
                cargaTermica = t.CargaTermica;
                sobrecarga = t.EnSobrecarga;
            }
            else if (p.Value == PuntoPinza220V.CircuitoC3)
            {
                EstadoTermicoCircuito220V t = _controlador.Motor.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC3Taller);
                cargaTermica = t.CargaTermica;
                sobrecarga = t.EnSobrecarga;
            }
            else
            {
                EstadoTermicoCircuito220V t1 = _controlador.Motor.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC1Iluminacion);
                EstadoTermicoCircuito220V t2 = _controlador.Motor.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC2Tomas);
                EstadoTermicoCircuito220V t3 = _controlador.Motor.ObtenerEstadoTermicoCircuito(ModuloTablero220V.PiaC3Taller);
                cargaTermica = Mathf.Max((float)t1.CargaTermica, Mathf.Max((float)t2.CargaTermica, (float)t3.CargaTermica));
                sobrecarga = t1.EnSobrecarga || t2.EnSobrecarga || t3.EnSobrecarga;
            }

            ActualizarBarraTermicaPinzaVisual((float)cargaTermica, sobrecarga);
        }

        private void ActualizarBarraTermicaPinzaVisual(float ratio, bool sobrecarga)
        {
            float clamped = Mathf.Clamp01(ratio);
            if (_barraTermicaPinza != null)
            {
                RectTransform rt = _barraTermicaPinza.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(clamped, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                Color colBarra;
                if (sobrecarga || clamped >= 0.70f)
                {
                    float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.0f);
                    colBarra = Color.Lerp(EstiloHud.Peligro, new Color(1f, 0.45f, 0.20f, 1f), pulso * 0.65f);
                }
                else if (clamped >= 0.35f)
                {
                    colBarra = EstiloHud.Alerta;
                }
                else
                {
                    colBarra = EstiloHud.Exito;
                }
                _barraTermicaPinza.color = colBarra;
            }

            int pct = Mathf.RoundToInt(clamped * 100f);
            if (_textoBarraTermicaPinza != null && pct != _ultimoPctTermicoPinza)
            {
                _ultimoPctTermicoPinza = pct;
                _textoBarraTermicaPinza.text = "CARGA TÉRMICA BIMETAL: " + pct + "%";
            }
        }

        private void RefrescarPanelCargas()
        {
            for (int i = 0; i < _botonesArtefactos.Length && i < CatalogoCargas220V.TotalArtefactos; i++)
            {
                Button? btn = _botonesArtefactos[i];
                if (btn == null) continue;

                ArtefactoDomiciliario220V art = CatalogoCargas220V.Artefactos[i];
                bool enc = _controlador.Motor.EstaArtefactoEncendido(i);
                string pref = art.Circuito == ModuloTablero220V.PiaC1Iluminacion
                    ? "C1"
                    : (art.Circuito == ModuloTablero220V.PiaC2Tomas ? "C2" : "C3");

                if (btn.image != null)
                {
                    btn.image.color = enc ? new Color(0.14f, 0.42f, 0.28f, 1f) : EstiloHud.Control;
                }

                Text? txt = btn.GetComponentInChildren<Text>(true);
                if (txt != null)
                {
                    txt.text = "[" + (enc ? "ON" : "OFF") + "] " + pref + " · " + art.Nombre
                        + " (" + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(art.CorrienteAmperes) + ")";
                    txt.color = enc ? Color.white : EstiloHud.Secundario;
                    txt.fontStyle = enc ? FontStyle.Bold : FontStyle.Normal;
                }
            }

            if (_textoResumenCargas != null)
            {
                _textoResumenCargas.text = "Cabecera: " + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(_controlador.Motor.CorrienteGeneralAmperes)
                    + "  |  C1: " + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(_controlador.Motor.CorrienteC1Amperes)
                    + " · C2: " + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(_controlador.Motor.CorrienteC2Amperes)
                    + " · C3: " + EvaluadorCorrienteYSobrecarga220V.FormatearAmperes(_controlador.Motor.CorrienteC3Amperes);
            }
        }

        private void RefrescarPanelObjetivos()
        {
            if (_panelObjetivos == null) return;

            bool esPractica = _controlador.ModoActual == ModoSimulacion.Guiado;
            if (_placaEvaluacionActiva != null) _placaEvaluacionActiva.SetActive(!esPractica);
            if (_botonColapsarObjetivos != null) _botonColapsarObjetivos.gameObject.SetActive(esPractica);

            if (!esPractica)
            {
                if (_cuerpoObjetivos != null) _cuerpoObjetivos.SetActive(false);
                if (_textoTituloObjetivos != null) _textoTituloObjetivos.text = "EVALUACIÓN ACTIVA";
                return;
            }

            IReadOnlyList<ObjetivoPractica220V> objetivos = _controlador.Motor.ObjetivosActuales;
            int total = objetivos.Count;
            int completados = 0;
            int indiceActivo = -1;

            for (int i = 0; i < total; i++)
            {
                if (objetivos[i].Completado)
                {
                    completados++;
                }
                else if (indiceActivo < 0)
                {
                    indiceActivo = i;
                }
            }

            if (_textoTituloObjetivos != null)
            {
                _textoTituloObjetivos.text = "OBJETIVOS (" + completados + "/" + total + ") [O]";
            }
            if (_textoBotonColapsarObjetivos != null)
            {
                _textoBotonColapsarObjetivos.text = _objetivosColapsados ? "[+]" : "[-]";
            }
            if (_cuerpoObjetivos != null)
            {
                _cuerpoObjetivos.SetActive(!_objetivosColapsados);
            }
            if (_objetivosColapsados) return;

            if (_barraProgresoObjetivos != null)
            {
                float ratio = total > 0 ? Mathf.Clamp01(completados / (float)total) : 0f;
                RectTransform rt = _barraProgresoObjetivos.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _barraProgresoObjetivos.color = completados == total ? EstiloHud.Exito : EstiloHud.Acento;
            }

            for (int i = 0; i < _textosFilasObjetivos.Length; i++)
            {
                Text? fila = _textosFilasObjetivos[i];
                if (fila == null) continue;

                if (i >= total)
                {
                    fila.gameObject.SetActive(false);
                    continue;
                }

                fila.gameObject.SetActive(true);
                ObjetivoPractica220V obj = objetivos[i];
                if (obj.Completado)
                {
                    fila.text = "[✓] " + obj.TituloCorto;
                    fila.color = EstiloHud.Exito;
                    fila.fontStyle = FontStyle.Normal;
                }
                else if (i == indiceActivo)
                {
                    fila.text = "[●] " + obj.TituloCorto;
                    fila.color = EstiloHud.Acento;
                    fila.fontStyle = FontStyle.Bold;
                }
                else
                {
                    fila.text = "[ ] " + obj.TituloCorto;
                    fila.color = EstiloHud.Secundario;
                    fila.fontStyle = FontStyle.Normal;
                }
            }

            if (_textoDetalleObjetivoActivo != null)
            {
                if (indiceActivo >= 0 && indiceActivo < total)
                {
                    _textoDetalleObjetivoActivo.text = "SIGUIENTE: " + objetivos[indiceActivo].DetalleTecnico;
                    _textoDetalleObjetivoActivo.color = EstiloHud.Texto;
                }
                else
                {
                    _textoDetalleObjetivoActivo.text = "✓ Todos los hitos completados. Presioná 'Emitir Dictamen' para cerrar el nivel.";
                    _textoDetalleObjetivoActivo.color = EstiloHud.Exito;
                }
            }
        }

        private void RefrescarMiniUnifilar()
        {
            if (_panelUnifilar == null || !_panelUnifilar.activeSelf) return;

            EstadoUnifilar220V uni = _controlador.Motor.ObtenerEstadoUnifilar();

            if (_uniLineaRed != null) _uniLineaRed.color = uni.AcometidaEnergizada ? ColorUnifilar220V : ColorUnifilar0V;
            AplicarNodoUnifilar(_uniCajaItmGeneral, _uniTextoItmGeneral, "ITM C25", uni.EstadoItmGeneral, uni.TramoGeneralADisyuntorEnergizado);
            if (_uniLineaGenDiff != null) _uniLineaGenDiff.color = uni.TramoGeneralADisyuntorEnergizado ? ColorUnifilar220V : ColorUnifilar0V;
            AplicarNodoUnifilar(_uniCajaDisyuntor, _uniTextoDisyuntor, "ID 30mA", uni.EstadoDisyuntor, uni.BarraDistribucionEnergizada);
            if (_uniBarraPeine != null) _uniBarraPeine.color = uni.BarraDistribucionEnergizada ? ColorUnifilar220V : ColorUnifilar0V;

            AplicarRamaUnifilar(0, "C1 " + _controlador.ObtenerCalibreCircuito(1), uni.EstadoTermicaC1, uni.SalidaFaseC1Energizada, uni.CargaC1Activa, _controlador.ObtenerNombreCircuito(1));
            AplicarRamaUnifilar(1, "C2 " + _controlador.ObtenerCalibreCircuito(2), uni.EstadoTermicaC2, uni.SalidaFaseC2Energizada, uni.CargaC2Activa, _controlador.ObtenerNombreCircuito(2));
            AplicarRamaUnifilar(2, "C3 " + _controlador.ObtenerCalibreCircuito(3), uni.EstadoTermicaC3, uni.SalidaFaseC3Energizada, uni.CargaC3Activa, _controlador.ObtenerNombreCircuito(3));
        }

        private static void AplicarNodoUnifilar(Image? caja, Text? txt, string nombre, EstadoLlave220V estado, bool salidaEnergizada)
        {
            if (caja != null)
            {
                caja.color = estado == EstadoLlave220V.Disparada
                    ? ColorUnifilarDisparo
                    : (salidaEnergizada ? ColorUnifilar220V : ColorUnifilar0V);
            }
            if (txt != null)
            {
                string sufijo = estado == EstadoLlave220V.Arriba ? "ON" : (estado == EstadoLlave220V.Disparada ? "DISP" : "OFF");
                txt.text = nombre + " · " + sufijo;
                txt.color = Color.white;
            }
        }

        private void AplicarRamaUnifilar(int idx, string codigo, EstadoLlave220V estado, bool faseEnergizada, bool cargaActiva, string nombreCarga)
        {
            if (idx < _uniCajasTermicas.Length && _uniCajasTermicas[idx] != null)
            {
                _uniCajasTermicas[idx].color = estado == EstadoLlave220V.Disparada
                    ? ColorUnifilarDisparo
                    : (faseEnergizada ? ColorUnifilar220V : ColorUnifilar0V);
            }
            if (idx < _uniTextosTermicas.Length && _uniTextosTermicas[idx] != null)
            {
                string suf = estado == EstadoLlave220V.Arriba ? "ON" : (estado == EstadoLlave220V.Disparada ? "DISP" : "OFF");
                _uniTextosTermicas[idx].text = codigo + "\n" + suf;
            }
            if (idx < _uniLineasCargas.Length && _uniLineasCargas[idx] != null)
            {
                _uniLineasCargas[idx].color = faseEnergizada ? ColorUnifilar220V : ColorUnifilar0V;
            }
            if (idx < _uniTextosCargas.Length && _uniTextosCargas[idx] != null)
            {
                _uniTextosCargas[idx].text = nombreCarga + "\n" + (cargaActiva ? "220V" : "0V");
                _uniTextosCargas[idx].color = cargaActiva ? EstiloHud.Exito : EstiloHud.Secundario;
            }
        }

        private void ActualizarBannerHerramienta(ModoHerramienta220V herramienta)
        {
            if (_textoBannerHerramienta == null || _fondoBannerHerramienta == null) return;

            if (_controlador.ModoArmadoDinActivo)
            {
                _fondoBannerHerramienta.color = FondoBannerIntervencion;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.text = _controlador.ModuloSeleccionadoParaArmado.HasValue
                    ? "ETAPA 1 (DIN) · Hacé clic en una ranura POS 1..POS 5 para montar " + _controlador.ObtenerNombreModuloDinamico(_controlador.ModuloSeleccionadoParaArmado.Value)
                    : "ETAPA 1 (CALIBRES + DIN) · Ajustá calibres abajo, montá POS 1..POS 5 y confirmá para pasar a Cableado";
                return;
            }

            if (_controlador.ModoCableadoObraActivo)
            {
                _fondoBannerHerramienta.color = FondoBannerTester;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Acento;
                _textoBannerHerramienta.color = Color.white;
                _textoBannerHerramienta.text = _controlador.BorneOrigenCableadoSeleccionado.HasValue
                    ? "ETAPA 2 (CABLEADO) · Origen: " + ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(_controlador.BorneOrigenCableadoSeleccionado.Value) + " → Clic en Borne Destino"
                    : "ETAPA 2 (CABLEADO IRAM/AEA) · Elegí Color + Sección abajo → Clic Borne Origen → Clic Borne Destino · [Z] Deshacer";
                return;
            }

            if (herramienta == ModoHerramienta220V.ManoOperar)
            {
                _fondoBannerHerramienta.color = FondoBannerMano;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Secundario;
                _textoBannerHerramienta.color = EstiloHud.Texto;
                _textoBannerHerramienta.text = "HERRAMIENTA: MANO · Clic en palancas o botón Test (T) · [C] Panel de Cargas";
            }
            else if (herramienta == ModoHerramienta220V.TesterMultimetro)
            {
                _fondoBannerHerramienta.color = FondoBannerTester;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Acento;
                _textoBannerHerramienta.color = Color.white;
                _textoBannerHerramienta.text = "HERRAMIENTA: TESTER · Clic der.: Punta Negra | Clic izq.: Punta Roja | [X] Soltar | [Esc] Salir";
            }
            else if (herramienta == ModoHerramienta220V.PinzaAmperometrica)
            {
                _fondoBannerHerramienta.color = FondoBannerIntervencion;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.color = Color.white;
                _textoBannerHerramienta.text = "HERRAMIENTA: PINZA (A~) · Hacé clic en un tramo de Fase iluminado | [C] Cargas | [Esc] Salir";
            }
            else
            {
                _fondoBannerHerramienta.color = FondoBannerIntervencion;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.text = "MODO INTERVENCIÓN · Clic en el módulo a reemplazar (¡bajá ITM General y verificá 0 V!) · [Esc] Cancelar";
            }
        }

        private void RefrescarPanelMultimetro()
        {
            EstadoMultimetro m = _controlador.Multimetro;

            ColorearBotonEscala(_botonEscalaOff, m.ModoActual == ModoMultimetro.Off, "OFF");
            ColorearBotonEscala(_botonEscalaVoltaje, m.ModoActual == ModoMultimetro.VoltajeAC, "V~ 600V");
            ColorearBotonEscala(_botonEscalaContinuidad, m.ModoActual == ModoMultimetro.Continuidad, "Ω CONT.");

            bool tienePuntas = m.PuntaNegraFijada.HasValue || m.PuntaRojaActual.HasValue;
            if (_botonSoltarPuntas != null) _botonSoltarPuntas.interactable = tienePuntas;
            if (_botonReemplazarFusible != null) _botonReemplazarFusible.gameObject.SetActive(m.FusibleQuemado);

            if (_textoAlertaFusible != null)
            {
                _textoAlertaFusible.gameObject.SetActive(m.FusibleQuemado);
                if (m.FusibleQuemado)
                {
                    _textoAlertaFusible.text = "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos";
                }
            }

            _textoPuntaNegra.text = "● NEGRA (Ref.): " + (m.PuntaNegraFijada.HasValue
                ? CatalogoTextosMonofasico220V.ObtenerNombreBorne(m.PuntaNegraFijada.Value)
                : "Sin apoyar — Clic der. en borne");
            _textoPuntaRoja.text = "● ROJA (Medir): " + (m.PuntaRojaActual.HasValue
                ? CatalogoTextosMonofasico220V.ObtenerNombreBorne(m.PuntaRojaActual.Value)
                : "Sin apoyar — Clic izq. en borne");

            if (m.FusibleQuemado)
            {
                _fondoLcd.color = FondoLcdPeligro;
                _textoLcd.color = EstiloHud.Peligro;
                _textoLcd.text = "FUSE ERR";
                _textoSubLcd.text = "FUSIBLE QUEMADO · Tocá 'Reemplazar Fusible'";
                return;
            }

            _fondoLcd.color = FondoLcdNormal;
            _textoLcd.color = ColorTextoLcd;

            if (m.ModoActual == ModoMultimetro.Off)
            {
                _textoLcd.text = "OFF";
                _textoSubLcd.text = "Elegí escala V~ 600V o Ω CONT. abajo";
            }
            else if (m.UltimaMedicion != null && m.PuntaNegraFijada.HasValue && m.PuntaRojaActual.HasValue)
            {
                _textoLcd.text = m.UltimaMedicion.TextoDisplay;
                _textoSubLcd.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "AC VOLTS · 600 V~ MAX" : "CONTINUIDAD · Ω / BEEP";
            }
            else
            {
                _textoLcd.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "--- V~" : "--- Ω";
                _textoSubLcd.text = !m.PuntaNegraFijada.HasValue
                    ? "Clic der. en borne = Punta Negra (Ref.)"
                    : "Clic izq. en borne = Medir con Roja";
            }
        }

        private void ManejarHerramientaCambiada(ModoHerramienta220V _)
        {
            RefrescarHudEnVivo();
        }

        private void ManejarFlujoCambiado(bool _)
        {
            RefrescarHudEnVivo();
        }

        private void ManejarObjetivoCompletado(ObjetivoPractica220V objetivo)
        {
            if (_controlador.ModoActual == ModoSimulacion.Guiado)
            {
                MostrarFeedbackYToast(objetivo.MensajeConfirmacion, EstiloHud.Exito);
                RefrescarPanelObjetivos();
            }
        }

        private void ManejarArmadoDinValidado(ResultadoValidacionArmadoDin resultado)
        {
            if (_tarjetaResultadoArmadoDin == null || _textoResultadoArmadoDin == null)
            {
                return;
            }

            if (resultado.EsValido)
            {
                _tarjetaResultadoArmadoDin.SetActive(false);
                return;
            }

            if (_textoTituloResultadoArmadoDin != null)
            {
                _textoTituloResultadoArmadoDin.text = "VERIFICACIÓN NORMATIVA AEA 90364 · CORREGÍ EL ARMADO";
            }

            _sbHallazgos.Clear();
            for (int i = 0; i < resultado.ErroresNormativos.Count; i++)
            {
                if (i > 0) _sbHallazgos.Append('\n');
                _sbHallazgos.Append("✕ ");
                _sbHallazgos.Append(resultado.ErroresNormativos[i]);
            }

            _textoResultadoArmadoDin.text = _sbHallazgos.ToString();
            _tarjetaResultadoArmadoDin.SetActive(true);
        }

        private void ManejarCableadoObraValidado(ResultadoValidacionCableado220V resultado)
        {
            if (_tarjetaResultadoArmadoDin == null || _textoResultadoArmadoDin == null)
            {
                return;
            }

            if (resultado.EsNormativamenteAprobado)
            {
                _tarjetaResultadoArmadoDin.SetActive(false);
                return;
            }

            if (_textoTituloResultadoArmadoDin != null)
            {
                _textoTituloResultadoArmadoDin.text = resultado.HayCortocircuito
                    ? "¡CORTOCIRCUITO FÍSICO EN CABLEADO! · CORREGÍ ANTES DE ENERGIZAR"
                    : "HALLAZGOS AEA 90364 / IRAM 2183 · CORREGÍ EL CABLEADO SIN REINICIAR";
            }

            _sbHallazgos.Clear();
            int max = Mathf.Min(resultado.HallazgosAEA.Count, 5);
            for (int i = 0; i < max; i++)
            {
                if (i > 0) _sbHallazgos.Append('\n');
                _sbHallazgos.Append("✕ ");
                _sbHallazgos.Append(resultado.HallazgosAEA[i].DescripcionTecnica);
            }
            if (resultado.HallazgosAEA.Count > max)
            {
                _sbHallazgos.Append("\n(+ ");
                _sbHallazgos.Append(resultado.HallazgosAEA.Count - max);
                _sbHallazgos.Append(" hallazgo(s) adicional(es) en Radiografía AI-Ready)");
            }

            _textoResultadoArmadoDin.text = _sbHallazgos.ToString();
            _tarjetaResultadoArmadoDin.SetActive(true);
        }

        private void ManejarPistaSolicitada(string pista, bool concedida)
        {
            if (concedida && _tarjetaPistaCriterio != null && _textoPistaCriterio != null)
            {
                _textoPistaCriterio.text = pista;
                _tarjetaPistaCriterio.SetActive(true);
            }
        }

        private void MostrarFeedbackYToast(string texto, Color color)
        {
            if (_textoFeedback != null)
            {
                _textoFeedback.text = texto;
                _textoFeedback.color = color;
            }
            if (_bordeFeedback != null) _bordeFeedback.color = color;

            if (_panelToast != null && _textoToast != null && _pantallaEnVivo.activeSelf)
            {
                _textoToast.text = texto;
                _textoToast.color = color;
                if (_bordeToast != null) _bordeToast.color = color;
                _panelToast.SetActive(true);
                _tiempoRestanteToast = DuracionToastSegundos;
            }
        }

        private void AbrirModalDictamen()
        {
            if (!_controlador.SesionActiva) return;
            if (_panelAyudaControles != null) _panelAyudaControles.SetActive(false);
            OcultarTooltip();
            _modalDictamen.SetActive(true);
        }

        private void CerrarModalDictamen()
        {
            _modalDictamen.SetActive(false);
        }

        private void ElegirDictamen(DictamenTecnico220V dictamen)
        {
            _modalDictamen.SetActive(false);
            _controlador.EmitirDictamen(dictamen);
        }

        private void MostrarCierre(ResultadoEvaluacion220V res, string rutaJson)
        {
            MostrarPantalla(_pantallaCierre);

            Color colorBanner = res.OcurrioAccidenteFatal
                ? new Color(0.55f, 0.10f, 0.10f, 1f)
                : (res.EsAprobado ? new Color(0.10f, 0.42f, 0.24f, 1f) : new Color(0.52f, 0.30f, 0.08f, 1f));

            _bannerVeredicto.color = colorBanner;
            _textoVeredicto.text = res.ReporteTelemetria.Evaluacion.VeredictoFinal;
            _textoResumenFinal.text = "PUNTAJE FINAL: " + res.PuntajeFinal + " / 100   |   TIEMPO: "
                + FormatearTiempo((int)res.ReporteTelemetria.DuracionTotalSegundos)
                + "   |   PISTAS: " + res.ReporteTelemetria.TotalAyudasSolicitadas
                + "   |   " + _controlador.Motor.ObtenerNombreEscenarioActual();

            DimensionesDesempeno220V d = res.Dimensiones220V;
            AsignarDimension(0, "SEGURIDAD CRÍTICA", d.SeguridadCritica);
            AsignarDimension(1, "CRITERIO DIAGNÓSTICO", d.CriterioDiagnostico);
            AsignarDimension(2, "DOMINIO INSTRUMENTAL", d.DominioInstrumental);
            AsignarDimension(3, "EFICIENCIA OPERATIVA", d.EficienciaOperativa);

            _sbHallazgos.Clear();
            IReadOnlyList<ObjetivoPractica220V> hitos = _controlador.Motor.ObjetivosActuales;
            if (hitos.Count > 0)
            {
                _sbHallazgos.AppendLine("HITOS DEL NIVEL:");
                for (int i = 0; i < hitos.Count; i++)
                {
                    _sbHallazgos.Append(hitos[i].Completado ? "✓ " : "✕ ");
                    _sbHallazgos.AppendLine(hitos[i].TituloCorto);
                }
                _sbHallazgos.AppendLine();
            }

            _sbHallazgos.AppendLine("HALLAZGOS DE EVALUACIÓN:");
            for (int i = 0; i < res.HallazgosTecnicos.Count; i++)
            {
                _sbHallazgos.AppendLine(res.HallazgosTecnicos[i]);
            }

            _textoHallazgos.text = _sbHallazgos.ToString();
            _textoHallazgos.rectTransform.sizeDelta = new Vector2(_textoHallazgos.rectTransform.sizeDelta.x, Mathf.Max(190f, _textoHallazgos.preferredHeight + 18f));

            string rutaRad = _controlador.UltimaRutaRadiografiaJson;
            _textoRutaTelemetria.text = string.IsNullOrEmpty(rutaJson)
                ? "Telemetría JSON v1.0 (simuladorId: tablero-monofasico-220v) generada en memoria."
                : "Telemetría JSON v1.0 exportada en:\n" + rutaJson
                    + (string.IsNullOrEmpty(rutaRad) ? string.Empty : "\nRadiografía Obra AI-Ready:\n" + rutaRad);

            _botonAbrirCarpeta.gameObject.SetActive(_controlador.PuedeAbrirCarpetaTelemetria);
            if (_botonSiguienteNivel != null)
            {
                _botonSiguienteNivel.gameObject.SetActive(_controlador.TieneSiguienteNivel);
            }
        }

        private void AsignarDimension(int idx, string titulo, double valor)
        {
            Color color = valor >= 75.0 ? EstiloHud.Exito : (valor >= 50.0 ? EstiloHud.Alerta : EstiloHud.Peligro);
            if (idx < _textosDimensiones.Length && _textosDimensiones[idx] != null)
            {
                _textosDimensiones[idx].text = titulo + "\n" + valor.ToString("0.0") + " / 100";
                _textosDimensiones[idx].color = color;
            }

            if (idx < _barrasDimensiones.Length && _barrasDimensiones[idx] != null)
            {
                float ratio = Mathf.Clamp01((float)(valor / 100.0));
                RectTransform rt = _barrasDimensiones[idx].rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _barrasDimensiones[idx].color = color;
            }
        }

        private void ManejarHoverCambiado(ElementoInteractuable220V? elemento, Vector2 posCursor)
        {
            _hoverActual = elemento;
            if (elemento == null || !_controlador.SesionActiva || TieneModalBloqueanteAbierto)
            {
                OcultarTooltip();
                return;
            }

            ActualizarContenidoTooltip(elemento);
            if (!_panelTooltip.gameObject.activeSelf) _panelTooltip.gameObject.SetActive(true);
            PosicionarTooltip(posCursor);
        }

        private void ActualizarContenidoTooltip(ElementoInteractuable220V elemento)
        {
            _textoTooltipTitulo.text = elemento.ObtenerTituloTooltip();
            if (_textoTooltipFuncion != null)
            {
                _textoTooltipFuncion.text = elemento.ObtenerFuncionTooltip();
            }
            _textoTooltipAccion.text = elemento.ObtenerAccionTooltip(_controlador.HerramientaActual);
            Color colorAcento = _controlador.HerramientaActual == ModoHerramienta220V.ReemplazarModulo
                ? EstiloHud.Alerta
                : EstiloHud.Acento;
            _bordeTooltip.color = colorAcento;
            _textoTooltipAccion.color = colorAcento;
        }

        private void OcultarTooltip()
        {
            _hoverActual = null;
            if (_panelTooltip != null && _panelTooltip.gameObject.activeSelf)
            {
                _panelTooltip.gameObject.SetActive(false);
            }
        }

        private void PosicionarTooltip(Vector2 posPantalla)
        {
            if (_panelTooltip == null || _canvasRect == null) return;
            Camera? cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, posPantalla, cam, out Vector2 pt)) return;

            Rect lim = _canvasRect.rect;
            Vector2 tam = _panelTooltip.sizeDelta;
            float x = pt.x + 22f;
            float y = pt.y - 22f;
            if (x + tam.x > lim.xMax - 14f) x = pt.x - 22f - tam.x;
            if (y - tam.y < lim.yMin + 14f) y = pt.y + 22f + tam.y;

            _panelTooltip.anchoredPosition = new Vector2(
                Mathf.Clamp(x, lim.xMin + 14f, lim.xMax - tam.x - 14f),
                Mathf.Clamp(y, lim.yMin + tam.y + 14f, lim.yMax - 14f));
        }

        private void SeleccionarMano() { _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar); }
        private void SeleccionarTester() { _controlador.EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro); }
        private void SeleccionarReemplazar() { _controlador.EstablecerHerramienta(ModoHerramienta220V.ReemplazarModulo); }
        private void SeleccionarPinza() { _controlador.EstablecerHerramienta(ModoHerramienta220V.PinzaAmperometrica); }
        private void AlternarFlujo220V() { _controlador.AlternarVisionFlujo220V(); }
        private void SolicitarPista() { _controlador.SolicitarPista(); }
        private void ReiniciarSesion() { if (_controlador.SesionActiva) _controlador.ReiniciarSesionActual(); }
        private void ReintentarDesdeDebriefing() { _controlador.ReiniciarSesionActual(); }
        private void SiguienteNivelDesdeDebriefing() { _controlador.IniciarSiguienteNivel(); }
        private void EscalaOff() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.Off); }
        private void EscalaVoltaje() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC); }
        private void EscalaContinuidad() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.Continuidad); }
        private void SoltarPuntas() { _controlador.SoltarPuntasTester(); }
        private void CerrarTester() { _controlador.CerrarTesterAVolverMano(); }
        private void ReemplazarFusible() { _controlador.ReemplazarFusibleTester(); }
        private void AlternarAudio() { _audioFeedback?.AlternarAudio(); }
        private void AbrirCarpeta() { _controlador.AbrirCarpetaTelemetria(); }
        private void AbrirCarpetaPlantillas() { CargadorPlantillasUnity220V.AbrirCarpetaPlantillasUsuario(); }
        private void SeleccionarModuloBandejaDin(ModuloTablero220V modulo) { _controlador.SeleccionarModuloBandejaArmado(modulo); }
        private void CiclarCalibreDin(ModuloTablero220V modulo) { _controlador.CiclarCalibreModuloObra1B(modulo); }
        private void VerificarArmadoDin() { _controlador.ValidarArmadoDin(); }
        private void ElegirColorMarron() { _controlador.SeleccionarColorCableado(ColorConductorIRAM.MarronFase); }
        private void ElegirColorCeleste() { _controlador.SeleccionarColorCableado(ColorConductorIRAM.CelesteNeutro); }
        private void ElegirColorPat() { _controlador.SeleccionarColorCableado(ColorConductorIRAM.VerdeAmarilloPAT); }
        private void ElegirSeccion1_5() { _controlador.SeleccionarSeccionCableado(SeccionConductorMm2.Seccion1_5); }
        private void ElegirSeccion2_5() { _controlador.SeleccionarSeccionCableado(SeccionConductorMm2.Seccion2_5); }
        private void ElegirSeccion4_0() { _controlador.SeleccionarSeccionCableado(SeccionConductorMm2.Seccion4_0); }
        private void DeshacerCableObra() { _controlador.DeshacerUltimoCableObra(); }
        private void VaciarCablesObra() { _controlador.VaciarCablesObra(); }
        private void EnergizarYProbarObra() { _controlador.EnergizarYProbarObra(); }
        private void SoltarPinza() { _controlador.SoltarPinzaAmperometrica(); }
        private void CerrarPinza() { _controlador.CerrarPinzaAVolverMano(); }
        private void AlternarArtefacto(int idx) { _controlador.AlternarArtefactoVivienda(idx); }

        private void VolverAMenuPrincipal()
        {
            if (Application.CanStreamedLevelBeLoaded("MenuPrincipal"))
            {
                SceneManager.LoadScene("MenuPrincipal");
                return;
            }
            MostrarFeedbackYToast("Ejecutá 'Simulador/Construir Menú Principal' en Unity para registrar MenuPrincipal en Build Settings.", EstiloHud.Alerta);
        }

        private void VolverABriefing()
        {
            RecargarPlantillasInstitucionales();
            if (_escenario != null)
            {
                _escenario.value = CatalogoTextosMonofasico220V.ObtenerIndiceNivel(_controlador.EscenarioActual);
                _escenario.RefreshShownValue();
            }
            ActualizarDescripcionesBriefing();
            MostrarPantalla(_pantallaInicio);
        }

        private void ActualizarTextoAudio(bool activo)
        {
            if (_textoAudio != null) _textoAudio.text = activo ? "Audio: ON [M]" : "Audio: OFF [M]";
        }

        private static void ColorearBotonHerramienta(Button? boton, bool activo, Color colorActivo)
        {
            if (boton == null || boton.image == null) return;
            boton.image.color = activo ? colorActivo : EstiloHud.Control;
            Text? txt = boton.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                txt.color = activo ? Color.white : EstiloHud.Secundario;
                txt.fontStyle = activo ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static void ColorearBotonEscala(Button boton, bool activo, string etiquetaBase)
        {
            if (boton == null || boton.image == null) return;
            boton.image.color = activo ? EstiloHud.Alerta : EstiloHud.Control;
            Text? txt = boton.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                txt.text = activo ? "● " + etiquetaBase : etiquetaBase;
                txt.color = activo ? EstiloHud.Fondo : EstiloHud.Texto;
                txt.fontStyle = activo ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static string FormatearCronometro(int segundosTotales)
        {
            return "TIEMPO  " + FormatearTiempo(segundosTotales);
        }

        private static string FormatearTiempo(int segundosTotales)
        {
            int min = Mathf.Max(0, segundosTotales) / 60;
            int seg = Mathf.Max(0, segundosTotales) % 60;
            return min.ToString("00") + ":" + seg.ToString("00");
        }
    }
}
